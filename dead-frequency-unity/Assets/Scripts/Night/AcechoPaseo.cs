// Los animatrónicos acechan en el paseo (30-12-2026, fran: «que a partir de la noche tres puedas llegar a ver en el modo libre
// cómo los animatrónicos te acechan en las esquinas antes de que salgan corriendo»).
// De vez en cuando uno llega andando por detrás de una esquina que tienes a la vista, se ladea para asomarse y te mira. Cuando
// lo ves un momento, o te acercas, echa a correr hasta donde no lo veas. No ataca ni cambia ninguna regla: es solo ambiente.
//  · Vale para el paseo libre y para el camino a pie de las noches 3, 6, 7, 8 y 9; al entrar en la sala de la noche se retira.
//  · Locutor y Kila desde la noche 3; el Coro desde la 4 (en la 3 se le conoce en el archivo).
//  · En cuanto lo pierdes de vista (se tapa, o miras a otro lado) desaparece al momento (fran, 30-12). A la vista, nunca: si le
//    sigues, busca otro sitio y sigue corriendo.
// Por dónde se puede andar se mide al cargar (rejilla de 30 cm desde el jugador). Prueba: -dfacecho <carpeta>.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class AcechoPaseo : MonoBehaviour
    {
        public const int PrimeraNoche = 3, PrimeraNocheCoro = 4;
        const float FirstMin = 14f, FirstMax = 28f, GapMin = 35f, GapMax = 80f;   // segundos hasta el primero y entre uno y otro
        const float Patience = 16f;                                               // si no lo ves, se cansa y se va

        // ------------------------------------------------------------------ Arranque
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
            Ensure();
            AcechoTest.Boot(); DeformaTest.Boot();
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (SceneManager.GetActiveScene().name != Flow.WalkScene || Flow.CurrentNight < PrimeraNoche) return;
            if (FindAnyObjectByType<AcechoPaseo>() == null) new GameObject("AcechoPaseo").AddComponent<AcechoPaseo>();
        }

        class Muneco { public GameObject go; public Marcha marcha; public CoroSpringBones ropa; public float alto, k; }
        readonly List<Muneco> munecos = new List<Muneco>();
        FirstPersonWalker walker;
        Transform eye;
        Camera cam;
        int last = -1;

        // Para la prueba
        internal static bool Manual;                       // la prueba decide cuándo sale uno
        internal static int Asomados, Huidas, Vistos, Esfumados, SalidasALaVista;
        internal static float MaxVel;
        internal static string UltimoFin = "";
        internal bool Listo { get; private set; }
        internal bool Ocupado { get; private set; }
        internal bool Asomado { get; private set; }
        internal bool Huyendo { get; private set; }
        internal GameObject Actual => actual != null ? actual.go : null;
        internal Vector3 ActualPos => actual != null ? actual.marcha.Now : Vector3.zero;
        internal int Cuantos => munecos.Count;
        internal int Celdas => reach.Count;
        internal bool ActualALaVista => actual != null && EnPantalla(actual);
        Muneco actual;

        IEnumerator Start()
        {
            yield return null; yield return null;          // las noches dejan los modelos a mano en su Start
            walker = FindAnyObjectByType<FirstPersonWalker>();
            if (walker == null || !walker.enabled || FindAnyObjectByType<LlegadaOficina>() != null) { Destroy(gameObject); yield break; }
            cam = walker.Cam; eye = cam.transform;
            // Se preparan ya, ocultos, para que no haya un tirón justo cuando se asoman.
            yield return Prepara(ArchivoNight.LocutorPrefab, 3.5f);                                            // × su paso: unos 4 m/s (tú corres a 2,9)
            yield return Prepara(DirectoNight.MascotaPrefab, 2f);
            if (Flow.CurrentNight >= PrimeraNocheCoro) yield return Prepara(ArchivoNight.CoroPrefab, 4.2f);
            if (munecos.Count == 0) { Debug.LogWarning("[Acecho] No hay modelos en la escena."); Destroy(gameObject); yield break; }
            yield return MideSuelo();
            Listo = true;
            if (Manual) yield break;
            yield return new WaitForSeconds(Random.Range(FirstMin, FirstMax));
            while (true)
            {
                yield return Uno(-1);
                yield return new WaitForSeconds(encontrado ? Random.Range(GapMin, GapMax) : 1.5f);
            }
        }

        IEnumerator Prepara(GameObject prefab, float k)
        {
            if (prefab == null) yield break;
            var m = new Muneco { k = k };
            m.go = ArchivoNight.Spawn(prefab, new Vector3(0f, -30f, 0f), Quaternion.identity);
            m.go.transform.SetParent(transform, true);
            if (prefab.name.ToLowerInvariant().Contains("coro")) m.ropa = CoroSpringBones.Setup(m.go.transform.GetChild(0).gameObject);
            var b = new Bounds(m.go.transform.position, Vector3.zero);
            foreach (var r in m.go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            m.alto = Mathf.Clamp(b.max.y - m.go.transform.position.y, 0.9f, 2.1f);
            m.marcha = Marcha.On(m.go);
            m.go.SetActive(false);
            munecos.Add(m);
            yield return null;
        }

        void Update()
        {
            // La noche ha llevado al jugador a su puesto: aquí se acaba el paseo.
            if (Listo && (walker == null || !walker.enabled)) Destroy(gameObject);
        }

        // Con lo oscuro que está el paseo, fuera del haz no se le veía la cara: un resto de luz muy flojo, que entra al asomarse.
        Light brillo; float brilloK, brilloMax;
        bool visto1, perdido;                              // ya lo has visto · y has dejado de verlo
        void LateUpdate()
        {
            // Aquí la cámara y él ya están en su sitio de este fotograma.
            if (actual != null && actual.go.activeSelf && (visto1 || Huyendo) && !AlgoALaVista(actual))
            {
                if (Malla(actual, 37, 13) > 3) Esfumados++;
                perdido = true; actual.go.SetActive(false);
            }
            if (brillo == null)
            {
                var g = new GameObject("acecho_luz"); g.transform.SetParent(transform, false);
                brillo = DFLight.Add(g, LightType.Point, 0.75f);
                brillo.range = 2.6f; brillo.color = new Color(0.8f, 0.9f, 1f); brillo.shadows = LightShadows.None;
                brilloMax = brillo.intensity;
            }
            brilloK = Mathf.MoveTowards(brilloK, actual == null ? 0f : Asomado ? 1f : Huyendo ? 0.6f : 0f, Time.deltaTime * 1.6f);
            brillo.enabled = actual != null && !perdido && brilloK > 0.01f;
            if (!brillo.enabled) return;
            brillo.intensity = brilloMax * brilloK;
            Vector3 p = actual.marcha.Now;
            brillo.transform.position = p + StationFind.Flat(eye.position - p).normalized * 0.8f + Vector3.up * actual.alto * 0.95f;   // delante, por el lado desde el que miras
        }

        // ------------------------------------------------------------------ Uno que acecha
        bool encontrado;
        Vector3 sitio, desde, haciaFuera;

        /// <summary>Busca una esquina, se asoma, espera a que lo veas y huye. which: cuál (−1 = al azar, sin repetir el último).</summary>
        internal IEnumerator Uno(int which)
        {
            Ocupado = true; encontrado = false; UltimoFin = "";
            if (which < 0) { which = Random.Range(0, munecos.Count); if (which == last && munecos.Count > 1) which = (which + 1) % munecos.Count; }
            yield return BuscaEsquina();
            if (!encontrado) { Ocupado = false; yield break; }
            last = which;
            var m = actual = munecos[which];
            Vector3 mira = StationFind.Flat(eye.position - sitio).normalized;
            Quaternion recto = Quaternion.LookRotation(mira);
            m.go.transform.SetPositionAndRotation(sitio, recto);
            if (Ve(eye.position, desde + Vector3.up * m.alto * 0.9f)) { SalidasALaVista++; encontrado = false; actual = null; Ocupado = false; yield break; }
            Marcha.LlegarDesde(m.go, desde, 0f, m.ropa != null ? 1.1f : 0.8f);
            if (m.ropa != null) m.ropa.ResetSim();
            Asomados++; visto1 = perdido = false;

            float visto = 0f, reaccion = Random.Range(1f, 1.8f), t = 0f, ladeo = 0f;
            Vector3 eje = Vector3.Cross(Vector3.up, haciaFuera);
            float maxLadeo = m.ropa != null ? 6f : 11f;
            while (t < Patience)
            {
                yield return null;
                if (perdido) break;
                float dt = Time.deltaTime; t += dt;
                if (!m.marcha.Moving)
                {
                    Asomado = true;
                    ladeo = Mathf.MoveTowards(ladeo, maxLadeo, dt * 16f);
                    recto = Quaternion.RotateTowards(recto, Quaternion.LookRotation(StationFind.Flat(eye.position - sitio).normalized), dt * 40f);   // te sigue con la mirada
                    m.go.transform.rotation = Quaternion.AngleAxis(ladeo, eje) * recto;
                }
                if (EnPantalla(m)) { if (visto == 0f) Vistos++; visto += dt; visto1 |= visto > 0.2f; }   // un atisbo mientras llega no cuenta: sigue su camino
                if (visto > reaccion || StationFind.Flat(eye.position - m.marcha.Now).magnitude < 3.2f) break;
            }
            Asomado = false; Huyendo = true;
            // Se endereza en un instante y echa a correr. Si lo has visto, mejor por donde se le vea correr un trozo.
            yield return Ruta(m.marcha.Now, visto > 0f && Random.value < 0.7f);
            while (!perdido && !m.marcha.Moving && ladeo > 0f)
            {
                ladeo = Mathf.MoveTowards(ladeo, 0f, Time.deltaTime * 90f);
                m.go.transform.rotation = Quaternion.AngleAxis(ladeo, eje) * recto;
                yield return null;
            }
            if (!perdido) Huidas++;
            float t0 = Time.time, seguido = 0f, tramo = 0f, tramoT = 0f;
            Vector3 antes = m.marcha.Now; tramo = tramoT = 0f;
            if (ruta.Count > 0) Marcha.Correr(m.go, ruta, m.k);
            while (true)
            {
                if (perdido) { UltimoFin = "perdido de vista"; break; }
                yield return null;
                if (perdido) continue;
                Vector3 ahora = m.marcha.Now;
                tramo += StationFind.Flat(ahora - antes).magnitude; tramoT += Time.deltaTime; antes = ahora;
                if (tramoT > 0.3f) { MaxVel = Mathf.Max(MaxVel, tramo / tramoT); tramo = tramoT = 0f; }   // media de 0,3 s: fotograma a fotograma baila
                // Antes de llegar, comprueba que el escondite sigue sin verse desde donde estás AHORA; si no, otro.
                if (m.marcha.Moving && ruta.Count > 0 && StationFind.Flat(ruta[ruta.Count - 1] - ahora).magnitude < 1.6f && Time.time > seguido && SeVe(m, ruta[ruta.Count - 1]))
                {
                    seguido = Time.time + 0.4f;
                    yield return Ruta(m.marcha.Now, false);
                    if (ruta.Count > 0) Marcha.Correr(m.go, ruta, m.k);
                    antes = m.marcha.Now; tramo = tramoT = 0f;
                    continue;
                }
                if (m.marcha.Moving) continue;
                if (!SeVe(m, m.marcha.Now) && !AlgoALaVista(m)) { UltimoFin = "tapado"; break; }   // (casi siempre ha desaparecido antes, en LateUpdate)
                // Muy seguido y sin salida: solo si hace rato que corre y ni siquiera lo tienes en pantalla.
                if (Time.time - t0 > 12f && !AlgoALaVista(m)) { UltimoFin = "fuera de pantalla"; break; }
                yield return Ruta(m.marcha.Now, false);
                if (ruta.Count > 0) Marcha.Correr(m.go, ruta, m.k); else yield return new WaitForSeconds(0.2f);
                antes = m.marcha.Now; tramo = tramoT = 0f;
            }
            if (!perdido && Malla(m, 37, 13) > 3) Esfumados++;   // lo mira la prueba
            m.go.SetActive(false);
            Huyendo = false; actual = null; Ocupado = false;
        }

        // ------------------------------------------------------------------ Qué se ve
        static readonly RaycastHit[] hits = new RaycastHit[32];
        readonly Dictionary<Collider, bool> opaco = new Dictionary<Collider, bool>();
        int rayos;

        /// <summary>¿Hay vista libre entre los dos puntos? Los cristales y lo que no se dibuja no tapan.</summary>
        bool Ve(Vector3 a, Vector3 b)
        {
            rayos++;
            Vector3 d = b - a; float l = d.magnitude;
            if (l < 0.05f) return true;
            int n = Physics.RaycastNonAlloc(a, d / l, hits, l, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Opaco(hits[i].collider)) return false;
            return true;
        }

        bool Opaco(Collider c)
        {
            if (opaco.TryGetValue(c, out bool o)) return o;
            var r = c.GetComponent<Renderer>();
            o = r != null && r.enabled && !c.transform.IsChildOf(walker.transform);
            if (o)
                foreach (var m in r.sharedMaterials)
                    if (m != null && (m.renderQueue >= 2500 || (m.HasProperty("_SurfaceType") && m.GetFloat("_SurfaceType") > 0.5f)
                        || (m.HasProperty("_AlphaCutoffEnable") && m.GetFloat("_AlphaCutoffEnable") > 0.5f))) { o = false; break; }
            return opaco[c] = o;
        }

        /// <summary>¿Se vería algo de él puesto ahí (cuerpo entero, con su anchura), mires a donde mires?</summary>
        bool SeVe(Muneco m, Vector3 p)
        {
            Vector3 e = eye.position, lado = Vector3.Cross(Vector3.up, StationFind.Flat(e - p).normalized) * 0.28f;
            for (int k = -1; k <= 1; k++)
                foreach (float h in new[] { 0.25f, 0.6f, 0.92f })
                    if (Ve(e, p + lado * k + Vector3.up * m.alto * h)) return true;
            return false;
        }

        /// <summary>¿Queda en pantalla alguna parte, aunque sea un hombro o el pie? Con algo de margen: ante la duda, sí.</summary>
        bool AlgoALaVista(Muneco m)
        {
            Vector3 e = eye.position, p = m.marcha.Now, up = m.marcha.Moving ? Vector3.up : m.go.transform.up;
            Vector3 lado = Vector3.Cross(Vector3.up, StationFind.Flat(e - p).normalized);
            foreach (float h in new[] { 0.04f, 0.25f, 0.5f, 0.75f, 0.97f })
                foreach (float k in new[] { 0f, -0.18f, 0.18f, -0.38f, 0.38f })
                {
                    Vector3 q = p + up * m.alto * h + lado * k, v = cam.WorldToViewportPoint(q);
                    if (v.z > 0f && v.x > -0.03f && v.x < 1.03f && v.y > -0.03f && v.y < 1.03f && Ve(e, q)) return true;
                }
            return Malla(m, 24, 8) > 0;   // antes de darlo por perdido, la silueta entera punto a punto: que no se esfume asomando un hombro
        }

        /// <summary>Cuántos puntos de la silueta se ven. La prueba lo repite con una malla más fina y perdona 3 puntos de 1026 (un par de centímetros).</summary>
        int Malla(Muneco m, int alto, int ancho)
        {
            Vector3 e = eye.position, p = m.marcha.Now, lado = Vector3.Cross(Vector3.up, StationFind.Flat(e - p).normalized);
            int n = 0;
            for (int i = 0; i <= alto; i++)
                for (int k = -ancho; k <= ancho; k++)
                {
                    Vector3 q = p + Vector3.up * m.alto * (0.03f + 0.94f * i / alto) + lado * (0.3f * k / ancho), v = cam.WorldToViewportPoint(q);
                    if (v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f && Ve(e, q) && ++n > 3) return n;
                }
            return n;
        }

        bool EnPantalla(Muneco m)
        {
            if (!m.go.activeInHierarchy) return false;
            Vector3 p = m.marcha.Now, up = m.marcha.Moving ? Vector3.up : m.go.transform.up;
            foreach (float h in new[] { 0.35f, 0.6f, 0.9f })
            {
                Vector3 q = p + up * m.alto * h, v = cam.WorldToViewportPoint(q);
                if (v.z > 0f && v.x > 0.02f && v.x < 0.98f && v.y > 0.02f && v.y < 0.98f && Ve(eye.position, q)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Por dónde se anda
        const float Cell = 0.3f, X0 = -21f, Z0 = -3f;
        const int NX = 111, NZ = 124;
        readonly bool[] walk = new bool[NX * NZ];
        readonly float[] floor = new float[NX * NZ];
        readonly List<int> reach = new List<int>();
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 }, DZ = { 0, 0, 1, -1, 1, -1, 1, -1 };
        static readonly Collider[] cols = new Collider[24];

        static int Idx(int x, int z) => x < 0 || z < 0 || x >= NX || z >= NZ ? -1 : z * NX + x;
        static int At(Vector3 p) => Idx(Mathf.RoundToInt((p.x - X0) / Cell), Mathf.RoundToInt((p.z - Z0) / Cell));
        Vector3 Pos(int i) => new Vector3(X0 + i % NX * Cell, floor[i], Z0 + i / NX * Cell);
        bool Anda(int i) => i >= 0 && walk[i];

        IEnumerator MideSuelo()
        {
            var seen = new bool[NX * NZ]; var q = new Queue<int>();
            int s = At(walker.transform.position);
            if (s < 0) yield break;
            floor[s] = walker.transform.position.y; seen[s] = true; q.Enqueue(s);
            int n = 0;
            while (q.Count > 0)
            {
                int c = q.Dequeue(); walk[c] = true; reach.Add(c);
                for (int k = 0; k < 4; k++)
                {
                    int i = Idx(c % NX + DX[k], c / NX + DZ[k]);
                    if (i < 0 || seen[i]) continue;
                    if (Mide(i) && Mathf.Abs(floor[i] - floor[c]) < 0.15f) { seen[i] = true; q.Enqueue(i); }
                    if (++n % 160 == 0) yield return null;
                }
            }
            Debug.Log("[Acecho] suelo medido: " + reach.Count + " celdas, " + munecos.Count + " personajes");
        }

        bool Mide(int i)
        {
            Vector3 p = new Vector3(X0 + i % NX * Cell, 0f, Z0 + i / NX * Cell);
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 2.4f, Vector3.down, hits, 3f, ~0, QueryTriggerInteraction.Ignore);
            float y = float.PositiveInfinity;
            for (int k = 0; k < n; k++) if (!hits[k].collider.transform.IsChildOf(walker.transform)) y = Mathf.Min(y, hits[k].point.y);
            if (y > 0.3f || y < -0.3f) return false;
            floor[i] = y; p.y = y;
            n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.38f, p + Vector3.up * 1.5f, 0.27f, cols, ~0, QueryTriggerInteraction.Ignore);
            for (int k = 0; k < n; k++) if (!cols[k].transform.IsChildOf(walker.transform)) return false;
            return true;
        }

        /// <summary>¿Se va en línea recta de a hasta b sin pisar nada?</summary>
        bool Recto(Vector3 a, Vector3 b)
        {
            int n = Mathf.CeilToInt(StationFind.Flat(b - a).magnitude / 0.1f);
            for (int i = 0; i <= n; i++) if (!Anda(At(Vector3.Lerp(a, b, n == 0 ? 0f : i / (float)n)))) return false;
            return true;
        }

        // Lo que se ve de cada celda desde 'ojo': 0 sin mirar, 1 tapada entera, 2 a medias, 3 a la vista.
        readonly byte[] vista = new byte[NX * NZ];
        Vector3 ojo;

        void DesdeAqui() { ojo = eye.position; System.Array.Clear(vista, 0, vista.Length); }

        int Vista(int i)
        {
            if (vista[i] != 0) return vista[i];
            Vector3 p = Pos(i);
            bool alto = Ve(ojo, p + Vector3.up * 1.6f), pecho = Ve(ojo, p + Vector3.up * 1f);
            vista[i] = (byte)(alto && pecho ? 3 : alto || pecho || Ve(ojo, p + Vector3.up * 0.4f) ? 2 : 1);
            return vista[i];
        }

        IEnumerator BuscaEsquina()
        {
            DesdeAqui();
            Vector3 frente = StationFind.Flat(eye.forward).normalized;
            var cand = new List<(int c, int v, float s)>();
            rayos = 0;
            foreach (int c in reach)
            {
                Vector3 d = StationFind.Flat(Pos(c) - ojo); float l = d.magnitude;
                if (l < 4.3f || l > 10.5f) continue;
                float ang = Vector3.Angle(frente, d);
                if (ang > 60f || Vista(c) != 1) { if (rayos > 260) { rayos = 0; yield return null; } continue; }
                int best = -1; float bd = 9f;
                for (int x = -2; x <= 2; x++)
                    for (int z = -2; z <= 2; z++)
                    {
                        int v = Idx(c % NX + x, c / NX + z); float m = x * x + z * z;
                        if (m == 0f || m >= bd || !Anda(v) || Vista(v) != 3 || !Recto(Pos(c), Pos(v))) continue;
                        bd = m; best = v;
                    }
                // de frente mejor que en el rabillo del ojo, y ni encima ni al fondo
                if (best >= 0) cand.Add((c, best, -ang * 0.05f - Mathf.Abs(l - 6.5f) * 0.45f + Random.value * 2.2f));
                if (rayos > 260) { rayos = 0; yield return null; }
            }
            cand.Sort((a, b) => b.s.CompareTo(a.s));
            for (int n = 0; n < cand.Count && n < 14; n++)
            {
                Vector3 a = Pos(cand[n].c), b = Pos(cand[n].v);
                // el punto justo en que la esquina deja de taparle la cabeza: medio cuerpo fuera
                Vector3 q = b;
                for (int k = 1; k <= 10; k++) { q = Vector3.Lerp(a, b, k / 10f); if (Ve(ojo, q + Vector3.up * 1.4f) && Ve(ojo, q + Vector3.up * 1f)) break; }
                if (!Anda(At(q))) continue;
                // de dónde viene: a un par de pasos, todo tapado y en línea recta
                int from = -1; float bs = 0.8f;
                int R = Mathf.CeilToInt(2.4f / Cell);
                for (int x = -R; x <= R; x++)
                    for (int z = -R; z <= R; z++)
                    {
                        int s = Idx(cand[n].c % NX + x, cand[n].c / NX + z);
                        if (!Anda(s)) continue;
                        float l = StationFind.Flat(Pos(s) - q).magnitude;
                        if (l <= bs || l > 2.4f || Vista(s) != 1 || !Fondo(s) || !Recto(Pos(s), q)) continue;
                        int mid = At(Vector3.Lerp(Pos(s), a, 0.5f));
                        if (!Anda(mid) || Vista(mid) != 1) continue;
                        bs = l; from = s;
                    }
                yield return null;
                if (from < 0) continue;
                sitio = q; desde = Pos(from); haciaFuera = StationFind.Flat(b - a).normalized; encontrado = true;
                yield break;
            }
        }

        /// <summary>Tapada ella y las de alrededor: un paso tuyo no la descubre.</summary>
        bool Fondo(int i)
        {
            for (int k = 0; k < 8; k++) { int v = Idx(i % NX + DX[k], i / NX + DZ[k]); if (Anda(v) && Vista(v) != 1) return false; }
            return true;
        }

        readonly List<Vector3> ruta = new List<Vector3>();
        readonly float[] coste = new float[NX * NZ], visto = new float[NX * NZ];
        readonly int[] padre = new int[NX * NZ];

        /// <summary>Camino de huida hasta un sitio tapado, sin acercarse a ti. aLaVista: mejor si se le ve correr un par de metros.</summary>
        IEnumerator Ruta(Vector3 from, bool aLaVista)
        {
            ruta.Clear();
            DesdeAqui();
            int s = Cerca(from);
            if (s < 0) yield break;
            System.Array.Fill(coste, -1f);
            float d0 = StationFind.Flat(from - ojo).magnitude, min = Mathf.Clamp(d0 - 1f, 1.3f, 5f);
            var q = new Queue<int>(); q.Enqueue(s); coste[s] = 0f; visto[s] = 0f; padre[s] = -1;
            int best = -1, lejos = -1; float bs = float.NegativeInfinity, ls = 0f;
            rayos = 0;
            while (q.Count > 0)
            {
                int c = q.Dequeue();
                float dist = StationFind.Flat(Pos(c) - ojo).magnitude;
                if (coste[c] >= 3.5f && Vista(c) == 1 && Fondo(c))
                {
                    float v = visto[c], sc = (aLaVista ? (v >= 1f && v <= 6f ? 8f - Mathf.Abs(v - 2.6f) * 1.5f : 0f) : -v) + dist * 0.15f - coste[c] * 0.12f + Random.value * 0.8f;
                    if (sc > bs) { bs = sc; best = c; }
                }
                if (coste[c] > 2f && dist > ls) { ls = dist; lejos = c; }
                if (coste[c] > 11f) continue;
                for (int k = 0; k < 8; k++)
                {
                    int x = c % NX, z = c / NX, i = Idx(x + DX[k], z + DZ[k]);
                    if (!Anda(i) || coste[i] >= 0f) continue;
                    if (k >= 4 && (!Anda(Idx(x + DX[k], z)) || !Anda(Idx(x, z + DZ[k])))) continue;   // sin recortar esquinas
                    if (StationFind.Flat(Pos(i) - ojo).magnitude < min) continue;
                    float step = k < 4 ? Cell : Cell * 1.414f;
                    coste[i] = coste[c] + step; visto[i] = visto[c] + (Vista(i) != 1 ? step : 0f); padre[i] = c;
                    q.Enqueue(i);
                }
                if (rayos > 900) { rayos = 0; yield return null; }
            }
            if (best < 0) best = lejos;
            if (best < 0) yield break;
            var cells = new List<Vector3>();
            for (int c = best; c >= 0; c = padre[c]) cells.Add(Pos(c));
            cells.Reverse();
            // Quita los escalones de la rejilla: de cada punto, al más lejano al que se va en línea recta.
            Vector3 at = Pos(s);
            for (int i = 0; i < cells.Count - 1;)
            {
                int j = cells.Count - 1;
                while (j > i + 1 && !Recto(at, cells[j])) j--;
                at = cells[j]; ruta.Add(at); i = j;
            }
        }

        int Cerca(Vector3 p)
        {
            int c = At(p);
            if (Anda(c)) return c;
            int best = -1; float bd = 1f;
            for (int x = -2; x <= 2 && c >= 0; x++)
                for (int z = -2; z <= 2; z++)
                {
                    int i = Idx(c % NX + x, c / NX + z);
                    if (!Anda(i)) continue;
                    float d = StationFind.Flat(Pos(i) - p).magnitude;
                    if (d < bd) { bd = d; best = i; }
                }
            return best;
        }
    }
}
