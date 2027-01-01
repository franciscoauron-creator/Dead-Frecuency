// La sombra del Coro (31-12-2026, fran: «no quiero que por la cara el Coro aparezca, te diga los números y se vaya; quiero que tengas que
// cumplir alguna condición», «que no se vean a simple vista, que tengas que fijarte bien, y solo si el fusible de la luz está fundido»).
// · Noches de oficina 2, 4 y 5: hay una sombra de tres cabezas en una de las cámaras. Solo está mientras el fusible de la luz está
//   fundido (por desgaste o por una sobretensión). Se marca su sala en el cuadro de detrás y se tira de la palanca con ella allí.
// · Cada una da un número más adelante, si se gana la noche: el Coro lo canta de fondo, sin aparecer. Todo está en la tabla Voces.
//     noche 2 → coro_sombra_baja  → 612 en la 7 (AntenaNight)      noche 4 → coro_sombra_media → 873 en la 8 (SalaControlNight)
//     noche 5 → coro_sombra_alta  → 1404 en la 9 (AntenaNight)
// · Si se falla la sala, se va a otra (nunca de la cámara que se está viendo). Nunca está en la CAM 6 (allí se arregla el fusible) ni,
//   en la 5, en la 1A (hace falta para el directo).
// Modelo: Resources/Props/SombraCoro (herramientas/sombra_coro.py). Lo crea CamPanel. Prueba: -dfmode sombra, con -dfnight 2, 4 o 5.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class SombraCoro : MonoBehaviour
    {
        /// <summary>En qué noche se busca y qué bandera deja en la partida.</summary>
        public static readonly (int noche, string bandera)[] Voces = { (2, "coro_sombra_baja"), (4, "coro_sombra_media"), (5, "coro_sombra_alta") };
        /// <summary>Retirada por ahora (1-1-2027, fran): los números salen del minijuego de Kila (KilaBosque.cs). El modelo y el código se guardan.
        /// Solo vuelve en sus propias pruebas (-dfmode sombra) o con -dfconsombra.</summary>
        public static bool Activa { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfmode"); return System.Array.IndexOf(a, "-dfconsombra") >= 0 || i >= 0 && i + 1 < a.Length && a[i + 1] == "sombra"; } }
        public static string BanderaDe(int noche) { if (!Activa) return null; foreach (var v in Voces) if (v.noche == noche) return v.bandera; return null; }

        /// <summary>Solo pruebas: true/false = como si se hubiera encontrado o no, sin tocar la partida. (-dfsombra = encontrada.)</summary>
        public static bool? Fuerza;
        public static bool Encontrada(string bandera)
        {
            if (Fuerza.HasValue) return Fuerza.Value;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfsombra") >= 0) return true;
            return Activa && Flow.Active && Flow.HasFlag(bandera);
        }

        public static SombraCoro Current { get; private set; }
        public string Sala { get; private set; }
        public bool Deshecha { get; private set; }
        /// <summary>0 = no está · 1 = está del todo.</summary>
        public float Presencia { get; private set; }
        public bool ALaVista => !Deshecha && Presencia > 0.35f;

        class Sitio { public Vector3 pie, normal, camara; }
        readonly Dictionary<string, List<Sitio>> sitios = new Dictionary<string, List<Sitio>>();
        readonly List<string> salas = new List<string>();
        CctvController cctv; OfficeController office;
        Transform cuerpo; SkinnedMeshRenderer piel; Light fondo; float fondoK;
        MaterialPropertyBlock mpb; readonly float[] opaca = new float[3];
        float cambiaEn; bool lista, fundidoAntes;
        string bandera;

        public static void Ensure(int noche, GameObject dueño)
        {
            string b = BanderaDe(noche);
            if (b == null || Current != null) return;
            if (!AutoShot.Active && Flow.Active && Flow.HasFlag(b)) return;   // esta ya la encontró
            dueño.AddComponent<SombraCoro>().bandera = b;
        }

        void Awake() { Current = this; }
        void OnDestroy() { if (Current == this) Current = null; if (cuerpo != null) Destroy(cuerpo.gameObject); if (fondo != null) Destroy(fondo.gameObject); }

        IEnumerator Start()
        {
            var pre = Resources.Load<GameObject>("Props/SombraCoro/sombra_coro");
            if (pre == null) { Debug.LogError("[Sombra] falta el modelo (Resources/Props/SombraCoro)"); yield break; }
            cuerpo = new GameObject("sombra_coro").transform;
            var g = Instantiate(pre, cuerpo, false);
            piel = g.GetComponentInChildren<SkinnedMeshRenderer>(true);
            piel.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; piel.receiveShadows = false; piel.updateWhenOffscreen = true;
            for (int i = 0; i < 3 && i < piel.sharedMaterials.Length; i++)
                opaca[i] = piel.sharedMaterials[i].name.Contains("dentro") ? 0.9f : piel.sharedMaterials[i].name.Contains("media") ? 0.45f : 0.22f;
            mpb = new MaterialPropertyBlock();
            // Un resplandor muy flojo en la pared: sin él, en las salas grandes a oscuras una silueta negra no se distingue de nada.
            fondo = DFLight.Add(new GameObject("sombra_fondo"), LightType.Point, Fondo);
            fondo.range = 3.4f; fondo.color = new Color(0.55f, 0.66f, 0.7f); fondo.shadows = LightShadows.None; fondoK = fondo.intensity;
            Pinta(0f);

            yield return new WaitForSeconds(1.6f);
            cctv = FindAnyObjectByType<CctvController>(); office = FindAnyObjectByType<OfficeController>();
            foreach (var c in CctvMap.Cameras)
            {
                if (c.room == NightData.Generador || (bandera == Voces[2].bandera && c.room == NightData.Estudio)) continue;
                var l = Busca(c.room);
                if (l.Count > 0) { sitios[c.room] = l; salas.Add(c.room); }
                Debug.Log("[Sombra] CAM " + c.id + " (" + c.room + "): " + l.Count + " sitios");
                yield return null;
            }
            if (salas.Count == 0) { Debug.LogError("[Sombra] no hay ningún sitio"); yield break; }
            Coloca(salas[Random.Range(0, salas.Count)]);
            lista = true;
        }

        const float Fondo = 0.42f;

        /// <summary>Cuánto se ilumina la pared en cada sala: lo justo para que la silueta se intuya. Cada una tiene su pared (blanca, roja, oscura)
        /// y su distancia, y con una sola cifra en unas no se veía nada y en otras saltaba a la vista (capturas del 31-12-2026).</summary>
        static float Claridad(string sala)
        {
            switch (sala)
            {
                case NightData.Archivo: return 4f;
                case NightData.EsquinaOeste: return 3f;
                case NightData.EsquinaEste: return 24f;
                case NightData.PasilloEste: return 50f;
                case NightData.Antena: return 22f;
                case NightData.Estudio: return 40f;
                case NightData.Control: return 40f;
                default: return 10f;
            }
        }

        /// <summary>Sitios de una sala: de pie contra una pared, enteros en la imagen de su cámara y sin nada delante.</summary>
        List<Sitio> Busca(string sala)
        {
            var res = new List<Sitio>();
            if (cctv == null || !cctv.CamPose(sala, out Vector3 cam, out Quaternion rot)) return res;
            float tv = Mathf.Tan(cctv.fieldOfView * 0.5f * Mathf.Deg2Rad), th = tv * Screen.width / Mathf.Max(1f, Screen.height);
            bool Dentro(Vector3 p, out Vector2 v)
            {
                Vector3 l = Quaternion.Inverse(rot) * (p - cam);
                v = l.z < 0.1f ? Vector2.one * 9f : new Vector2(l.x / l.z / th, l.y / l.z / tv);                 // -1..1
                return Mathf.Abs(v.x) < 0.88f && Mathf.Abs(v.y) < 0.9f && !(v.x > 0.3f && v.y < 0.05f);            // abajo a la derecha está el plano
            }
            for (float x = -0.85f; x <= 0.86f; x += 0.1f)
                for (float y = -0.3f; y <= 0.61f; y += 0.15f)
                {
                    Vector3 dir = rot * new Vector3(x * th, y * tv, 1f).normalized;
                    if (!Physics.Raycast(cam, dir, out RaycastHit h, 10.5f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(h.normal.y) > 0.2f || h.collider.name.Contains("curtain")) continue;   // en el telón rojo no se la vería nunca
                    Vector3 n = StationFind.Flat(h.normal).normalized, p = h.point + n * 0.2f;
                    if (!Physics.Raycast(new Vector3(p.x, h.point.y, p.z), Vector3.down, out RaycastHit s, 5f, ~0, QueryTriggerInteraction.Ignore) || s.normal.y < 0.9f || Mathf.Abs(s.point.y) > 0.12f) continue;
                    p.y = s.point.y;
                    if (StationFind.Flat(p - cam).magnitude < 2.6f || res.Exists(q => (q.pie - p).sqrMagnitude < 0.36f)) continue;
                    Vector3 lado = Vector3.Cross(Vector3.up, n);
                    bool ok = true;
                    foreach (float a in new[] { 0.35f, 1f, 1.5f, 1.95f })
                        for (int k = -1; k <= 1 && ok; k++)
                        {
                            Vector3 q = p + Vector3.up * a + lado * k * 0.3f;
                            // detrás, pared lisa; delante, nada; y dentro de la imagen
                            ok = Dentro(q, out _) && Physics.Raycast(q + n * 0.05f, -n, 0.6f, ~0, QueryTriggerInteraction.Ignore) && !Physics.Linecast(cam, q, ~0, QueryTriggerInteraction.Ignore);
                        }
                    if (ok) res.Add(new Sitio { pie = p, normal = n, camara = cam });
                }
            return res;
        }

        void Coloca(string sala)
        {
            Sala = sala; var l = sitios[sala]; Pon(l[Random.Range(0, l.Count)]);
            cambiaEn = Time.time + Random.Range(45f, 70f);
        }

        void Pon(Sitio s)
        {
            // de cara a medio camino entre la pared y la cámara, para que se cuenten las tres cabezas
            Vector3 cara = Vector3.Slerp(s.normal, StationFind.Flat(s.camara - s.pie).normalized, 0.45f);
            cuerpo.SetPositionAndRotation(s.pie, Quaternion.LookRotation(cara));
            fondo.transform.position = s.pie + s.normal * 0.95f + Vector3.up * 1.7f;
        }

        /// <summary>¿La está enseñando ahora una pantalla que se mira?</summary>
        bool EnPantalla => cctv != null && cctv.Current.room == Sala && !cctv.NoSignal && (office == null || office.CamerasUp);

        void Update()
        {
            if (!lista || PauseMenu.Paused) return;
            var p = Night.Power as PowerSystem;
            bool fundido = p != null && p.IsFuseBlown(Fuse.LightsCams) && !p.IsOutage && Night.Clock != null && Night.Clock.Running;
            // Al fundirse otra vez puede estar en otra sala.
            if (fundido && !fundidoAntes && Presencia <= 0f && !Deshecha && salas.Count > 1) Coloca(salas[Random.Range(0, salas.Count)]);
            fundidoAntes = fundido;
            bool quiere = fundido && !Deshecha && OfficeDark.Dark > 0.9f;
            Presencia = Mathf.MoveTowards(Presencia, quiere ? 1f : 0f, Time.deltaTime / (quiere ? 2.5f : 0.6f));
            if (quiere && Time.time > cambiaEn) Muda();
            Pinta(Presencia);
            if (Presencia <= 0f) return;
            // Se mueve despacio, a veces casi nada: es lo que la distingue de una mancha.
            float t = Time.time, brio = 0.35f + 0.65f * Mathf.PerlinNoise(t * 0.11f, 4.2f);
            Forma("vaiven", 50f + 50f * Mathf.Sin(t * 0.55f) * brio);
            Forma("estira", 50f + 50f * Mathf.Sin(t * 0.37f + 1.3f) * brio);
            Forma("jirones", 50f + 50f * Mathf.Sin(t * 0.9f + 0.6f) * brio);
        }

        void Forma(string n, float v) { int i = Indice(n); if (i >= 0) piel.SetBlendShapeWeight(i, v); }
        readonly Dictionary<string, int> indices = new Dictionary<string, int>();
        int Indice(string n)
        {
            if (indices.TryGetValue(n, out int k)) return k;
            k = -1; for (int i = 0; i < piel.sharedMesh.blendShapeCount; i++) if (piel.sharedMesh.GetBlendShapeName(i).EndsWith(n)) k = i;
            return indices[n] = k;
        }

        void Pinta(float a)
        {
            bool on = a > 0.001f;
            if (piel.enabled != on) piel.enabled = on;
            if (fondo.enabled != on) fondo.enabled = on;
            if (!on) return;
            for (int i = 0; i < 3; i++) { mpb.SetColor("_UnlitColor", new Color(0f, 0f, 0f, opaca[i] * a)); piel.SetPropertyBlock(mpb, i); }
            fondo.intensity = fondoK * a * Claridad(Sala) * (DebugFondo > 0f ? DebugFondo : 1f);
        }

        /// <summary>Se va a otra sala, si no la están mirando.</summary>
        void Muda()
        {
            if (EnPantalla || salas.Count < 2) { cambiaEn = Time.time + 6f; return; }
            string otra; do otra = salas[Random.Range(0, salas.Count)]; while (otra == Sala);
            if (cctv.Current.room == otra) { cambiaEn = Time.time + 3f; return; }   // ni se la ve aparecer
            Coloca(otra);
        }

        /// <summary>La descarga del cuadro (CamPanel), antes de que salte el fusible. Devuelve si la ha deshecho.</summary>
        public bool Descarga(string sala)
        {
            if (!ALaVista) return false;
            if (sala != Sala) { Muda(); return false; }
            Deshecha = true;
            var r = Night.Radio as RadioController; if (r != null) r.Pendiente(bandera);
            AmbienceController.PlayOneShot("coro_canto", 0.45f, 0.55f);
            Debug.Log("[Sombra] deshecha en " + sala + ": " + bandera);
            return true;
        }

        // ------------------------------------------------------------------ Solo pruebas
        public static float DebugFondo;
        public bool DebugLista => lista;
        public IReadOnlyList<string> DebugSalas => salas;
        public int DebugSitios(string sala) => sitios.TryGetValue(sala, out var l) ? l.Count : 0;
        public void DebugPon(string sala, int i) { Sala = sala; Pon(sitios[sala][i % sitios[sala].Count]); cambiaEn = Time.time + 999f; }
        public void DebugMuda() { cambiaEn = Time.time; }
        public Bounds DebugBounds => piel.bounds;
    }
}
