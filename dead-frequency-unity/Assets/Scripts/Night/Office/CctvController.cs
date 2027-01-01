// Monitor de cámaras (equivale a CameraSystem + CameraView del juego web).
// Renderiza la cámara CCTV elegida en un RenderTexture y lo muestra a pantalla completa con aspecto CRT/VHS (OnGUI).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    /// <summary>Plano de cámaras de la Estación Kilohercio (copiado de src/game/data/map.ts).</summary>
    public static class CctvMap
    {
        public struct CamDef
        {
            public string id, room, name;
            public Vector2 map;
            public CamDef(string id, string room, string name, float x, float y)
            {
                this.id = id; this.room = room; this.name = name; map = new Vector2(x, y);
            }
        }

        /// <summary>Tamaño del minimapa en la web (coordenadas locales).</summary>
        public static readonly Vector2 MapSize = new Vector2(360f, 300f);

        public static readonly CamDef[] Cameras =
        {
            new CamDef("1A", "estudio", "Estudio A", 172, 58),
            new CamDef("1B", "control", "Sala de control", 82, 124),
            new CamDef("1C", "vestibulo", "Vestíbulo", 300, 112),
            new CamDef("2", "archivo", "Archivo de cintas", 172, 134),
            new CamDef("3A", "pasillo_oeste", "Pasillo oeste", 110, 192),
            new CamDef("3B", "esquina_oeste", "Esquina oeste", 118, 244),
            new CamDef("4A", "pasillo_este", "Pasillo este", 252, 186),
            new CamDef("4B", "esquina_este", "Esquina este", 228, 244),
            new CamDef("5", "antena", "Sala de la antena", 300, 32),
            new CamDef("6", "generador", "Sala del generador", 172, 194),
        };

        public static readonly Vector2 OfficeMapPos = new Vector2(172f, 272f);

        /// <summary>Pasillos dibujados en el minimapa.</summary>
        public static readonly string[][] Links =
        {
            new[] { "estudio", "control" },
            new[] { "estudio", "vestibulo" },
            new[] { "estudio", "archivo" },
            new[] { "vestibulo", "antena" },
            new[] { "control", "pasillo_oeste" },
            new[] { "archivo", "pasillo_oeste" },
            new[] { "archivo", "generador" },
            new[] { "vestibulo", "pasillo_este" },
            new[] { "pasillo_oeste", "esquina_oeste" },
            new[] { "pasillo_este", "esquina_este" },
            new[] { "esquina_oeste", "oficina" },
            new[] { "esquina_este", "oficina" },
        };

        public static int IndexOfRoom(string room)
        {
            for (int i = 0; i < Cameras.Length; i++) if (Cameras[i].room == room) return i;
            return -1;
        }

        public static int IndexOfId(string id)
        {
            for (int i = 0; i < Cameras.Length; i++) if (Cameras[i].id == id) return i;
            return -1;
        }

        public static Vector2 RoomMapPos(string room)
        {
            int i = IndexOfRoom(room);
            return i >= 0 ? Cameras[i].map : OfficeMapPos;
        }
    }

    [DisallowMultipleComponent]
    public class CctvController : MonoBehaviour
    {
        [Header("Render")]
        public int renderWidth = 640;
        [Range(60f, 100f)] public float fieldOfView = 78f;
        [Tooltip("Barrido lento a izquierda/derecha de cada cámara (grados). 0 = fija.")]
        public float sweepDegrees = 4f;
        public float sweepPeriod = 9f;
        public bool fillLight = true;
        public float fillIntensity = 0.7f;
        public float fillRange = 14f;
        public Color tint = new Color(0.80f, 0.95f, 0.86f, 1f);

        [Header("Estado inicial")]
        public int startIndex = 0;

        OfficeController office;
        Camera cam;
        Light fill;
        RenderTexture rt;
        AudioSource staticSource;
        AudioSource caidaSource;   // 31-12: el fallo que suena mientras se mira una cámara que no funciona
        AudioSource switchSource;

        Transform[] nodes;
        Vector3[] camPos;
        Quaternion[] camRot;
        bool ready;

        int current;
        float interferenceUntil;
        IAI subscribedAI;

        int savedMask = -1;
        bool maskStolen;

        Texture2D white, noise, scan, vignette;
        Color32[] noisePixels;
        float noiseTimer;
        GUIStyle labelStyle, smallStyle, buttonStyle, buttonOnStyle, bigStyle;
        int styleHeight;

        /// <summary>Hook de Bosses/OnAirBoss: true = las teclas 0-9 son del panel del código (no cambian de cámara).</summary>
        public static bool DigitKeysCaptured;

        public int CurrentIndex { get { return current; } }
        public CctvMap.CamDef Current { get { return CctvMap.Cameras[current]; } }

        /// <summary>
        /// Sin imagen. Regla de la web: las cámaras van por la línea del generador y NUNCA se cortan por un fusible
        /// (si F2 las apagara, no podrías llegar a la CAM 6 para reiniciarlo); solo el apagón total las mata.
        /// </summary>
        bool Blown
        {
            get { PowerSystem p = Night.Power as PowerSystem; return p != null && p.IsOutage; }
        }

        /// <summary>29-12: la cámara que se mira está caída (CamPanel): solo estática hasta reiniciarla en el cuadro de detrás.</summary>
        bool Fallen { get { return CamPanel.Current != null && CamPanel.Current.IsDown(CctvMap.Cameras[current].room); } }

        /// <summary>¿Se está mirando la CAM 6 (generador), donde está el cuadro de fusibles?</summary>
        public bool OnGeneratorCam { get { return office != null && office.CamerasUp && CctvMap.Cameras[current].room == "generador"; } }

        /// <summary>
        /// Reinicia un fusible desde el cuadro de la CAM 6 (como el clic en el panel de fusibles de la web).
        /// Solo funciona con el monitor subido y la CAM 6 seleccionada. Teclas: F1 / F2 / F3.
        /// </summary>
        public bool TryResetFuse(Fuse f)
        {
            if (!OnGeneratorCam || (office != null && office.Locked)) return false;
            PowerSystem p = Night.Power as PowerSystem;
            if (p == null) return false;
            bool ok = p.TryReset(f);
            // (03-12-2026) sin clic de tecla al rearmar fusibles: solo suena al abrir las cámaras
            return ok;
        }

        float InterferenceLevel { get { return Mathf.Clamp01((interferenceUntil - Time.time) / 0.4f); } }

        /// <summary>La imagen está cortada (ráfaga de interferencia, cámara caída o apagón total).</summary>
        public bool NoSignal { get { return Time.time < interferenceUntil || Blown || Fallen; } }

        /// <summary>Sala observada (id web) o null si el monitor está bajado o sin señal.</summary>
        public string WatchedRoom
        {
            get
            {
                if (office == null || !office.CamerasUp || office.TabletRaise < 1f || NoSignal) return null;
                return CctvMap.Cameras[current].room;
            }
        }

        // ------------------------------------------------------------------ Ciclo de vida

        void Awake()
        {
            office = GetComponent<OfficeController>();
            current = Mathf.Clamp(startIndex, 0, CctvMap.Cameras.Length - 1);
            staticSource = StationFind.MakeSource(gameObject, 0f, true);
            staticSource.clip = Night.Clip("loop/estatica_camaras");
            staticSource.volume = 0f;
            caidaSource = StationFind.MakeSource(gameObject, 0f, true);
            caidaSource.clip = Night.Clip("loop/camara_caida");
            caidaSource.volume = 0.22f;   // bajo: no debe tapar las pistas de los enemigos
            switchSource = StationFind.MakeSource(gameObject, 0f, false);
        }

        void Start()
        {
            SetupNodes();
            SetupCamera();
            BuildTextures();
            SetupTvScreen();
            SetupHeroKeys();
            ready = true;
        }

        void OnDestroy()
        {
            if (subscribedAI != null) subscribedAI.Moved -= OnMoved;
            subscribedAI = null;
            if (rt != null) { rt.Release(); Destroy(rt); }
            RestoreOfficeMask();
        }

        void SetupNodes()
        {
            int n = CctvMap.Cameras.Length;
            nodes = new Transform[n];
            camPos = new Vector3[n];
            camRot = new Quaternion[n];
            for (int i = 0; i < n; i++)
            {
                string room = CctvMap.Cameras[i].room;
                Transform t = StationFind.Find("CCTV_" + room);
                nodes[i] = t;
                if (t == null)
                {
                    Debug.LogWarning("[CCTV] No encuentro 'CCTV_" + room + "'.");
                    camPos[i] = Vector3.zero;
                    camRot[i] = Quaternion.identity;
                    continue;
                }
                camPos[i] = t.position;

                // La mirada de la cámara de Blender (-Z local) puede acabar en otro eje tras el FBX:
                // elegimos el eje que apunta hacia los Anchor_<sala>_* de esa sala.
                Vector3 dir;
                var anchors = StationFind.FindPrefix("Anchor_" + room + "_");
                if (anchors.Count > 0)
                {
                    Vector3 c = Vector3.zero;
                    foreach (Transform a in anchors) c += a.position;
                    c /= anchors.Count;
                    // Apuntamos un poco por encima de los pies (a media altura del personaje).
                    Vector3 to = c + Vector3.up * 0.9f - t.position;
                    dir = StationFind.BestAxis(t, to, true);
                    // Si el eje elegido se desvía mucho, miramos directamente al centro de los anclajes.
                    if (Vector3.Dot(dir, to.normalized) < 0.6f) dir = to.normalized;
                }
                else
                {
                    // Sin anclajes: según la conversión de ejes del FBX, -Z de Blender suele quedar en -Y local.
                    dir = -t.up;
                    if (Mathf.Abs(dir.y) > 0.95f) dir = -t.forward;
                }
                if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
                camRot[i] = Quaternion.LookRotation(dir.normalized, Vector3.up);
                if (room == "generador" && PlaceGeneratorCam(i)) continue;
                Unblock(i, anchors.Count > 0 ? AnchorCenter(anchors) + Vector3.up * 0.9f : (Vector3?)null);
            }
        }

        /// <summary>04-12 (fran: «la cámara 6 del generador no ve la sala del generador»): la CAM 6 se pone en la esquina
        /// alta de la sala más alejada del grupo electrógeno (gen_engine/gen_alternator/gen_radiator) y lo mira de frente.</summary>
        bool PlaceGeneratorCam(int i)
        {
            Bounds b = default; bool has = false;
            foreach (var n in new[] { "gen_engine", "gen_alternator", "gen_radiator", "gen_plinth" })
            {
                var t = StationFind.Find(n); if (t == null) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds); }
            }
            if (!has) { Debug.LogWarning("[CCTV] CAM 6: no encuentro el generador"); return false; }
            const int mask = ~0; var q = QueryTriggerInteraction.Ignore;
            float floor = b.min.y;
            Vector3 T = b.center, S = new Vector3(T.x, floor + 2.4f, T.z);
            // el frente del grupo (donde están la placa y el cuadro con relojes): mejor verlo de cara
            Vector3 front = Vector3.zero;
            foreach (var n in new[] { "gen_plate", "gen_ctrl" }) { var t = StationFind.Find(n); if (t != null) front += StationFind.Flat(t.position - T); }
            if (front.sqrMagnitude > 1e-4f) front.Normalize();
            Vector3 bestP = Vector3.zero; float bestScore = -1f, bestDist = 0f;
            for (int a = 0; a < 72; a++)
            {
                Vector3 d = Quaternion.Euler(0f, a * 5f, 0f) * Vector3.forward;
                float dist = Physics.Raycast(S, d, out RaycastHit h, 8f, mask, q) ? h.distance : 8f;
                if (dist >= 7.9f) continue;                       // por un hueco de puerta: fuera de la sala
                // dentro de la sala: pegada a la pared o, si la pared queda lejos, a 4,5 m como mucho (que se vea grande)
                float use = Mathf.Min(dist - 0.35f, 4.5f);
                if (use < 1.8f) continue;
                Vector3 p = S + d * use;
                if (Physics.CheckSphere(p, 0.15f, mask, q)) continue;
                // ¿se ve el generador desde ahí? (lo primero que toca el rayo tiene que ser parte de él)
                Vector3 aim = T + Vector3.up * 0.2f;
                if (Physics.Raycast(p, (aim - p).normalized, out RaycastHit g, Vector3.Distance(p, aim) + 0.5f, mask, q) &&
                    !g.collider.transform.name.StartsWith("gen_") && Vector3.Distance(g.point, aim) > 1.2f) continue;
                float score = use + 2.5f * Vector3.Dot(d, front) + (dist - 0.35f <= 4.5f ? 0.5f : 0f);   // de frente y en la pared
                if (score > bestScore) { bestScore = score; bestP = p; bestDist = use; }
            }
            if (bestScore < 0f) { Debug.LogWarning("[CCTV] CAM 6: no encuentro un rincón con vista al generador"); return false; }
            // Mirar al generador, apuntando un poco por delante para que se vea también el suelo de la sala.
            Vector3 look = Vector3.Lerp(T, new Vector3(bestP.x, floor, bestP.z), 0.12f);
            Debug.Log("[CCTV] CAM 6 (generador) colocada a " + bestDist.ToString("0.0") + " m del generador, " +
                      "movida " + Vector3.Distance(bestP, camPos[i]).ToString("0.0") + " m");
            camPos[i] = bestP;
            camRot[i] = Quaternion.LookRotation((look - bestP).normalized, Vector3.up);
            GeneratorTarget = T;
            return true;
        }

        /// <summary>Centro del grupo electrógeno (para la prueba de la CAM 6).</summary>
        public static Vector3? GeneratorTarget;
        /// <summary>La cámara que pinta la imagen de las cámaras (para las pruebas).</summary>
        public Camera FeedCamera { get { return cam; } }

        /// <summary>Desde dónde y hacia dónde mira de verdad la cámara de esa sala (ya recolocada).</summary>
        public bool CamPose(string room, out Vector3 pos, out Quaternion rot)
        {
            int i = CctvMap.IndexOfRoom(room);
            bool ok = i >= 0 && nodes != null && nodes[i] != null;
            pos = ok ? camPos[i] : Vector3.zero; rot = ok ? camRot[i] : Quaternion.identity;
            return ok;
        }

        static Vector3 AnchorCenter(List<Transform> a) { Vector3 c = Vector3.zero; foreach (var t in a) c += t.position; return c / a.Count; }

        /// <summary>04-12 (fran: «la cámara del generador está mal orientada o bugeada», CAM 6 miraba a una pared a un palmo):
        /// si la cámara está metida en la pared o mira a algo a menos de 1,6 m, se saca hacia la sala y se gira hacia la
        /// vista más abierta que mejor vea los anclajes de la sala.</summary>
        void Unblock(int i, Vector3? target)
        {
            const int mask = ~0;
            var q = QueryTriggerInteraction.Ignore;
            Vector3 p = camPos[i], fwd = camRot[i] * Vector3.forward;
            bool embedded = Physics.CheckSphere(p, 0.12f, mask, q);
            bool blocked = Physics.Raycast(p, fwd, 1.6f, mask, q);
            if (!embedded && !blocked) return;
            Vector3 toward = target.HasValue ? StationFind.Flat(target.Value - p) : -StationFind.Flat(fwd);
            if (toward.sqrMagnitude < 1e-4f) toward = Vector3.forward;
            toward.Normalize();
            for (int s = 0; s < 20 && Physics.CheckSphere(p, 0.12f, mask, q); s++) p += toward * 0.1f;
            Vector3 best = fwd; float bestScore = -1f;
            if (target.HasValue && !Physics.Linecast(p, target.Value, mask, q)) { best = (target.Value - p).normalized; bestScore = 999f; }
            else
                for (int a = 0; a < 36; a++)
                {
                    Vector3 d = Quaternion.Euler(22f, a * 10f, 0f) * Vector3.forward;
                    float clear = Physics.Raycast(p, d, out RaycastHit h, 15f, mask, q) ? h.distance : 15f;
                    float score = clear * (target.HasValue ? 0.6f + 0.4f * Mathf.Max(0f, Vector3.Dot(StationFind.Flat(d).normalized, toward)) : 1f);
                    if (score > bestScore) { bestScore = score; best = d; }
                }
            Debug.Log("[CCTV] CAM " + CctvMap.Cameras[i].id + " (" + CctvMap.Cameras[i].room + ") " + (embedded ? "metida en la pared" : "tapada") +
                      ": se recoloca " + Vector3.Distance(p, camPos[i]).ToString("0.00") + " m y se gira " + Vector3.Angle(best, fwd).ToString("0") + "°");
            camPos[i] = p;
            camRot[i] = Quaternion.LookRotation(best, Vector3.up);
        }

        void SetupCamera()
        {
            var go = new GameObject("CctvCamera");
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = fieldOfView;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.depth = -10f;
            cam.allowMSAA = false;
            // HDRP: volumen propio de vídeo viejo (capa DFCctvLook) + el de la noche; SMAA.
            DFRender.SetupCctvCamera(cam);

            if (fillLight)
            {
                var lg = new GameObject("CctvFill");
                lg.transform.SetParent(go.transform, false);
                fill = DFLight.Add(lg, LightType.Point, fillIntensity);   // intensidad heredada → candelas
                fill.range = fillRange;
                fill.color = new Color(0.85f, 0.95f, 1f);
                fill.shadows = LightShadows.None;
                fill.enabled = false;
                var toggle = go.AddComponent<CctvFillLight>();
                toggle.fill = fill;
            }
            EnsureRT();
            PlaceCamera();
        }

        void EnsureRT()
        {
            int w = Mathf.Max(64, renderWidth);
            float aspect = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f;
            int h = Mathf.Max(48, Mathf.RoundToInt(w / Mathf.Max(0.5f, aspect)));
            if (rt != null && rt.width == w && rt.height == h) return;
            if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
            rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.name = "CctvRT";
            rt.filterMode = FilterMode.Bilinear;
            rt.Create();
            cam.targetTexture = rt;
            if (tvMat != null) tvMat.SetTexture("_EmissiveColorMap", tvRT != null ? (Texture)tvRT : rt);
        }

        void BuildTextures()
        {
            white = Texture2D.whiteTexture;

            noise = new Texture2D(192, 108, TextureFormat.RGBA32, false);
            noise.filterMode = FilterMode.Point;
            noise.wrapMode = TextureWrapMode.Repeat;
            noisePixels = new Color32[noise.width * noise.height];
            RegenNoise();

            // Líneas de barrido: 2 filas claras, 2 oscuras (se repite en vertical).
            scan = new Texture2D(1, 4, TextureFormat.RGBA32, false);
            scan.filterMode = FilterMode.Point;
            scan.wrapMode = TextureWrapMode.Repeat;
            scan.SetPixels32(new[]
            {
                new Color32(0, 0, 0, 0), new Color32(0, 0, 0, 0),
                new Color32(0, 0, 0, 90), new Color32(0, 0, 0, 90),
            });
            scan.Apply();

            const int vs = 128;
            vignette = new Texture2D(vs, vs, TextureFormat.RGBA32, false);
            vignette.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[vs * vs];
            for (int y = 0; y < vs; y++)
                for (int x = 0; x < vs; x++)
                {
                    float dx = (x + 0.5f) / vs * 2f - 1f, dy = (y + 0.5f) / vs * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 0.8f);
                    float a = Mathf.Clamp01((d - 0.55f) / 0.65f);
                    px[y * vs + x] = new Color32(0, 0, 0, (byte)(a * a * 235f));
                }
            vignette.SetPixels32(px);
            vignette.Apply();
        }

        void RegenNoise()
        {
            for (int i = 0; i < noisePixels.Length; i++)
            {
                byte v = (byte)Random.Range(0, 256);
                noisePixels[i] = new Color32(v, v, v, 255);
            }
            noise.SetPixels32(noisePixels);
            noise.Apply(false);
        }

        // ------------------------------------------------------------------ Bucle

        void Update()
        {
            if (!ready) return;
            SubscribeAI();

            float raise = office != null ? office.TabletRaise : 0f;
            bool up = office != null && office.CamerasUp;

            if (up && office != null && !office.Locked) ReadInput();
            // Botón BAJAR MONITOR (04-12, fran: «no funciona»): el clic se lee aquí con Input, no con los eventos de
            // OnGUI (otro OnGUI podía quedárselo). lowerRect lo deja OnGUI en coordenadas de GUI (y hacia abajo).
            if (up && office != null && !office.Locked && office.TabletRaise >= 1f && !PauseMenu.Paused && lowerRect.width > 0f
                && !AutoShot.Active && Input.GetMouseButtonDown(0))
            {
                Vector2 mp = Input.mousePosition; mp.y = Screen.height - mp.y;
                if (lowerRect.Contains(mp)) { office.SetTablet(false); lowerRect = Rect.zero; }
            }

            // Ruido animado (~20 fps, como una cinta VHS).
            noiseTimer -= Time.deltaTime;
            if (noiseTimer <= 0f && (raise > 0f || TvOn))
            {
                noiseTimer = 0.05f;
                RegenNoise();
            }

            EnsureRT();
            PlaceCamera();
            // Con el monitor bajado, la tele de la mesa (tv_screen) se apaga y la cámara no se dibuja (31-12-2026, fran).
            bool render = raise > 0.01f && !Blown;
            if (cam.enabled != render) cam.enabled = render;
            UpdateTvScreen();
            if (raise > 0.01f && raise < 0.95f) ComposeTv();
            UpdateHeroKeys();

            // Con el monitor a pantalla completa no hace falta renderizar la oficina.
            if (raise >= 1f) StealOfficeMask();
            else RestoreOfficeMask();

            // Estática de fondo mientras se miran las cámaras (31-12, sonido de fran); sube con la interferencia. Baja a
            // propósito: no debe tapar pasos ni golpes.
            float vol = 0f;
            if (raise > 0f) vol = 0.16f + (Blown || Fallen ? 0f : 0.08f * InterferenceLevel);
            if (staticSource.clip != null)
            {
                if (vol > 0f && !staticSource.isPlaying) staticSource.Play();
                else if (vol <= 0f && staticSource.isPlaying) staticSource.Stop();
                staticSource.volume = vol;
            }
            bool caida = raise > 0f && (Blown || Fallen);
            if (caidaSource.clip != null && caida != caidaSource.isPlaying && !AudioListener.pause) { if (caida) caidaSource.Play(); else caidaSource.Stop(); }
        }

        // ------------------------------------------------------------------ Tele y teclado de la mesa (oficina v1)

        Material tvMat;
        Color tvEmission;
        readonly System.Collections.Generic.Dictionary<string, Transform> heroKeys = new System.Collections.Generic.Dictionary<string, Transform>();
        readonly System.Collections.Generic.Dictionary<string, Vector3> heroRest = new System.Collections.Generic.Dictionary<string, Vector3>();
        readonly System.Collections.Generic.Dictionary<string, float> heroPressed = new System.Collections.Generic.Dictionary<string, float>();

        /// <summary>Pantalla tv_screen (material tv_screen_mat, UV 0..1): emite la RenderTexture de la CCTV.</summary>
        void SetupTvScreen()
        {
            Transform t = StationFind.Find("tv_screen");
            Renderer r = t != null ? t.GetComponent<Renderer>() : null;
            if (r == null) return;
            tvMat = r.material;   // instancia propia (el material tv_screen_mat ya trae la variante con mapa emisivo)
            tvEmission = Color.white * DFLight.EmissionNits(0.9f);
            tvMat.SetTexture("_EmissiveColorMap", rt);
            tvMat.SetColor("_EmissiveColor", tvEmission);
        }

        RenderTexture tvRT;
        float tvPower;   // 0 = tele apagada · 1 = encendida
        /// <summary>¿Sigue dando luz la pantalla de la mesa? (se apaga al bajar el monitor)</summary>
        public bool TvOn => tvPower > 0f;

        /// <summary>Cuánta estática lleva la imagen (fuerte durante la ráfaga o sin señal); la misma en la tele y en el monitor.</summary>
        float NoiseAlpha()
        {
            if (Blown) return 0.95f;
            if (Fallen) return 0.42f;   // sobre negro: que se lean el mapa y los fusibles
            bool signal = Time.time >= interferenceUntil && rt != null;
            return signal ? 0.07f : 0.35f + 0.6f * InterferenceLevel;
        }

        /// <summary>La tele de la mesa: copia de la imagen de la cámara con estática encima (la vista a pantalla completa
        /// pone su propio ruido en OnGUI, por eso la tele lleva su textura aparte).</summary>
        void ComposeTv()
        {
            if (tvMat == null || rt == null || noise == null) return;
            if (tvRT == null || tvRT.width != rt.width || tvRT.height != rt.height)
            {
                if (tvRT != null) { tvRT.Release(); Destroy(tvRT); }
                tvRT = new RenderTexture(rt.width, rt.height, 0, RenderTextureFormat.ARGB32) { name = "CctvTv" };
                tvRT.Create();
                tvMat.SetTexture("_EmissiveColorMap", tvRT);
            }
            RenderTexture prev = RenderTexture.active;
            if (!Fallen) Graphics.Blit(rt, tvRT);
            RenderTexture.active = tvRT;
            if (Fallen) GL.Clear(false, true, Color.black);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, tvRT.width, tvRT.height, 0);
            // Misma estática que la vista de cámaras. Color neutro de DrawTexture = 0,5 (alfa 0,5 = opaco), de ahí el ×0,5.
            Graphics.DrawTexture(new Rect(0, 0, tvRT.width, tvRT.height), noise, new Rect(Random.value, Random.value, 1f, 1f),
                                 0, 0, 0, 0, new Color(0.5f, 0.5f, 0.5f, NoiseAlpha() * 0.5f));
            GL.PopMatrix();
            RenderTexture.active = prev;
        }

        void UpdateTvScreen()
        {
            if (tvMat == null) return;
            // Sin corriente se apaga; con interferencia parpadea.
            float k = Blown ? 0f : (Time.time < interferenceUntil ? (Random.value > 0.5f ? 0.15f : 0.6f) : 1f);
            // Al bajar el monitor la imagen se apaga en un cuarto de segundo, como un tubo viejo.
            bool up = office != null && office.CamerasUp;
            tvPower = up ? 1f : Mathf.MoveTowards(tvPower, 0f, Time.deltaTime * 4f);
            k *= tvPower * tvPower;
            tvMat.SetColor("_EmissiveColor", tvEmission * (k * Mathf.Lerp(1f, 6f, OfficeDark.Dark)));   // con las salas a oscuras la imagen es casi negra: que la pantalla se siga viendo encendida
        }

        /// <summary>Teclas hero del teclado de cámaras (kb_key0..9, kb_key_enter/clr/cam): se hunden al pulsar.</summary>
        void SetupHeroKeys()
        {
            var names = new System.Collections.Generic.List<string> { "kb_key_enter", "kb_key_clr", "kb_key_cam" };
            for (int i = 0; i <= 9; i++) names.Add("kb_key" + i);
            foreach (string n in names)
            {
                Transform k = StationFind.Find(n);
                if (k == null) continue;
                heroKeys[n] = k;
                heroRest[n] = k.localPosition;
            }
        }

        void PressHeroKey(string name)
        {
            if (heroKeys.ContainsKey(name)) heroPressed[name] = Time.time;
        }

        void UpdateHeroKeys()
        {
            foreach (var kv in heroKeys)
            {
                float since = heroPressed.TryGetValue(kv.Key, out float t0) ? Time.time - t0 : 99f;
                float depth = since < 0.12f ? 0.004f : Mathf.Lerp(0.004f, 0f, Mathf.Clamp01((since - 0.12f) / 0.08f));
                Transform k = kv.Value;
                Vector3 down = k.parent != null ? k.parent.InverseTransformDirection(Vector3.down) : Vector3.down;
                k.localPosition = heroRest[kv.Key] + down * depth;
            }
        }

        /// <summary>Calentado (DFPrewarm): renderiza cada cámara una vez al cargar la noche, tapado por la pantalla de
        /// carga, para que la primera vez que el jugador abre una cámara no haya tirón. Devuelve cuántas renderizó.</summary>
        public int PrewarmAll()
        {
            if (cam == null || camPos == null || rt == null) return 0;
            int n = 0; bool was = cam.enabled;
            for (int i = 0; i < camPos.Length; i++)
            {
                if (nodes[i] == null) continue;
                cam.transform.SetPositionAndRotation(camPos[i], camRot[i]);
                try { cam.Render(); n++; } catch { }
            }
            cam.enabled = was;
            PlaceCamera();
            return n;
        }

        void PlaceCamera()
        {
            if (cam == null || nodes == null) return;
            float sweep = sweepDegrees > 0f && sweepPeriod > 0f
                ? Mathf.Sin(Time.time * Mathf.PI * 2f / sweepPeriod + current * 1.7f) * sweepDegrees
                : 0f;
            cam.transform.SetPositionAndRotation(camPos[current], Quaternion.Euler(0f, sweep, 0f) * camRot[current]);
            cam.fieldOfView = fieldOfView;
        }

        void StealOfficeMask()
        {
            if (maskStolen || office == null || office.ViewCamera == null) return;
            savedMask = office.ViewCamera.cullingMask;
            office.ViewCamera.cullingMask = 0;
            maskStolen = true;
        }

        void RestoreOfficeMask()
        {
            if (!maskStolen) return;
            if (office != null && office.ViewCamera != null) office.ViewCamera.cullingMask = savedMask;
            maskStolen = false;
        }

        void SubscribeAI()
        {
            IAI ai = Night.AI;
            if (ReferenceEquals(ai, subscribedAI)) return;
            if (subscribedAI != null) subscribedAI.Moved -= OnMoved;
            subscribedAI = ai;
            if (subscribedAI != null) subscribedAI.Moved += OnMoved;
        }

        AnimatronicPresenter presenter;
        void OnMoved(CharId c, string from, string to)
        {
            // Si algo se mueve en la sala que miras, la imagen se corta un instante.
            if (office == null || !office.CamerasUp) return;
            string room = CctvMap.Cameras[current].room;
            // El Coro entra y sale a la vista (31-12); la estática solo le tapa donde no hay por dónde.
            if (c == CharId.Coro && (from == room || to == room))
            {
                if (presenter == null) presenter = FindAnyObjectByType<AnimatronicPresenter>();
                if (presenter != null && presenter.HayCamino(room)) return;
            }
            if (from == room || to == room) Interfere(0.9f);
        }

        void ReadInput()
        {
            // Teclas 1..6 = grupo de cámaras (1 -> 1A/1B/1C, 3 -> 3A/3B ...). Pulsar otra vez recorre el grupo.
            // (Noche 5: mientras se teclea el código en la CAM 1A, las cifras son del panel del boss.)
            for (int d = 1; d <= 9 && !DigitKeysCaptured; d++)
            {
                if (AutoShot.KeyDown(KeyCode.Alpha0 + d))
                {
                    PressHeroKey("kb_key" + d);
                    SelectGroup(d.ToString());
                    return;
                }
            }
            // Cuadro de fusibles de la CAM 6: F1 puertas, F2 luces, F3 radio.
            if (AutoShot.KeyDown(KeyCode.F1)) { TryResetFuse(Fuse.Doors); return; }
            if (AutoShot.KeyDown(KeyCode.F2)) { TryResetFuse(Fuse.LightsCams); return; }
            if (AutoShot.KeyDown(KeyCode.F3)) { TryResetFuse(Fuse.Radio); return; }
            if (AutoShot.KeyDown(KeyCode.Tab))
            {
                PressHeroKey("kb_key_cam");
                bool back = false;
                int n = CctvMap.Cameras.Length;
                Select((current + (back ? n - 1 : 1)) % n);
            }
        }

        void SelectGroup(string digit)
        {
            int first = -1;
            bool inGroup = CctvMap.Cameras[current].id.StartsWith(digit);
            int n = CctvMap.Cameras.Length;
            for (int k = 1; k <= n; k++)
            {
                int i = inGroup ? (current + k) % n : k - 1;
                if (!CctvMap.Cameras[i].id.StartsWith(digit)) continue;
                first = i;
                break;
            }
            if (first >= 0) Select(first);
        }

        public void Select(string cameraId)
        {
            int i = CctvMap.IndexOfId(cameraId);
            if (i >= 0) Select(i);
        }

        public void Select(int index)
        {
            if (index < 0 || index >= CctvMap.Cameras.Length || index == current) return;
            current = index;
            if (office != null && office.CamerasUp)
                StationFind.PlayOneShot(switchSource, StationFind.RandomClip("sfx/canal", 5), 0.7f);
            Interfere(0.3f);
            PlaceCamera();
        }

        /// <summary>Corta la señal unos segundos (ráfaga de estática).</summary>
        public void Interfere(float seconds)
        {
            interferenceUntil = Mathf.Max(interferenceUntil, Time.time + seconds);
        }

        /// <summary>Lo llama OfficeController al subir/bajar el tablet.</summary>
        public void OnTabletChanged(bool open)
        {
            if (open) Interfere(0.25f);
        }

        // ------------------------------------------------------------------ Dibujo

        void BuildStyles()
        {
            int h = Screen.height;
            if (labelStyle != null && styleHeight == h) return;
            styleHeight = h;
            Font f = StationFind.UIFont;
            float u = h / 1080f;

            // Sin ajuste de línea: los rótulos son de una línea (los saltos "\n" explícitos siguen funcionando).
            bigStyle = new GUIStyle(GUI.skin.label) { font = f, fontSize = Mathf.Max(14, Mathf.RoundToInt(44 * u)), fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            bigStyle.normal.textColor = Color.white;
            labelStyle = new GUIStyle(bigStyle) { fontSize = Mathf.Max(12, Mathf.RoundToInt(30 * u)) };
            smallStyle = new GUIStyle(bigStyle) { fontSize = Mathf.Max(10, Mathf.RoundToInt(20 * u)), fontStyle = FontStyle.Normal };

            buttonStyle = new GUIStyle(GUI.skin.button) { font = f, fontSize = Mathf.Max(10, Mathf.RoundToInt(22 * u)), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            Texture2D bg = SolidTex(new Color(0.08f, 0.12f, 0.09f, 0.92f));
            Texture2D bgHover = SolidTex(new Color(0.16f, 0.26f, 0.18f, 0.95f));
            Texture2D bgOn = SolidTex(new Color(0.75f, 0.95f, 0.70f, 0.95f));
            buttonStyle.normal.background = bg;
            buttonStyle.hover.background = bgHover;
            buttonStyle.active.background = bgOn;
            buttonStyle.normal.textColor = new Color(0.75f, 0.95f, 0.75f);
            buttonStyle.hover.textColor = Color.white;
            buttonStyle.active.textColor = Color.black;
            buttonStyle.border = new RectOffset(0, 0, 0, 0);

            buttonOnStyle = new GUIStyle(buttonStyle);
            buttonOnStyle.normal.background = bgOn;
            buttonOnStyle.hover.background = bgOn;
            buttonOnStyle.normal.textColor = Color.black;
            buttonOnStyle.hover.textColor = Color.black;
        }

        static Texture2D SolidTex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            if (!ready || office == null) return;
            float raise = office.TabletRaise;
            // La vista se acerca a la tele (OfficeController.ApplyView); el monitor entra cuando ya casi la llena.
            if (raise < 0.95f) return;
            BuildStyles();
            GUI.depth = 5;

            float sw = Screen.width, sh = Screen.height;
            Rect tablet = new Rect(0f, 0f, sw, sh);

            // Marco del monitor.
            Fill(tablet, new Color(0.05f, 0.055f, 0.05f, 1f));
            float m = Mathf.Round(sh * 0.018f);
            Rect feed = new Rect(tablet.x + m, tablet.y + m, tablet.width - 2 * m, tablet.height - 2 * m);
            Fill(feed, Color.black);

            bool blown = Blown;
            float inter = InterferenceLevel;
            bool fallen = !blown && Fallen;
            bool signal = !blown && !fallen && Time.time >= interferenceUntil && rt != null;
            float t = Time.time;

            if (!blown && !fallen && rt != null)
            {
                // Imagen con jitter horizontal y aberración cromática.
                float jitter = (Random.value - 0.5f) * (2f + 18f * inter);
                Rect r = new Rect(feed.x + jitter, feed.y, feed.width, feed.height);
                GUI.color = tint;
                GUI.DrawTexture(r, rt, ScaleMode.StretchToFill, false);
                GUI.color = new Color(1f, 0.2f, 0.2f, 0.16f);
                GUI.DrawTexture(new Rect(r.x + 2.5f, r.y, r.width, r.height), rt, ScaleMode.StretchToFill, true);
                GUI.color = new Color(0.2f, 0.9f, 1f, 0.14f);
                GUI.DrawTexture(new Rect(r.x - 2.5f, r.y, r.width, r.height), rt, ScaleMode.StretchToFill, true);
            }

            // Ruido (fuerte durante la ráfaga o sin señal).
            float noiseA = NoiseAlpha();
            GUI.color = new Color(1f, 1f, 1f, noiseA);
            GUI.DrawTextureWithTexCoords(feed, noise, new Rect(Random.value, Random.value, 1f, 1f));

            // Banda de tracking VHS que baja lentamente.
            float bandY = Mathf.Repeat(t * 0.12f, 1.25f) - 0.15f;
            Fill(new Rect(feed.x, feed.y + bandY * feed.height, feed.width, feed.height * 0.05f), new Color(1f, 1f, 1f, 0.05f + 0.15f * inter));
            if (inter > 0f)
                Fill(new Rect(feed.x, feed.y + Random.value * feed.height, feed.width, feed.height * 0.015f), new Color(1f, 1f, 1f, 0.35f * inter));

            // Líneas de barrido + viñeta.
            GUI.color = Color.white;
            float lines = Mathf.Max(1f, feed.height / 4f / Mathf.Max(1f, sh / 540f));
            GUI.DrawTextureWithTexCoords(feed, scan, new Rect(0f, 0f, 1f, lines));
            GUI.DrawTexture(feed, vignette, ScaleMode.StretchToFill, true);

            CctvMap.CamDef cd = CctvMap.Cameras[current];
            float pad = sh * 0.035f;

            // Arriba a la izquierda: rótulo de cámara + REC a su derecha, y debajo la línea de teclas de las cámaras.
            // (Arriba a la derecha está el reloj del HUD; abajo a la izquierda, los fusibles y la cinta. Por eso aquí
            //  no se pinta marca de tiempo: la hora ya la muestra el HUD.)
            string title = "CAM " + cd.id + "  " + cd.name.ToUpperInvariant();
            float titleH = sh * 0.06f;
            float titleW = Mathf.Min(feed.width * 0.6f, bigStyle.CalcSize(new GUIContent(title)).x);
            Shadowed(new Rect(feed.x + pad, feed.y + pad, titleW + 4f, titleH), title, bigStyle);

            // REC parpadeante, pegado al rótulo.
            if (Mathf.Repeat(t, 1.2f) < 0.8f)
            {
                float dot = sh * 0.022f;
                Rect recR = new Rect(feed.x + pad + titleW + sh * 0.03f, feed.y + pad + sh * 0.017f, dot, dot);
                Fill(recR, new Color(0.9f, 0.08f, 0.06f, 1f));
                Shadowed(new Rect(recR.xMax + dot * 0.5f, feed.y + pad + sh * 0.004f, sh * 0.1f, sh * 0.05f), "REC", labelStyle);
            }

            // Sin línea de teclas (30-11-2026: solo ratón). Botón para bajar el monitor abajo en el centro (04-12)
            // (también vale el clic derecho); las cámaras se eligen en el mapa y los fusibles en su cuadro de la CAM 6.
            // Con un nombre largo (p. ej. «ARCHIVO DE CINTAS») el botón se aparta a la derecha para no pisar el REC.
            float recEnd = feed.x + pad + titleW + sh * 0.03f + sh * 0.022f * 1.5f + labelStyle.CalcSize(new GUIContent("REC")).x + sh * 0.02f;
            DrawLowerButton(feed, sh, recEnd);
            bool genCam = cd.room == "generador";

            // Las cámaras nunca se cortan por un fusible (van por la línea del generador): solo el apagón total.
            if (blown)
                CenterText(feed, "SIN SEÑAL\nSIN ENERGÍA");
            else if (fallen)
                CenterText(feed, "SIN SEÑAL");
            else if (!signal && inter > 0.5f)
                CenterText(feed, "· · ·");

            // Cuadro de fusibles de la CAM 6 (encima del minimapa, debajo del reloj del HUD).
            if (genCam && !blown) DrawFusePanel(FusePanelRect(feed, pad, sw, sh), t);

            DrawMinimap(feed, pad);

            GUI.color = Color.white;
        }

        // ------------------------------------------------------------------ Cuadro de fusibles (CAM 6)

        // Medidas del panel en unidades del lienzo virtual 1280x720 (las mismas que FUSE_PANEL de la web).
        const float FusePanelW = 480f;
        const float FusePanelH = 180f;
        const float FuseRowTop = 44f;
        const float FuseRowH = 46f;
        static readonly string[] FuseNames = { "PUERTAS", "LUCES", "RADIO" };

        static readonly Color OsdC = new Color(0.949f, 0.949f, 0.910f, 1f);   // #f2f2e8
        static readonly Color DimC = new Color(0.722f, 0.722f, 0.675f, 1f);   // #b8b8ac
        static readonly Color HotC = new Color(1f, 0.753f, 0.251f, 1f);       // #ffc040
        static readonly Color ResetC = new Color(1f, 0.690f, 0.188f, 1f);     // #ffb030
        static readonly Color BlownC = new Color(1f, 0.353f, 0.251f, 1f);     // #ff5a40

        /// <summary>Rectángulo del cuadro de fusibles: alineado a la derecha con el minimapa y justo encima de él.</summary>
        static Rect FusePanelRect(Rect feed, float pad, float sw, float sh)
        {
            float s;
            Rect map = MinimapRect(feed, pad, sw, sh, out s);
            float u = GuiKit.Scale;
            float w = FusePanelW * u, h = FusePanelH * u;
            return new Rect(map.xMax - w, map.yMin - 12f * u - h, w, h);
        }

        /// <summary>Dónde queda el cuadro de fusibles con el monitor subido del todo (píxeles de pantalla, origen arriba
        /// a la izquierda). Lo usa el HUD para que los avisos no lo tapen.</summary>
        public Rect FusePanelScreenRect
        {
            get
            {
                float sw = Screen.width, sh = Screen.height;
                float m = Mathf.Round(sh * 0.018f);
                Rect feed = new Rect(m, m, sw - 2 * m, sh - 2 * m);
                return FusePanelRect(feed, sh * 0.035f, sw, sh);
            }
        }

        /// <summary>Borde inferior (píxeles de pantalla) del rótulo de cámara + su línea de teclas, con el monitor subido.
        /// El HUD empieza los avisos por debajo (a 16:9 cae en ~113/720; en otros aspectos puede bajar).</summary>
        public float HeaderScreenBottom
        {
            get
            {
                float sh = Screen.height;
                return Mathf.Round(sh * 0.018f) + sh * 0.035f + sh * 0.06f + sh * 0.004f + sh * 0.04f;
            }
        }

        /// <summary>¿Se está dibujando el cuadro de fusibles? (CAM 6 en pantalla y con energía).</summary>
        public bool FusePanelShown { get { return OnGeneratorCam && !Blown; } }

        /// <summary>Zona clicable de la fila i (coordenadas locales del panel): toda la fila, no solo el botón.</summary>
        static Rect FuseRowHit(int i)
        {
            return new Rect(6f, FuseRowTop + i * FuseRowH - 4f, FusePanelW - 12f, 42f);
        }

        /// <summary>
        /// Cuadro de fusibles como el de la web: F1 PUERTAS / F2 LUCES / F3 RADIO con barra de desgaste (o de progreso
        /// del reinicio), estado y botón REINICIAR. Clic en cualquier punto de la fila = TryResetFuse.
        /// </summary>
GUIStyle lowerStyle;

        Rect lowerRect;
        /// <summary>Solo pruebas: centro del botón BAJAR MONITOR en coordenadas de pantalla de Input (y hacia arriba).</summary>
        public Vector2 LowerButtonScreenPoint => new Vector2(lowerRect.center.x, Screen.height - lowerRect.center.y);
        /// <summary>Solo pruebas: un clic en ese punto (coordenadas de Input), con las mismas condiciones que Update.</summary>
        public bool DebugClickLower(Vector2 inputPt)
        {
            if (office == null || !office.CamerasUp || office.Locked || office.TabletRaise < 1f || lowerRect.width <= 0f) return false;
            Vector2 mp = inputPt; mp.y = Screen.height - mp.y;
            if (!lowerRect.Contains(mp)) return false;
            office.SetTablet(false); lowerRect = Rect.zero; return true;
        }

        void DrawLowerButton(Rect feed, float sh, float minX)
        {
            // 04-12 (fran): abajo en el centro, más grande. El clic se lee en Update (ver lowerRect).
            float w = sh * 0.34f, h = sh * 0.065f;
            Rect r = new Rect(feed.center.x - w / 2f, feed.yMax - sh * 0.035f - h, w, h);
            lowerRect = r;
            Event e = Event.current;
            Vector2 mp = Input.mousePosition; mp.y = Screen.height - mp.y;
            bool hot = office != null && office.TabletRaise >= 1f && !office.Locked && r.Contains(mp);
            Fill(r, hot ? new Color(0.78f, 0.86f, 0.74f, 0.92f) : new Color(0f, 0f, 0f, 0.6f));
            Fill(new Rect(r.x, r.yMax - 2f, r.width, 2f), new Color(OsdC.r, OsdC.g, OsdC.b, 0.7f));
            if (lowerStyle == null) lowerStyle = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter };
            lowerStyle.normal.textColor = hot ? Color.black : OsdC;
            GUI.Label(r, "▼  BAJAR MONITOR", lowerStyle);
            if (hot && e.type == EventType.MouseDown && e.button == 0) e.Use();   // que no lo reciba nada de debajo
        }

        void DrawFusePanel(Rect P, float t)
        {
            PowerSystem p = Night.Power as PowerSystem;
            if (p == null) return;
            Matrix4x4 saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;

            float u = P.width / FusePanelW;
            Event ev = Event.current;
            Vector2 mouse = ev.mousePosition;
            bool locked = office.Locked;
            bool interactive = office.TabletRaise >= 1f && !locked;

            // Fila bajo el ratón (la prueba se hace en píxeles de pantalla, sin matriz).
            int hover = -1;
            for (int i = 0; i < 3; i++)
            {
                Rect hr = FuseRowHit(i);
                Rect sr = new Rect(P.x + hr.x * u, P.y + hr.y * u, hr.width * u, hr.height * u);
                if (sr.Contains(mouse)) hover = i;
            }
            if (!interactive) hover = -1;

            if (hover >= 0 && !PauseMenu.Paused && ev.type == EventType.MouseDown && ev.button == 0)
            {
                TryResetFuse((Fuse)hover);
                ev.Use();
            }

            // A partir de aquí se dibuja en unidades del lienzo virtual (0..480 x 0..180).
            GUI.matrix = Matrix4x4.TRS(new Vector3(P.x, P.y, 0f), Quaternion.identity, new Vector3(u, u, 1f));
            Rect box = new Rect(0f, 0f, FusePanelW, FusePanelH);
            GuiKit.Fill(box, new Color(0f, 0f, 0f, 0.66f));
            GuiKit.Stroke(box, new Color(OsdC.r, OsdC.g, OsdC.b, 0.7f), 2f);
            GuiKit.Text("FUSIBLES", 14f, 28f, 16, DimC, 0, true);

            // Fusibles dibujados en blanco y negro (FuseArt, 02-12-2026): sin barras, cifras ni textos de ayuda.
            for (int i = 0; i < 3; i++)
            {
                Fuse f = (Fuse)i;
                float y = FuseRowTop + i * FuseRowH;
                bool resetting = p.IsResetting(f);
                bool blown = !resetting && p.IsFuseBlown(f);
                float wear = Mathf.Clamp01(p.Wear(f) / 100f);
                bool can = !resetting && !p.IsOutage && !locked;
                bool hov = hover == i && can;
                Color ink = blown ? new Color(0.55f, 0.55f, 0.52f, 1f) : FuseArt.InkFor(FuseArt.State(wear, blown, resetting), t);

                // Resalte de la fila bajo el ratón.
                if (hover == i) GuiKit.Fill(FuseRowHit(i), new Color(OsdC.r, OsdC.g, OsdC.b, can ? 0.10f : 0.04f));

                GuiKit.Text(FuseNames[i], 14f, y + 23f, 15, ink, 0, true);
                FuseArt.Draw(new Rect(118f, y + 2f, 214f, 30f), wear, blown, resetting, resetting ? p.ResetProgress(f) : 0f, t);

                // Botón de reiniciar: solo un recuadro con la palabra (la fila entera es clicable).
                Rect b = new Rect(FusePanelW - 132f, y, 120f, 34f);
                GuiKit.Fill(b, hov ? new Color(OsdC.r, OsdC.g, OsdC.b, 0.92f) : new Color(1f, 1f, 1f, can ? 0.05f : 0.02f));
                GuiKit.Stroke(b, new Color(OsdC.r, OsdC.g, OsdC.b, can ? 0.7f : 0.25f), 1f);
                Color tc = hov ? new Color(0.05f, 0.05f, 0.04f, 1f) : can ? OsdC : new Color(0.5f, 0.5f, 0.47f, 1f);
                GuiKit.Text("REINICIAR", b.x + b.width / 2f, b.y + 23f, 13, tc, 1, true, !hov);
            }

            GUI.matrix = saved;
            GUI.color = Color.white;
        }

        /// <summary>Rectángulo del minimapa (abajo a la derecha del monitor) para un recuadro de imagen dado.</summary>
        static Rect MinimapRect(Rect feed, float pad, float sw, float sh, out float s)
        {
            s = Mathf.Min(sh * 0.44f / CctvMap.MapSize.y, sw * 0.34f / CctvMap.MapSize.x);
            Vector2 size = CctvMap.MapSize * s;
            return new Rect(feed.xMax - pad - size.x, feed.yMax - pad - size.y, size.x, size.y);
        }

        /// <summary>Dónde queda el minimapa con el monitor subido del todo, en píxeles de pantalla (origen arriba a la
        /// izquierda). Lo usa la cinta para no taparlo.</summary>
        public Rect MinimapScreenRect
        {
            get
            {
                float sw = Screen.width, sh = Screen.height;
                float m = Mathf.Round(sh * 0.018f);
                Rect feed = new Rect(m, m, sw - 2 * m, sh - 2 * m);
                float s;
                return MinimapRect(feed, sh * 0.035f, sw, sh, out s);
            }
        }

        // ------------------------------------------------------------------ Minimapa (02-12-2026)
        // Estilo de los fusibles (FuseArt): trazo fino en blanco y negro sobre fondo oscuro, sin rellenos de color. La planta
        // es el contorno real de la estación (DFMinimapBake: Resources/UI/minimapa_planta.png + .txt con los límites y la
        // posición real de cada cámara). La sala de grabación sale en la planta, sin cámara. Los animatrónicos no se pintan.
        static Texture2D planTex;
        static float planMinX, planMaxX, planMinZ, planMaxZ;
        static readonly Dictionary<string, Vector2> planPos = new Dictionary<string, Vector2>();
        static bool planLoaded;

        static void LoadPlan()
        {
            if (planLoaded) return;
            planLoaded = true;
            planTex = Resources.Load<Texture2D>("UI/minimapa_planta");
            var txt = Resources.Load<TextAsset>("UI/minimapa_planta");
            if (txt == null) return;
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            foreach (string line in txt.text.Split('\n'))
            {
                string[] p = line.Trim().Split('\t');
                if (p.Length == 5 && p[0] == "limites")
                {
                    planMinX = float.Parse(p[1], ci); planMaxX = float.Parse(p[2], ci); planMinZ = float.Parse(p[3], ci); planMaxZ = float.Parse(p[4], ci);
                }
                else if (p.Length == 3) planPos[p[0]] = new Vector2(float.Parse(p[1], ci), float.Parse(p[2], ci));
            }
        }

        /// <summary>Dónde va la planta dentro del panel (conserva sus proporciones).</summary>
        static Rect PlanRect(Rect panel)
        {
            LoadPlan();
            float aspect = planTex != null ? planTex.width / (float)planTex.height : 0.8f;
            Rect inner = new Rect(panel.x + 8f, panel.y + 8f, panel.width - 16f, panel.height - 16f);
            float w = Mathf.Min(inner.width, inner.height * aspect), h = w / aspect;
            return new Rect(inner.center.x - w / 2f, inner.center.y - h / 2f, w, h);
        }

        /// <summary>Punto del mundo (x, z) → punto de pantalla dentro de la planta (el estudio arriba, la oficina abajo).</summary>
        static Vector2 PlanPoint(Rect plan, Vector2 xz)
        {
            float u = (planMaxX - xz.x) / Mathf.Max(0.01f, planMaxX - planMinX);
            float v = (planMaxZ - xz.y) / Mathf.Max(0.01f, planMaxZ - planMinZ);
            return new Vector2(plan.x + u * plan.width, plan.y + v * plan.height);
        }

        /// <summary>Recuadro de la marca de la cámara i (en píxeles de pantalla) dentro de la planta.</summary>
        static Rect MarkerRect(Rect plan, int i, float s)
        {
            Vector2 c;
            if (planPos.TryGetValue(CctvMap.Cameras[i].id, out Vector2 xz)) c = PlanPoint(plan, xz);
            else c = new Vector2(plan.x + CctvMap.Cameras[i].map.x / CctvMap.MapSize.x * plan.width, plan.y + CctvMap.Cameras[i].map.y / CctvMap.MapSize.y * plan.height);
            Vector2 bs = new Vector2(34f * s, 20f * s);
            // Que la marca no se salga de la planta (03-12-2026).
            c.x = Mathf.Clamp(c.x, plan.x + bs.x / 2f, plan.xMax - bs.x / 2f);
            c.y = Mathf.Clamp(c.y, plan.y + bs.y / 2f, plan.yMax - bs.y / 2f);
            return new Rect(c.x - bs.x / 2f, c.y - bs.y / 2f, bs.x, bs.y);
        }

        /// <summary>Solo pruebas: clic en el centro de la marca de la cámara i, como el ratón (con el monitor subido).</summary>
        public bool DebugClickMarker(int i)
        {
            float sw = Screen.width, sh = Screen.height;
            float m = Mathf.Round(sh * 0.018f);
            Rect feed = new Rect(m, m, sw - 2 * m, sh - 2 * m);
            float s;
            Rect panel = MinimapRect(feed, sh * 0.035f, sw, sh, out s);
            return ClickMinimap(MarkerRect(PlanRect(panel), i, s).center, panel, s);
        }

        bool ClickMinimap(Vector2 p, Rect panel, float s)
        {
            if (office == null || office.Locked) return false;
            Rect plan = PlanRect(panel);
            for (int i = 0; i < CctvMap.Cameras.Length; i++)
                if (MarkerRect(plan, i, s).Contains(p)) { if (i != current) Select(i); return true; }
            return false;
        }

        void DrawMinimap(Rect feed, float pad)
        {
            float sw = Screen.width, sh = Screen.height;
            float s;
            Rect panel = MinimapRect(feed, pad, sw, sh, out s);
            Fill(panel, new Color(0f, 0f, 0f, 0.6f));
            Outline(panel, new Color(OsdC.r, OsdC.g, OsdC.b, 0.35f), 1f);
            Rect plan = PlanRect(panel);
            if (planTex != null)
            {
                GUI.color = new Color(OsdC.r, OsdC.g, OsdC.b, 0.75f);
                GUI.DrawTexture(plan, planTex, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }

            Event e = Event.current;
            Vector2 mouse = e.mousePosition;
            bool interactive = office.TabletRaise >= 1f && !office.Locked;
            if (interactive && !PauseMenu.Paused && e.type == EventType.MouseDown && e.button == 0 && panel.Contains(mouse))
                if (ClickMinimap(mouse, panel, s)) e.Use();

            // La oficina: «TÚ».
            Vector2 o = planPos.TryGetValue("TU", out Vector2 oxz) ? PlanPoint(plan, oxz) : new Vector2(plan.center.x, plan.yMax - 10f);
            GUIStyle tu = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(9, Mathf.RoundToInt(13 * s)) };
            tu.normal.textColor = OsdC;
            GUI.Label(new Rect(o.x - 30f, o.y - 10f, 60f, 20f), "TÚ", tu);

            // Marcas de cámara: la seleccionada en blanco; las demás en gris; bajo el ratón, el contorno más claro.
            PowerSystem ps = Night.Power as PowerSystem;
            bool fuseAlert = false;
            if (ps != null)
                for (int k = 0; k < 3; k++)
                    if (ps.IsFuseBlown((Fuse)k) || ps.Wear((Fuse)k) >= PowerSystem.FuseWarn * 100f) fuseAlert = true;
            GUIStyle lab = new GUIStyle(smallStyle) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Max(8, Mathf.RoundToInt(12 * s)), fontStyle = FontStyle.Bold };
            for (int i = 0; i < CctvMap.Cameras.Length; i++)
            {
                Rect b = MarkerRect(plan, i, s);
                bool on = i == current, hot = interactive && b.Contains(mouse);
                Fill(b, on ? new Color(OsdC.r, OsdC.g, OsdC.b, 0.92f) : new Color(0f, 0f, 0f, 0.75f));
                Outline(b, on ? OsdC : hot ? new Color(OsdC.r, OsdC.g, OsdC.b, 0.95f) : new Color(0.55f, 0.55f, 0.52f, 0.7f), hot ? 2f : 1f);
                lab.normal.textColor = on ? new Color(0.05f, 0.05f, 0.04f, 1f) : hot ? OsdC : new Color(0.62f, 0.62f, 0.58f, 1f);
                GUI.Label(b, CctvMap.Cameras[i].id, lab);
                // Caída: la marca sale tachada (se reinicia en el cuadro de detrás).
                if (CamPanel.Current != null && CamPanel.Current.IsDown(CctvMap.Cameras[i].room))
                    Line(new Vector2(b.x, b.yMax), new Vector2(b.xMax, b.y), Mathf.Max(2f, 2.5f * s), new Color(0.75f, 0.16f, 0.12f, 1f));
                // La CAM 6 avisa (punto rojo oscuro que parpadea) si hay algún fusible fundido o caliente.
                if (CctvMap.Cameras[i].room == "generador" && fuseAlert && Mathf.FloorToInt(Time.time * 2f) % 2 == 0)
                {
                    float d = Mathf.Max(3f, 5f * s);
                    Fill(new Rect(b.xMax - d - 2f, b.y + 2f, d, d), new Color(0x8a / 255f, 0x1a / 255f, 0x1a / 255f, 1f));
                }
            }
            GUI.color = Color.white;
        }
        // ------------------------------------------------------------------ Primitivas OnGUI

        void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, white);
            GUI.color = Color.white;
        }

        void Outline(Rect r, Color c, float w)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
        }

        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Matrix4x4 saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(ang, a);
            Fill(new Rect(a.x, a.y - w * 0.5f, len, w), c);
            GUI.matrix = saved;
        }

        void Shadowed(Rect r, string text, GUIStyle style)
        {
            Color keep = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
            style.normal.textColor = keep;
            GUI.Label(r, text, style);
        }

        void CenterText(Rect r, string text)
        {
            var st = new GUIStyle(bigStyle) { alignment = TextAnchor.MiddleCenter };
            Shadowed(r, text, st);
        }
    }
}
