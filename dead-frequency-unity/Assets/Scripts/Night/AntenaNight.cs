// Noche 9 · Cierre de emisión, en 3D (rehecha el 02-12-2026 según fran). Sala del transmisor (marcadores N9_*).
// Dos vistas: TRANSMISOR y PUERTA. Mirando a la puerta, un clic acerca a Mikel a ella; ya cerca, un clic en la puerta la
// cierra o la abre; llevando el ratón al borde de abajo se vuelve atrás.
// · Calibración (se mantiene): tres deslizadores BAJA / MEDIA / ALTA; las tres agujas en verde 3 s = una calibración.
//   Con 3 antes de las 6 AM queda «calibrado»; si no, la noche 10 empieza con un 25 % de corrupción.
// · El Locutor llega a la puerta: se le echa encontrando SU frecuencia en el walkie y manteniéndola 1,5 s. Con la puerta
//   cerrada hay tiempo (25 s); abierta, muy poco (8 s). Pero la puerta no puede quedarse cerrada: si llega el Coro con
//   ella cerrada, la revienta (queda rota un rato) y además hay que echarlo.
// · El Coro en la puerta abierta: se le echa manteniendo la linterna sobre él (LinternaCoro). ALTA 1404 se oye de fondo solo si se deshizo su sombra (TickCanto).
// · Kila: entra riendo desde la puerta y corre hasta un armario de válvulas; desajusta la aguja de una fase. Nunca mata.
//   Se la echa cortando un momento esa fase con su interruptor (la fase pierde lo avanzado). Si se la deja mucho tiempo,
//   roba el walkie y lo esconde por la sala: hay que encontrarlo y hacerle clic.
// · 04-12: la puerta va en el hueco real de la sala; el Locutor se anuncia (pasos, golpes, voz) y el walkie tiene barra SEÑAL.
// · 04-12: la NOCHE 7 («La otra voz») también va aquí (Mode7): mismas amenazas, sin calibración, y una tercera vista, el
//   ORDENADOR (KILOS, como en la 8), con las llamadas de R. por el walkie y los documentos (TransmisorPC). Los números ya no los canta el Coro (1-1-2027; SombraCoro.Activa): el 873 sale del minijuego de Kila.
// · 08-12 (fran, noche 7): el Locutor da más margen (llega más tarde, avisa 10 s antes, 40 s con la puerta cerrada y
//   14 s abierta) y su frecuencia es más fácil de encontrar (redonda de 50 en 50, la barra SEÑAL la nota desde más lejos
//   y basta con quedarse a ±30 kHz). La noche 9 no cambia.
// Solo ratón. Va sobre la escena del paseo (Flow.IsWalkNight incluye la 7 y la 9).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class AntenaNight : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            var args = System.Environment.GetCommandLineArgs();
            if ((System.Array.IndexOf(args, "-dfantena") >= 0 || System.Array.IndexOf(args, "-dfn7") >= 0) && SceneManager.GetActiveScene().name != Flow.WalkScene)
            {
                SceneManager.LoadScene(Flow.WalkScene);
                return;
            }
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (!ShouldRun() || SceneManager.GetActiveScene().name != Flow.WalkScene || FindAnyObjectByType<AntenaNight>() != null) return;
            new GameObject("AntenaNight").AddComponent<AntenaNight>();
        }

        public static bool ShouldRun()
        {
            var a = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(a, "-dfantena") >= 0 || System.Array.IndexOf(a, "-dfn7") >= 0) return true;
            return Flow.Active && (Flow.CurrentNight == 9 || Flow.CurrentNight == 7);
        }

        /// <summary>Noche 7 (ordenador y llamadas de R.) en vez de la 9.</summary>
        public static bool IsMode7()
        {
            var a = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(a, "-dfn7") >= 0) return true;
            return System.Array.IndexOf(a, "-dfantena") < 0 && Flow.Active && Flow.CurrentNight == 7;
        }

        public const string CalibratedFlag = "n9_calibrado";
        public const int CalibrationsNeeded = 3;

        enum Phase { Walk, Enter, Static, Dead, Won }
        Phase phase = Phase.Walk;
        float phaseT;
        public enum View { Transmisor, Puerta, PuertaCerca, Ordenador }
        public bool Mode7 { get; private set; }
        public TransmisorPC PC { get; private set; }
        Vector3 pcEye, pcScreen;
        bool sangBaja;
        float TimerK => Mode7 ? 1.3f : 1f;   // la noche 7 va algo más despacio que la 9
        public View CurrentView { get; private set; }
        static readonly string[] Bands = { "BAJA", "MEDIA", "ALTA" };
        FirstPersonWalker walker;
        Camera cam;
        Light lamp;
        Vector3 eye, doorEye, doorPos, fases;
        Quaternion camTarget;
        Vector3 camPos;
        Vector3 camFrom;
        Quaternion camFromRot;
        AudioSource sfxSrc, chantSrc;

        const float HourSecs = 50f;
        float clock;
        public float Hour => Mathf.Clamp(clock / HourSecs, 0f, 6f);

        // Calibración.
        public readonly float[] Slider = { 0.5f, 0.5f, 0.5f };
        readonly float[] seed = new float[3];
        readonly float[] kilaOffset = new float[3];   // desajuste que mete Kila en cada fase
        readonly bool[] cut = new bool[3];             // fase cortada con su interruptor
        float greenFor;
        public int Calibrations { get; private set; }
        int dragging = -1;
        readonly Transform[] knobs = new Transform[3], needles = new Transform[3], pivots = new Transform[3];
        readonly Vector3[] knobBase = new Vector3[3], needleBasePos = new Vector3[3];
        readonly Quaternion[] needleBaseRot = new Quaternion[3];

        // Puerta.
        GameObject door;
        public bool DoorClosed { get; private set; }
        public bool DoorBroken => Time.time < brokenUntil;
        float brokenUntil;

        // Walkie.
        public bool HasWalkie { get; private set; } = true;
        public float Walkie { get; private set; } = 1030f;
        GameObject hiddenWalkie;

        // Amenazas.
        GameObject coro, locutor;
        public bool CoroAtDoor { get; private set; }
        public bool LocutorAtDoor { get; private set; }
        public float LocutorFreq { get; private set; }
        float coroNext, coroSince, locNext, locSince, locHeld;
        // 04-12 (fran: «efectos de sonido para saber que el Locutor está ahí» y «no hay indicador de cuál es su onda»):
        // pasos por el pasillo antes de llegar, su voz y golpes en la puerta mientras está, y la barra SEÑAL del walkie
        // (más la estática, que se limpia y sube de tono al acercarse a su frecuencia).
        AudioSource hallSrc, staticSrc;
        float locStepsFrom = -1f, nextHallSfx;
        public int LocutorCues { get; private set; }
        public float Signal => LocutorAtDoor && HasWalkie ? Mathf.Clamp01(1f - Mathf.Abs(Walkie - LocutorFreq) / SignalRange) : 0f;
        bool AnySignal => LocutorAtDoor;
        // Noche 7 (08-12): más margen y más fácil de sintonizar que en la 9.
        float SignalRange => Mode7 ? 450f : 250f;    // desde cuánto lejos la barra SEÑAL nota su onda
        float TuneTol => Mode7 ? 30f : 10f;          // cuánto puedes desviarte y que cuente
        float LocWarn => Mode7 ? 10f : 6f;           // pasos en el pasillo antes de llegar
        float LocClosedT => Mode7 ? 40f : LocClosed;
        float LocOpenT => Mode7 ? 14f : LocOpen;
        bool Tuned => HasWalkie && Mathf.Abs(Walkie - LocutorFreq) <= TuneTol;
        readonly LinternaCoro luz = new LinternaCoro();
        bool testLamp;            // pruebas: como si el ratón estuviera sobre el Coro
        bool sangAlta;
        const float CoroWindow = 12f, LocClosed = 25f, LocOpen = 13f;   // 29-12: 8 → 11, porque ahora tarda unos 2 s en llegar andando a la puerta; 11 → 13, por el tiempo que se lleva la linterna del Coro
        public int KilaPhase { get; private set; } = -1;   // fase que está desajustando (-1 = no está)
        float kilaNext, kilaSince;
        const float KilaStealAfter = 20f;
        GameObject[] kilaEyes;
        Vector3[] cabinets;

        string sub;
        float subUntil;
        string deathText;

        void Start()
        {
            walker = FindAnyObjectByType<FirstPersonWalker>();
            cam = walker != null ? walker.GetComponentInChildren<Camera>() : Camera.main;
            sfxSrc = StationFind.MakeSource(gameObject, 0f, false);
            chantSrc = StationFind.MakeSource(gameObject, 0f, true);
            chantSrc.clip = Night.Clip("loop/coro_gregoriano");
            Transform vf = StationFind.Find("N9_Vista_Fases");
            Transform room = StationFind.Find("Spawn_antena");
            eye = vf != null ? vf.position : (room != null ? room.position + Vector3.up * 1.5f : Vector3.zero);
            Vector3 P(string n, Vector3 fb) { Transform t = StationFind.Find(n); if (t == null) return fb; var r = t.GetComponent<Renderer>(); return r != null ? r.bounds.center : t.position; }
            fases = (P("N9_Fase_BAJA", eye + Vector3.back) + P("N9_Fase_MEDIA", eye + Vector3.back) + P("N9_Fase_ALTA", eye + Vector3.back)) / 3f;
            doorPos = room != null ? room.position : eye + Vector3.forward * 3f;
            doorNormal = StationFind.Flat(eye - doorPos).normalized;
            // 04-12 (fran: «la puerta en el marco de la puerta de la habitación»): se busca el hueco real de la sala.
            DoorwayFound = FindDoorway(room != null ? room.position : doorPos);
            doorSide = Vector3.Cross(Vector3.up, doorNormal);
            doorEye = doorPos + doorNormal * 1.6f + Vector3.up * 1.55f;
            // pasos y voz del Locutor salen del pasillo, al otro lado de la puerta
            var outside = new GameObject("antena_pasillo_audio");
            outside.transform.position = doorPos - doorNormal * 1.2f + Vector3.up * 1.4f;
            hallSrc = StationFind.MakeSource(outside, 1f, false);
            hallSrc.minDistance = 1.5f; hallSrc.maxDistance = 14f;
            staticSrc = StationFind.MakeSource(gameObject, 0f, true);
            staticSrc.clip = Night.Clip("loop/static"); staticSrc.volume = 0f;
            cabinets = new Vector3[4];
            for (int i = 0; i < 4; i++) cabinets[i] = P("tx_armario" + i, fases + Vector3.right * (i - 1.5f));
            for (int i = 0; i < 3; i++)
            {
                knobs[i] = StationFind.Find("tx_fase_" + Bands[i].ToLowerInvariant() + "_mando");
                needles[i] = StationFind.Find("tx_fase_" + Bands[i].ToLowerInvariant() + "_aguja");
                pivots[i] = StationFind.Find("N9_Aguja_" + Bands[i]);
                if (knobs[i] != null) knobBase[i] = knobs[i].position;
                if (needles[i] != null) { needleBasePos[i] = needles[i].position; needleBaseRot[i] = needles[i].rotation; }
                seed[i] = Random.value * 100f;
            }
            // La puerta (una hoja sencilla en el hueco: abierta = girada contra la pared).
            door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "antena_puerta";
            Destroy(door.GetComponent<Collider>());
            door.transform.localScale = new Vector3(doorWidth - 0.04f, 2.05f, 0.05f);
            Transform wood = StationFind.Find("ar_docdesk_top");
            if (wood != null) door.GetComponent<Renderer>().sharedMaterial = wood.GetComponent<Renderer>().sharedMaterial;
            PlaceDoor();
            Mode7 = IsMode7();
            if (Mode7)
            {
                BuildComputer(); var gk = new GameObject("n7_kilos"); gk.transform.position = pcScreen;
                PC = new TransmisorPC(() => HasWalkie ? Walkie : -9999f, Say, (id, v) => Sfx(id, v), gk, () => Hour);
                Say("Mikel: «Hay dos voces y una de ellas me quiere aquí dentro.»", 6f);
                StoryTalk.Voice(sfxSrc, "n7_mikel");
            }
            else
            {
                string echo = Night7Echo();
                if (echo.Length > 0) Say("Mikel:" + echo, 6f);
                talk = new StoryTalk(gameObject, "n9_charla", echo.Length > 0 ? 6f : 1f, Say, new[]
                    {
                        "R. (walkie): «Tienes su forma de quedarte callado.»",
                        "R. (walkie): «Hablaba mucho de un hermano pequeño. Decía que hacía trampas al escondite inglés.»",
                        "R. (walkie): «Mikel. Con ka. Lo escribía en todos los cuadernos.»",
                        "Mikel: «Tú sabías que la llamada era falsa.»",
                        "R. (walkie): «La reconocí en la segunda palabra. Cortaba siempre igual, un pelín tarde. Se lo había enseñado yo.»",
                        "R. (walkie): «Y me callé. Y tu madre estuvo diez años al lado del teléfono.»",
                    },
                    new StoryTalk.Option("«¿Y si mañana falla?»", "R. (walkie): «Entonces el nuevo locutor serás tú. Ya tiene tu voz. Solo le falta que te sientes.»"),
                    new StoryTalk.Option("«¿Y a ti qué te pasa si se apaga?»", "R. (walkie): «A mí no me pasa nada. Yo llevo ocho años fuera de antena.»"));
            }
            var args = System.Environment.GetCommandLineArgs();
            if ((System.Array.IndexOf(args, "-dfantena") >= 0 || System.Array.IndexOf(args, "-dfn7") >= 0) && walker != null)
            {
                var cc = walker.GetComponent<CharacterController>();
                cc.enabled = false; walker.transform.position = new Vector3(eye.x, eye.y - 1.4f, eye.z); cc.enabled = true;
            }
            int si = System.Array.IndexOf(args, "-dfshot");
            if (si >= 0 && si + 1 < args.Length) { shotDir = args[si + 1]; Application.logMessageReceived += OnLog; }
        }

        /// <summary>Lo que imprimiste en la noche 7 cambia lo que Mikel piensa al llegar (fran: «que cambie más cosas que solo el final»).</summary>
        public static string Night7Echo()
        {
            if (!Flow.Active) return "";
            if (Flow.HasFlag("n7_doc1_real")) return " «El plano que imprimí... la trampilla está bajo el Estudio A.»";
            if (Flow.HasFlag(N7NoCellarFlag)) return " «Según el informe de obra, aquí no hay sótano. Mejor. Una cosa menos.»";
            return "";
        }

        // Noche 9: charla con R. y el parte de Prieto pegado al transmisor (enseña de dónde sale PURGAR en la noche 10).
        StoryTalk talk;
        bool parteOpen;
        const string Parte = "Los aplausos del 1610 no paran ni quitando la corriente. He probado a devolverle la misma onda del revés y se calla un rato. " +
            "Luego vuelve por otro lado.\n\nSi algún día hay que apagarlo del todo, que alguien compruebe antes qué más cuelga de esta señal.\n\nJ. Prieto";
        static Rect ParteBtn => new Rect(GuiKit.Left + 24f, GuiKit.Top + 60f, 190f, 34f);
        static Rect PartePaper => new Rect(GuiKit.W / 2f - 290f, GuiKit.Top + 120f, 580f, 330f);

        public const string N7NoCellarFlag = "n7_sin_sotano";

        /// <summary>Noche 7: monitor y teclado sobre la mesa del micro (pared este), y la impresora al lado.</summary>
        void BuildComputer()
        {
            Transform mic = StationFind.Find("ant_micro_base");
            Vector3 c = new Vector3((eye.x + fases.x) * 0.5f, 0f, (eye.z + fases.z) * 0.5f);
            Vector3 basePos = mic != null ? mic.position : eye + Vector3.right * 1.5f + Vector3.down * 0.55f;
            Vector3 face = StationFind.Flat(c - basePos).normalized;           // hacia el centro de la sala
            Vector3 side = Vector3.Cross(Vector3.up, face);
            float top = basePos.y - 0.015f;
            Vector3 mon = new Vector3(basePos.x, top, basePos.z) - face * 0.05f + side * 0.45f;
            Material dark = null;
            Transform radio = StationFind.Find("ant_rack0");
            if (radio != null && radio.GetComponent<Renderer>() != null) dark = radio.GetComponent<Renderer>().sharedMaterial;
            GameObject Box(string n, Vector3 size, Vector3 pos, Material m)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                g.name = n; Destroy(g.GetComponent<Collider>());
                g.transform.localScale = size; g.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(face));
                if (m != null) g.GetComponent<Renderer>().sharedMaterial = m;
                return g;
            }
            Box("n7_monitor", new Vector3(0.44f, 0.36f, 0.4f), mon + Vector3.up * 0.2f, dark);
            var screen = Box("n7_pantalla", new Vector3(0.34f, 0.26f, 0.01f), mon + Vector3.up * 0.21f + face * 0.205f, null);
            var sm = new Material(screen.GetComponent<Renderer>().sharedMaterial);
            sm.color = new Color(0.12f, 0.25f, 0.5f);
            if (sm.HasProperty("_EmissiveColor")) { sm.EnableKeyword("_EMISSIVE_COLOR_MAP"); sm.SetColor("_EmissiveColor", new Color(0.3f, 0.55f, 1f) * 6f); }
            screen.GetComponent<Renderer>().material = sm;
            Box("n7_teclado", new Vector3(0.42f, 0.03f, 0.15f), mon + face * 0.33f + Vector3.up * 0.015f, dark);
            Box("n7_impresora", new Vector3(0.42f, 0.16f, 0.32f), mon - side * 0.9f + Vector3.up * 0.08f, dark);
            var glow = new GameObject("n7_pantalla_luz");
            glow.transform.position = mon + Vector3.up * 0.25f + face * 0.4f;
            Light gl = DFLight.Add(glow, LightType.Point, 0.25f);
            gl.color = new Color(0.55f, 0.72f, 1f); gl.range = 2.5f; gl.shadows = LightShadows.None;
            pcScreen = mon + Vector3.up * 0.21f + face * 0.2f;
            pcEye = pcScreen + face * 0.75f + Vector3.up * 0.18f;
        }

        void PlaceDoor()
        {
            // Cerrada: la hoja llena el marco. Abierta: girada 90° sobre la bisagra (jamba de un lado), hacia dentro de la sala.
            float h = door.transform.localScale.y;
            if (DoorClosed) door.transform.SetPositionAndRotation(doorPos + Vector3.up * h / 2f, Quaternion.LookRotation(doorNormal));
            else
            {
                Vector3 hinge = doorPos + doorSide * (doorWidth / 2f);
                door.transform.SetPositionAndRotation(hinge + doorNormal * (doorWidth / 2f) + Vector3.up * h / 2f - doorSide * 0.03f, Quaternion.LookRotation(doorSide));
            }
        }

        // ------------------------------------------------------------------ Hueco de la puerta
        Vector3 doorNormal, doorSide;   // normal: hacia dentro de la sala
        float doorWidth = 0.95f;
        public bool DoorwayFound { get; private set; }

        /// <summary>Busca el hueco de la puerta de la sala: rayos horizontales en 360° desde el centro; donde la distancia
        /// salta (se escapa por el hueco) y vuelve, las dos jambas. Se queda con el hueco de ancho de puerta más cercano a
        /// <paramref name="near"/> (el nodo de entrada del paseo).</summary>
        bool FindDoorway(Vector3 near)
        {
            // 29-12: en el mapa v3 los rayos tomaban por puerta el hueco entre la mesa y un armario, y los enemigos salían de un
            // rincón cerrado. La puerta de verdad lleva jambas «dlNN_0» y «dlNN_1»: se usa la pareja más cercana a la sala.
            var jambas = new Dictionary<string, Transform[]>();
            foreach (Transform t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                string n = t.name;
                if (n.Length < 5 || !n.StartsWith("dl") || !char.IsDigit(n[2]) || !(n.EndsWith("_0") || n.EndsWith("_1"))) continue;
                string k = n.Substring(0, n.Length - 2);
                if (!jambas.TryGetValue(k, out var par)) jambas[k] = par = new Transform[2];
                par[n[n.Length - 1] - '0'] = t;
            }
            float cerca = 3.5f;
            foreach (var par in jambas.Values)
            {
                if (par[0] == null || par[1] == null) continue;
                Renderer ra = par[0].GetComponent<Renderer>(), rb = par[1].GetComponent<Renderer>();
                if (ra == null || rb == null) continue;
                Vector3 a = StationFind.Flat(ra.bounds.center), b = StationFind.Flat(rb.bounds.center), m = (a + b) * 0.5f;
                float lejos = Vector3.Distance(m, StationFind.Flat(near)), ancho = Vector3.Distance(a, b);
                if (lejos >= cerca || ancho < 0.7f || ancho > 1.7f) continue;
                cerca = lejos;
                doorWidth = Mathf.Clamp(ancho - 0.03f, 0.8f, 1.6f);
                doorNormal = Vector3.Cross(Vector3.up, (b - a).normalized);
                if (Vector3.Dot(doorNormal, StationFind.Flat(near) - m) < 0f) doorNormal = -doorNormal;
                doorPos = new Vector3(m.x, near.y, m.z) - doorNormal * 0.05f;
            }
            if (cerca < 3.5f) { Debug.Log("[antena] puerta de la sala en " + doorPos.ToString("F2") + " ancho " + doorWidth.ToString("F2")); return true; }
            float floorY = Physics.Raycast(eye, Vector3.down, out RaycastHit fh, 4f, ~0, QueryTriggerInteraction.Ignore) ? fh.point.y : eye.y - 1.5f;
            Vector3 c = new Vector3((eye.x + fases.x) * 0.5f, 0f, (eye.z + fases.z) * 0.5f);
            const int N = 720;
            var d = new float[N]; var pts = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * 360f / N, 0f) * Vector3.forward;
                float best = 20f; Vector3 bp = c + dir * 20f;
                foreach (float hh in new[] { 0.5f, 1.2f, 1.8f })
                {
                    Vector3 o = new Vector3(c.x, floorY + hh, c.z);
                    if (Physics.Raycast(o, dir, out RaycastHit h, 20f, ~0, QueryTriggerInteraction.Ignore) && h.distance < best) { best = h.distance; bp = new Vector3(h.point.x, floorY, h.point.z); }
                }
                d[i] = best; pts[i] = bp;
            }
            float bestScore = float.MaxValue; bool found = false;
            for (int i = 0; i < N; i++)
            {
                int a = i, b = (i + 1) % N;
                if (d[b] - d[a] < 0.9f) continue;   // sube: jamba A en a
                for (int k = 2; k < N / 6; k++)
                {
                    int j = (i + k) % N, jp = (j + N - 1) % N;
                    if (d[jp] - d[j] < 0.9f) continue;   // baja: jamba B en j
                    Vector3 ja = pts[a], jb = pts[j];
                    float w = Vector3.Distance(ja, jb);
                    if (w < 0.7f || w > 2.4f) break;
                    Vector3 mid = (ja + jb) * 0.5f;
                    float score = Vector3.Distance(StationFind.Flat(mid), StationFind.Flat(near));
                    if (score < bestScore)
                    {
                        bestScore = score; found = true;
                        doorWidth = Mathf.Clamp(w, 0.8f, 1.6f);
                        Vector3 along = StationFind.Flat(jb - ja).normalized;
                        Vector3 n = Vector3.Cross(Vector3.up, along);
                        if (Vector3.Dot(n, StationFind.Flat(c - mid)) < 0f) n = -n;
                        doorNormal = n;
                        doorPos = mid - n * 0.05f;   // un poco metida en el marco
                    }
                    break;
                }
            }
            Debug.Log("[antena] hueco de la puerta " + (found ? "encontrado en " + doorPos.ToString("F2") + " ancho " + doorWidth.ToString("F2") : "NO encontrado (se usa Spawn_antena)"));
            return found;
        }


        void OnDestroy() { PC?.K.Suelta(); DFBrightness.ExtraEV = 0f; Application.logMessageReceived -= OnLog; }
        void Say(string s, float secs) { sub = s; subUntil = Time.time + secs; }
        void Sfx(string id, float v = 1f) { if (AmbienceController.IsKeyClick(id)) return; StationFind.PlayOneShot(sfxSrc, Night.Clip(id), v); }

        void Update()
        {
            if (PauseMenu.Paused) return;
            phaseT += Time.deltaTime;
            switch (phase)
            {
                case Phase.Walk:
                    if (walker != null && Vector3.Distance(StationFind.Flat(walker.transform.position), StationFind.Flat(eye)) < 2.2f) BeginEnter();
                    break;
                case Phase.Enter:
                    float k = Mathf.SmoothStep(0f, 1f, phaseT / 1.5f);
                    cam.transform.position = Vector3.Lerp(camFrom, eye, k);
                    cam.transform.rotation = Quaternion.Slerp(camFromRot, Quaternion.LookRotation(fases - eye), k);
                    if (phaseT > 1.6f)
                    {
                        phase = Phase.Static; phaseT = 0f; SetView(View.Transmisor);
                        coroNext = Time.time + Random.Range(45f, 60f) * TimerK;
                        kilaNext = Time.time + Random.Range(25f, 35f) * TimerK;
                        locNext = Time.time + (Mode7 ? Random.Range(45f, 60f) : Random.Range(20f, 30f) * TimerK); staticSrc.Play();
                    }
                    break;
                case Phase.Static: UpdateStatic(); UpdateShots(); break;
                case Phase.Dead:
                case Phase.Won:
                    if (phaseT > 2.5f && Input.GetMouseButtonDown(0))
                    {
                        if (phase == Phase.Won) { if (Flow.Active) Flow.NightWon(); else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
                        else if (Flow.Active) Flow.RetryNight(); else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    }
                    break;
            }
        }

        void BeginEnter()
        {
            phase = Phase.Enter; phaseT = 0f;
            walker.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            cam.transform.SetParent(null, true);
            cam.useOcclusionCulling = false;
            foreach (var fl in cam.GetComponentsInChildren<Light>(true)) fl.enabled = false;
            camFrom = cam.transform.position; camFromRot = cam.transform.rotation;
            var lg = new GameObject("antena_linterna");
            lamp = DFLight.Add(lg, LightType.Spot, 3f);
            lamp.spotAngle = 30f; lamp.innerSpotAngle = 14f; lamp.range = 13f; lamp.intensity *= 4.5f;
            lamp.color = new Color(1f, 0.92f, 0.78f);
            DFBrightness.ExtraEV = 0.9f;   // 04-12: menos oscuro (antes −0,4)
            // luz de la sala junto a la puerta (para ver quién está en el hueco), con parpadeo de vez en cuando
            var rl = new GameObject("antena_luz_puerta");
            rl.transform.position = doorPos + doorNormal * 1.3f + Vector3.up * 2.6f;
            Light pl = DFLight.Add(rl, LightType.Point, 2.4f);
            pl.range = 8f; pl.color = new Color(1f, 0.78f, 0.55f); pl.shadows = LightShadows.None;
            FlickerLight.AttachLight(rl, pl);
        }

        void SetView(View v)
        {
            if (CurrentView == View.Ordenador && v != View.Ordenador) PC?.K.Aparta();
            CurrentView = v;
            camPos = v == View.PuertaCerca ? doorEye : v == View.Ordenador ? pcEye : eye;
            Vector3 target = v == View.Transmisor ? fases : v == View.Ordenador ? pcScreen : doorPos + Vector3.up * 1.3f;
            camTarget = Quaternion.LookRotation(target - camPos);
            Sfx(v == View.PuertaCerca ? "sfx/pasos/tile_0" : "sfx/cam_" + Random.Range(0, 3), 0.35f);
        }

        float Drift(int i) => 0.15f + 0.7f * Mathf.PerlinNoise(seed[i], Time.time * (0.05f + 0.02f * i)) + kilaOffset[i];
        public float Needle(int i) => cut[i] ? -1f : Mathf.Clamp((Slider[i] - Drift(i)) * 2.5f, -1f, 1f);
        public bool Green(int i) => Mathf.Abs(Needle(i)) < 0.1f;

        void UpdateStatic()
        {
            if (PC != null && PC.K.Jugando) { if (!CodeNotebook.IsOpen) PC.K.VistaFija(Input.GetMouseButtonDown(0), Input.GetMouseButton(0)); return; }      // la noche está parada
            float dt = Time.deltaTime;
            clock += dt;
            cam.transform.position = Vector3.Lerp(cam.transform.position, camPos, dt * 6f);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, camTarget, dt * 8f);
            Ray ray = shotDir != null ? new Ray(cam.transform.position, camTarget * Vector3.forward) : cam.ScreenPointToRay(Input.mousePosition);
            Vector3 from = cam.transform.position - cam.transform.right * 0.15f - Vector3.up * 0.1f;
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(SalaControlNight.LampHit(ray, 30f) - from));

            ReadInput(ray);
            if (PC != null) { PC.Tick(dt); PC.K.Tick(dt, CurrentView != View.Ordenador || CodeNotebook.IsOpen); }
            if (talk != null && shotDir == null) talk.Tick(dt, LocutorAtDoor || CoroAtDoor || KilaPhase >= 0 || !HasWalkie);

            // Calibración y mandos 3D.
            bool all = Green(0) && Green(1) && Green(2);
            greenFor = all ? greenFor + dt : 0f;
            if (greenFor >= 3f)
            {
                greenFor = 0f; Calibrations++;
                for (int i = 0; i < 3; i++) seed[i] = Random.value * 100f;
                Sfx("sfx/acierto", 0.5f);
                Say(Calibrations >= CalibrationsNeeded ? "(Las tres fases en verde. El transmisor zumba limpio.)" : "(Fases en verde. Las agujas vuelven a irse.)", 4f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (knobs[i] != null) knobs[i].position = new Vector3(knobBase[i].x, Mathf.Lerp(1.07f, 1.43f, Slider[i]) + (knobBase[i].y - 1.25f), knobBase[i].z);
                if (needles[i] != null && pivots[i] != null)
                {
                    needles[i].SetPositionAndRotation(needleBasePos[i], needleBaseRot[i]);
                    needles[i].RotateAround(pivots[i].position, (eye - pivots[i].position).normalized, -Needle(i) * 50f);
                }
            }

            // Kila: entra riendo, corre a un armario y desajusta una fase. Si se la deja, roba el walkie.
            if (KilaPhase < 0 && Time.time >= kilaNext) KilaArrives();
            if (KilaPhase >= 0)
            {
                kilaOffset[KilaPhase] = Mathf.MoveTowards(kilaOffset[KilaPhase], 0.35f, dt * 0.05f);
                if (HasWalkie && Time.time - kilaSince > KilaStealAfter) StealWalkie();
            }
            PlaceKilaEyes();

            TickCanto();
            // El Coro en la puerta.
            if (!CoroAtDoor && Time.time >= coroNext) CoroArrives();
            bool facingDoor = CurrentView == View.Puerta || CurrentView == View.PuertaCerca;
            if (CoroAtDoor && luz.Tick(facingDoor && (shotDir != null ? testLamp : LinternaCoro.Aimed(ray, coro, doorPos - doorNormal * 0.3f)), dt, chantSrc)) CoroLeaves();
            if (CoroAtDoor && Time.time - coroSince > CoroWindow) Die("EL CORO TE HA ENCONTRADO");

            // El Locutor: se le echa con su frecuencia en el walkie.
            // Aviso: 6 s antes (10 en la noche 7), pasos por el pasillo que se acercan.
            if (!LocutorAtDoor && Time.time >= locNext - LocWarn && Time.time < locNext && Time.time >= nextHallSfx)
            {
                if (locStepsFrom < 0f) { locStepsFrom = Time.time; LocutorCues++; Say("(Pasos en el pasillo. Lentos. Zapatos de suela dura.)", 3f); }
                float k = Mathf.InverseLerp(locNext - LocWarn, locNext, Time.time);
                StationFind.PlayOneShot(hallSrc, Night.Clip("sfx/step_A_" + Random.Range(0, 3)), Mathf.Lerp(0.35f, 1f, k));
                nextHallSfx = Time.time + 0.62f;
            }
            if (!LocutorAtDoor && Time.time >= locNext) LocutorArrives();
            if (LocutorAtDoor && Time.time >= nextHallSfx)
            {   // mientras está: golpes en la puerta (cerrada) o su voz por el hueco (abierta), cada pocos segundos
                if (DoorClosed) StationFind.PlayOneShot(hallSrc, Night.Clip("sfx/knock_" + Random.Range(0, 2)), 0.9f);
                else StationFind.PlayOneShot(hallSrc, Night.Clip(Random.value < 0.5f ? "voice/w_locutor_default" : "sfx/feedback"), 0.6f);
                LocutorCues++;
                nextHallSfx = Time.time + Random.Range(4f, 6.5f);
            }
            float sig = Signal;
            staticSrc.volume = (LocutorAtDoor && HasWalkie ? Mathf.Lerp(0.1f, 0.5f, sig) : 0.04f) * GameSettings.Master;
            staticSrc.pitch = LocutorAtDoor ? Mathf.Lerp(0.7f, 1.25f, sig) : 1f;
            if (LocutorAtDoor)
            {
                locHeld = Tuned ? locHeld + dt : 0f;
                if (locHeld >= 1.5f) LocutorLeaves();
                else if (Time.time - locSince > (DoorClosed ? LocClosedT : LocOpenT)) Die("EL LOCUTOR TE HA SACADO AL AIRE");
            }

            if (clock >= 6f * HourSecs && phase == Phase.Static) Win();
        }

        void KilaArrives()
        {
            KilaPhase = Random.Range(0, 3); kilaSince = Time.time;
            Sfx("voice/w_mascota_default", 0.6f);
            Say("(Una risa de niña cruza la sala. Algo pequeño se mete entre los armarios del transmisor.)", 4f);
        }

        void KilaLeaves()
        {
            KilaPhase = -1;
            kilaNext = Time.time + Random.Range(30f, 45f) * (Hour >= 4f ? 0.7f : 1f) * TimerK;
            Say("(Un chasquido en el armario. La risa se aleja por la puerta.)", 3f);
        }

        void StealWalkie()
        {
            HasWalkie = false;
            hiddenWalkie = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hiddenWalkie.name = "walkie_escondido";
            hiddenWalkie.transform.localScale = new Vector3(0.07f, 0.2f, 0.05f);
            Vector3 c = cabinets[Random.Range(0, cabinets.Length)];
            Vector3 toEye = StationFind.Flat(eye - c).normalized, side = Vector3.Cross(Vector3.up, toEye);
            hiddenWalkie.transform.position = new Vector3(c.x, 0.12f, c.z) + toEye * 0.55f + side * Random.Range(-0.5f, 0.5f);
            Transform radio = StationFind.Find("radio_body");
            if (radio != null) hiddenWalkie.GetComponent<Renderer>().sharedMaterial = radio.GetComponent<Renderer>().sharedMaterial;
            Sfx("voice/w_mascota_control", 0.8f);
            Say("(¡El walkie! Una risa... y unos pasitos que se esconden por la sala.)", 4f);
            KilaLeaves();
        }

        /// <summary>Clic en el walkie escondido: se recupera.</summary>
        void FindWalkie()
        {
            HasWalkie = true;
            if (hiddenWalkie != null) Destroy(hiddenWalkie);
            Sfx("sfx/click_3", 0.6f);
            Say("(Lo tienes. Estaba tirado entre los cables.)", 3f);
        }

        bool kilaEyesOn; int kilaCab; Vector3 kilaEyesNow;
        void PlaceKilaEyes()
        {
            if (kilaEyes == null)
            {
                kilaEyes = new GameObject[2];
                Transform bulb = StationFind.Find("ar_bulb_main");
                for (int i = 0; i < 2; i++)
                {
                    var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Destroy(e.GetComponent<Collider>());
                    e.transform.localScale = Vector3.one * 0.03f;
                    if (bulb != null) e.GetComponent<Renderer>().sharedMaterial = bulb.GetComponent<Renderer>().sharedMaterial;
                    kilaEyes[i] = e;
                }
            }
            // 29-12: entra corriendo desde la puerta hasta el armario y se va corriendo por donde ha venido
            bool on = KilaPhase >= 0;
            if (on) kilaCab = KilaPhase;
            if (on && !kilaEyesOn) { kilaEyesNow = doorPos - doorNormal * 0.8f + Vector3.up * 0.7f; kilaEyesOn = true; }
            if (!on && kilaEyesOn && (kilaEyesNow - (doorPos - doorNormal * 0.8f + Vector3.up * 0.7f)).sqrMagnitude < 0.02f) kilaEyesOn = false;
            foreach (var e in kilaEyes) e.SetActive(kilaEyesOn);
            if (!kilaEyesOn) return;
            Vector3 c = cabinets[Mathf.Clamp(kilaCab + (kilaCab >= 1 ? 1 : 0), 0, cabinets.Length - 1)];
            Vector3 toEye = StationFind.Flat(eye - c).normalized, side = Vector3.Cross(Vector3.up, toEye);
            Vector3 p = new Vector3(c.x, 0.7f, c.z) + toEye * 0.5f + side * 0.45f;
            Vector3 goal = on ? p : doorPos - doorNormal * 0.8f + Vector3.up * 0.7f;
            kilaEyesNow = Vector3.MoveTowards(kilaEyesNow, goal, Time.deltaTime * (on ? 3.2f : 4.2f));
            Vector3 hop = Vector3.up * ((kilaEyesNow - goal).sqrMagnitude > 0.01f ? 0.07f * Mathf.Abs(Mathf.Sin(Time.time * 11f)) : 0f);
            for (int i = 0; i < 2; i++) kilaEyes[i].transform.position = kilaEyesNow + hop + side * (i == 0 ? -0.05f : 0.05f);
        }

        void CoroArrives()
        {
            CoroAtDoor = true; coroSince = Time.time;
            if (DoorClosed)
            {
                DoorClosed = false; brokenUntil = Time.time + 40f; PlaceDoor();
                Sfx("sfx/bang_0", 1f);
                Say("(¡La puerta revienta contra la pared! Tres voces en el hueco.)", 4f);
            }
            else Say("(Tres voces en la puerta. Vienen a por el generador... y a por ti.)", 4f);
            if (ArchivoNight.CoroPrefab != null && coro == null)
                coro = ArchivoNight.Spawn(ArchivoNight.CoroPrefab, doorPos - doorNormal * 0.3f, Quaternion.LookRotation(doorNormal));
            CoroCamino.Llegar(coro, eye);
            chantSrc.volume = 0.5f * GameSettings.Music; chantSrc.Play();
        }

        void LocutorArrives()
        {
            LocutorAtDoor = true; locSince = Time.time; locHeld = 0f; locStepsFrom = -1f;
            LocutorFreq = Mode7 ? 650f + Random.Range(0, 18) * 50f : 600f + Random.Range(0, 95) * 10f;   // noche 7: 650..1500, de 50 en 50
            StationFind.PlayOneShot(hallSrc, Night.Clip("voice/w_locutor_default"), 0.9f);
            nextHallSfx = Time.time + 3f; LocutorCues++;
            Vector3 p = doorPos - doorNormal * 0.55f;   // en el hueco, al otro lado del marco
            if (ArchivoNight.LocutorPrefab != null && locutor == null)
                locutor = ArchivoNight.Spawn(ArchivoNight.LocutorPrefab, p, Quaternion.LookRotation(StationFind.Flat(eye - p)));
            if (DoorClosed) { if (locutor != null) locutor.SetActive(false); } else Marcha.Llegar(locutor, eye);
            Say("Locutor: «¡Última semana, querido público! No se me levante nadie.»", 4f);
        }

        void LocutorLeaves()
        {
            LocutorAtDoor = false;
            if (DoorClosed) { if (locutor != null) locutor.SetActive(false); } else Marcha.Irse(locutor, eye);
            locNext = Time.time + (Mode7 ? Random.Range(45f, 60f) * (Hour >= 4f ? 0.8f : 1f) : Random.Range(25f, 40f) * (Hour >= 4f ? 0.7f : 1f) * TimerK);
            Sfx("sfx/feedback", 0.5f);
            Say("(El walkie le devuelve su propia voz. «Qué mala acústica...» Se va.)", 3f);
        }

        void CoroLeaves()
        {
            float eff = luz.Eff;
            CoroAtDoor = false;
            CoroCamino.Irse(coro, eye);
            chantSrc.Stop();
            AmbienceController.PlayOneShot("coro_canto", 0.6f, 0.7f);
            coroNext = Time.time + Random.Range(30f, 45f) * (0.45f + eff / 0.6f) * (Hour >= 4f ? 0.7f : 1f) * TimerK;
            Say(eff < 0.3f ? "(Cada vez les cuesta más apartarse de la luz.)" : Mode7 ? "(Las tres voces se alejan por el pasillo.)" : "(Las tres voces se alejan hacia el generador.)", 3f);
        }

        // ------------------------------------------------------------------ El número, de fondo (31-12-2026, fran)
        // El Coro ya no lo dice al echarlo de la puerta. Si en la noche 2 (para la 7) o en la 5 (para la 9) se deshizo su sombra
        // (SombraCoro), se le oye cantarlo a lo lejos, sin aparecer, dos veces en la noche y con un rato sin sustos para apuntarlo.
        int cantos; AudioSource lejosSrc, lejosCoro; float lejosHasta;
        static readonly float[] HoraCanto = { 1.5f, 3.3f };
        bool HaySombra => SombraCoro.Encontrada(Mode7 ? "coro_sombra_baja" : "coro_sombra_alta");

        void TickCanto()
        {
            if (lejosCoro != null)
            {
                float vol = (Time.time < lejosHasta ? 0.2f : 0f) * GameSettings.Music;
                lejosCoro.volume = Mathf.MoveTowards(lejosCoro.volume, vol, Time.deltaTime * 0.12f);
                if (lejosCoro.volume <= 0f && Time.time > lejosHasta && lejosCoro.isPlaying) lejosCoro.Stop();
            }
            if (cantos >= HoraCanto.Length || Hour < HoraCanto[cantos] || !HaySombra) return;
            if (CoroAtDoor || LocutorAtDoor || locStepsFrom >= 0f || KilaPhase >= 0 || Time.time < subUntil) return;
            if (PC != null && (PC.State == TransmisorPC.Call.Ringing || PC.State == TransmisorPC.Call.Talking)) return;
            cantos++;
            float libre = Time.time + 13f;   // nadie llega mientras canta
            coroNext = Mathf.Max(coroNext, libre); locNext = Mathf.Max(locNext, libre + LocWarn); kilaNext = Mathf.Max(kilaNext, libre);
            if (lejosSrc == null)
            {
                var g = new GameObject("coro_lejos"); g.transform.SetParent(transform, false); g.transform.position = doorPos - doorNormal * 6f + Vector3.up * 1.5f;
                lejosSrc = StationFind.MakeSource(g, 0f, false); lejosSrc.spatialBlend = 0.6f; lejosSrc.minDistance = 7f; lejosSrc.maxDistance = 40f;
                lejosCoro = StationFind.MakeSource(g, 0f, true); lejosCoro.spatialBlend = 0.6f; lejosCoro.minDistance = 7f; lejosCoro.maxDistance = 40f; lejosCoro.clip = Night.Clip("loop/coro_gregoriano");
                g.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2600f;
                g.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Hallway;
            }
            lejosHasta = Time.time + 11f; lejosCoro.volume = 0.02f; lejosCoro.Play();
            StoryTalk.Voice(lejosSrc, Mode7 ? "coro_612" : "coro_1404");
            if (Mode7) { sangBaja = true; Say("Alonso (lejos, voz grave): «Esta me la sé yo. Seis… uno… dos. ¿He estado bien?»", 9f); }
            else { sangAlta = true; Say("Cubero (lejos, voz aguda): «Prevenidos. Uno… cuatro… cero… cuatro. Hemos terminado. Luz de sala, por favor.»" + (Flow.Active && Flow.HasFlag("n7_doc2_real") ? " (Los tres tonos del registro que imprimiste.)" : ""), 9f); }
        }

        /// <summary>Solo pruebas: sin la sombra no canta; con ella canta de fondo, sin que se le vea.</summary>
        System.Collections.IEnumerator PruebaCanto(string cual, System.Func<bool> canto)
        {
            float reloj = clock; subUntil = 0f; if (PC != null) for (float t = Time.time; PC.State == TransmisorPC.Call.Talking && Time.time - t < 1f;) { PC.HangUp(); yield return null; }
            coroNext = locNext = kilaNext = Time.time + 60f; clock = 1.6f * HourSecs;
            SombraCoro.Fuerza = false; yield return new WaitForSeconds(1.2f);
            Check("sin haber deshecho la sombra, " + cual + " no suena", !canto());
            SombraCoro.Fuerza = true; coroNext = Time.time + 1f; subUntil = 0f; yield return new WaitForSeconds(4f);
            Check("con la sombra deshecha, " + cual + " suena de fondo", canto() && lejosSrc != null && lejosSrc.isPlaying);
            Check("y al Coro no se le ve ni llega mientras canta", !CoroAtDoor && (coro == null || !coro.activeInHierarchy || Marcha.On(coro) == null || !Marcha.On(coro).enabled || !CoroCamino.SeVe(new CoroCamino.Ojo { pos = eye }, Marcha.On(coro).Now)));
            clock = reloj; SombraCoro.Fuerza = null; coroNext = locNext = kilaNext = Time.time + 60f;
        }

        /// <summary>Clic en la puerta (estando cerca): cerrar / abrir (rota no cierra).</summary>
        void ToggleDoor()
        {
            if (DoorBroken) { Say("(La puerta cuelga de una bisagra. No cierra.)", 2f); return; }
            DoorClosed = !DoorClosed;
            PlaceDoor();
            // al abrir ya está ahí: da el último paso hacia el hueco
            if (locutor != null) { if (LocutorAtDoor && !DoorClosed) Marcha.LlegarDesde(locutor, locutor.transform.position - doorNormal * 0.7f); else locutor.SetActive(false); }
            Sfx(DoorClosed ? "sfx/door_close" : "sfx/door_open", 0.7f);
        }

        /// <summary>Interruptor de la fase i: la corta un momento (echa a Kila si está en ella; la fase pierde lo avanzado).</summary>
        void CutPhase(int i)
        {
            cut[i] = true; greenFor = 0f;
            Slider[i] = Mathf.Clamp01(Slider[i] + (Random.value < 0.5f ? -0.3f : 0.3f));
            Sfx("sfx/fase_corta", 0.6f);
            Invoke(nameof(Restore), 0.8f);
            if (KilaPhase == i) { kilaOffset[i] = 0f; KilaLeaves(); }
        }

        void Restore() { for (int i = 0; i < 3; i++) cut[i] = false; Sfx("sfx/fase_vuelve", 0.4f); }

        void Die(string text)
        {
            if (phase == Phase.Dead) return;
            phase = Phase.Dead; phaseT = 0f; deathText = text; PC?.K.Callar(); Cursor.visible = true;
            chantSrc.Stop(); staticSrc.Stop();
            Susto.Sonar(Night.Clip(text.Contains("CORO") ? "sfx/stinger_coro" : "sfx/stinger_locutor"));
        }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f; PC?.K.Callar(); Cursor.visible = true;
            chantSrc.Stop();
            Sfx("sfx/chime", 0.8f);
            if (Flow.Active && !AutoShot.Active && Mode7)
            {
                if (sangBaja) Flow.SetFlag("coro_baja");
                for (int k = 0; k < 3; k++)
                    if (PC.Printed(k)) Flow.SetFlag("n7_doc" + k + (PC.PrintedReal(k) ? "_real" : "_falso"));
                if (PC.Printed(1) && !PC.PrintedReal(1)) Flow.SetFlag(N7NoCellarFlag);
            }
            else if (Flow.Active && !AutoShot.Active)
            {
                Flow.SetFlag(Calibrations >= CalibrationsNeeded ? CalibratedFlag : DeadFrequencyBoss.UncalibratedFlag);
                if (sangAlta) Flow.SetFlag("coro_alta");
            }
        }

        // ------------------------------------------------------------------ Mandos (solo ratón)
        Rect TabRect(int i) => new Rect(GuiKit.W / 2f - (Mode7 ? 273f : 182f) + i * 182f + 2f, GuiKit.Top + 34f, 178f, 26f);
        int Tabs => Mode7 ? 3 : 2;
        static readonly string[] TabNames = { "TRANSMISOR", "PUERTA", "ORDENADOR" };
        static readonly View[] TabViews = { View.Transmisor, View.Puerta, View.Ordenador };
        static Rect SliderRect(int i) => new Rect(GuiKit.W / 2f - 210f + i * 150f, GuiKit.Bottom - 300f, 120f, 200f);
        static Rect SwitchRect(int i) => new Rect(GuiKit.W / 2f - 210f + i * 150f + 30f, GuiKit.Bottom - 62f, 60f, 26f);
        static Rect WalkieRect => new Rect(GuiKit.Right - 270f, GuiKit.Bottom - 132f, 246f, 108f);
        static Rect DialDown => new Rect(WalkieRect.x + 10f, WalkieRect.y + 68f, 108f, 32f);
        static Rect DialUp => new Rect(WalkieRect.x + 128f, WalkieRect.y + 68f, 108f, 32f);
        static Rect BackZone => new Rect(GuiKit.Left, GuiKit.Bottom - 40f, GuiKit.W, 40f);

        void ReadInput(Ray ray)
        {
            if (shotDir != null || CodeNotebook.IsOpen) { if (shotDir != null && CurrentView == View.Ordenador) PC.K.Enciende(); else if (PC != null) Cursor.visible = true; return; }
            Vector2 m = GuiKit.Mouse;
            bool down = Input.GetMouseButtonDown(0), held = Input.GetMouseButton(0);
            if (down && PC != null && PC.ClickPanel(m)) return;   // llamada de R. / hoja impresa
            if (down && parteOpen) { parteOpen = false; Sfx("sfx/click_1", 0.4f); return; }
            if (down && talk != null && talk.Click(m)) return;
            if (down && !Mode7 && CurrentView == View.Transmisor && ParteBtn.Contains(m)) { parteOpen = true; Sfx("sfx/click_0", 0.4f); return; }
            // Volver atrás: ratón en el borde de abajo estando junto a la puerta.
            if (CurrentView == View.PuertaCerca && BackZone.Contains(m) && !WalkieRect.Contains(m)) { SetView(View.Puerta); return; }
            if (HasWalkie)
            {
                if (held && DialDown.Contains(m)) Walkie = Mathf.Max(600f, Walkie - 120f * Time.deltaTime);
                if (held && DialUp.Contains(m)) Walkie = Mathf.Min(1600f, Walkie + 120f * Time.deltaTime);
                float w = Input.mouseScrollDelta.y;
                if (Mathf.Abs(w) > 0.01f && CurrentView != View.Transmisor) Walkie = Mathf.Clamp(Mathf.Round((Walkie + w * 10f) / 10f) * 10f, 600f, 1600f);
            }
            if (CurrentView == View.Ordenador) PC.K.VistaFija(down && PC.Paper == null, held);
            if (down)
            {
                for (int i = 0; i < Tabs; i++) if (TabRect(i).Contains(m)) { SetView(TabViews[i]); return; }
                if (CurrentView == View.Transmisor)
                {
                    for (int i = 0; i < 3; i++) if (SwitchRect(i).Contains(m)) { CutPhase(i); return; }
                    for (int i = 0; i < 3; i++) if (SliderRect(i).Contains(m)) dragging = i;
                    if (!HasWalkie && hiddenWalkie != null && ClickedObject(ray, hiddenWalkie, 0.25f)) { FindWalkie(); return; }
                }
                else if (CurrentView == View.Puerta && !WalkieRect.Contains(m)) { SetView(View.PuertaCerca); return; }
                else if (CurrentView == View.PuertaCerca && !WalkieRect.Contains(m) && ClickedObject(ray, door, 0.6f)) { ToggleDoor(); return; }
            }
            if (!held) dragging = -1;
            if (dragging >= 0) { Rect r = SliderRect(dragging); Slider[dragging] = Mathf.Clamp01((r.yMax - 20f - m.y) / (r.height - 40f)); }
        }

        static bool ClickedObject(Ray ray, GameObject go, float radius)
        {
            var r = go.GetComponent<Renderer>();
            Vector3 c = r != null ? r.bounds.center : go.transform.position;
            return Vector3.Cross(ray.direction, c - ray.origin).magnitude < radius && Vector3.Dot(ray.direction, c - ray.origin) > 0f;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            Color ink = GuiKit.Ink, dim = GuiKit.Hex("#8f8a76"), red = GuiKit.Hex("#d24030"), green = GuiKit.Hex("#8cf0a0");
            float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phaseT)));
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT, Mode7 ? "noche7" : "noche9");   // 04-12: pantalla de muerte
                else GuiKit.Text("6 AM", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phaseT > 2.5f) GuiKit.Text("Haz clic para " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (phase == Phase.Walk) Objetivo.Pintar("Ve a la sala del transmisor");
            bool enPc = phase == Phase.Static && CurrentView == View.Ordenador && PC != null; if (enPc && PC.K.PintaFija()) return;
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub))
            {
                float sy = enPc ? GuiKit.Bottom - 56f : GuiKit.Bottom - 340f, sx = enPc ? Kilos.Hueco.center.x : cx, sw = enPc ? 800f : 840f;   // en el ordenador, abajo y centrado en su pantalla
                if (enPc) GuiKit.Fill(new Rect(sx - 410f, sy - 24f, 820f, 16f + GuiKit.WrappedHeight(sub, sw, 20)), new Color(0f, 0f, 0f, 0.75f));
                GuiKit.Wrapped(sub, sx - sw / 2f, sy, sw, 20, ink, 1f, 1);
            }
            if (phase != Phase.Static) return;
            int h = Mathf.FloorToInt(Hour);
            GuiKit.Text((h == 0 ? 12 : h) + " AM", GuiKit.Right - 36f, GuiKit.Top + 64f, 44, GuiKit.Hex("#e9e6d6"), 2, true);
            string title = CurrentView == View.Transmisor ? "TRANSMISOR" : CurrentView == View.Ordenador ? "ORDENADOR" : "PUERTA";
            GuiKit.Text(title, cx, GuiKit.Top + 22f, 22, ink, 1, true);
            for (int i = 0; i < Tabs; i++)
            {
                bool on = TabViews[i] == CurrentView || (i == 1 && CurrentView == View.PuertaCerca);
                GuiKit.MinimalButton(TabRect(i), TabNames[i], 13, on || TabRect(i).Contains(GuiKit.Mouse));
            }
            if (!Mode7) for (int i = 0; i < CalibrationsNeeded; i++)
                GuiKit.Fill(new Rect(GuiKit.Left + 24f + i * 20f, GuiKit.Top + 30f, 14f, 14f), i < Calibrations ? green : new Color(1f, 1f, 1f, 0.15f));
            // Walkie: frecuencia y botones ◀ ▶ (mantener pulsado; la rueda afina de 10 en 10 mirando a la puerta).
            GuiKit.DialogBox(WalkieRect);
            if (HasWalkie)
            {
                GuiKit.Text("WALKIE", WalkieRect.x + 12f, WalkieRect.y + 20f, 12, dim, 0, true, false);
                GuiKit.Text(Walkie.ToString("0") + " kHz", WalkieRect.center.x + 30f, WalkieRect.y + 24f, 22, ink, 1, true, false);
                // barra SEÑAL: lo cerca que estás de la frecuencia del Locutor (solo cuando está en la puerta)
                var bar = new Rect(WalkieRect.x + 12f, WalkieRect.y + 36f, WalkieRect.width - 24f, 22f);
                GuiKit.Fill(bar, new Color(0f, 0f, 0f, 0.6f));
                float s = Signal;
                bool onIt = LocutorAtDoor && Tuned;
                GuiKit.Fill(new Rect(bar.x + 2f, bar.y + 2f, (bar.width - 4f) * s, bar.height - 4f), onIt ? green : Color.Lerp(red, GuiKit.Hex("#e8c860"), s));
                GuiKit.Text(AnySignal ? (onIt ? "¡SU VOZ!" : "SEÑAL") : "SIN SEÑAL", bar.center.x, bar.center.y + 5f, 12, AnySignal ? Color.black : dim, 1, true, false);
                if (LocutorAtDoor && locHeld > 0f) GuiKit.Fill(new Rect(bar.x, bar.yMax, bar.width * Mathf.Clamp01(locHeld / 1.5f), 3f), green);
                GuiKit.MinimalButton(DialDown, "◀", 16, DialDown.Contains(GuiKit.Mouse) && Input.GetMouseButton(0));
                GuiKit.MinimalButton(DialUp, "▶", 16, DialUp.Contains(GuiKit.Mouse) && Input.GetMouseButton(0));
            }
            else GuiKit.Text("SIN WALKIE", WalkieRect.center.x, WalkieRect.center.y + 6f, 16, dim, 1, true, false);
            if (CurrentView == View.PuertaCerca) GuiKit.Fill(new Rect(GuiKit.Left, GuiKit.Bottom - 6f, GuiKit.W, 6f), new Color(ink.r, ink.g, ink.b, 0.15f));
            if (PC != null) PC.DrawPanel();
            if (talk != null) talk.Draw();
            if (CurrentView != View.Transmisor) return;
            if (!Mode7) GuiKit.MinimalButton(ParteBtn, "PARTE TÉCNICO, 1983", 13, ParteBtn.Contains(GuiKit.Mouse));
            for (int i = 0; i < 3; i++)
            {
                Rect r = SliderRect(i);
                GuiKit.DialogBox(r);
                var dial = new Rect(r.x + 10f, r.y + 8f, r.width - 20f, 46f);
                GuiKit.Fill(dial, GuiKit.Hex("#d2c6a2"));
                GuiKit.Fill(new Rect(dial.center.x - dial.width * 0.05f, dial.y, dial.width * 0.1f, dial.height), new Color(0.3f, 0.6f, 0.3f, 0.6f));
                float nx = dial.center.x + Needle(i) * dial.width * 0.45f;
                GuiKit.Fill(new Rect(nx - 1f, dial.y + 4f, 2f, dial.height - 8f), Green(i) ? GuiKit.Hex("#1a5a24") : GuiKit.Hex("#7a1010"));
                var track = new Rect(r.center.x - 3f, r.y + 70f, 6f, r.height - 90f);
                GuiKit.Fill(track, new Color(1f, 1f, 1f, 0.2f));
                float ky = r.yMax - 20f - Slider[i] * (r.height - 40f);
                GuiKit.Fill(new Rect(r.center.x - 22f, Mathf.Clamp(ky, track.y, track.yMax) - 6f, 44f, 12f), ink);
                GuiKit.Text(Bands[i], r.center.x, r.yMax + 18f, 13, dim, 1, true);
                GuiKit.MinimalButton(SwitchRect(i), cut[i] ? "OFF" : "ON", 12, SwitchRect(i).Contains(GuiKit.Mouse));
            }
            if (parteOpen)
            {
                Rect p = PartePaper;
                GuiKit.Fill(p, GuiKit.Hex("#d2c6a2"));
                GuiKit.Text("PARTE TÉCNICO · 1983", p.center.x, p.y + 44f, 22, GuiKit.Hex("#1a1510"), 1, true, false);
                GuiKit.Wrapped(Parte, p.x + 36f, p.y + 90f, p.width - 72f, 18, GuiKit.Hex("#221c12"));
            }
        }

        // ------------------------------------------------------------------ Pruebas (-dfantena -dfshot <dir>)
        string shotDir;
        int shotN;
        float shotAt;
        readonly System.Text.StringBuilder report = new System.Text.StringBuilder();
        int pass, fail;
        static readonly List<string> logErrors = new List<string>();
        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) logErrors.Add(type + ": " + msg + "\n" + stack);
        }
        void Check(string name, bool ok) { if (ok) pass++; else fail++; report.AppendLine((ok ? "PASS  " : "FAIL  ") + name); }

        void UpdateShots()
        {
            View[] vs = Mode7 ? new[] { View.Transmisor, View.Puerta, View.PuertaCerca, View.Ordenador } : new[] { View.Transmisor, View.Puerta, View.PuertaCerca };
            int n = vs.Length * 2;
            if (shotDir == null || Time.time < shotAt || shotN > n) return;
            coroNext = Mathf.Max(coroNext, Time.time + 5f);
            kilaNext = Mathf.Max(kilaNext, Time.time + 5f);
            locNext = Mathf.Max(locNext, Time.time + 8f);
            if (shotN < n)
            {
                if (shotN % 2 == 0) { SetView(vs[shotN / 2]); shotAt = Time.time + 2f; }
                else { DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, (Mode7 ? "n7_" : "antena_") + (shotN / 2) + ".png")); shotAt = Time.time + 0.3f; }
                shotN++;
                return;
            }
            if (shotN == n) { shotN++; StartCoroutine(Mode7 ? Checks7() : Checks()); }
        }

        void Shot(string name) => DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, name + ".png"));

        /// <summary>Pruebas de la noche 7 (-dfn7 -dfshot): llamadas de R. (falso y verdadero), preguntas, ordenador, contraseñas,
        /// rompecabezas, impresión, documento falso, señal perdida, el Coro canta BAJA y victoria.</summary>
        System.Collections.IEnumerator WaitCall()
        {
            for (float t0 = Time.time; PC.State == TransmisorPC.Call.Ringing && Time.time - t0 < 8f; ) yield return null;
        }

        System.Collections.IEnumerator Checks7()
        {
            coroNext = kilaNext = locNext = Time.time + 999f;
            Check("noche 7: ordenador y llamadas de R. en la sala del transmisor", PC != null && Mode7);
            Check("la puerta está en el hueco real de la sala", DoorwayFound);
            SetView(View.Ordenador);
            yield return new WaitForSeconds(1.2f);
            // 1) Llamada FALSA: tres pitidos y suena sola (sin tocar el walkie); se le pregunta y se le cuelga.
            Walkie = 1500f;
            PC.DebugRing(true); yield return null;
            Check("llega una llamada de «R.» al walkie (pita)", PC.State == TransmisorPC.Call.Ringing && PC.Beeps == 1);
            float tRing = Time.time;
            while (PC.State == TransmisorPC.Call.Ringing && PC.Beeps < 3 && Time.time - tRing < 8f) yield return null;
            Check("con 2 pitidos aún no habla", PC.State == TransmisorPC.Call.Ringing);
            yield return WaitCall();
            float tCall = Time.time - tRing;
            Check("tras el 3.er pitido suena directamente, sin sintonizar (" + tCall.ToString("0.0") + " s)", PC.State == TransmisorPC.Call.Talking && PC.Beeps == 3 && tCall < 6f);
            Check("se elige la pregunta de una lista de 3", PC.DebugQuestions == 3);
            PC.Ask(0); yield return null;
            Check("el falso R. contesta (dudando): «" + PC.DebugLastAnswer + "»", !string.IsNullOrEmpty(PC.DebugLastAnswer));
            yield return new WaitForSeconds(0.6f);
            Shot("n7_llamada_falsa");
            yield return new WaitForSeconds(0.3f);
            PC.HangUp();
            Check("colgarle al falso R. cuenta como pillarle", PC.FakesCaught == 1 && PC.State == TransmisorPC.Call.Waiting);
            // 2) Llamada VERDADERA: se le sigue.
            PC.DebugRing(false); yield return WaitCall();
            Check("el R. verdadero también suena tras 3 pitidos", PC.State == TransmisorPC.Call.Talking);
            PC.Ask(1); PC.Follow();
            Check("el R. verdadero da la instrucción del expediente 1", PC.Instruction != null && !PC.DebugInstructionFake);
            // 3) Ordenador: pista cifrada, contraseña, rompecabezas e impresión.
            PC.DebugOpen("PAPELERA/NOTA.TXT");
            Check("la pista está donde dice R. (PAPELERA/NOTA.TXT, al revés)", PC.DebugOpenText != null && PC.DebugOpenText.Contains("S O S U A L P A"));
            PC.DebugOpen("EMISIONES/1983/ESCALETA_13-11.DOC");
            Check("contraseña mal descifrada: no abre", !PC.TryPassword("SOSUALPA"));
            yield return new WaitForSeconds(0.3f); Shot("n7_contrasena"); yield return new WaitForSeconds(0.3f);
            Check("contraseña bien descifrada (APLAUSOS): abre", PC.TryPassword("APLAUSOS"));
            yield return new WaitForSeconds(0.5f);
            Shot("n7_rompecabezas_ordenar");
            yield return new WaitForSeconds(0.3f);
            PC.DebugSolve();
            Check("ordenando los fragmentos se repara el archivo", PC.DebugRepaired);
            PC.DebugPrint(); yield return new WaitForSeconds(2.8f);
            Check("se imprime la escaleta verdadera", PC.Printed(0) && PC.PrintedReal(0) && PC.Paper != null);
            Shot("n7_hoja_impresa");
            yield return new WaitForSeconds(0.3f);
            PC.DebugClosePaper();
            yield return new WaitForSeconds(0.3f); Shot("n7_hoja_en_pantalla"); yield return new WaitForSeconds(0.3f);
            Check("pasa al expediente 2", PC.Task == 1);
            // 4) Llamada falsa seguida: documento falso («no hay sótano»).
            PC.DebugRing(true); yield return WaitCall();
            PC.Ask(0); PC.Follow();
            Check("seguir al falso R. da su instrucción falsa", PC.DebugInstructionFake && PC.Instruction.Contains("¿Un sótano?"));
            PC.DebugOpen("MANTENIMIENTO/INFORME_OBRAS_1979.DOC");
            Check("su contraseña (1979) abre el informe falso", PC.TryPassword("1979"));
            yield return new WaitForSeconds(0.4f);
            Shot("n7_rompecabezas_luces");
            yield return new WaitForSeconds(0.3f);
            PC.DebugSolve();
            Check("encendiendo las 9 celdas se repara", PC.DebugRepaired);
            PC.DebugPrint(); yield return new WaitForSeconds(2.8f);
            Check("se imprime el informe falso (cambia diálogos y el final)", PC.Printed(1) && !PC.PrintedReal(1));
            PC.DebugClosePaper();
            // 5) Mover el walkie mientras habla ya no corta la llamada (solo sirve para el Locutor).
            PC.DebugRing(false); yield return WaitCall();
            for (float until = Time.time + 3f; Time.time < until; ) { Walkie = 600f + Mathf.PingPong(Time.time * 400f, 1000f); yield return null; }
            Check("mover el walkie no corta la llamada de R.", PC.State == TransmisorPC.Call.Talking);
            PC.HangUp();
            PC.DebugOpen("PERSONAL/R");
            yield return new WaitForSeconds(0.4f);
            Shot("n7_carpetas");
            yield return new WaitForSeconds(0.3f);
            yield return KilaBosque.Prueba(PC.K, Check, f => Shot("n7_" + f));
            // 6) Amenazas de la noche 9: el Coro canta BAJA 612 al echarlo; el Locutor se anuncia.
            SetView(View.Puerta);
            coroNext = Time.time; yield return null; yield return null;
            testLamp = true; yield return new WaitForSeconds(1.8f); testLamp = false;
            Check("la linterna echa al Coro y ya no canta el número", !CoroAtDoor && !sangBaja);
            yield return PruebaCanto("BAJA 612", () => sangBaja);
            int cues0 = LocutorCues;
            locNext = Time.time + 2f; yield return new WaitForSeconds(2.4f);
            Check("el Locutor llega anunciándose (pasos)", LocutorAtDoor && LocutorCues > cues0);
            Check("su frecuencia es redonda (de 50 en 50): " + LocutorFreq.ToString("0"), Mathf.Approximately(LocutorFreq % 50f, 0f));
            Walkie = LocutorFreq >= 1100f ? LocutorFreq - 400f : LocutorFreq + 400f; yield return null;
            Check("la barra SEÑAL ya la nota a 400 kHz (" + Signal.ToString("0.00") + ")", Signal > 0.05f);
            Walkie = LocutorFreq + 25f; yield return new WaitForSeconds(1.8f);
            Check("a 25 kHz de su onda ya cuenta: se va", !LocutorAtDoor);
            // Más margen: con la puerta abierta aguanta más de 10 s (antes 8).
            locNext = Time.time; yield return null; yield return null;
            Walkie = LocutorFreq >= 1100f ? LocutorFreq - 300f : LocutorFreq + 300f;
            float tLoc = Time.time;
            while (LocutorAtDoor && phase == Phase.Static && Time.time - tLoc < 12f) yield return null;
            Check("con la puerta abierta da más margen (vivo a los " + (Time.time - tLoc).ToString("0") + " s; muere a los " + LocOpenT.ToString("0") + ")", phase == Phase.Static && LocutorAtDoor);
            Walkie = LocutorFreq; yield return new WaitForSeconds(1.8f);
            Check("con la puerta cerrada aguanta " + LocClosedT.ToString("0") + " s y avisa " + LocWarn.ToString("0") + " s antes", LocClosedT >= 40f && LocWarn >= 10f && !LocutorAtDoor);
            clock = 6f * HourSecs; yield return null; yield return null;
            Check("6 AM: victoria", phase == Phase.Won);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("modo=transmisor (noche 7)");
            sb.AppendLine($"pruebas: {pass} PASS, {fail} FAIL");
            sb.Append(report);
            sb.AppendLine($"errores/excepciones en el log: {logErrors.Count}");
            foreach (var e in logErrors) sb.AppendLine(e);
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(shotDir, "estado.txt"), sb.ToString()); } catch { }
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }

        System.Collections.IEnumerator Checks()
        {
            if (talk != null)
            {
                // Charla con R. (en las pruebas no corre sola)
                talk.TestRun(); talk.Tick(99f, true);
                Check("charla con R.: con una amenaza encima, las respuestas esperan", talk.Choosing);
                yield return new WaitForSeconds(0.2f);
                DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "antena_charla.png"));
                yield return new WaitForSeconds(0.2f);
                Check("charla con R.: un clic elige la respuesta", talk.Click(StoryTalk.TestOption(0)) && !talk.Choosing && !talk.Done);
                talk.TestRun(); Check("charla con R.: contesta y termina", talk.Done);
            }
            coroNext = kilaNext = locNext = Time.time + 999f;   // cada prueba los llama cuando toca
            Check("marcadores N9_* y mandos del transmisor en la escena", knobs[0] != null && knobs[1] != null && knobs[2] != null && pivots[0] != null && needles[0] != null);
            SetView(View.Transmisor);
            int c0 = Calibrations;
            for (float until = Time.time + 4f; Time.time < until; ) { for (int i = 0; i < 3; i++) Slider[i] = Mathf.Clamp01(Drift(i)); yield return null; }
            Check("las tres agujas en verde 3 s = una calibración", Calibrations == c0 + 1);
            // Puerta: acercarse, cerrar, volver.
            SetView(View.Puerta); SetView(View.PuertaCerca);
            ToggleDoor();
            Check("junto a la puerta, un clic la cierra", DoorClosed);
            yield return new WaitForSeconds(1.5f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "antena_puerta_cerrada.png"));
            yield return new WaitForSeconds(0.3f);
            Check("la puerta está en el hueco real de la sala (ancho " + doorWidth.ToString("0.00") + " m)", DoorwayFound);
            // Locutor con la puerta cerrada: aviso por pasos, se le echa con su frecuencia.
            int cues0 = LocutorCues;
            locNext = Time.time + 2f; yield return new WaitForSeconds(1f);
            Check("antes de llegar se oyen sus pasos en el pasillo", LocutorCues > cues0 && !LocutorAtDoor);
            yield return new WaitForSeconds(1.2f);
            Check("llega el Locutor", LocutorAtDoor);
            Walkie = Mathf.Clamp(LocutorFreq + 200f, 600f, 1600f); if (Mathf.Abs(Walkie - LocutorFreq) < 150f) Walkie = LocutorFreq - 200f;
            yield return null;
            float sFar = Signal;
            Walkie = LocutorFreq + 50f; yield return null;
            Check("la barra SEÑAL sube al acercarse a su onda (" + sFar.ToString("0.00") + " → " + Signal.ToString("0.00") + ")", Signal > sFar + 0.3f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "antena_senal.png"));
            yield return new WaitForSeconds(0.3f);
            Walkie = LocutorFreq; yield return new WaitForSeconds(1.8f);
            Check("con su frecuencia en el walkie, el Locutor se va", !LocutorAtDoor);
            // El Coro con la puerta cerrada la revienta.
            coroNext = Time.time; yield return null; yield return null;
            Check("si llega el Coro con la puerta cerrada, la revienta", CoroAtDoor && !DoorClosed && DoorBroken);
            ToggleDoor();
            Check("la puerta rota no cierra", !DoorClosed);
            SetView(View.Puerta); testLamp = true; yield return new WaitForSeconds(1.8f); testLamp = false;
            Check("la linterna echa al Coro y ya no canta el número", !CoroAtDoor && !sangAlta);
            yield return PruebaCanto("ALTA 1404", () => sangAlta);
            // Locutor con la puerta abierta: poco tiempo.
            locNext = Time.time; yield return null; yield return null;
            float t0 = Time.time;
            while (LocutorAtDoor && phase == Phase.Static && Time.time - t0 < LocOpen + 3f) yield return null;
            Check("con la puerta abierta hay muy poco tiempo para el Locutor (" + (Time.time - t0).ToString("0") + " s)", phase == Phase.Dead && Time.time - t0 < LocOpen + 1f);
            phase = Phase.Static;   // seguir probando tras el susto
            LocutorAtDoor = false; if (locutor != null) locutor.SetActive(false); locNext = Time.time + 999f;
            // Kila.
            SetView(View.Transmisor);
            kilaNext = Time.time; yield return null; yield return null;
            int kp = KilaPhase;
            Check("Kila entra y desajusta una fase", kp >= 0);
            yield return new WaitForSeconds(1.2f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "antena_kila.png"));
            yield return new WaitForSeconds(0.3f);
            CutPhase(kp);
            Check("cortando su fase con el interruptor, Kila se va", KilaPhase < 0);
            yield return new WaitForSeconds(1f);
            kilaNext = Time.time; yield return null; yield return null;
            kilaSince -= KilaStealAfter + 1f; yield return null; yield return null;
            Check("si se la deja, roba el walkie y lo esconde", !HasWalkie && hiddenWalkie != null);
            yield return new WaitForSeconds(1f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "antena_walkie_escondido.png"));
            yield return new WaitForSeconds(0.3f);
            Ray toWalkie = new Ray(eye, hiddenWalkie.GetComponent<Renderer>().bounds.center - eye);
            if (ClickedObject(toWalkie, hiddenWalkie, 0.25f)) FindWalkie();
            Check("clic en el walkie escondido lo recupera", HasWalkie);
            clock = 6f * HourSecs; yield return null; yield return null;
            Check("6 AM: victoria", phase == Phase.Won);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("modo=antena (noche 9)");
            sb.AppendLine($"pruebas: {pass} PASS, {fail} FAIL");
            sb.Append(report);
            sb.AppendLine($"errores/excepciones en el log: {logErrors.Count}");
            foreach (var e in logErrors) sb.AppendLine(e);
            try { System.IO.File.WriteAllText(System.IO.Path.Combine(shotDir, "estado.txt"), sb.ToString()); } catch { }
            yield return new WaitForSeconds(1f);
            Application.Quit();
        }
    }
}
