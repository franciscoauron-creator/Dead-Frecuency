// Noche 8 · La cinta, en 3D (02-12-2026, propuesta de las noches 6-10): Mikel pasa la noche en la cabina del Estudio A
// con el magnetófono del directo del 83 (880). Cuatro vistas fijas: PLETINA, ESCENARIO (el Locutor en su micro),
// BUTACAS (Kila salta de fila en fila si no la miras) y PUERTA del fondo (el Coro).
// · Para que suene la cinta hay que MANTENER pulsado REPRODUCIR. La tensión sube mientras suena; si entra en rojo la
//   cinta se parte y hay que empalmarla arrastrando un extremo hasta el otro. Mientras suena, el Coro se irrita y viene antes.
// · Kila avanza una fila cada pocos segundos si no se mira a las butacas; mirándola un rato retrocede. En la primera fila, ataca.
// · El Coro llega por la puerta del fondo: CALMAR (se gasta, como en la noche 6). Al calmarlo canta MEDIA 873.
// · Se gana a las 6 AM. Escuchar la cara A entera deja la bandera n8_cara_a.
// Solo ratón. Va sobre la escena del paseo (Flow.IsWalkNight incluye la 8).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class CabinaNight : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcabina") >= 0 && SceneManager.GetActiveScene().name != Flow.WalkScene)
            {
                SceneManager.LoadScene(Flow.WalkScene);
                return;
            }
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (!ShouldRun() || SceneManager.GetActiveScene().name != Flow.WalkScene || FindAnyObjectByType<CabinaNight>() != null) return;
            new GameObject("CabinaNight").AddComponent<CabinaNight>();
        }

        public static bool ShouldRun()
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfcabina") >= 0) return true;
            return Flow.Active && Flow.CurrentNight == 8;
        }

        enum Phase { Walk, Enter, Static, Dead, Won }
        Phase phase = Phase.Walk;
        float phaseT;
        static readonly string[] ViewNames = { "PLETINA", "ESCENARIO", "BUTACAS", "PUERTA" };
        FirstPersonWalker walker;
        Camera cam;
        Light lamp;
        int view;
        Vector3 eye, booth;
        Vector3[] targets;
        Quaternion camTarget;
        Vector3 camFrom;
        Quaternion camFromRot;
        AudioSource sfxSrc, chantSrc, tapeSrc;

        const float HourSecs = 50f;
        float clock;
        public float Hour => Mathf.Clamp(clock / HourSecs, 0f, 6f);

        // Cinta.
        const float TapeLength = 90f;
        public float Progress { get; private set; }   // 0..1 de la cara A
        public float Tension { get; private set; }
        public bool Broken { get; private set; }
        bool playing;
        float spliceX;            // posición del extremo que se arrastra (0..1)
        bool dragSplice;

        // Kila en las butacas: fila 0 (fondo) .. 5 (primera fila: ataca).
        public int KilaRow { get; private set; }
        float kilaNext, watchedFor;
        GameObject[] kilaEyes;

        // El Coro.
        GameObject coro, locutor;
        bool coroAtDoor;
        float coroNext, coroSince;
        int calmUses;
        float lastCalm = -999f;
        bool sangMedia;
        const float CoroWindow = 12f, CalmRecovery = 40f;

        // Lo que se oye en la cara A según avanza (voces: voice/n8_cinta_<i>; las acotaciones no llevan voz).
        static readonly (float at, string text)[] TapeCues =
        {
            (0.05f, "Locutor (cinta): «¡Buenas noches, Kilohercio! ¡Cuánta gente! No se me vaya nadie.»"),
            (0.18f, "(Risas. Aplausos sueltos, de personas.)"),
            (0.32f, "Locutor (cinta): «Caballero de la fila cuatro, siéntese. ¿No? Entonces cerremos, que hay corriente.»"),
            (0.50f, "R. (cinta, lejos): «¡Corta! ¡Que cortes!»"),
            (0.64f, "(Aplausos iguales, uno detrás de otro. Debajo, golpes. Muchos golpes.)"),
            (0.80f, "Mikel: «Eso no son aplausos.»"),
        };
        int tapeCue;
        StoryTalk talk;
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
            tapeSrc = StationFind.MakeSource(gameObject, 0f, true);
            tapeSrc.clip = Night.Clip("loop/static");
            Vector3 C(string n, Vector3 fb) { Transform t = StationFind.Find(n); if (t == null) return fb; var r = t.GetComponent<Renderer>(); return r != null ? r.bounds.center : t.position; }
            booth = C("booth_console_top", new Vector3(-4f, 1f, 35f));
            Vector3 deck = booth;   // el magnetófono del directo va sobre la consola de la cabina (reel_deck es el del control)
            Vector3 stage = C("Anchor_estudio_locutor", booth + Vector3.forward * 6f);
            Vector3 seats = C("Spawn_estudio_butacas", booth + Vector3.forward * 4f);
            Vector3 back = C("Spawn_estudio_entrada", booth + Vector3.right * 4f);
            // El ojo, pegado al cristal de la cabina (entre la consola y la esquina de los dos cristales) para ver la sala.
            Vector3 gn = C("booth_glass_n", booth), gw = C("booth_glass_w", booth);
            Vector3 corner = new Vector3(gw.x, booth.y, gn.z);
            eye = Vector3.Lerp(new Vector3(booth.x, booth.y, booth.z), corner, 0.55f) + Vector3.up * 0.6f;
            targets = new[] { deck, stage + Vector3.up * 1.3f, seats + Vector3.up * 0.6f, back + Vector3.up * 1.4f };
            Debug.Log("[Cabina] cabina " + booth + " pletina " + deck + " escenario " + stage + " butacas " + seats + " fondo " + back
                      + " cristal_n " + C("booth_glass_n", Vector3.zero) + " cristal_w " + C("booth_glass_w", Vector3.zero) + " techo " + C("booth_roof", Vector3.zero) + " ojo " + eye);
            if (ArchivoNight.LocutorPrefab != null)
                locutor = ArchivoNight.Spawn(ArchivoNight.LocutorPrefab, stage, Quaternion.LookRotation(StationFind.Flat(eye - stage)));
            N8Drips.Ensure(gameObject).Eye = eye;   // goteras del estudio (N8_Gotera_*), 04-12-2026
            Say("Mikel: «Desde aquí los contó.»" + (Flow.Active && Flow.HasFlag("n7_doc0_real") ? " «Sesenta y cuatro, ponía en la escaleta que imprimí.»" : Flow.Active && Flow.HasFlag("n7_doc0_falso") ? " «La escaleta decía que todo acabó a la una, sin incidencias. Entonces, ¿por qué está esta cinta aquí?»" : ""), 7f);
            StoryTalk.Voice(sfxSrc, "n8_mikel");
            talk = new StoryTalk(gameObject, "n8_charla", 3f, Say, new[]
            {
                "R. (walkie): «Estás en mi silla. La oigo crujir.»",
                "R. (walkie): «Está vieja, la cinta. Si la fuerzas, se parte. Yo la he partido cuatro veces, siempre en el mismo sitio.»",
            });
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-dfcabina") >= 0 && walker != null)
            {
                var cc = walker.GetComponent<CharacterController>();
                cc.enabled = false; walker.transform.position = new Vector3(eye.x, booth.y - 0.9f, eye.z); cc.enabled = true;
            }
            int i = System.Array.IndexOf(args, "-dfshot");
            if (i >= 0 && i + 1 < args.Length) { shotDir = args[i + 1]; Application.logMessageReceived += OnLog; }
        }

        void OnDestroy() { DFBrightness.ExtraEV = 0f; Application.logMessageReceived -= OnLog; }
        void Say(string s, float secs) { sub = s; subUntil = Time.time + secs; }
        void Sfx(string id, float v = 1f) { if (AmbienceController.IsKeyClick(id)) return; StationFind.PlayOneShot(sfxSrc, Night.Clip(id), v); }

        void Update()
        {
            if (PauseMenu.Paused) return;
            phaseT += Time.deltaTime;
            switch (phase)
            {
                case Phase.Walk:
                    if (walker != null && Vector3.Distance(StationFind.Flat(walker.transform.position), StationFind.Flat(eye)) < 2f) BeginEnter();
                    break;
                case Phase.Enter:
                    float k = Mathf.SmoothStep(0f, 1f, phaseT / 1.5f);
                    cam.transform.position = Vector3.Lerp(camFrom, eye, k);
                    cam.transform.rotation = Quaternion.Slerp(camFromRot, Quaternion.LookRotation(targets[0] - eye), k);
                    if (phaseT > 1.6f)
                    {
                        phase = Phase.Static; phaseT = 0f; SetView(0);
                        coroNext = Time.time + Random.Range(40f, 55f);
                        kilaNext = Time.time + Random.Range(6f, 10f);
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
            GetComponent<N8Drips>()?.HideNear(eye);
            walker.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            cam.transform.SetParent(null, true);
            cam.useOcclusionCulling = false;
            foreach (var fl in cam.GetComponentsInChildren<Light>(true)) fl.enabled = false;
            camFrom = cam.transform.position; camFromRot = cam.transform.rotation;
            var lg = new GameObject("cabina_linterna");
            lamp = DFLight.Add(lg, LightType.Spot, 3f);
            lamp.spotAngle = 22f; lamp.innerSpotAngle = 10f; lamp.range = 14f; lamp.intensity *= 3f;
            lamp.color = new Color(1f, 0.92f, 0.78f);
            // Las válvulas del magnetófono: un brillo ámbar sobre la pletina para orientarse.
            var vg = new GameObject("cabina_valvulas");
            vg.transform.position = targets[0] + Vector3.up * 0.4f;
            Light vl = DFLight.Add(vg, LightType.Point, 0.8f);
            vl.color = new Color(1f, 0.6f, 0.3f); vl.range = 2.5f; vl.shadows = LightShadows.None;
            DFBrightness.ExtraEV = -0.4f;
        }

        void SetView(int v)
        {
            view = (v + 4) % 4;
            camTarget = Quaternion.LookRotation(targets[view] - eye);
            Sfx("sfx/cam_" + Random.Range(0, 3), 0.35f);
        }

        float CalmEfficacy()
        {
            int back = Mathf.FloorToInt((Time.time - lastCalm) / CalmRecovery);
            if (back > 0 && calmUses > 0) { calmUses = Mathf.Max(0, calmUses - back); lastCalm += back * CalmRecovery; }
            return Mathf.Pow(0.6f, calmUses);
        }

        void UpdateStatic()
        {
            float dt = Time.deltaTime;
            clock += dt;
            cam.transform.position = eye;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, camTarget, dt * 8f);
            Ray ray = shotDir != null ? new Ray(eye, targets[view] - eye) : cam.ScreenPointToRay(Input.mousePosition);
            Vector3 from = eye - cam.transform.right * 0.15f - Vector3.up * 0.1f;
            Vector3 at = LampHit(ray, 40f);
            lamp.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));

            ReadInput();
            if (shotDir == null) talk.Tick(dt, coroAtDoor);

            // Cinta: suena solo con REPRODUCIR pulsado y sin romper.
            bool sounding = playing && !Broken && Progress < 1f;
            if (sounding)
            {
                Progress = Mathf.Min(1f, Progress + dt / TapeLength);
                Tension += dt * (0.09f + 0.08f * Mathf.PerlinNoise(Time.time * 0.7f, 2.2f));
                if (!coroAtDoor) coroNext -= dt * 0.6f;   // la cinta irrita al Coro
                if (tapeCue < TapeCues.Length && Progress >= TapeCues[tapeCue].at)
                {
                    if (!talk.Done) talk.Stop();   // la cinta manda: R. se calla para escucharla
                    string line = TapeCues[tapeCue].text;
                    Say(line, StoryTalk.Seconds(line, StoryTalk.Voice(sfxSrc, "n8_cinta_" + tapeCue)));
                    tapeCue++;
                }
                if (Progress >= 1f) { Say("(Se acaba la cara A. Falta la otra.)", 5f); Sfx("sfx/chime", 0.4f); }
                if (Tension >= 1f) { Broken = true; spliceX = 0.15f; Sfx("sfx/bang_0", 0.5f); Say("(¡Clac! La cinta se ha partido.)", 3f); }
            }
            else Tension = Mathf.Max(0f, Tension - dt * 0.25f);
            if (sounding != tapeSrc.isPlaying) { if (sounding) { tapeSrc.volume = 0.12f; tapeSrc.Play(); } else tapeSrc.Stop(); }

            // Kila.
            if (view == 2) { watchedFor += dt; if (watchedFor >= 2f && KilaRow > 0) { KilaRow--; watchedFor = 0f; kilaNext = Time.time + Random.Range(6f, 10f); } }
            else watchedFor = 0f;
            if (view != 2 && Time.time >= kilaNext)
            {
                KilaRow++;
                kilaNext = Time.time + Random.Range(6f, 10f);
                Sfx("sfx/step_" + Random.Range(0, 3), 0.3f);
                if (KilaRow >= 5) Die("KILA TE HA ALCANZADO");
            }
            PlaceKilaEyes();

            // El Coro.
            if (!coroAtDoor && Time.time >= coroNext) CoroArrives();
            if (coroAtDoor && Time.time - coroSince > CoroWindow) Die("EL CORO TE HA ENCONTRADO");

            if (clock >= 6f * HourSecs && phase == Phase.Static) Win();
        }

        /// <summary>Punto al que apunta la linterna: el primer choque que no sea un cristal (el de la cabina no la para).</summary>
        internal static Vector3 LampHit(Ray ray, float max)
        {
            var hits = Physics.RaycastAll(ray, max);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                string n = h.transform.name.ToLowerInvariant();
                if (n.Contains("glass") || n.Contains("cristal")) continue;
                return h.point;
            }
            return ray.GetPoint(max * 0.5f);
        }

        /// <summary>Dos destellos de ojos entre las butacas, en la fila de Kila (de la del fondo a la primera).</summary>
        bool kilaEyesSet; float kilaEyesT = 1f; Vector3 kilaEyesNow, kilaEyesFrom, kilaEyesTo;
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
            Vector3 seats = targets[2] - Vector3.up * 0.6f, toEye = StationFind.Flat(eye - seats).normalized, side = Vector3.Cross(Vector3.up, toEye);
            Vector3 p = seats + toEye * (KilaRow - 2f) * 1.15f + Vector3.up * 0.8f + side * (KilaRow % 2 == 0 ? 1.1f : -1.1f);   // filas cada 1,15 m y pasillo de 1,6 m (estudio de la noche 8, 04-12-2026)
            // 29-12: los ojos van de una fila a otra a saltitos en vez de cambiar de sitio de golpe
            if (!kilaEyesSet) { kilaEyesSet = true; kilaEyesNow = kilaEyesFrom = kilaEyesTo = p; }
            if ((p - kilaEyesTo).sqrMagnitude > 0.01f) { kilaEyesFrom = kilaEyesNow; kilaEyesTo = p; kilaEyesT = 0f; }
            kilaEyesT = Mathf.Min(1f, kilaEyesT + Time.deltaTime / 1.1f);
            kilaEyesNow = Vector3.Lerp(kilaEyesFrom, kilaEyesTo, Mathf.SmoothStep(0f, 1f, kilaEyesT)) + Vector3.up * (0.16f * Mathf.Abs(Mathf.Sin(kilaEyesT * Mathf.PI * 3f)));
            for (int i = 0; i < 2; i++) kilaEyes[i].transform.position = kilaEyesNow + side * (i == 0 ? -0.06f : 0.06f);
        }

        void CoroArrives()
        {
            coroAtDoor = true; coroSince = Time.time;
            if (ArchivoNight.CoroPrefab != null && coro == null)
                coro = ArchivoNight.Spawn(ArchivoNight.CoroPrefab, targets[3] - Vector3.up * 1.4f, Quaternion.LookRotation(StationFind.Flat(eye - targets[3])));
            Marcha.Llegar(coro, eye);
            chantSrc.volume = 0.5f * GameSettings.Music; chantSrc.Play();
            Say("(Tres voces en la puerta del fondo del estudio.)", 4f);
        }

        void Calm()
        {
            if (!coroAtDoor || view != 3) { Sfx("sfx/click_2", 0.4f); return; }
            float eff = CalmEfficacy();
            calmUses++; lastCalm = Time.time;
            coroAtDoor = false;
            Marcha.Irse(coro, eye);
            chantSrc.Stop();
            AmbienceController.PlayOneShot("jingle", 0.7f);
            coroNext = Time.time + Random.Range(25f, 40f) * (0.45f + eff);
            if (!sangMedia) { sangMedia = true; Say("Prieto (voz media): «El mío va flojo de tensión. Ocho… siete… tres. Ya está. Ya no me pesa.»", 8f); StoryTalk.Voice(sfxSrc, "coro_873"); }
            else Say(eff < 0.4f ? "(La sintonía apenas le hace efecto.)" : "(Las tres voces se alejan.)", 3f);
        }

        void Die(string text)
        {
            if (phase == Phase.Dead) return;
            phase = Phase.Dead; phaseT = 0f; deathText = text;
            chantSrc.Stop(); tapeSrc.Stop();
            Sfx(text.Contains("CORO") ? "sfx/stinger_coro" : "sfx/stinger_locutor", 1f);
        }

        void Win()
        {
            phase = Phase.Won; phaseT = 0f;
            chantSrc.Stop(); tapeSrc.Stop();
            Sfx("sfx/chime", 0.8f);
            if (Flow.Active && !AutoShot.Active)
            {
                if (Progress >= 1f) Flow.SetFlag("n8_cara_a");
                if (sangMedia) Flow.SetFlag("coro_media");
            }
        }

        // ------------------------------------------------------------------ Mandos en pantalla (solo ratón)
        static Rect ArrowRect(int dir) => dir < 0
            ? new Rect(GuiKit.Left + 12f, GuiKit.H / 2f - 55f, 58f, 110f)
            : new Rect(GuiKit.Right - 70f, GuiKit.H / 2f - 55f, 58f, 110f);
        static Rect TabRect(int i) => new Rect(GuiKit.W / 2f - 2f * 182f + i * 182f + 2f, GuiKit.Top + 34f, 178f, 26f);
        static Rect CalmBtn => new Rect(GuiKit.Left + 24f, GuiKit.Bottom - 72f, 190f, 46f);
        static Rect PlayBtn => new Rect(GuiKit.W / 2f - 110f, GuiKit.Bottom - 120f, 220f, 46f);
        static Rect TensionRect => new Rect(GuiKit.W / 2f - 200f, GuiKit.Bottom - 170f, 400f, 14f);
        static Rect SpliceRect => new Rect(GuiKit.W / 2f - 220f, GuiKit.H / 2f - 20f, 440f, 40f);

        void ReadInput()
        {
            if (shotDir != null) return;
            Vector2 m = GuiKit.Mouse;
            bool down = Input.GetMouseButton(0);
            if (Input.GetMouseButtonDown(0)) ClickAt(m);
            playing = view == 0 && down && PlayBtn.Contains(m);
            if (Broken && view == 0)
            {
                if (Input.GetMouseButtonDown(0) && Mathf.Abs(m.x - (SpliceRect.x + SpliceRect.width * spliceX)) < 24f && SpliceRect.Contains(m)) dragSplice = true;
                if (dragSplice && down) DragSplice((m.x - SpliceRect.x) / SpliceRect.width);
                if (!down) dragSplice = false;
            }
        }

        /// <summary>Empalme: el extremo izquierdo se arrastra hasta el derecho (al 85 % del recuadro).</summary>
        void DragSplice(float x)
        {
            spliceX = Mathf.Clamp01(x);
            if (spliceX > 0.8f)
            {
                Broken = false; Tension = 0.4f; dragSplice = false;
                Sfx("sfx/click_3", 0.6f);
                Say("(Empalmada. La cinta vuelve a correr... con un salto.)", 3f);
            }
        }

        void ClickAt(Vector2 m)
        {
            if (ArrowRect(-1).Contains(m)) { SetView(view - 1); return; }
            if (ArrowRect(1).Contains(m)) { SetView(view + 1); return; }
            for (int i = 0; i < 4; i++) if (TabRect(i).Contains(m)) { if (i != view) SetView(i); return; }
            if (CalmBtn.Contains(m)) Calm();
        }

        static void DrawButton(Rect r, string label, int size, bool active = false)
        {
            bool hot = r.Contains(GuiKit.Mouse);
            Color ink = GuiKit.Hex("#e8e2c8");
            GuiKit.Fill(r, hot ? new Color(0.78f, 0.86f, 0.74f, 0.9f) : active ? new Color(0.25f, 0.32f, 0.2f, 0.8f) : new Color(0f, 0f, 0f, 0.55f));
            GuiKit.Stroke(r, new Color(ink.r, ink.g, ink.b, 0.5f), 1f);
            GuiKit.Text(label, r.center.x, r.center.y + size * 0.4f, size, hot ? Color.black : ink, 1, true, !hot);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            Color ink = GuiKit.Hex("#e8e2c8"), dim = GuiKit.Hex("#8f8a76"), red = GuiKit.Hex("#d24030");
            float cx = GuiKit.W / 2f;
            if (phase == Phase.Dead || phase == Phase.Won)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(phaseT)));
                if (phase == Phase.Dead) DeathScreen.Draw(deathText, phaseT, "noche8");   // 04-12: pantalla de muerte
                else GuiKit.Text("6 AM", cx, GuiKit.H / 2f - 30f, 42, ink, 1, true);
                if (phaseT > 2.5f) GuiKit.Text("Haz clic para " + (phase == Phase.Won ? "continuar" : "reintentar la noche"), cx, GuiKit.Bottom - 48f, 18, dim, 1);
                return;
            }
            if (Time.time < subUntil && !string.IsNullOrEmpty(sub)) GuiKit.Wrapped(sub, cx - 420f, GuiKit.Bottom - 230f, 840f, 20, ink, 1f, 1);
            if (phase != Phase.Static) return;
            int h = Mathf.FloorToInt(Hour);
            GuiKit.Text((h == 0 ? 12 : h) + " AM", GuiKit.Right - 36f, GuiKit.Top + 64f, 44, GuiKit.Hex("#e9e6d6"), 2, true);
            GuiKit.Text(ViewNames[view], cx, GuiKit.Top + 22f, 22, ink, 1, true);
            for (int i = 0; i < 4; i++) DrawButton(TabRect(i), ViewNames[i], 13, i == view);
            DrawButton(ArrowRect(-1), "◀", 30);
            DrawButton(ArrowRect(1), "▶", 30);
            DrawButton(CalmBtn, "CALMAR", 16, coroAtDoor);
            float eff = CalmEfficacy();
            var meter = new Rect(CalmBtn.xMax + 14f, CalmBtn.y + 8f, 90f, 30f);
            GuiKit.Fill(meter, new Color(0f, 0f, 0f, 0.55f));
            GuiKit.Fill(new Rect(meter.x + 3f, meter.y + 3f, (meter.width - 6f) * eff, meter.height - 6f), new Color(ink.r, ink.g, ink.b, 0.6f));
            if (view != 0) return;
            // Pletina: progreso de la cara A, tensión (rojo a partir del 80 %), REPRODUCIR y el empalme.
            var prog = new Rect(cx - 200f, GuiKit.Bottom - 196f, 400f, 6f);
            GuiKit.Fill(prog, new Color(0f, 0f, 0f, 0.6f));
            GuiKit.Fill(new Rect(prog.x, prog.y, prog.width * Progress, prog.height), ink);
            GuiKit.Fill(TensionRect, new Color(0f, 0f, 0f, 0.6f));
            GuiKit.Fill(new Rect(TensionRect.x + TensionRect.width * 0.8f, TensionRect.y, TensionRect.width * 0.2f, TensionRect.height), new Color(0.55f, 0.1f, 0.1f, 0.6f));
            GuiKit.Fill(new Rect(TensionRect.x, TensionRect.y + 3f, TensionRect.width * Mathf.Clamp01(Tension), TensionRect.height - 6f), Tension >= 0.8f ? red : ink);
            GuiKit.Text("TENSIÓN", TensionRect.x, TensionRect.y - 6f, 12, dim, 0, true);
            DrawButton(PlayBtn, Broken ? "CINTA ROTA" : "▶  REPRODUCIR", 16, playing);
            if (Broken)
            {
                GuiKit.Fill(SpliceRect, new Color(0f, 0f, 0f, 0.7f));
                float y = SpliceRect.center.y;
                GuiKit.Fill(new Rect(SpliceRect.x, y - 4f, SpliceRect.width * spliceX, 8f), GuiKit.Hex("#5a4632"));
                GuiKit.Fill(new Rect(SpliceRect.x + SpliceRect.width * 0.85f, y - 4f, SpliceRect.width * 0.15f, 8f), GuiKit.Hex("#5a4632"));
                GuiKit.Fill(new Rect(SpliceRect.x + SpliceRect.width * spliceX - 5f, y - 12f, 10f, 24f), ink);
            }
        }

        // ------------------------------------------------------------------ Pruebas (-dfcabina -dfshot <dir>)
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
            if (shotDir == null || Time.time < shotAt) return;
            coroNext = Mathf.Max(coroNext, Time.time + 5f);
            kilaNext = Mathf.Max(kilaNext, Time.time + 5f);
            if (shotN < 8)
            {
                int v = shotN / 2;
                if (shotN % 2 == 0) { SetView(v); shotAt = Time.time + 2f; }
                else { DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "cabina_" + v + ".png")); shotAt = Time.time + 0.3f; }
                shotN++;
                return;
            }
            if (shotN == 8) { shotN++; StartCoroutine(Checks()); }
        }

        System.Collections.IEnumerator Checks()
        {
            talk.TestRun(); Check("charla con R.: dice sus frases y termina", talk.Done);
            ClickAt(TabRect(0).center); Check("pestaña PLETINA", view == 0);
            var drips = GetComponent<N8Drips>();
            Check("goteras del estudio: 7 puntos y ya han caído gotas", drips != null && drips.Count == 7 && drips.Falls > 0);
            float p0 = Progress;
            playing = true;
            yield return new WaitForSeconds(2f);
            Check("con REPRODUCIR pulsado la cinta avanza y se tensa", Progress > p0 && Tension > 0.1f);
            Tension = 0.99f;
            yield return new WaitForSeconds(0.5f);
            playing = false;
            Check("en rojo, la cinta se parte", Broken);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "cabina_rota.png"));
            yield return new WaitForSeconds(0.3f);
            DragSplice(0.9f);
            Check("arrastrando un extremo hasta el otro se empalma", !Broken && Tension < 0.5f);
            ClickAt(TabRect(1).center); Check("pestaña ESCENARIO", view == 1);
            int r0 = KilaRow;
            kilaNext = Time.time; yield return null; yield return null;
            Check("sin mirar las butacas, Kila avanza una fila", KilaRow == r0 + 1);
            ClickAt(TabRect(2).center);
            yield return new WaitForSeconds(2.3f);
            Check("mirándola, Kila retrocede", KilaRow == r0);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "cabina_butacas.png"));
            yield return new WaitForSeconds(0.3f);
            ClickAt(TabRect(3).center);
            coroNext = Time.time; yield return null; yield return null;
            Check("el Coro llega a la puerta del fondo", coroAtDoor);
            yield return new WaitForSeconds(1.5f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(shotDir, "cabina_coro.png"));
            yield return new WaitForSeconds(0.3f);
            ClickAt(CalmBtn.center);
            Check("CALMAR lo retira y canta MEDIA 873", !coroAtDoor && sangMedia);
            ClickAt(TabRect(1).center);
            KilaRow = 4; kilaNext = Time.time; yield return null; yield return null;
            Check("Kila en la primera fila: GAME OVER", phase == Phase.Dead);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("modo=cabina (noche 8)");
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
