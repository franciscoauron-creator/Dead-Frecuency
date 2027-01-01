// Coloca los tres animatrónicos en los Anchor_* de la sala donde los tiene la IA (Night.AI.RoomOf).
// En las puertas de la oficina solo se ven con la luz del pasillo encendida (como en el juego web).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    [DisallowMultipleComponent]
    public class AnimatronicPresenter : MonoBehaviour
    {
        [Header("Modelos (los asigna el script que monta la escena)")]
        public GameObject locutorModel;
        public GameObject mascotaModel;
        public GameObject coroModel;

        [Header("Orientación")]
        [Tooltip("Gira cada personaje para que mire a la cámara de su sala (o al jugador en las puertas).")]
        public bool faceCamera = true;
        [Tooltip("Grados extra si el modelo no mira a su +Z local (p. ej. 180 si mira a -Z).")]
        public float locutorYawOffset = 0f;
        public float mascotaYawOffset = 0f;
        public float coroYawOffset = 0f;

        [Header("Puertas")]
        [Tooltip("false = en la puerta solo se ve con la luz del pasillo encendida.")]
        public bool showAtDoorWhenDark = false;

        class Puppet
        {
            public CharId id;
            public string key;
            public GameObject prefab;
            public Transform holder;
            public bool suppressed;
            public string anchorName;
            public CoroPoser poser;
            public CoroSpringBones ropa; public string room;      // sala en la que está puesto (null = puerta)
            public bool doorShown, leaving; public Side doorSide;   // 29-12: llegada y salida andando en las puertas
        }

        /// <summary>Solo pruebas (AutoShot -dfmode coro): fuerza dónde se ve el Coro sin depender de la IA.</summary>
        public static string DebugCoroAnchor, DebugCoroRoom;
        public static bool DebugCoroDoor;
        public static int DebugCoroStage = -1;

        /// <summary>Fallo de percepción (PerceptionGlitches): este muñeco se pinta en PhantomRoom aunque no esté allí. La IA no se entera.</summary>
        public static CharId PhantomChar;
        public static string PhantomRoom;
        public bool HasAnchor(string room, CharId c) => anchors.ContainsKey("Anchor_" + room + "_" + Key(c));
        readonly Dictionary<string, Transform> camNodes = new Dictionary<string, Transform>();

        static readonly CharId[] All = { CharId.Locutor, CharId.Mascota, CharId.Coro };

        readonly Puppet[] puppets = new Puppet[3];
        readonly Dictionary<string, Transform> anchors = new Dictionary<string, Transform>();
        Transform officeEye;
        IAI subscribedAI;
        bool ready;

        public static string Key(CharId c) { return c.ToString().ToLowerInvariant(); }

        public GameObject ModelFor(CharId c)
        {
            switch (c)
            {
                case CharId.Locutor: return locutorModel;
                case CharId.Mascota: return mascotaModel;
                default: return coroModel;
            }
        }

        public float YawOffset(CharId c)
        {
            switch (c)
            {
                case CharId.Locutor: return locutorYawOffset;
                case CharId.Mascota: return mascotaYawOffset;
                default: return coroYawOffset;
            }
        }

        /// <summary>Oculta al personaje en el mundo (lo usa el Jumpscare mientras pone su copia delante de la cámara).</summary>
        public void SetSuppressed(CharId c, bool suppressed)
        {
            Puppet p = puppets[(int)c];
            if (p == null) return;
            p.suppressed = suppressed;
            Refresh();
        }

#if UNITY_EDITOR
        /// <summary>Solo editor: carga Assets/Characters/&lt;personaje&gt;.fbx.</summary>
        public static GameObject LoadModelInEditor(CharId c)
        {
            return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/" + Key(c) + ".fbx");
        }

        void Reset()
        {
            if (locutorModel == null) locutorModel = LoadModelInEditor(CharId.Locutor);
            if (mascotaModel == null) mascotaModel = LoadModelInEditor(CharId.Mascota);
            if (coroModel == null) coroModel = LoadModelInEditor(CharId.Coro);
        }
#endif

        // ------------------------------------------------------------------ Ciclo de vida

        void Start()
        {
            foreach (Transform a in StationFind.FindPrefix("Anchor_"))
                if (!anchors.ContainsKey(a.name)) anchors[a.name] = a;
            if (anchors.Count == 0) Debug.LogWarning("[Presenter] No hay ningún Anchor_* en la escena.");
            officeEye = StationFind.Find("OfficeCam");

            foreach (CharId c in All)
            {
                var p = new Puppet { id = c, key = Key(c), prefab = ModelFor(c) };
                puppets[(int)c] = p;
                var holder = new GameObject("Anim_" + p.key);
                holder.transform.SetParent(transform, false);
                p.holder = holder.transform;
                if (p.prefab != null)
                {
                    // Se instancia como hijo para conservar la rotación/escala propias del FBX.
                    GameObject model = Instantiate(p.prefab, p.holder, false);
                    model.name = p.key;
                    foreach (Collider col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    if (c == CharId.Coro)
                    {
                        p.ropa = CoroSpringBones.Setup(model);   // Coro v2: materiales y ropa con muelles
                        p.poser = model.AddComponent<CoroPoser>();
                    }
                }
                else
                {
                    Debug.LogWarning("[Presenter] Falta el modelo de '" + p.key + "' (asignar el campo en el inspector).");
                }
                holder.SetActive(false);
            }
            ready = true;
            Refresh();
            StartCoroutine(BuscaCaminos());
        }

        void OnDestroy()
        {
            if (subscribedAI != null) subscribedAI.Moved -= OnMoved;
            subscribedAI = null;
        }

        void Update()
        {
            if (!ready) return;
            IAI ai = Night.AI;
            if (!ReferenceEquals(ai, subscribedAI))
            {
                if (subscribedAI != null) subscribedAI.Moved -= OnMoved;
                subscribedAI = ai;
                if (subscribedAI != null) subscribedAI.Moved += OnMoved;
            }
            Refresh();
        }

        void OnMoved(CharId c, string from, string to)
        {
            if (ready) Refresh();
        }

        // ------------------------------------------------------------------ Colocación

        void Refresh()
        {
            IAI ai = Night.AI;
            IOffice office = Night.Office;
            for (int i = 0; i < puppets.Length; i++)
            {
                Puppet p = puppets[i];
                if (p == null || p.holder == null) continue;

                string room = null;
                bool atDoor = false;
                Side side = Side.Left;
                if (ai != null && IsActive(ai, p.id))
                {
                    room = ai.RoomOf(p.id);
                    if (ai.AtDoor(p.id, Side.Left) || room == "puerta_izq") { atDoor = true; side = Side.Left; }
                    else if (ai.AtDoor(p.id, Side.Right) || room == "puerta_der") { atDoor = true; side = Side.Right; }
                }

                string anchorName = null;
                if (atDoor) anchorName = "Anchor_door_" + (side == Side.Left ? "left" : "right") + "_" + p.key;
                else if (!string.IsNullOrEmpty(room) && room != "oficina") anchorName = "Anchor_" + room + "_" + p.key;

                // El Coro en el archivo (CAM 2): fase 0 = tras el telón cerrado (no se ve), 1 = asomado en la abertura,
                // 2+ = fuera, delante del telón.
                int coroStage = -1;
                if (p.id == CharId.Coro && room == NightData.Archivo && !atDoor)
                {
                    var sys = ai as AISystem;
                    coroStage = sys != null ? sys.CoroVisualStage() : 1;
                    if (coroStage >= 2 && anchors.ContainsKey("Anchor_archivo_coro_out")) anchorName = "Anchor_archivo_coro_out";
                }
                if (PhantomRoom != null && p.id == PhantomChar) { room = PhantomRoom; atDoor = false; coroStage = -1; anchorName = "Anchor_" + room + "_" + p.key; }
                bool dbg = p.id == CharId.Coro && DebugCoroAnchor != null;
                if (dbg) { anchorName = DebugCoroAnchor; atDoor = DebugCoroDoor; room = DebugCoroRoom; coroStage = DebugCoroStage; }
                if (p.id == CharId.Coro) UpdateCurtain(coroStage);

                if (p.id == CharId.Coro && room == NightData.Generador && !atDoor && !dbg) SitioGenerador();

                Transform anchor = null;
                if (anchorName != null && !anchors.TryGetValue(anchorName, out anchor) && p.id == CharId.Coro && !atDoor && room != null) anchor = CoroSpot(room);

                bool visible = anchor != null && !p.suppressed && p.prefab != null && coroStage != 0;
                // Pasillo a oscuras: en la puerta no se ve nada hasta encender la luz.
                if (visible && atDoor && !showAtDoorWhenDark && !dbg) visible = office != null && office.LightOn(side);

                // Se va de la puerta con la luz encendida: se le ve marcharse antes de aparecer en otra sala.
                bool doorAnchor = p.anchorName != null && p.anchorName.StartsWith("Anchor_door_");
                if (p.doorShown && doorAnchor && anchorName != p.anchorName && room != "oficina" && !p.suppressed && !dbg)
                {
                    bool seen = p.holder.gameObject.activeSelf && office != null && office.LightOn(p.doorSide) && !office.CamerasUp;
                    if (!p.leaving && seen) { p.leaving = true; Marcha.IrseA(p.holder.gameObject, DoorHide(p.doorSide, p.holder.position)); }
                    if (p.leaving && seen) continue;
                }
                p.leaving = false;
                // 31-12: si se va de la sala que está en pantalla, se le ve salir; mientras, sigue puesto allí.
                if (p.id == CharId.Coro && !dbg && Saliendo(p, room, anchorName, atDoor && office != null && office.LightOn(side) && !office.CamerasUp)) { GlowCoro(p, p.holder.gameObject.activeSelf && p.room != NightData.Archivo && p.room != NightData.PasilloOeste); continue; }
                // 3B y 4B: no se le ve llegar ni irse. Si se está mirando esa cámara, el cambio espera a que se deje de mirar.
                if (p.id == CharId.Coro && !dbg && Espera(p, room, anchorName, atDoor)) { GlowCoro(p, p.holder.gameObject.activeSelf && !atDoor); continue; }
                if (!atDoor || p.anchorName != anchorName) p.doorShown = false;

                if (visible)
                {
                    if (p.anchorName != anchorName)
                    {
                        bool puesto = p.id == CharId.Coro && p.holder.gameObject.activeSelf && p.room == room && room != null && !atDoor;
                        Vector3 antes = p.holder.position; pasos = null;
                        Marcha.Parar(p.holder.gameObject);
                        p.anchorName = anchorName;
                        Place(p, anchor, atDoor, room);
                        // Asomado tras el telón: un paso hacia la abertura para que las cabezas salgan por ella.
                        if (p.id == CharId.Coro && coroStage == 1)
                            p.holder.position += p.holder.forward * 0.3f;
                        p.room = atDoor ? null : room;
                        if (p.id == CharId.Coro && !atDoor && !dbg) Entra(p, room, coroStage, puesto, antes);
                    }
                }
                else if (anchor == null || (p.id == CharId.Coro && !atDoor))   // el Coro, al volver a dejarse ver, entra otra vez
                {
                    p.anchorName = null; if (p.id == CharId.Coro) { p.room = null; pasos = null; }
                }
                if (p.id == CharId.Coro && visible && pasos != null) Desliza(p);
                if (p.id == CharId.Coro) GlowCoro(p, visible && !atDoor && ai is AISystem s1 && s1.IsWandering(CharId.Coro));
                else GlowDark(p, visible && !atDoor && OfficeDark.Dark > 0.5f);
                if (visible && p.poser != null) PoseCoro(p.poser, atDoor, room, coroStage);
                if (p.holder.gameObject.activeSelf != visible) p.holder.gameObject.SetActive(visible);
                // La primera vez que la luz le pilla en la puerta está llegando: da los últimos pasos hasta el marco.
                if (visible && atDoor && !dbg && !p.doorShown)
                {
                    p.doorShown = true; p.doorSide = side;
                    // El Coro huye de la luz enseguida: se asoma más deprisa y desde más cerca.
                    bool coro = p.id == CharId.Coro;
                    Vector3 at = p.holder.position, hide = DoorHide(side, at);
                    Marcha.LlegarDesde(p.holder.gameObject, Vector3.MoveTowards(at, hide, coro ? 1.3f : 1.9f), 0f, coro ? 1.7f : 1f);
                }
            }
        }

        // ------------------------------------------------------------------ El Coro entra y sale deslizándose (31-12-2026)
        // fran: «quiero que no aparezca de la nada el Coro». En las cámaras cambiaba de sala de golpe, tapado con estática. Ahora entra
        // siempre desde donde esa cámara no le ve (CoroCamino) y, si le estás mirando (también por la tele de la mesa), se le ve irse.
        // Solo es lo que se ve: la IA ya está en la sala nueva y las reglas no cambian. Aquí se mueve el soporte, no el modelo.
        readonly Dictionary<string, List<Vector3>> caminos = new Dictionary<string, List<Vector3>>();   // marca -> [sitio ... escondite]
        List<Vector3> pasos; int tramo; bool sale; float rumbo, rumboV, rapidez, vaiven, saleHasta; Quaternion alFinal;
        const float Entrar = 1.5f, Correr = 2.6f;      // m/s

        /// <summary>Solo pruebas.</summary>
        public bool CoroAndando => pasos != null;
        public Transform CoroSoporte => puppets[(int)CharId.Coro] != null ? puppets[(int)CharId.Coro].holder : null;
        public string CoroSala => puppets[(int)CharId.Coro] != null ? puppets[(int)CharId.Coro].room : null;
        public bool HayCamino(string room) => room != null && (Pegada(room) || Camino(MarcaDe(room), room) != null);

        string MarcaDe(string room) => room == NightData.Archivo && anchors.ContainsKey("Anchor_archivo_coro_out") ? "Anchor_archivo_coro_out" : "Anchor_" + room + "_coro";

        CoroCamino.Ojo OjoDe(string room, float margen)
        {
            cctvRef.CamPose(room, out Vector3 cam, out Quaternion rot);
            return new CoroCamino.Ojo { pos = cam, rot = rot, fov = cctvRef.fieldOfView, aspecto = Screen.height > 0 ? (float)Screen.width / Screen.height : 16f / 9f, margen = margen };
        }

        List<Vector3> Camino(string marca, string room)
        {
            if (caminos.TryGetValue(marca, out var c)) return c;
            if (cctvRef == null) cctvRef = FindAnyObjectByType<CctvController>();
            if (cctvRef == null || !cctvRef.CamPose(room, out _, out _)) return null;
            if (room == NightData.Generador) SitioGenerador();
            Transform a = anchors.TryGetValue(marca, out Transform t) ? t : CoroSpot(room);
            if (a == null) return null;
            c = CoroCamino.Busca(OjoDe(room, cctvRef.sweepDegrees + 3f), a.position, 7f, true) ?? CoroCamino.Rodea(OjoDe(room, cctvRef.sweepDegrees + 3f), a.position, 14f);
            caminos[marca] = c;
            string s = ""; if (c != null) foreach (Vector3 p in c) s += " " + p.ToString("F2");
            Debug.Log("[Coro] camino en " + room + ": " + (c != null ? s : "NO HAY, se tapa con estática"));
            return c;
        }

        /// <summary>Se buscan al empezar, uno por fotograma, para que no haya un tirón cuando cambie de sala.</summary>
        System.Collections.IEnumerator BuscaCaminos()
        {
            yield return new WaitForSeconds(1f);
            if (coroModel == null) yield break;
            foreach (var c in CctvMap.Cameras) { if (Pegada(c.room)) continue; Camino(MarcaDe(c.room), c.room); yield return null; }
        }

        /// <summary>¿Es la sala que se está viendo? Solo con el monitor subido: bajado queda apagado (fran, 31-12).</summary>
        bool EnImagen(string room)
        {
            if (room == null) return false;
            if (cctvRef == null) cctvRef = FindAnyObjectByType<CctvController>();
            return cctvRef != null && Night.Office is OfficeController o && o.CamerasUp && cctvRef.Current.room == room && !(CamPanel.Current != null && CamPanel.Current.IsDown(room));
        }

        /// <summary>Las cámaras pegadas a la oficina (fran, 31-12): ahí el Coro no entra ni sale andando.</summary>
        static bool Pegada(string room) => room == NightData.EsquinaOeste || room == NightData.EsquinaEste;

        /// <summary>¿Se está mirando de verdad esa imagen? (monitor subido y con señal)</summary>
        bool Mirando(string room) => EnImagen(room) && !cctvRef.NoSignal;

        bool Espera(Puppet p, string room, string anchorName, bool atDoor)
        {
            if (p.anchorName == anchorName && p.holder.gameObject.activeSelf || p.suppressed) return false;
            bool sigue = Pegada(p.room) && p.holder.gameObject.activeSelf && room != p.room && room != "oficina" && Mirando(p.room);
            bool aun = Pegada(room) && !atDoor && p.room != room && Mirando(room);
            if (sigue) return true;                                  // se queda donde está
            if (!aun) return false;
            if (p.holder.gameObject.activeSelf) p.holder.gameObject.SetActive(false);   // ya no está en la de antes; aquí aún no se le ve
            p.anchorName = null; p.room = null; pasos = null; sale = false;
            return true;
        }

        /// <summary>Lleva la salida. True mientras siga a la vista en la sala de la que se va.</summary>
        bool Saliendo(Puppet p, string room, string anchorName, bool enPuertaConLuz)
        {
            bool sigue = p.room != null && room != p.room && !Pegada(p.room) && room != "oficina" && !enPuertaConLuz && !p.suppressed && p.holder.gameObject.activeSelf && EnImagen(p.room);
            if (!sigue) { if (sale) { sale = false; pasos = null; } return false; }
            if (pasos == null) sale = false;       // otra rama (Espera) puede haber borrado el camino a media salida: se busca otro
            if (!sale)
            {
                var c = Camino(p.anchorName, p.room);
                if (c == null) return false;                  // sin salida: lo tapa la estática, como antes
                var r = new List<Vector3> { p.holder.position };
                if (pasos != null) for (int i = tramo - 1; i >= 0; i--) r.Add(pasos[i]);      // le pilla entrando: vuelve por donde venía
                else for (int i = 1; i < c.Count; i++) r.Add(c[i]);
                Empieza(p, r, Correr, p.holder.rotation, true); saleHasta = Time.time + 6f;
            }
            Desliza(p);
            if (pasos != null && Time.time < saleHasta) return true;
            sale = false; pasos = null;
            return false;
        }

        void Entra(Puppet p, string room, int coroStage, bool puesto, Vector3 antes)
        {
            if (Pegada(room)) return;
            Vector3 sitio = p.holder.position; List<Vector3> r;
            if (puesto) r = new List<Vector3> { antes, sitio };                                                    // sale de entre el telón
            else if (coroStage == 1) r = new List<Vector3> { sitio - p.holder.forward * 0.9f, sitio };             // se acerca por detrás del telón
            else
            {
                var c = Camino(p.anchorName, room);
                if (c == null) return;
                r = new List<Vector3>(c); r.Reverse(); r[r.Count - 1] = sitio;
            }
            var ia = Night.AI as AISystem; var a = ia != null ? ia.Get(CharId.Coro) : null;
            Empieza(p, r, a != null && a.Running ? Correr : Entrar, p.holder.rotation, false);
            if (p.ropa != null && !puesto) p.ropa.ResetSim();
        }

        void Empieza(Puppet p, List<Vector3> r, float v, Quaternion fin, bool salida)
        {
            pasos = r; tramo = 1; sale = salida; rapidez = v; alFinal = fin; rumboV = 0f; vaiven = 0f;
            rumbo = salida ? (p.holder.rotation * Quaternion.Inverse(Quaternion.Euler(0f, YawOffset(p.id), 0f))).eulerAngles.y : Rumbo(r[1] - r[0], 0f);
            p.holder.position = r[0];
        }

        static float Rumbo(Vector3 d, float def) { d.y = 0f; return d.sqrMagnitude < 1e-5f ? def : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        int ultimoDesliza = -1;
        void Desliza(Puppet p)
        {
            if (Time.frameCount == ultimoDesliza) return;     // Refresh puede llamarse dos veces en un fotograma
            ultimoDesliza = Time.frameCount;
            float dt = Mathf.Min(Time.deltaTime, 0.05f * Mathf.Max(1f, Time.timeScale));
            Vector3 pos = p.holder.position, meta = pasos[tramo];
            float queda = Vector3.Distance(pos, meta); bool ultimo = tramo == pasos.Count - 1;
            float cara = (alFinal * Quaternion.Inverse(Quaternion.Euler(0f, YawOffset(p.id), 0f))).eulerAngles.y;
            float quiere = !sale && ultimo && queda < 0.7f ? cara : Rumbo(meta - pos, rumbo);
            rumbo = Mathf.SmoothDampAngle(rumbo, quiere, ref rumboV, sale ? 0.16f : 0.24f, 900f, Mathf.Max(dt, 1e-4f));
            float v = rapidez * (ultimo && !sale ? Mathf.Clamp(queda / 0.5f, 0.25f, 1f) : 1f);
            if (queda > 0.7f || sale) v *= Mathf.Clamp(1.15f - Mathf.Abs(Mathf.DeltaAngle(rumbo, quiere)) / 110f, 0.05f, 1f);   // primero se gira, luego anda
            float ds = Mathf.Min(v * dt, queda); vaiven += ds * 4.2f; float k = Mathf.Clamp01(v / rapidez) * (queda > 0.02f ? 1f : 0f);
            pos = Vector3.MoveTowards(pos, meta, ds);
            p.holder.SetPositionAndRotation(pos, Quaternion.Euler(0f, rumbo, 0f) * Quaternion.Euler((rapidez > 2f ? 12f : 7f) * k, 0f, Mathf.Sin(vaiven) * 2.6f * k) * Quaternion.Euler(0f, YawOffset(p.id), 0f));
            if (Vector3.Distance(pos, meta) > 0.004f) return;
            if (!ultimo) { tramo++; return; }
            if (!sale && Mathf.Abs(Mathf.DeltaAngle(rumbo, cara)) > 1f) return;
            if (!sale) p.holder.SetPositionAndRotation(meta, alFinal);
            pasos = null;
        }

        /// <summary>La marca del generador es de antes de recolocar esa sala y quedó dentro del grupo electrógeno: se busca un sitio a la vista.</summary>
        void SitioGenerador()
        {
            if (searched.Contains(NightData.Generador) || !anchors.TryGetValue("Anchor_generador_coro", out Transform old)) return;
            anchors.Remove("Anchor_generador_coro");
            if (CoroSpot(NightData.Generador) == null) anchors["Anchor_generador_coro"] = old;
        }

        /// <summary>Rincón de la antesala que no se ve desde la silla (al lado del marco): de ahí vienen y ahí vuelven.</summary>
        Vector3 DoorHide(Side side, Vector3 at)
        {
            float s = Mathf.Sign(at.x - (officeEye != null ? officeEye.position.x : 0f));
            return new Vector3(s * 4.6f, at.y, 0.1f);
        }

        // ------------------------------------------------------------------ El Coro en cualquier sala (29-12-2026)
        // Solo tenía sitio en el archivo, el pasillo oeste y el generador. Al huir puede meterse en cualquiera de las diez, así
        // que en las demás se le busca uno: suelo libre delante de la cámara, dentro del cuadro y sin pisar a los otros dos.
        CctvController cctvRef;
        readonly HashSet<string> searched = new HashSet<string>();

        Transform CoroSpot(string room)
        {
            string name = "Anchor_" + room + "_coro";
            if (anchors.TryGetValue(name, out Transform done)) return done;
            if (cctvRef == null) cctvRef = FindAnyObjectByType<CctvController>();
            if (cctvRef == null || !cctvRef.CamPose(room, out Vector3 cam, out Quaternion rot) || !searched.Add(room)) return null;
            float halfV = Mathf.Tan(cctvRef.fieldOfView * 0.5f * Mathf.Deg2Rad), halfH = halfV * 1.6f;
            Transform other = null;
            foreach (string k in new[] { "locutor", "mascota" }) if (other == null) anchors.TryGetValue("Anchor_" + room + "_" + k, out other);
            Vector3 f = StationFind.Flat(rot * Vector3.forward).normalized;
            const int mask = ~0; var q = QueryTriggerInteraction.Ignore;
            // En la CAM 6 el grupo electrógeno, con piezas sin colisión, tapa el centro y la derecha: el sitio a la vista es el suelo de la izquierda.
            float side = room == NightData.Generador ? -24f : 0f;
            // Donde no hay marca de otro personaje que diga a qué altura está el suelo, el suelo es lo más bajo que se alcanza.
            float floor = float.PositiveInfinity;
            for (float d = 1f; d <= 7f; d += 0.4f)
                for (int a = -36; a <= 36; a += 6)
                {
                    Vector3 p = cam + Quaternion.Euler(0f, a, 0f) * f * d;
                    if (Physics.Raycast(new Vector3(p.x, cam.y - 0.1f, p.z), Vector3.down, out RaycastHit h, 6f, mask, q)) floor = Mathf.Min(floor, h.point.y);
                }
            Vector3 best = Vector3.zero; float bestScore = float.NegativeInfinity;
            for (float d = 1.8f; d <= 7f; d += 0.4f)
                for (int a = -36; a <= 36; a += 6)
                {
                    Vector3 p = cam + Quaternion.Euler(0f, a, 0f) * f * d;
                    if (!Physics.Raycast(new Vector3(p.x, cam.y - 0.1f, p.z), Vector3.down, out RaycastHit h, 6f, mask, q) || h.normal.y < 0.9f) continue;
                    p.y = h.point.y;
                    if (Mathf.Abs(p.y - (other != null ? other.position.y : floor)) > 0.35f) continue;   // encima de una mesa, no
                    if (Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.6f, 0.38f, mask, q)) continue;
                    Vector3 head = p + Vector3.up * 1.7f, chest = p + Vector3.up * 1.1f;
                    if (Physics.Linecast(cam, head, mask, q) || Physics.Linecast(cam, chest, mask, q)) continue;
                    Vector3 lh = Quaternion.Inverse(rot) * (head - cam), lc = Quaternion.Inverse(rot) * (chest - cam);
                    if (lh.z < 0.5f || Mathf.Abs(lh.y / lh.z) > halfV * 0.9f || Mathf.Abs(lc.y / lc.z) > halfV * 0.9f || Mathf.Abs(lh.x / lh.z) > halfH * 0.75f) continue;
                    float near = 9f;
                    foreach (string k in new[] { "locutor", "mascota" })
                        if (anchors.TryGetValue("Anchor_" + room + "_" + k, out Transform o)) near = Mathf.Min(near, StationFind.Flat(o.position - p).magnitude);
                    if (near < 0.8f) continue;
                    float score = -Mathf.Abs(d - 3.4f) - Mathf.Abs(a - side) * (side != 0f ? 0.12f : 0.02f) + Mathf.Min(near, 1.5f) * 0.4f;
                    if (score > bestScore) { bestScore = score; best = p; }
                }
            if (float.IsNegativeInfinity(bestScore))
            {
                Debug.LogWarning("[Presenter] El Coro no tiene sitio libre en " + room + (other != null ? ": usa el de otro" : ""));
                if (other == null) return null;
                best = other.position;
            }
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(best, Quaternion.LookRotation(StationFind.Flat(cam - best).normalized));
            Debug.Log("[Presenter] Sitio del Coro en " + room + ": " + best.ToString("F2") + ", a " + StationFind.Flat(cam - best).magnitude.ToString("F1") + " m de la cámara");
            return anchors[name] = go.transform;
        }

        /// <summary>Suelto por la emisora hay que poder encontrarlo por las cámaras, y varias salas están a oscuras: lleva delante una
        /// luz pequeña que tiembla, como un fluorescente a medio encender.</summary>
        // (GlowDark) El Locutor y Kila, solo durante el apagón: un resto de luz para que se les intuya por las cámaras.
        readonly Dictionary<CharId, Light> darkGlow = new Dictionary<CharId, Light>();
        void GlowDark(Puppet p, bool on)
        {
            if (!darkGlow.TryGetValue(p.id, out Light l))
            {
                if (!on) return;
                var g = new GameObject("apagon_luz_" + p.key);
                g.transform.SetParent(transform, false);
                l = DFLight.Add(g, LightType.Point, 1.3f);
                l.range = 3f; l.color = new Color(0.8f, 0.9f, 1f); l.shadows = LightShadows.None;
                darkGlow[p.id] = l;
            }
            if (l.enabled != on) l.enabled = on;
            if (on) l.transform.position = p.holder.position + p.holder.rotation * Quaternion.Inverse(Quaternion.Euler(0f, YawOffset(p.id), 0f)) * new Vector3(0.3f, 1.8f, 0.9f);
        }

        Light coroGlow; float coroGlowK;
        void GlowCoro(Puppet p, bool on)
        {
            if (coroGlow == null)
            {
                if (!on) return;
                var g = new GameObject("coro_suelto_luz");
                g.transform.SetParent(transform, false);
                coroGlow = DFLight.Add(g, LightType.Point, CoroGlow);
                coroGlow.range = 3.2f; coroGlow.color = new Color(0.78f, 0.9f, 1f); coroGlow.shadows = LightShadows.None;
                coroGlowK = coroGlow.intensity;
            }
            if (coroGlow.enabled != on) coroGlow.enabled = on;
            if (!on) return;
            coroGlow.transform.position = p.holder.position + p.holder.rotation * Quaternion.Inverse(Quaternion.Euler(0f, YawOffset(p.id), 0f)) * new Vector3(0.35f, 2f, 1.1f);
            float n = Mathf.PerlinNoise(Time.time * 5f, 3.3f);
            // Con el edificio a oscuras es casi lo único que lo delata: algo más viva y sin apagarse del todo.
            coroGlow.intensity = coroGlowK * Mathf.Lerp(1f, 1.7f, OfficeDark.Dark) * (n < 0.28f ? Mathf.Lerp(0.25f, 0.5f, OfficeDark.Dark) : 0.8f + 0.3f * n);
        }
        const float CoroGlow = 1.1f;

        // ------------------------------------------------------------------ Telón del archivo
        // Los paños cuelgan de pivotes en su extremo exterior (Curtain_archivo_left/right): escalar en X los abre o cierra.
        // Se exportan entreabiertos (escala 1 = abertura por la que se asoma el Coro).
        Transform[] curtains;
        Vector3[] curtainBase;
        float curtainK = 1f;

        void UpdateCurtain(int coroStage)
        {
            if (curtains == null)
            {
                Transform l = StationFind.Find("Curtain_archivo_left"), r = StationFind.Find("Curtain_archivo_right");
                curtains = new[] { l, r };
                curtainBase = new[] { l != null ? l.localScale : Vector3.one, r != null ? r.localScale : Vector3.one };
            }
            // -1 (no está / no activo): cerrado · 0 cerrado · 1 entreabierto · 2+ abierto.
            // Medido en Unity: paños de 1,26 y 1,40 m con 0,51 m de abertura → ×1,22 la cierra del todo.
            float target = coroStage <= 0 ? 1.22f : coroStage == 1 ? 1f : 0.5f;
            curtainK = Mathf.MoveTowards(curtainK, target, Time.deltaTime * 0.8f);
            for (int i = 0; i < 2; i++)
            {
                if (curtains[i] == null) continue;
                Vector3 s = curtainBase[i];
                curtains[i].localScale = new Vector3(s.x * curtainK, s.y, s.z);
            }
        }

        /// <summary>Pose del Coro según dónde está y a quién mira (la cámara de su sala o, en la puerta, la oficina).</summary>
        void PoseCoro(CoroPoser poser, bool atDoor, string room, int coroStage)
        {
            CoroPoser.Pose pose;
            if (atDoor) pose = CoroPoser.Pose.Door;
            else if (room == NightData.Archivo) pose = coroStage >= 2 ? CoroPoser.Pose.Out : CoroPoser.Pose.Peek;
            else if (room == NightData.Generador) pose = CoroPoser.Pose.Hunch;
            else if (room == NightData.PasilloOeste) pose = CoroPoser.Pose.Corridor;
            else pose = CoroPoser.Pose.Idle;
            poser.pose = pose;
            poser.room = atDoor ? null : room;
            if (atDoor) poser.target = officeEye;
            else if (room != null)
            {
                if (!camNodes.TryGetValue(room, out Transform cam)) camNodes[room] = cam = StationFind.Find("CCTV_" + room);
                poser.target = cam;
            }
        }

        static bool IsActive(IAI ai, CharId c)
        {
            IReadOnlyList<CharId> act = ai.Active;
            if (act == null) return false;
            for (int i = 0; i < act.Count; i++) if (act[i] == c) return true;
            return false;
        }

        void Place(Puppet p, Transform anchor, bool atDoor, string room)
        {
            Vector3 pos = anchor.position;
            // En la puerta, siempre dentro de lo que se ve por el hueco: algunos sitios quedaban justo detrás del marco.
            if (atDoor && officeEye != null)
            {
                float dx = Mathf.Abs(pos.x - officeEye.position.x);
                pos.z = officeEye.position.z - dx * Mathf.Clamp((officeEye.position.z - pos.z) / Mathf.Max(0.1f, dx), p.id == CharId.Coro ? 0.29f : 0.24f, 0.47f);
            }
            Vector3 look = Vector3.zero;
            if (faceCamera)
            {
                Transform target = atDoor ? officeEye : StationFind.Find("CCTV_" + room);
                if (target != null) look = StationFind.Flat(target.position - pos);
                // La CAM 6 se recoloca al empezar y su marca se quedó donde estaba: sin esto daban la espalda a la cámara.
                if (!atDoor && room == NightData.Generador)
                {
                    if (cctvRef == null) cctvRef = FindAnyObjectByType<CctvController>();
                    if (cctvRef != null && cctvRef.CamPose(room, out Vector3 cam, out _)) look = StationFind.Flat(cam - pos);
                }
            }
            if (look.sqrMagnitude < 1e-4f) look = StationFind.Flat(anchor.forward);
            if (look.sqrMagnitude < 1e-4f) look = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(look.normalized, Vector3.up) * Quaternion.Euler(0f, YawOffset(p.id), 0f);
            p.holder.SetPositionAndRotation(pos, rot);
        }
    }
}
