// El Operador (29-12-2026): el cámara que vino a filmar la gala de 1983 y sigue grabando. Todas las noches de oficina desde la 4.
// Anda por la emisora de verdad, de sala en sala y por las puertas (OperadorRuta): solo aparece una vez, al empezar, en un sitio que
// no ve ninguna cámara. En cada sala filma un rato, se gira hacia tu cámara, el piloto rojo parpadea y la cámara se cae
// (CamPanel.Drop). Se queda un rato: si la reinicias con él dentro, vuelve a mirarla y se cae otra vez.
// No mata, no se le puede echar y no entra en el generador (los fusibles) ni en las cámaras de las puertas (3B y 4B). No está en CharId ni en la IA a propósito.
// Pista para saber si sigue ahí con la imagen caída: con esa cámara elegida se oye el rollo de película bajo la estática.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class Operador : MonoBehaviour
    {
        public static Operador Current { get; private set; }
        public static bool ForNight(int n) => n >= 4 && !Flow.IsWalkNight(n);   // todas las de oficina desde la 4: hoy, 4, 5 y 10 (fran, 29-12-2026)

        public enum Fase { Espera, Anda, Filma, Mira, Dentro }

        // ------------------------------------------------------------------ Reglas
        struct Reglas { public float desde, deLargo; public Vector2 filma, dentro; }
        /// <summary>Sale un poco antes de la 1 AM: desde la 1 tiene que estar siempre en alguna cámara (fran). Hasta 'desde' no tira ninguna.</summary>
        const float Sale = 0.55f;
        /// <summary>desde = hora a la que empieza a tirar cámaras · deLargo = probabilidad de pasar por una sala sin tocar la cámara.</summary>
        static Reglas De(int n) => n >= 10
            ? new Reglas { desde = 1f, deLargo = 0.45f, filma = new Vector2(5f, 9f), dentro = new Vector2(14f, 20f) }
            : new Reglas { desde = 1.3f, deLargo = 0.45f, filma = new Vector2(5f, 9f), dentro = new Vector2(14f, 20f) };
        public const float MiraTime = 2.6f;        // parpadeo del piloto antes de que se caiga la cámara
        const float VistoOtraVez = 1.4f, SinMirar = 9f;   // tras un reinicio: segundos viéndolo (o sin mirar) hasta que cae de nuevo

        /// <summary>Salas en las que no entra ni pasa nunca: el generador (los fusibles) y las dos esquinas que enseñan las puertas de
        /// la oficina, CAM 3B y 4B (lo pidió fran el 29-12-2026).</summary>
        public static readonly string[] Vetadas = { NightData.Generador, NightData.EsquinaOeste, NightData.EsquinaEste };
        static readonly string[] Salas =
        {
            NightData.Vestibulo, NightData.Antena, NightData.Estudio, NightData.Control, NightData.Archivo,
            NightData.PasilloOeste, NightData.PasilloEste,
        };

        Reglas R;
        Fase fase = Fase.Espera;
        float hasta, visto, desdeReinicio; bool dejaPasar, reiniciada;
        string sala;
        /// <summary>Sala en la que está (null mientras va de una a otra).</summary>
        public string Room => fase == Fase.Espera || (fase == Fase.Anda && cuerpo.Falta > 2.5f) ? null : sala;
        public Fase State => fase;
        /// <summary>Cámaras que ha tirado, y de ellas las que ha vuelto a tirar tras un reinicio.</summary>
        public int Drops { get; private set; }
        public int Redrops { get; private set; }
        /// <summary>Solo pruebas: cámaras tiradas durante el directo (tiene que ser 0).</summary>
        public int EnElDirecto { get; private set; }
        public readonly List<string> Visitadas = new List<string>(), Tiradas = new List<string>();

        CamPanel panel; CctvController cctv; OfficeController office;
        OperadorCuerpo cuerpo; bool fuera;       // fuera = ya ha salido a andar
        readonly OperadorRuta ruta = new OperadorRuta(); int zona; bool preparando, midiendo;
        public OperadorRuta Ruta => ruta;
        AudioSource rollo, efectos, pasos; AudioLowPassFilter sordo;
        readonly Dictionary<string, List<Vector3>> sitios = new Dictionary<string, List<Vector3>>();

        void Awake()
        {
            Current = this;
            noche = NightDirector.Instance != null && NightDirector.Instance.Config != null ? NightDirector.Instance.Config.NightNumber : 4; R = De(noche);
            // el filtro va en el objeto del rollo, para no ensordecer los demás sonidos
            var g = new GameObject("Operador_rollo"); g.transform.SetParent(transform, false);
            rollo = StationFind.MakeSource(g, 0f, true); rollo.clip = Night.Clip("operador/rollo"); rollo.volume = 0f;
            sordo = g.AddComponent<AudioLowPassFilter>(); sordo.cutoffFrequency = 22000f;
            efectos = StationFind.MakeSource(gameObject, 0f, false);
            pasos = StationFind.MakeSource(gameObject, 0f, false);
            cuerpo = OperadorCuerpo.Crear(transform);
            if (cuerpo != null) { cuerpo.Paso = Pisa; cuerpo.Visible = p => !ruta.Lista || ruta.SeVe(p); cuerpo.Suelo = (p, def) => ruta.Lista ? ruta.Suelo(p, def) : def; }
        }

        void OnDestroy()
        {
            if (panel != null) panel.Restarted -= AlReiniciar;
            if (Current == this) Current = null;
        }

        bool Jugando => NightDirector.Instance != null && NightDirector.Instance.Playing && Night.Clock != null && Night.Clock.Running;

        void Update()
        {
            if (cctv == null) cctv = FindAnyObjectByType<CctvController>();
            if (office == null) office = Night.Office as OfficeController;
            if (panel == null && CamPanel.Current != null) { panel = CamPanel.Current; panel.RandomFalls = false; panel.Restarted += AlReiniciar; }
            Encuadre(); Suena();
            if (cuerpo != null) cuerpo.Vista(SeLeOye);
            if (!ruta.Lista && !preparando && cctv != null && Night.Clock != null && Night.Clock.Running) { preparando = true; StartCoroutine(ruta.Preparar(cctv, office)); }
            if (!ruta.Lista) return;
            if (zona == 0) { ElegirZona(); if (zona == 0) { zona = -1; Debug.LogError("[Operador] no hay por dónde andar"); } }
            if (zona < 0) return;
            if (!midiendo) { midiendo = true; StartCoroutine(MedirTramos()); }
            if (!Jugando || panel == null || cctv == null || cuerpo == null) return;

            switch (fase)
            {
                case Fase.Espera:
                    if (Night.Clock.Hour < Sale || Time.time < hasta) return;
                    Entrar(Siguiente());
                    break;
                case Fase.Anda:
                    if (cuerpo.Andando) return;
                    fase = Fase.Filma; hasta = Time.time + Random.Range(R.filma.x, R.filma.y); cuerpo.Filmar();
                    break;
                case Fase.Filma:
                    if (Time.time < hasta) return;
                    if (EnDirecto) return;
                    // de largo, o ya hay demasiadas cámaras caídas: sigue su camino sin tocar esta
                    if (Intocable(sala)) { Salir(); return; }
                    if (!panel.IsDown(sala) && (dejaPasar || panel.DownCount >= CamPanel.MaxDown)) { Salir(); return; }
                    Mirar();
                    break;
                case Fase.Mira:
                    if (Time.time < hasta) return;
                    if (!panel.IsDown(sala) && !EnDirecto) Tirar();
                    if (!reiniciada) quedate = Time.time + Random.Range(R.dentro.x, R.dentro.y);
                    reiniciada = false; fase = Fase.Dentro;
                    break;
                case Fase.Dentro:
                    if (reiniciada)
                    {
                        // la imagen ha vuelto y él sigue ahí, mirándote: en cuanto lo ves un momento, se cae otra vez
                        desdeReinicio += Time.deltaTime;
                        if (office != null && office.WatchedRoom == sala) visto += Time.deltaTime;
                        if ((visto < VistoOtraVez && desdeReinicio < SinMirar) || EnDirecto) return;
                        Redrops++; Tirar(); reiniciada = false; cuerpo.Mirar(false);
                        quedate = Mathf.Max(quedate, Time.time + 5f);
                        return;
                    }
                    if (Time.time >= quedate) Salir();
                    break;
            }
        }

        float quedate;
        /// <summary>En la noche 5 la CAM 1A hace falta para el código del directo: por ahí pasa, pero no la toca.</summary>
        bool Intocable(string s) => noche == 5 && s == NightData.Estudio;
        /// <summary>Durante el directo de la noche 5 no se cae ninguna cámara: si le pilla en una sala, sigue filmando y espera.</summary>
        static bool EnDirecto => NightDirector.Instance != null && NightDirector.Instance.Boss is OnAirBoss b && b.Live;
        int noche = 4;

        void Entrar(string s)
        {
            if (System.Array.IndexOf(Vetadas, s) >= 0) return;
            if (!cctv.CamPose(s, out Vector3 cam, out Quaternion rot)) { hasta = Time.time + 5f; return; }
            Vector3? at = Sitio(s, cam, rot);
            if (at == null) { sinSitio.Add(s); return; }
            if (!fuera)
            {
                Vector3? de = ruta.Escondido(at.Value);
                if (de == null) { Debug.LogError("[Operador] no hay ningún punto escondido del que salir"); hasta = Time.time + 999f; return; }
                cuerpo.Poner(de.Value); fuera = true;
            }
            var c = ruta.Camino(cuerpo.transform.position, at.Value);
            if (c == null) { Debug.LogError("[Operador] no hay camino hasta " + s); sinSitio.Add(s); hasta = Time.time + 1f; fase = Fase.Espera; return; }
            sala = s; Visitadas.Add(s); reiniciada = false;
            dejaPasar = Night.Clock.Hour < R.desde || Random.value < R.deLargo;
            cuerpo.Ir(c, cam); fase = Fase.Anda;
            Debug.Log("[Operador] va a " + s + (dejaPasar ? " (de largo)" : "") + $", {cuerpo.Falta:F0} m");
        }
        readonly HashSet<string> sinSitio = new HashSet<string>();

        void Mirar()
        {
            fase = Fase.Mira; hasta = Time.time + MiraTime; cuerpo.Mirar(true);
            if (SeLeOye) StationFind.PlayOneShot(efectos, Night.Clip("operador/enfoque"), 0.7f);
        }

        /// <summary>Único sitio desde el que se apaga una cámara.</summary>
        void Tirar()
        {
            bool oye = SeLeOye;
            panel.Drop(sala); Drops++; if (EnDirecto) EnElDirecto++; Tiradas.Add(sala);
            if (oye) StationFind.PlayOneShot(efectos, Night.Clip("operador/corte"), 0.8f);
            Debug.Log("[Operador] tira la cámara de " + sala);
        }

        void AlReiniciar(string s)
        {
            if (s != sala || (fase != Fase.Dentro && fase != Fase.Mira)) return;
            visto = desdeReinicio = 0f; reiniciada = true; fase = Fase.Dentro; cuerpo.Mirar(true);
        }

        void Salir() { Entrar(Siguiente()); }

        /// <summary>Metros entre dos salas que no enseña ninguna cámara (se calculan al empezar la noche).</summary>
        readonly Dictionary<string, float> tapado = new Dictionary<string, float>();
        public float Tapado(string a, string b) => a != null && b != null && tapado.TryGetValue(a + ">" + b, out float v) ? v : 0f;
        System.Collections.IEnumerator MedirTramos()
        {
            foreach (string a in Salas) foreach (string b in Salas)
                {
                    if (string.CompareOrdinal(a, b) >= 0) continue;
                    var p = DebugSitio(a); var q = DebugSitio(b); yield return null; if (p == null || q == null) continue;
                    var c = ruta.Camino(p.Value, q.Value); float v = c != null ? ruta.Oculto(c) : 99f; tapado[a + ">" + b] = tapado[b + ">" + a] = v;
                    Debug.Log($"[Operador] tramo {a} - {b}: {v:F1} m sin cámara"); yield return null;
                }
        }

        /// <summary>Sala vecina a la última, mejor si hace tiempo que no pasa. La primera, lejos de la oficina.</summary>
        string Siguiente()
        {
            if (sala == null && !sinSitio.Contains(NightData.Vestibulo)) return NightData.Vestibulo;
            string best = null; float score = float.NegativeInfinity;
            foreach (string s in Salas)
            {
                if (s == sala || sinSitio.Contains(s)) continue;
                bool vecina = false; if (sala != null) foreach (string n in NightData.Neighbours(sala)) if (n == s) vecina = true;
                int last = Visitadas.LastIndexOf(s);
                float v = (vecina ? 2f : 0f) + Mathf.Min(8, last < 0 ? 8 : Visitadas.Count - last) * 1.3f + Random.value * 3f - Tapado(sala, s) * 0.4f - (Tapado(sala, s) > 4.7f ? 20f : 0f);
                if (v > score) { score = v; best = s; }
            }
            return best ?? NightData.Vestibulo;
        }

        // ------------------------------------------------------------------ Dónde se pone
        /// <summary>Un trozo de suelo que se vea bien por la cámara de la sala, lejos de donde se ponen los demás.</summary>
        Vector3? Sitio(string s, Vector3 cam, Quaternion rot)
        {
            if (!sitios.TryGetValue(s, out var ok)) sitios[s] = ok = Buscar(s, cam, rot);
            return ok.Count > 0 ? ok[Random.Range(0, ok.Count)] : (Vector3?)null;
        }

        /// <summary>La zona andable en la que hay sitio en más salas (el edificio; ni la calle ni un hueco suelto).</summary>
        public string ElegirZona()
        {
            zona = 0; var cuenta = new Dictionary<int, int>(); string txt = "";
            foreach (string s in Salas)
            {
                if (!cctv.CamPose(s, out var p, out var r)) continue;
                var v = new HashSet<int>(); Buscar(s, p, r, v); txt += s + "=" + string.Join("/", v) + " ";
                foreach (int z in v) { cuenta.TryGetValue(z, out int k); cuenta[z] = k + 1; if (zona == 0 || cuenta[z] > cuenta[zona]) zona = z; }
            }
            sitios.Clear();   // lo buscado antes de saber la zona puede ser inalcanzable
            Debug.Log("[Operador] zona andable " + zona + " · " + txt); return txt;
        }
        public int Zona => zona;

        List<Vector3> Buscar(string s, Vector3 cam, Quaternion rot, HashSet<int> votos = null)
        {
            const int mask = ~0; const QueryTriggerInteraction q = QueryTriggerInteraction.Ignore;
            var otros = StationFind.FindPrefix("Anchor_" + s + "_");
            float ty = Mathf.Tan(cctv.fieldOfView * 0.5f * Mathf.Deg2Rad), tx = ty * 16f / 9f;
            var cand = new List<(float score, Vector3 p)>();
            for (int i = 0; i <= 14; i++)
                for (int j = 0; j <= 10; j++)
                {
                    float x = Mathf.Lerp(-0.72f, 0.72f, i / 14f), y = Mathf.Lerp(-0.92f, 0.1f, j / 10f);
                    if (!Physics.Raycast(cam, rot * new Vector3(x * tx, y * ty, 1f), out RaycastHit h, 14f, mask, q)) continue;
                    if (h.normal.y < 0.9f) continue;
                    Vector3 p = h.point; float d = StationFind.Flat(p - cam).magnitude;
                    if (d < 1.8f || d > 9f) continue;
                    if (Physics.CheckCapsule(p + Vector3.up * 0.6f, p + Vector3.up * 1.6f, 0.34f, mask, q)) continue;
                    int celda = ruta.Cerca(p, 0.3f); if (celda < 0 || Mathf.Abs(ruta.suelo[celda] - p.y) > 0.15f || (zona > 0 && ruta.isla[celda] != zona)) continue;   // hay que poder llegar andando
                    // la cámara de su cara tiene que verse entera, sin nada delante
                    Vector3 cara = p + Vector3.up * 1.65f, v = Quaternion.Inverse(rot) * (cara - cam);
                    if (v.z < 0.5f || Mathf.Abs(v.x / v.z) > 0.8f * tx || v.y / v.z > 0.82f * ty || Physics.Linecast(cam, cara, mask, q)) continue;
                    float cerca = 9f; foreach (var a in otros) cerca = Mathf.Min(cerca, StationFind.Flat(a.position - p).magnitude);
                    if (cerca < 0.85f) continue;
                    // en pantalla: la cara a media altura y a la izquierda del mapa (que ocupa la esquina de abajo a la derecha), sin caer en los subtítulos
                    float px = 0.5f + v.x / v.z / tx * 0.5f, py = 0.5f + v.y / v.z / ty * 0.5f, mal = 0f;
                    if (px > 0.62f && py < 0.52f) mal += 6f;
                    if (py < 0.34f) mal += 3f;
                    mal += Mathf.Abs(py - 0.56f) * 5f + Mathf.Abs(px - 0.42f) * 2.5f;
                    if (votos != null) { votos.Add(ruta.isla[celda]); continue; }
                    cand.Add((-Mathf.Abs(d - 2.9f) + Mathf.Min(cerca, 2f) * 0.6f - mal, p));
                }
            if (votos != null) return null;
            cand.Sort((a, b) => b.score.CompareTo(a.score));
            var r = new List<Vector3>();
            foreach (var c in cand) { if (r.Count >= 3) break; if (r.TrueForAll(o => (o - c.p).magnitude > 1f) && c.score > cand[0].score - 1.5f) r.Add(c.p); }
            if (r.Count == 0) Debug.LogError("[Operador] sin sitio al que llegar andando en " + s + ": no irá");
            Debug.Log("[Operador] " + s + ": " + cand.Count + " sitios posibles, se queda con " + r.Count);
            return r;
        }

        public Vector3? DebugSitio(string s) { cctv.CamPose(s, out var p, out var r); return Sitio(s, p, r); }
        /// <summary>Solo pruebas: sitios de una sala.</summary>
        public int DebugSitios(string s) { cctv.CamPose(s, out var p, out var r); Sitio(s, p, r); return sitios[s].Count; }
        /// <summary>Solo pruebas: lo manda a una sala, dejándolo a pocos metros para no esperar la caminata entera.</summary>
        public void DebugEntrar(string s, bool deLargo = false, float metros = 5f)
        {
            Entrar(s); if (sala != s || fase != Fase.Anda) return; dejaPasar = deLargo;
            var c = ruta.Camino(cuerpo.transform.position, cuerpo.Destino); if (c == null) return;
            float l = 0f; int i = c.Count - 1; while (i > 0 && l < metros) { l += (c[i] - c[i - 1]).magnitude; i--; }
            if (i <= 0) return; cctv.CamPose(s, out Vector3 cam, out _); c.RemoveRange(0, i); cuerpo.Poner(c[0]); cuerpo.Ir(c, cam);
        }
        public void DebugSalir() { quedate = 0f; hasta = 0f; }
        public OperadorCuerpo Cuerpo => cuerpo;

        // ------------------------------------------------------------------ Sonido
        /// <summary>¿Está elegida en el monitor la cámara de su sala? (con imagen o sin ella)</summary>
        bool SeLeOye => Room != null && MonitorPuesto && cctv.Current.room == Room || enPantalla;
        bool MonitorPuesto => office != null && office.CamerasUp && office.TabletRaise >= 1f && cctv != null;
        /// <summary>¿Sale en la cámara elegida, aunque solo esté de paso?</summary>
        bool enPantalla; float miraEn;
        void Encuadre()
        {
            if (Time.unscaledTime < miraEn) return; miraEn = Time.unscaledTime + 0.12f;
            enPantalla = fuera && cuerpo != null && MonitorPuesto && LoVe(cctv.Current.room, cuerpo.transform.position);
        }
        public bool LoVe(string camara, Vector3 pie)
        {
            if (!cctv.CamPose(camara, out var p, out var r)) return false;
            float ty = Mathf.Tan(cctv.fieldOfView * 0.5f * Mathf.Deg2Rad), tx = ty * 16f / 9f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = pie + Vector3.up * (0.4f + 0.65f * k), v = Quaternion.Inverse(r) * (a - p);
                if (v.z > 0.2f && Mathf.Abs(v.x / v.z) < tx && Mathf.Abs(v.y / v.z) < ty && !Physics.Linecast(p + (a - p).normalized * 0.3f, a, ~0, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        void Suena()
        {
            float vol = 0f, corte = 22000f;
            if (Jugando && !PauseMenu.Paused)
            {
                if (SeLeOye) { bool caida = panel != null && panel.IsDown(cctv.Current.room); vol = caida ? 0.42f : 0.55f; corte = caida ? 2600f : 9000f; }
            }
            if (rollo.clip == null) return;
            rollo.volume = Mathf.MoveTowards(rollo.volume, vol, Time.unscaledDeltaTime * 1.8f);
            sordo.cutoffFrequency = corte;
            if (rollo.volume > 0f && !rollo.isPlaying) rollo.Play(); else if (rollo.volume <= 0f && rollo.isPlaying) rollo.Stop();
        }

        /// <summary>Los dos pasillos (x0, x1, z0, z1): el oeste, CAM 3A, a tu izquierda; el este, CAM 4A, a tu derecha.</summary>
        static readonly (Vector4 caja, float pan)[] Pasillos = { (new Vector4(3.6f, 5.7f, 1f, 15f), -0.75f), (new Vector4(-9.6f, -6.8f, -1.9f, 13.3f), 0.75f) };

        /// <summary>31-12 (fran): sus pasos solo suenan cuando anda por un pasillo, lejanos y por su lado, lo tengas o no en el
        /// monitor. En las salas no se le oye andar.</summary>
        void Pisa(int k)
        {
            if (!Jugando || PauseMenu.Paused) return;
            Vector3 p = cuerpo.transform.position;
            if (ruta.Lista && !ruta.SeVe(p)) return;                      // por donde nadie lo ve va deprisa: ahí, en silencio
            foreach (var (c, pan) in Pasillos)
            {
                if (p.x < c.x || p.x > c.y || p.z < c.z || p.z > c.w) continue;
                pasos.panStereo = pan;
                StationFind.PlayOneShot(pasos, Night.Clip("operador/paso_d_" + k % 6), Mathf.Lerp(0.2f, 0.09f, Mathf.InverseLerp(2f, 14f, p.z)));
                return;
            }
        }
    }
}
