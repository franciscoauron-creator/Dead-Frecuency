// Noche 6 · Retransmisión, en 3D (02-12-2026, propuesta de las noches 6-10): Mikel pasa la noche en la sala de control
// (11_sala_de_control) con cuatro vistas fijas: el TERMINAL (la pletina del 13/11/83), la PUERTA vigilada, el PANEL de
// señales y la CABINA (el cristal de la sala de grabación). Va sobre la escena del paseo, como la noche 3 (ArchivoNight).
// · (1-1-2027, fran) El terminal es un ordenador con KILOS, como el de la noche 8 (KilosNoches.cs): los bloques están en la carpeta
//   CINTA_13-11-83 y el minijuego de Kila, en el escritorio (da el 612; no hace falta para acabar la noche).
// · Auditoría del terminal: cada bloque del expediente sale corrupto; arrastrando el mando de TRACKING hasta que la onda
//   cuadra se lee. Mover el tracking hace ruido: el Coro viene antes.
// · El Coro llega desde el archivo por la puerta. Se le echa manteniendo la linterna sobre él (29-12: ya no hay CALMAR);
//   cada vez aguanta la luz un poco más y vuelve antes (LinternaCoro).
// · Se gana al llegar a las 6 AM. Leer todos los bloques no es obligatorio (deja la bandera n6_auditoria).
// · 04-12: el Locutor tras el cristal de la CABINA (walkie: ◀ ▶ o rueda; barra SEÑAL; mantener su frecuencia 1,5 s) y
//   Kila bajo la consola del TERMINAL (linterna sobre sus ojos 1,2 s). Descifrar un bloque calla un rato al Coro. Sala más clara.
// · 08-12 (fran: «en la noche 6 no se puede echar a Kila porque no se la ve»): Kila ya no son dos puntitos bajo el
//   terminal; es su modelo, que se asoma por el rincón del extremo del PANEL de señales (vista PANEL), con los ojos
//   brillando. Se la echa igual: linterna (el ratón) sobre ella 1,2 s con la vista PANEL.
// Solo ratón: flechas y pestañas para las vistas, el ordenador con su puntero, arrastre o rueda en el tracking, walkie.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class ControlNight : MonoBehaviour
    {
        // ------------------------------------------------------------------ Arranque
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            var a = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(a, "-dfcontrol") >= 0 && SceneManager.GetActiveScene().name != Flow.WalkScene)
            {
                SceneManager.LoadScene(Flow.WalkScene);
                return;
            }
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (!ShouldRun() || SceneManager.GetActiveScene().name != Flow.WalkScene || FindAnyObjectByType<ControlNight>() != null) return;
            new GameObject("ControlNight").AddComponent<ControlNight>();
        }

        public static bool ShouldRun()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcontrol") >= 0) return true;
            return Flow.Active && Flow.CurrentNight == 6;
        }

        enum Phase { Walk, Enter, Static, Dead, Won }
        Phase phase = Phase.Walk;
        float phaseT;

        static readonly string[] ViewNames = { "TERMINAL", "PUERTA", "PANEL", "CABINA" };
        FirstPersonWalker walker;
        Camera cam;
        Light lamp;
        int view;
        Vector3 eye, room;
        Vector3[] targets;
        Quaternion camTarget;
        Vector3 camFrom;
        Quaternion camFromRot;
        AudioSource sfxSrc, chantSrc;

        // Reloj: 6 horas de 50 s.
        const float HourSecs = 50f;
        float clock;   // segundos de la fase estática
        public float Hour => Mathf.Clamp(clock / HourSecs, 0f, 6f);

        // Expediente del terminal (registro del 13/11/1983, guion general §4).
        static readonly string[] Blocks =
        {
            "23:58 — Empieza el directo. Entradas vendidas: 64.",
            "00:04 — El Locutor toma el micrófono sin pauta. «La emisión debe continuar.» 00:05 — R. ordena cortar. El transmisor no responde.",
            "00:06 — Un señor de la fila cuatro se levanta. El Locutor: «No se preocupen. Solo he ampliado al personal.» Se bloquean las puertas del auditorio. 00:09 — Aplausos por todos los altavoces.",
            "01:17 — Fin de los aplausos. Sin respuesta del auditorio. 08:40 — Cuerpos retirados: 63.",
        };
        readonly bool[] decoded = new bool[4];
        Kilos kilos; int ultimo = -1;
        /// <summary>El bloque que está abierto en el ordenador (−1 si ninguno).</summary>
        int openBlock { get { var n = kilos?.EnMarcha; return n != null && view == 0 ? (int)n.dato : -1; } }
        float tracking = 0.5f, trackTarget, lockedFor;

        // El Coro.
        GameObject coro;
        bool coroAtDoor;
        float coroNext, coroSince;
        readonly LinternaCoro luz = new LinternaCoro();
        const float CoroWindow = 12f;

        // 04-12 (fran: «solo está el Coro; desde la 4 hay que enfrentarse a los tres» y «la cabina y el terminal son
        // inútiles»): el Locutor aparece tras el cristal de la CABINA (se le echa con su frecuencia en el walkie) y Kila se
        // mete bajo la consola del TERMINAL (se la echa con la linterna sobre sus ojos). Descifrar un bloque calla un rato al Coro.
        GameObject locutor;
        Light onAir;
        public bool LocutorIn { get; private set; }
        public float LocutorFreq { get; private set; }
        float locNext, locSince, locHeld;
        const float LocWindow = 24f;
        public float Walkie { get; private set; } = 1030f;
        AudioSource staticSrc;
        public bool KilaIn { get; private set; }
        float kilaNext, kilaSince, kilaLit, kilaJump;
        bool testLamp;
        const float KilaWindow = 18f;
        GameObject[] kilaEyes;
        Vector3 kilaSpot;                   // su cabeza/pecho: donde tiene que caer la linterna
        GameObject kila;                    // el modelo (DirectoNight.MascotaPrefab)
        Vector3 kilaBase, kilaOut;          // pies en el rincón del panel y hacia dónde se asoma
        Light kilaGlow;
        const int KilaView = 2;             // vista PANEL

        StoryTalk talk;   // R. por el walkie al principio de la noche (29-12-2026)
        string sub;
        float subUntil;
        string deathText;

        // ------------------------------------------------------------------ Montaje
        void Start()
        {
            walker = FindAnyObjectByType<FirstPersonWalker>();
            cam = walker != null ? walker.GetComponentInChildren<Camera>() : Camera.main;
            sfxSrc = StationFind.MakeSource(gameObject, 0f, false);
            chantSrc = StationFind.MakeSource(gameObject, 0f, true);
            chantSrc.clip = Night.Clip("loop/coro_gregoriano");
            staticSrc = StationFind.MakeSource(gameObject, 0f, true);
            staticSrc.clip = Night.Clip("loop/static"); staticSrc.volume = 0f;
            Transform door = StationFind.Find("Spawn_control_puerta"), seat = StationFind.Find("Spawn_control");
            room = seat != null ? seat.position : new Vector3(9.5f, 0f, 19f);
            Vector3 doorPos = door != null ? door.position : room + Vector3.forward * 2.5f;
            Vector3 C(string n, Vector3 fb) { Transform t = StationFind.Find(n); var r = t != null ? t.GetComponent<Renderer>() : null; return r != null ? r.bounds.center : fb; }
            Vector3 console = C("console_top", room + Vector3.back);
            eye = room + StationFind.Flat(room - console).normalized * 0.4f + Vector3.up * 1.4f;
            targets = new[] { console, doorPos + Vector3.up * 1.4f, C("console_panel", console + Vector3.up * 0.3f), C("gr_cristal_control", room + Vector3.forward * 2f) };
            targets[3].y = eye.y - 0.25f;   // 04-12: la vista CABINA mira a través del cristal a la altura de una persona (antes, al suelo)
            trackTarget = Random.Range(0.15f, 0.85f); MontaOrdenador(console);
            Say("Mikel: «Si grabó aquella noche, grabó también quién cerró las puertas.»", 6f);
            StoryTalk.Voice(sfxSrc, "n6_mikel");
            talk = new StoryTalk(gameObject, "n6_charla", 5f, Say, new[]
                {
                    "R. (walkie): «Tenías que haberte marchado antes de las doce.»",
                    "Mikel: «La puerta no abre.»",
                    "R. (walkie): «No. Ya lo sé. Lo siento.»",
                    "Mikel: «La cinta no estaba. La tienes tú.»",
                    "R. (walkie): «…El cristal que tienes delante es de doce milímetros. Lo puse yo.»",
                },
                new StoryTalk.Option("«¿Qué pasó en el 83?»",
                    "R. (walkie): «Que mandé cortar y no me hicieron caso. Sesenta y cuatro personas. Las conté desde la cabina, una a una, porque estaba contento.»",
                    "R. (walkie): «Lo demás está en el periódico. Mal contado, pero está.»"),
                new StoryTalk.Option("«¿Quién puso el anuncio?»",
                    "R. (walkie): «Yo no.»",
                    "R. (walkie): «Te lo juro. Pensé que me habías encontrado tú.»"),
                new StoryTalk.Option("(Cortar)"));
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcontrol") >= 0 && walker != null)
            {
                var cc = walker.GetComponent<CharacterController>();
                cc.enabled = false; walker.transform.position = room + Vector3.up * 0.05f; cc.enabled = true;
            }
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-dfshot");
            if (i >= 0 && i + 1 < args.Length) { shotDir = args[i + 1]; Application.logMessageReceived += OnLog; }
        }

        void MontaOrdenador(Vector3 en)
        {
            var g = new GameObject("n6_kilos"); g.transform.position = en; kilos = new Kilos(g, 6) { Di = Say, Hora = () => Hour };
            for (int i = 0; i < Blocks.Length; i++) { int k = i; kilos.Busca("CINTA_13-11-83/BLOQUE_" + (i + 1)).pinta = (v, d, q) => PintaBloque(k, v, d, q); }
        }

        void OnDestroy() { kilos?.Suelta(); DFBrightness.ExtraEV = 0f; Application.logMessageReceived -= OnLog; }

        void Say(string s, float secs) { sub = s; subUntil = Time.time + secs; }
        void Sfx(string id, float v = 1f) { if (AmbienceController.IsKeyClick(id)) return; StationFind.PlayOneShot(sfxSrc, Night.Clip(id), v); }

        // ------------------------------------------------------------------ Bucle
        void Update()
        {
            if (PauseMenu.Paused) return;
            phaseT += Time.deltaTime;
            switch (phase)
            {
                case Phase.Walk:
                    if (walker != null && Vector3.Distance(StationFind.Flat(walker.transform.position), StationFind.Flat(room)) < 2.2f) BeginEnter();
                    break;
                case Phase.Enter:
                    float k = Mathf.SmoothStep(0f, 1f, phaseT / 1.5f);
                    cam.transform.position = Vector3.Lerp(camFrom, eye, k);
                    cam.transform.rotation = Quaternion.Slerp(camFromRot, Quaternion.LookRotation(targets[0] - eye), k);
                    if (phaseT > 1.6f)
                    {
                        phase = Phase.Static; phaseT = 0f; SetView(0);
                        coroNext = Time.time + Random.Range(35f, 50f);
                        locNext = Time.time + Random.Range(22f, 32f);
                        kilaNext = Time.time + Random.Range(45f, 60f);
                        if (staticSrc.clip != null) staticSrc.Play();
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
            foreach (var fl in cam.GetComponentsInChildren<Light>(true)) fl.enabled = false;   // la linterna del paseo la sustituye la de las vistas
            camFrom = cam.transform.position; camFromRot = cam.transform.rotation;
            var lg = new GameObject("control_linterna");
            lamp = DFLight.Add(lg, LightType.Spot, 3f);
            // 04-12 (fran: «la linterna no ilumina bien»): haz más ancho, más largo y más fuerte.
            lamp.spotAngle = 32f; lamp.innerSpotAngle = 16f; lamp.range = 14f; lamp.intensity *= 5f;
            lamp.color = new Color(1f, 0.92f, 0.78f);
            // y una luz tenue de techo (fluorescente medio muerto) para que la sala no sea negra
            var cg = new GameObject("control_techo");
            cg.transform.position = room + Vector3.up * 2.5f;
            Light ceil = DFLight.Add(cg, LightType.Point, 2.6f);
            ceil.color = new Color(0.85f, 0.9f, 1f); ceil.range = 9f; ceil.shadows = LightShadows.None;
            FlickerLight.AttachLight(cg, ceil);
            // Luces con sentido para orientarse (02-12-2026): el brillo verde de la pantalla del terminal sobre la mesa y un
            // piloto rojo junto a la puerta. Tenues: la sala sigue a oscuras y la linterna manda.
            var tg = new GameObject("control_terminal_brillo");
            tg.transform.position = targets[0] + Vector3.up * 0.35f + StationFind.Flat(eye - targets[0]).normalized * 0.25f;
            Light tl = DFLight.Add(tg, LightType.Point, 0.9f);
            tl.color = new Color(0.45f, 1f, 0.55f); tl.range = 2.6f; tl.shadows = LightShadows.None;
            var pg = new GameObject("control_piloto_puerta");
            pg.transform.position = targets[1] + Vector3.up * 0.75f + StationFind.Flat(eye - targets[1]).normalized * 0.3f;
            Light pl = DFLight.Add(pg, LightType.Point, 1.1f);
            pl.color = new Color(1f, 0.15f, 0.1f); pl.range = 3f; pl.shadows = LightShadows.None;
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(dot.GetComponent<Collider>());
            dot.transform.position = pg.transform.position; dot.transform.localScale = Vector3.one * 0.025f;
            Transform bulb = StationFind.Find("radio_pilot") ?? StationFind.Find("ar_bulb_main");
            if (bulb != null) dot.GetComponent<Renderer>().sharedMaterial = bulb.GetComponent<Renderer>().sharedMaterial;
            DFBrightness.ExtraEV = 1.0f;   // 04-12 (fran: «todo muy oscuro»): antes −0,4
            // luz roja de «EN EL AIRE» tras el cristal de la cabina: se enciende cuando llega el Locutor, para verle
            var ag = new GameObject("control_en_el_aire");
            Vector3 gdir = StationFind.Flat(targets[3] - eye).normalized;
            ag.transform.position = new Vector3(targets[3].x, room.y + 2.3f, targets[3].z) + gdir * 0.6f;
            onAir = DFLight.Add(ag, LightType.Point, 3f);
            onAir.color = new Color(1f, 0.25f, 0.15f); onAir.range = 4f; onAir.shadows = LightShadows.None; onAir.enabled = false;
        }

        void SetView(int v)
        {
            if (view == 0) kilos?.Aparta();
            view = (v + 4) % 4;
            camTarget = Quaternion.LookRotation(targets[view] - eye);
            Sfx("sfx/cam_" + Random.Range(0, 3), 0.35f);
        }

        void UpdateStatic()
        {
            if (kilos.Jugando) { if (!CodeNotebook.IsOpen) kilos.VistaFija(Input.GetMouseButtonDown(0), Input.GetMouseButton(0)); return; }      // la noche está parada
            clock += Time.deltaTime;
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, camTarget, Time.deltaTime * 8f);
            // Linterna: al punto bajo el ratón (en las capturas, al centro de la vista).
            Ray ray = shotDir != null ? new Ray(eye, targets[view] - eye) : cam.ScreenPointToRay(Input.mousePosition);
            Vector3 from = eye - cam.transform.right * 0.15f - Vector3.up * 0.1f;
            Vector3 at = SalaControlNight.LampHit(ray, 30f);
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));

            ReadInput();
            if (shotDir == null) talk.Tick(Time.deltaTime, coroAtDoor || LocutorIn || KilaIn);

            kilos.Tick(Time.deltaTime, view != 0 || CodeNotebook.IsOpen); if (openBlock != ultimo) { ultimo = openBlock; lockedFor = 0f; }
            // Tracking: el bloque abierto se descifra al sostener la onda cuadrada 1,5 s.
            if (openBlock >= 0 && !decoded[openBlock])
            {
                if (Mathf.Abs(tracking - trackTarget) < 0.04f) lockedFor += Time.deltaTime; else lockedFor = 0f;
                if (lockedFor >= 1.5f)
                {
                    decoded[openBlock] = true; Sfx("sfx/acierto", 0.3f); trackTarget = Random.Range(0.15f, 0.85f); lockedFor = 0f;
                    luz.Reset(); if (!coroAtDoor) coroNext += 12f;   // el terminal sirve: cada bloque descifrado calla un rato al Coro
                    Say("(Bloque descifrado. En el archivo, las tres voces se callan de golpe.)", 4f);
                }
            }

            // El Coro.
            if (!coroAtDoor && Time.time >= coroNext) CoroArrives();
            if (coroAtDoor && luz.Tick(view == 1 && (shotDir != null ? testLamp : LinternaCoro.Aimed(ray, coro, targets[1] - Vector3.up * 1.4f)), Time.deltaTime, chantSrc)) CoroLeaves();
            if (coroAtDoor && Time.time - coroSince > CoroWindow) Die("EL CORO TE HA ENCONTRADO");

            // El Locutor, tras el cristal de la CABINA: se le echa manteniendo su frecuencia en el walkie 1,5 s.
            if (!LocutorIn && Time.time >= locNext) LocutorArrives();
            if (LocutorIn)
            {
                bool tuned = Mathf.Abs(Walkie - LocutorFreq) <= 10f;
                locHeld = tuned ? locHeld + Time.deltaTime : 0f;
                if (locHeld >= 1.5f) LocutorLeaves();
                else if (Time.time - locSince > LocWindow) Die("EL LOCUTOR TE HA SACADO AL AIRE");
            }
            // estática del walkie: cuanto más cerca de su frecuencia, más limpia y más alta su voz (indicador sonoro)
            float sig = Signal;
            staticSrc.volume = (LocutorIn ? Mathf.Lerp(0.08f, 0.45f, sig) : 0.05f) * GameSettings.Master;
            staticSrc.pitch = LocutorIn ? Mathf.Lerp(0.7f, 1.25f, sig) : 1f;

            // Kila, asomada por el rincón del PANEL: se la echa con la linterna encima (mirando el panel).
            if (!KilaIn && Time.time >= kilaNext) KilaArrives();
            if (KilaIn)
            {
                if (view == KilaView && LampOnKila()) kilaLit += Time.deltaTime; else kilaLit = Mathf.Max(0f, kilaLit - Time.deltaTime * 0.5f);
                if (kilaLit >= 1.2f) KilaLeaves();
                else if (Time.time - kilaSince > KilaWindow) Die("KILA TE HA ALCANZADO");
                // mientras está, revuelve la cinta: la onda del tracking salta
                if (Time.time > kilaJump) { kilaJump = Time.time + 2.2f; trackTarget = Random.Range(0.15f, 0.85f); }
            }
            PlaceKilaEyes();

            if (clock >= 6f * HourSecs) Win();
        }

        void ReadInput()
        {
            if (shotDir != null) { if (view == 0) kilos.Enciende(); return; }
            if (CodeNotebook.IsOpen) { Cursor.visible = true; return; }
            Vector2 m = GuiKit.Mouse; bool clic = Input.GetMouseButtonDown(0); if (clic) { if (talk.Click(m)) return; ClickAt(m); }
            // walkie: ◀ ▶ mantenidos; la rueda afina de 10 en 10 (salvo con el tracking abierto en el terminal)
            if (Input.GetMouseButton(0) && DialDown.Contains(m)) Walkie = Mathf.Max(600f, Walkie - 120f * Time.deltaTime);
            if (Input.GetMouseButton(0) && DialUp.Contains(m)) Walkie = Mathf.Min(1600f, Walkie + 120f * Time.deltaTime);
            if (!(view == 0 && openBlock >= 0) && Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
                Walkie = Mathf.Clamp(Mathf.Round((Walkie + Input.mouseScrollDelta.y * 10f) / 10f) * 10f, 600f, 1600f);
            if (view == 0 && openBlock >= 0)
            {
                float w = Input.mouseScrollDelta.y;
                if (Mathf.Abs(w) > 0.01f) SetTracking(tracking + w * 0.01f);
            }
            if (view == 0)
            {
                kilos.VistaFija(clic, Input.GetMouseButton(0));
                if (openBlock >= 0 && kilos.Cogido == "tracking") SetTracking((kilos.Cursor.x - pista.x) / pista.width);
            }
        }

        void SetTracking(float v)
        {
            float nv = Mathf.Clamp01(v);
            // Ruido del cabezal: el Coro lo oye y adelanta su llegada.
            if (!coroAtDoor) coroNext -= Mathf.Abs(nv - tracking) * 8f;
            tracking = nv;
        }

        void CoroArrives()
        {
            coroAtDoor = true; coroSince = Time.time;
            GameObject prefab = ArchivoNight.CoroPrefab;
            if (prefab != null && coro == null)
                coro = ArchivoNight.Spawn(prefab, targets[1] - Vector3.up * 1.4f, Quaternion.LookRotation(StationFind.Flat(eye - targets[1])));
            CoroCamino.Llegar(coro, eye);
            chantSrc.volume = 0.5f * GameSettings.Music; chantSrc.Play();
            Say("(Tres voces, al otro lado de la puerta. Muy bajito. Cada vez más cerca.)", 4f);
        }

        /// <summary>0..1: lo cerca que está el walkie de la frecuencia del Locutor (la barra SEÑAL).</summary>
        public float Signal => LocutorIn ? Mathf.Clamp01(1f - Mathf.Abs(Walkie - LocutorFreq) / 250f) : 0f;

        void LocutorArrives()
        {
            LocutorIn = true; locSince = Time.time; locHeld = 0f;
            LocutorFreq = 600f + Random.Range(0, 95) * 10f;
            Vector3 glass = targets[3], dir = StationFind.Flat(glass - eye).normalized;
            Vector3 p = new Vector3(glass.x, room.y, glass.z) + dir * 0.8f;
            if (ArchivoNight.LocutorPrefab != null && locutor == null)
                locutor = ArchivoNight.Spawn(ArchivoNight.LocutorPrefab, p, Quaternion.LookRotation(StationFind.Flat(eye - p)));
            Marcha.Llegar(locutor, eye);   // cruza por detrás del cristal
            if (onAir != null) onAir.enabled = true;
            Sfx("sfx/feedback", 0.45f);
            Say("Locutor (al otro lado del cristal de la cabina): «¡Silencio en la sala! Vamos a entrar en directo...»", 5f);
        }

        void LocutorLeaves()
        {
            LocutorIn = false;
            Marcha.Irse(locutor, eye);
            if (onAir != null) onAir.enabled = false;
            locNext = Time.time + Random.Range(28f, 42f) * (Hour >= 4f ? 0.75f : 1f);
            Sfx("sfx/feedback", 0.5f);
            Say("(El walkie le devuelve su propia voz. Se acoplan. Se aleja del cristal.)", 3f);
        }

        void KilaArrives()
        {
            KilaIn = true; kilaSince = Time.time; kilaLit = 0f; kilaJump = Time.time + 1.5f;
            FindKilaCorner();
            if (kila == null && DirectoNight.MascotaPrefab != null)
                kila = ArchivoNight.Spawn(DirectoNight.MascotaPrefab, kilaBase, Quaternion.LookRotation(StationFind.Flat(eye - kilaBase)));
            if (kila != null) { Marcha.Parar(kila); kila.SetActive(true); }
            if (kilaGlow == null)
            {
                var g = new GameObject("control_kila_luz");
                kilaGlow = DFLight.Add(g, LightType.Point, 0.7f);
                kilaGlow.color = new Color(1f, 0.55f, 0.45f); kilaGlow.range = 1.6f; kilaGlow.shadows = LightShadows.None;
            }
            kilaGlow.enabled = true;
            PlaceKila();
            Sfx("voice/w_mascota_control", 0.6f);
            Say("(Una risita junto al panel de señales. Algo pequeño se asoma por el rincón.)", 4f);
        }

        /// <summary>El rincón: el extremo del panel de señales que queda a la izquierda en la vista PANEL, un poco por
        /// detrás. Kila se esconde tras ese extremo y asoma la cabeza y un hombro hacia fuera.</summary>
        void FindKilaCorner()
        {
            Vector3 fwd = StationFind.Flat(targets[KilaView] - eye).normalized, right = Vector3.Cross(Vector3.up, fwd);
            Transform pt = StationFind.Find("console_panel");
            Renderer pr = pt != null ? pt.GetComponent<Renderer>() : null;
            if (pr != null)
            {
                Bounds b = pr.bounds;
                Vector3 axis = b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
                float ext = b.size.x >= b.size.z ? b.extents.x : b.extents.z;
                Vector3 a = b.center + axis * ext, c = b.center - axis * ext;
                Vector3 end = Vector3.Dot(a - eye, right) < Vector3.Dot(c - eye, right) ? a : c;
                kilaOut = StationFind.Flat(end - b.center).normalized;
                kilaBase = new Vector3(end.x, room.y, end.z) + kilaOut * KilaCornerOut + fwd * KilaCornerBack;
            }
            else
            {
                Vector3 t = targets[KilaView];
                kilaOut = -right;
                kilaBase = new Vector3(t.x, room.y, t.z) - right * 1.2f + fwd * 0.3f;
            }
        }

        // Ajustes del rincón (metros): cuánto sale del extremo del panel y cuánto queda por detrás.
        const float KilaCornerOut = 0.25f, KilaCornerBack = 0.2f, KilaHead = 0.95f;

        /// <summary>Kila asomándose: sale de detrás del extremo del panel al llegar y se balancea, inclinada hacia fuera.</summary>
        void PlaceKila()
        {
            float t = Time.time - kilaSince;
            float slide = Mathf.SmoothStep(0f, 1f, t / 0.8f);
            Vector3 pos = kilaBase - (kilaOut * 0.5f + Vector3.up * 0.7f) * (1f - slide);   // sube desde detrás del panel
            Quaternion face = Quaternion.LookRotation(StationFind.Flat(eye - pos));
            float lean = 14f + Mathf.Sin(t * 2.2f) * 5f;
            // inclinarla hacia fuera del panel (el signo depende de qué lado sea el rincón)
            Quaternion rot = face * Quaternion.Euler(0f, 0f, lean);
            if (Vector3.Dot(rot * Vector3.up, kilaOut) < 0f) rot = face * Quaternion.Euler(0f, 0f, -lean);
            if (kila != null) kila.transform.SetPositionAndRotation(pos, rot);
            kilaSpot = pos + rot * new Vector3(0f, KilaHead, 0f);
            if (kilaGlow != null) kilaGlow.transform.position = kilaSpot + StationFind.Flat(eye - kilaSpot).normalized * 0.5f;
        }

        void KilaLeaves()
        {
            KilaIn = false;
            if (kila != null) Marcha.IrseA(kila, kila.transform.position - kilaOut * 0.7f + Vector3.down * 0.8f);   // se agacha y se mete detrás del panel
            if (kilaGlow != null) kilaGlow.enabled = false;
            kilaNext = Time.time + Random.Range(35f, 50f) * (Hour >= 4f ? 0.75f : 1f);
            Sfx("sfx/stinger_mascota", 0.25f * Susto.Bajo);
            Say("(Kila chilla con la luz en los ojos y se esconde detrás del panel.)", 3f);
        }

        bool LampOnKila()
        {
            if (shotDir != null) return testLamp;   // en la prueba no se mueve el ratón: se simula la linterna encima
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            // vale cualquier punto entre su cabeza y su cintura
            Vector3 waist = kilaSpot - (kila != null ? kila.transform.up : Vector3.up) * 0.45f;
            for (int i = 0; i <= 3; i++)
            {
                Vector3 p = Vector3.Lerp(kilaSpot, waist, i / 3f);
                if (Vector3.Cross(ray.direction, p - ray.origin).magnitude < 0.3f) return true;
            }
            return false;
        }

        /// <summary>Para las pruebas: si Kila se ve en la vista PANEL (dentro del encuadre y sin nada delante).</summary>
        bool KilaVisible(out string why)
        {
            Quaternion q = Quaternion.LookRotation(targets[KilaView] - eye);
            Vector3 local = Quaternion.Inverse(q) * (kilaSpot - eye);
            float halfV = cam.fieldOfView * 0.5f * Mathf.Deg2Rad, halfH = Mathf.Atan(Mathf.Tan(halfV) * cam.aspect);
            float vx = Mathf.Atan2(local.x, local.z) / halfH, vy = Mathf.Atan2(local.y, local.z) / halfV;
            Vector3 dir = kilaSpot - eye;
            bool blocked = Physics.Raycast(eye + dir.normalized * 0.4f, dir.normalized, out RaycastHit hit, dir.magnitude - 0.6f)
                           && (kila == null || !hit.transform.IsChildOf(kila.transform));
            why = $"encuadre x={vx:0.00} y={vy:0.00}" + (blocked ? " tapada por " + hit.transform.name : "");
            return local.z > 0f && Mathf.Abs(vx) < 0.9f && Mathf.Abs(vy) < 0.85f && !blocked;
        }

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
            foreach (var e in kilaEyes) e.SetActive(KilaIn);
            if (!KilaIn) return;
            PlaceKila();
            // los ojos, brillando en su cara (hacia Mikel)
            Vector3 toEye = StationFind.Flat(eye - kilaSpot).normalized, side = Vector3.Cross(Vector3.up, toEye);
            for (int i = 0; i < 2; i++) kilaEyes[i].transform.position = kilaSpot + toEye * KilaEyeFront + side * (i == 0 ? -0.05f : 0.05f);
        }

        const float KilaEyeFront = 0.12f;

        /// <summary>La linterna le ha dado el tiempo que hace falta (LinternaCoro): se va por el pasillo.</summary>
        void CoroLeaves()
        {
            float eff = luz.Eff;
            coroAtDoor = false;
            CoroCamino.Irse(coro, eye);
            chantSrc.Stop();
            AmbienceController.PlayOneShot("coro_canto", 0.6f, 0.7f);
            coroNext = Time.time + Random.Range(25f, 40f) * (0.45f + eff / 0.6f);
            Say(eff < 0.3f ? "(Se tapan la cara los tres. Esta vez les ha costado apartarse de la luz.)" : "(Se tapan la cara los tres. Las voces se apagan y se alejan por el pasillo.)", 4f);
        }

        void Die(string text)
        {
            if (phase == Phase.Dead) return;
            phase = Phase.Dead; phaseT = 0f; deathText = text;
            chantSrc.Stop(); staticSrc.Stop(); kilos.Callar(); Cursor.visible = true;
            Susto.Sonar(Night.Clip(text.Contains("CORO") ? "sfx/stinger_coro" : text.Contains("KILA") ? "sfx/stinger_mascota" : "sfx/stinger_locutor"));
        }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f; kilos.Callar(); Cursor.visible = true;
            chantSrc.Stop();
            Sfx("sfx/chime", 0.8f);
            if (Flow.Active && !AutoShot.Active && System.Array.TrueForAll(decoded, d => d)) Flow.SetFlag("n6_auditoria");
        }

        // ------------------------------------------------------------------ Mandos en pantalla (solo ratón)
        static Rect ArrowRect(int dir) => dir < 0
            ? new Rect(GuiKit.Left + 12f, GuiKit.H / 2f - 55f, 58f, 110f)
            : new Rect(GuiKit.Right - 70f, GuiKit.H / 2f - 55f, 58f, 110f);
        static Rect TabRect(int i) => new Rect(GuiKit.W / 2f - 2f * 182f + i * 182f + 2f, GuiKit.Top + 34f, 178f, 26f);
        Rect pista;      // el mando de tracking, en la imagen de KILOS
        static Rect WalkieRect => new Rect(GuiKit.Right - 270f, GuiKit.Bottom - 132f, 246f, 108f);
        static Rect DialDown => new Rect(WalkieRect.x + 10f, WalkieRect.y + 68f, 108f, 32f);
        static Rect DialUp => new Rect(WalkieRect.x + 128f, WalkieRect.y + 68f, 108f, 32f);

        void ClickAt(Vector2 m)
        {
            if (ArrowRect(-1).Contains(m)) { SetView(view - 1); return; }
            if (ArrowRect(1).Contains(m)) { SetView(view + 1); return; }
            for (int i = 0; i < 4; i++) if (TabRect(i).Contains(m)) { if (i != view) SetView(i); return; }
        }

        static void DrawButton(Rect r, string label, int size, bool active = false)
        {
            bool hot = r.Contains(GuiKit.Mouse);
            Color ink = GuiKit.Hex("#e8e2c8");
            GuiKit.Fill(r, hot ? new Color(0.78f, 0.86f, 0.74f, 0.9f) : active ? new Color(0.25f, 0.32f, 0.2f, 0.8f) : new Color(0f, 0f, 0f, 0.55f));
            GuiKit.Stroke(r, new Color(ink.r, ink.g, ink.b, 0.5f), 1f);
            GuiKit.Text(label, r.center.x, r.center.y + size * 0.4f, size, hot ? Color.black : ink, 1, true, !hot);
        }

        /// <summary>Walkie con su frecuencia, ◀ ▶ y la barra SEÑAL (indicador de lo cerca que estás de la voz del Locutor).</summary>
        void DrawWalkie(Color ink, Color dim, Color red)
        {
            GuiKit.DialogBox(WalkieRect);
            GuiKit.Text("WALKIE", WalkieRect.x + 12f, WalkieRect.y + 20f, 12, dim, 0, true, false);
            GuiKit.Text(Walkie.ToString("0") + " kHz", WalkieRect.center.x + 30f, WalkieRect.y + 24f, 22, ink, 1, true, false);
            var bar = new Rect(WalkieRect.x + 12f, WalkieRect.y + 36f, WalkieRect.width - 24f, 22f);
            GuiKit.Fill(bar, new Color(0f, 0f, 0f, 0.6f));
            float s = Signal;
            Color sc = s > 0.94f ? GuiKit.Hex("#8cf0a0") : Color.Lerp(red, GuiKit.Hex("#e8c860"), s);
            GuiKit.Fill(new Rect(bar.x + 2f, bar.y + 2f, (bar.width - 4f) * s, bar.height - 4f), sc);
            GuiKit.Text(LocutorIn ? (s > 0.94f ? "¡SU VOZ!" : "SEÑAL") : "SIN SEÑAL", bar.center.x, bar.center.y + 5f, 12, LocutorIn ? Color.black : dim, 1, true, false);
            if (LocutorIn && locHeld > 0f) GuiKit.Fill(new Rect(bar.x, bar.yMax, bar.width * Mathf.Clamp01(locHeld / 1.5f), 3f), GuiKit.Hex("#8cf0a0"));
            GuiKit.MinimalButton(DialDown, "◀", 16, DialDown.Contains(GuiKit.Mouse) && Input.GetMouseButton(0));
            GuiKit.MinimalButton(DialUp, "▶", 16, DialUp.Contains(GuiKit.Mouse) && Input.GetMouseButton(0));
        }

        string Corrupt(string s, float amount)
        {
            if (amount <= 0.01f) return s;
            var b = new System.Text.StringBuilder(s);
            var rnd = new System.Random(Mathf.FloorToInt(Time.time * 12f));
            const string junk = "▓▒░#%&@¿?";
            for (int i = 0; i < b.Length; i++) if (b[i] != ' ' && rnd.NextDouble() < amount) b[i] = junk[rnd.Next(junk.Length)];
            return b.ToString();
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || shotClean) return;
            GuiKit.BeginVirtual();
            Color ink = GuiKit.Hex("#e8e2c8"), dim = GuiKit.Hex("#8f8a76"), red = GuiKit.Hex("#d24030");
            float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phaseT)));
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT, "noche6");   // 04-12: pantalla de muerte
                else GuiKit.Text("6 AM", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phaseT > 2.5f) GuiKit.Text("Haz clic para " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (phase == Phase.Walk) Objetivo.Pintar("Ve a la sala de control");
            bool pc = phase == Phase.Static && view == 0; if (pc && kilos.PintaFija()) return;
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub)) { float sx = pc ? Kilos.Hueco.center.x : cx, sy = GuiKit.Bottom - (pc ? 56f : 120f); if (pc) GuiKit.Fill(new Rect(sx - 410f, sy - 24f, 820f, 16f + GuiKit.WrappedHeight(sub, 800f, 20)), new Color(0f, 0f, 0f, 0.8f)); GuiKit.Wrapped(sub, sx - (pc ? 400f : 420f), sy, pc ? 800f : 840f, 20, ink, 1f, 1); }
            if (phase != Phase.Static) return;
            int h = Mathf.FloorToInt(Hour);
            GuiKit.Text((h == 0 ? 12 : h) + " AM", GuiKit.Right - 36f, GuiKit.Top + 64f, 44, GuiKit.Hex("#e9e6d6"), 2, true);
            GuiKit.Text(ViewNames[view], cx, GuiKit.Top + 22f, 22, ink, 1, true);
            for (int i = 0; i < 4; i++) DrawButton(TabRect(i), ViewNames[i], 13, i == view);
            DrawButton(ArrowRect(-1), "◀", 30);
            DrawButton(ArrowRect(1), "▶", 30);
            DrawWalkie(ink, dim, red);
            talk.Draw();
        }

        /// <summary>Un bloque de la cinta, en su ventana: el texto torcido, la onda y el mando de TRACKING. La onda es cuadrada cuando está en su sitio.</summary>
        void PintaBloque(int i, Kilos.Ventana v, Rect d, string q)
        {
            bool va = openBlock == i; Color verde = GuiKit.Hex("#8cf0a0"); var t = new Rect(d.x + 12f, d.y + 12f, d.width - 24f, d.height - 186f); kilos.Redondo(t, 6f, GuiKit.Hex("#07150c"));
            float off = Mathf.Abs(tracking - trackTarget), noise = decoded[i] ? 0f : va ? Mathf.Clamp01(off * 3f + 0.05f) : 0.9f;
            kilos.Tx(Corrupt(Blocks[i], noise), new Rect(t.x + 22f, t.y + 18f, t.width - 44f, t.height - 30f), 21, verde, TextAnchor.UpperLeft, false, true);
            var onda = new Rect(d.x + 12f, t.yMax + 12f, d.width - 24f, 74f); kilos.Redondo(onda, 6f, GuiKit.Hex("#07150c"));
            for (int k = 0; k < 64; k++) { float u = k / 64f, hi = k % 8 < 4 ? 1f : -1f, y = onda.center.y - hi * 20f + (decoded[i] ? 0f : Mathf.Sin(u * 64f + Time.time * 9f) * off * 70f); kilos.Caja(new Rect(onda.x + 6f + u * (onda.width - 12f), Mathf.Clamp(y, onda.y + 4f, onda.yMax - 6f), (onda.width - 12f) / 64f, 2.5f), verde); }
            kilos.Tx(decoded[i] ? "Leído" : "Tracking", new Rect(d.x + 16f, onda.yMax + 6f, 200f, 26f), 16, GuiKit.Hex("#1b1b22"), TextAnchor.MiddleLeft, true); pista = new Rect(d.x + 24f, onda.yMax + 40f, d.width - 48f, 30f); kilos.Z(pista, "tracking" + q, () => { }, v);
            kilos.Redondo(new Rect(pista.x - 8f, pista.center.y - 5f, pista.width + 16f, 10f), 5f, GuiKit.Hex("#8a93a8")); float x = pista.x + pista.width * (va && !decoded[i] ? tracking : 0.5f); kilos.Redondo(new Rect(x - 10f, pista.y - 2f, 20f, 34f), 5f, GuiKit.Hex("#3b5a94")); kilos.Redondo(new Rect(x - 8.5f, pista.y - 0.5f, 17f, 31f), 4f, GuiKit.Hex("#f4f3ec"));
        }

        // ------------------------------------------------------------------ Pruebas (-dfcontrol -dfshot <dir>)
        string shotDir;
        int shotN;
        float shotAt;
        bool shotClean;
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
            if (shotDir == null || Time.time < shotAt) return;
            coroNext = Mathf.Max(coroNext, Time.time + 5f);   // que no llegue mientras se capturan las vistas
            if (!LocutorIn) locNext = Mathf.Max(locNext, Time.time + 5f);
            if (!KilaIn) kilaNext = Mathf.Max(kilaNext, Time.time + 5f);
            if (shotN < 8)
            {
                int v = shotN / 2;
                if (shotN % 2 == 0) { SetView(v); shotAt = Time.time + 2f; }
                else { DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_" + v + ".png")); shotAt = Time.time + 0.3f; }
                shotN++;
                return;
            }
            if (shotN == 8)
            {
                shotN++;
                StartCoroutine(Checks());
            }
        }

        System.Collections.IEnumerator Checks()
        {
            // Charla con R. (en las pruebas no corre sola)
            talk.TestRun(); talk.Tick(99f, true);
            Check("charla con R.: con una amenaza encima, las respuestas esperan", talk.Choosing);
            yield return new WaitForSeconds(0.2f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_charla.png"));
            yield return new WaitForSeconds(0.2f);
            Check("charla con R.: un clic elige la respuesta", talk.Click(StoryTalk.TestOption(0)) && !talk.Choosing && !talk.Done);
            talk.TestRun(); Check("charla con R.: contesta y termina", talk.Done);
            int v0 = view;
            ClickAt(ArrowRect(1).center); Check("flecha ▶ cambia a la vista siguiente", view == (v0 + 1) % 4);
            ClickAt(TabRect(0).center); Check("pestaña TERMINAL", view == 0);
            var bq = kilos.Busca("CINTA_13-11-83/BLOQUE_1"); kilos.AbreYa(bq.padre); yield return new WaitForSeconds(0.3f); DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_kilos.png")); yield return new WaitForSeconds(0.2f);
            kilos.AbreYa(bq); yield return null; Check("el terminal es KILOS y el bloque se abre en su ventana", openBlock == 0);
            SetTracking(trackTarget);
            yield return new WaitForSeconds(1.8f);
            Check("el tracking en su sitio descifra el bloque", decoded[0]);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_terminal.png"));
            yield return new WaitForSeconds(0.3f);
            yield return KilaBosque.Prueba(kilos, Check, f => DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_" + f + ".png")));
            ClickAt(TabRect(1).center); Check("pestaña PUERTA", view == 1);
            coroNext = Time.time; yield return null; yield return null;
            Check("el Coro llega a la puerta", coroAtDoor);
            yield return new WaitForSeconds(2f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_coro.png"));
            yield return new WaitForSeconds(0.3f);
            float n0 = luz.Need;
            ClickAt(TabRect(0).center); testLamp = true; yield return new WaitForSeconds(1.8f);
            Check("alumbrando desde otra vista, el Coro no se va", coroAtDoor);
            ClickAt(TabRect(1).center); yield return new WaitForSeconds(0.6f);
            Check("un destello corto no basta", coroAtDoor);
            yield return new WaitForSeconds(1.3f); testLamp = false;
            Check("la linterna sobre el Coro lo echa", !coroAtDoor);
            Check("la próxima vez aguanta más la luz (" + n0.ToString("0.0") + " → " + luz.Need.ToString("0.0") + " s)", luz.Need > n0 + 0.3f);
            // el Locutor tras el cristal de la CABINA: se le echa con su frecuencia en el walkie
            coroNext = Time.time + 999f;
            ClickAt(TabRect(3).center);
            locNext = Time.time; yield return null; yield return null;
            Check("el Locutor aparece tras el cristal de la cabina", LocutorIn && (locutor == null || locutor.activeSelf));
            Walkie = LocutorFreq + 200f; yield return null;
            float sFar = Signal;
            Walkie = LocutorFreq + 60f; yield return null;
            Check("la barra SEÑAL sube al acercarse (" + sFar.ToString("0.00") + " → " + Signal.ToString("0.00") + ")", Signal > sFar + 0.3f);
            yield return new WaitForSeconds(1f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_locutor.png"));
            yield return new WaitForSeconds(0.3f);
            Check("fuera de su frecuencia no se va", LocutorIn);
            ClickAt(DialDown.center);   // un clic no rompe nada
            Walkie = LocutorFreq;
            yield return new WaitForSeconds(1.8f);
            Check("manteniendo su frecuencia 1,5 s se va", !LocutorIn);
            // Kila asomada por el rincón del PANEL: se la ve y la linterna encima la echa
            ClickAt(TabRect(KilaView).center);
            kilaNext = Time.time; yield return null; yield return null;
            Check("Kila aparece en la vista PANEL", KilaIn && view == KilaView);
            Check("Kila tiene su modelo (no solo los ojos)", kila != null && kila.activeSelf);
            yield return new WaitForSeconds(1.5f);
            bool seen = KilaVisible(out string why);
            Check("Kila se ve en el PANEL (" + why + ")", seen);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "control_kila.png"));
            yield return new WaitForSeconds(0.3f);
            ClickAt(TabRect(0).center); yield return new WaitForSeconds(0.2f);
            testLamp = true;
            yield return new WaitForSeconds(1.6f);
            Check("con la linterna desde otra vista no se va", KilaIn);
            ClickAt(TabRect(KilaView).center);
            yield return new WaitForSeconds(1.6f);
            testLamp = false;
            for (float hasta = Time.time + 3f; Time.time < hasta && kila != null && kila.activeSelf; ) yield return null;   // se va andando
            Check("la linterna encima (vista PANEL) la echa", !KilaIn && (kila == null || !kila.activeSelf));
            locNext = kilaNext = Time.time + 999f;
            ClickAt(TabRect(1).center);
            coroNext = Time.time; yield return null; yield return null;
            coroSince -= CoroWindow;   // sin alumbrarlo a tiempo
            yield return null; yield return null;
            Check("si no se le echa a tiempo, GAME OVER", phase == Phase.Dead);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("modo=control (noche 6)");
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
