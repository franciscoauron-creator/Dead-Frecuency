// Port de src/game/scenes/MenuScene.ts: menú principal con estética de los 80. Cinta VHS en PLAY, logo cromado
// que late con la música, neón "Estación Kilohercio", reloj DOM 13-NOV-1983 23:58 (la cinta del último directo) y un dial de radio AM en el que cada
// opción es una "emisora" (la aguja salta a la que eliges). Modos: principal, noches, ajustes y créditos.
// Los animatrónicos del fondo dicen frases grabadas de vez en cuando (MenuLines).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class MenuController : MonoBehaviour
    {
        public const string GameVersion = "1.3";

        /// <summary>1.2: los del escenario ya no hablan en el menú. Las frases (MenuLines) y el código se guardan
        /// para usarlos en otro sitio: basta con poner esto a true.</summary>
        const bool MenuVoices = false;

        const float W = GuiKit.W, H = GuiKit.H;
        static readonly Rect Dial = new Rect(130, 640, 1020, 58);   // dial lineal de la 1.1 (ya no se dibuja)
        const float FMin = 530f, FMax = 1700f;

        // 1.2: ruleta circular. Las opciones van en el borde y giran; la elegida queda bajo el indicador rojo de arriba.
        static readonly Vector2 KnobC = new Vector2(640, 660);
        const float KnobR = 88f, LabelR = 146f, Step = 46f;
        float dialPos;   // posición animada de la ruleta (en opciones)
        static readonly Vector2 OnAir = new Vector2(628, 103);
        static readonly Rect SettingsPanel = new Rect((W - 760) / 2, 90, 760, 520);
        static readonly string[] SettingKeys = { "master", "music", "voices", "brightness", "fullscreen" };
        static readonly string[] SettingLabels = { "VOLUMEN GENERAL", "MÚSICA", "VOCES", "BRILLO", "PANTALLA COMPLETA" };

        static readonly string[] Credits =
        {
            "DEAD FREQUENCY",
            "",
            "Un juego de terror en la Estación Kilohercio.",
            "Historia original del autor del juego.",
            "Oficina, estación y animatrónicos modelados en Blender.",
            "Voces generadas con ElevenLabs y procesadas como radio.",
            "Música del menú «Menu Arpeggio»: del autor del juego.",
            "",
            "Modelos y texturas: Poly Haven (polyhaven.com) · CC0",
            "Efectos de sonido de Kenney (kenney.nl) · CC0",
            "Ratón a los bordes: mirar · ESPACIO: cámaras · R: radio",
            "Q / E: puertas · A / D: luces · ESC / P: pausa",
        };
        static readonly Rect CreditsPanel = new Rect((W - 760) / 2, 110, 760, 420);

        enum Mode { Main, Nights, Credits, Settings }

        class Station
        {
            public string label;
            public float freq;
            public Action action;
        }

        // ------------------------------------------------------------------ Estado
        MenuAudio audio;
        Texture2D bg;
        readonly List<Station> stations = new List<Station>();
        int sel;
        float needle = 1000f;
        Mode mode = Mode.Main;
        int nightSel = 1, hoverNight = -1;
        float time, trackingAt = 3f;
        bool exited;

        // Latido del título (0..1) y pico reciente de la música.
        float beat, beatPeak = 0.05f;

        // Frases de los animatrónicos.
        float nextLineAt;
        bool speaking;
        MenuSpeaker speechWho;
        string speechText;
        float speechUntil;
        int lastLine = -1;
        bool hasLastWho;
        MenuSpeaker lastWho;

        // Ajustes.
        int settingSel;
        float voicePreviewAt;

        // ------------------------------------------------------------------ Ciclo de vida
        void Awake()
        {
            Flow.Boot();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            audio = gameObject.AddComponent<MenuAudio>();
            bg = Resources.Load<Texture2D>("Menu/menu_bg");
            nextLineAt = 5f + UnityEngine.Random.value * 4f;
            BuildStations();
            dialPos = sel - 0.6f;
            ghostTex = Resources.Load<Texture2D>("Menu/oyente_silueta");
            nextGhostAt = 7f + UnityEngine.Random.value * 6f;
            dripX = new float[18]; dripLen = new float[18]; dripMax = new float[18]; dripSpeed = new float[18];
            for (int i = 0; i < dripX.Length; i++)
            {
                dripX[i] = (i + UnityEngine.Random.Range(0.1f, 0.9f)) / dripX.Length;
                dripMax[i] = UnityEngine.Random.Range(0.04f, 0.42f);
                dripSpeed[i] = UnityEngine.Random.Range(0.004f, 0.02f);
                dripLen[i] = dripMax[i] * UnityEngine.Random.Range(0.2f, 0.7f);
            }
            var args = Environment.GetCommandLineArgs();
            int ti = Array.IndexOf(args, "-dfmenu");
            if (ti >= 0 && ti + 1 < args.Length) StartCoroutine(TestMenu(args[ti + 1]));
            if (ShowCreditsOnOpen) { ShowCreditsOnOpen = false; mode = Mode.Credits; }
        }

        void BuildStations()
        {
            var save = Flow.Save;
            var list = new List<Station>();
            if (Flow.CanContinue && !save.completed)
                list.Add(new Station { label = "CONTINUAR · NOCHE " + save.currentNight, action = () => Leave(Flow.Continue) });
            list.Add(new Station { label = "NUEVA PARTIDA", action = () => Leave(Flow.NewGame) });
            if (save.highestNight > 1)
                list.Add(new Station
                {
                    label = "NOCHES",
                    action = () =>
                    {
                        mode = Mode.Nights;
                        nightSel = Mathf.Min(save.highestNight, Mathf.Max(1, save.currentNight));
                    }
                });
            list.Add(new Station { label = "AJUSTES", action = () => mode = Mode.Settings });
            list.Add(new Station { label = "CRÉDITOS", action = () => mode = Mode.Credits });

            // Emisoras repartidas por el dial según el ancho de cada rótulo, para que nunca se monten.
            const float Gap = 26f;
            float total = Gap * (list.Count - 1);
            foreach (var s in list) total += LabelWidth(s.label);
            float cx = Dial.x + Dial.width / 2 - total / 2;
            foreach (var s in list)
            {
                float w = LabelWidth(s.label);
                float centre = cx + w / 2;
                cx += w + Gap;
                s.freq = Mathf.Round(FMin + (centre - Dial.x) / Dial.width * (FMax - FMin));
                stations.Add(s);
            }
            sel = 0;
            needle = stations[0].freq - 120f;
        }

        static float LabelWidth(string label) => label.Length * 13 + 34;

        /// <summary>1.3: los botones de prueba no salen en el juego normal. Con -dfpruebas se ven; con -dfpruebas sotano u oyente
        /// se abre esa escena directamente (es lo que usa «Probar minijuegos»).</summary>
        internal static readonly bool Pruebas = Array.IndexOf(Environment.GetCommandLineArgs(), "-dfpruebas") >= 0;
        static bool pruebaAbierta;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AbrirPrueba()
        {
            if (!Pruebas || pruebaAbierta) return;
            pruebaAbierta = true;
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-dfpruebas");
            string s = i + 1 < a.Length ? a[i + 1] : "", escena = s == "sotano" ? Flow.CellarScene : s == "oyente" ? Flow.OyenteTestScene : null;
            if (escena != null && Application.CanStreamedLevelBeLoaded(escena)) UnityEngine.SceneManagement.SceneManager.LoadScene(escena);
        }

        /// <summary>Botón TEMPORAL «PRUEBA: SÓTANO» (arriba a la izquierda).</summary>
        static readonly Rect CellarRect = new Rect(18, 18, 182, 30);
        /// <summary>Botón TEMPORAL «PRUEBA: OYENTE» (debajo): entorno de pruebas de El Oyente (04-12-2026).</summary>
        static readonly Rect OyenteTestRect = new Rect(18, 54, 182, 30);

        // Fondo de la 1.2: sangre que chorrea y la silueta de El Oyente que aparece un instante.
        Texture2D ghostTex;
        float nextGhostAt, ghostUntil, ghostX;
        float[] dripX, dripLen, dripMax, dripSpeed;

        /// <summary>Sale del menú (para la música y las voces) y ejecuta la navegación.</summary>
        void Leave(Action go)
        {
            if (exited) return;
            exited = true;
            audio.StopAll();
            go();
        }

        // ------------------------------------------------------------------ Geometría
        float FreqX(float f) => Dial.x + (f - FMin) / (FMax - FMin) * Dial.width;

        /// <summary>Ángulo (grados, 0 = arriba, horario) de la opción i en la ruleta.</summary>
        float StationAngle(int i) => (i - dialPos) * Step;

        Rect StationRect(int i)
        {
            var s = stations[i];
            float w = LabelWidth(s.label);
            float a = StationAngle(i) * Mathf.Deg2Rad;
            float sn = Mathf.Sin(a);
            Vector2 p = KnobC + new Vector2(sn, -Mathf.Cos(a)) * LabelR;
            // en los lados el rótulo crece hacia fuera para no pisar la ruleta
            return new Rect(p.x - w / 2 + w / 2 * Mathf.Clamp(sn * 1.4f, -1f, 1f), p.y - 18, w, 34);
        }

        float StationAlpha(int i) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(50f, 95f, Mathf.Abs(StationAngle(i))));

        static Rect NightRect(int n)
        {
            const float w = 78, gap = 12;
            float x0 = W / 2 - (10 * w + 9 * gap) / 2;
            return new Rect(x0 + (n - 1) * (w + gap), 422, w, 52);
        }

        static Rect SliderRect(int i) => new Rect(W / 2 - 20, SettingsPanel.y + 96 + i * 62, 320, 26);
        static Rect BackRect() => new Rect(W / 2 - 90, SettingsPanel.yMax - 58, 180, 38);
        static Rect SliderHit(Rect r) => new Rect(r.x - 10, r.y - 12, r.width + 20, r.height + 24);

        int StationAt(Vector2 p)
        {
            for (int i = 0; i < stations.Count; i++) if (StationAlpha(i) > 0.3f && StationRect(i).Contains(p)) return i;
            return -1;
        }

        void Select(int i)
        {
            int n = Mathf.Clamp(i, 0, stations.Count - 1);   // la ruleta tiene tope a cada lado
            if (n == sel) return;
            sel = n;
            audio.Click(1.25f);
        }

        // ------------------------------------------------------------------ Lógica
        static bool Pressed(params KeyCode[] keys)
        {
            foreach (var k in keys) if (Input.GetKeyDown(k)) return true;
            return false;
        }

        static bool Left => Pressed(KeyCode.LeftArrow, KeyCode.A);
        static bool Right => Pressed(KeyCode.RightArrow, KeyCode.D);
        static bool Accept => Pressed(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space);

        void Update()
        {
            if (exited) return;
            float dt = Time.unscaledDeltaTime;
            time += dt;

            // Latido del título: sube rápido con los golpes y cae despacio.
            // Normalizado al pico reciente: funciona igual en partes suaves y fuertes de la canción.
            float raw = audio.MusicLevel();
            beatPeak = Mathf.Max(raw, beatPeak - dt * 0.01f, 0.01f);
            float hit = Mathf.Max(0f, raw / beatPeak - 0.35f) * 1.5f;
            beat = Mathf.Max(hit, beat - dt * 4f);
            if (MenuVoices) UpdateSpeech();
            UpdateBackground(dt);

            // La ruleta gira hacia la opción elegida; al girar suena la estática.
            float before = dialPos;
            dialPos += (sel - dialPos) * Mathf.Min(1f, dt * 8f);
            float speed = Mathf.Abs(dialPos - before) / Mathf.Max(dt, 1e-3f);
            audio.SetStatic(0.1f + Mathf.Min(0.9f, speed * 0.25f));

            Vector2 mouse = GuiKit.Mouse;
            bool click = Input.GetMouseButtonDown(0);

            if (mode == Mode.Settings) { UpdateSettings(mouse, click); return; }

            if (mode == Mode.Credits)
            {
                if (credits == null) credits = new CreditsRoll();
                credits.Update(dt, click, Input.GetMouseButton(0));
                if (credits.Done)
                {
                    audio.Click(0.8f);
                    credits = null;
                    mode = Mode.Main;
                }
                return;
            }

            if (mode == Mode.Nights)
            {
                int highest = Flow.Save.highestNight;
                hoverNight = -1;
                for (int n = 1; n <= 10; n++) if (n <= highest && NightRect(n).Contains(mouse)) hoverNight = n;
                if (hoverNight > 0 && hoverNight != nightSel)
                {
                    nightSel = hoverNight;
                    audio.Click(1.3f);
                }
                if (Left) nightSel = Mathf.Max(1, nightSel - 1);
                if (Right) nightSel = Mathf.Min(highest, nightSel + 1);
                if (Pressed(KeyCode.Escape))
                {
                    mode = Mode.Main;
                    audio.Click(0.8f);
                    return;
                }
                if (Accept) { StartNight(nightSel); return; }
                if (click)
                {
                    for (int n = 1; n <= highest; n++) if (NightRect(n).Contains(mouse)) { StartNight(n); return; }
                    // Clic fuera de las noches: volver.
                    if (StationAt(mouse) < 0) { mode = Mode.Main; return; }
                }
            }

            // TEMPORAL (04-12-2026): acceso a la prueba del sótano con El Oyente. Quitar cuando el sótano entre en la historia.
            if (Pruebas && mode == Mode.Main && click && CellarRect.Contains(mouse))
            {
                audio.Click();
                Leave(() => LoadingScreen.Go(Flow.CellarScene, "EL SÓTANO"));
                return;
            }
            if (Pruebas && mode == Mode.Main && click && OyenteTestRect.Contains(mouse) && Application.CanStreamedLevelBeLoaded(Flow.OyenteTestScene))
            {
                audio.Click();
                Leave(() => LoadingScreen.Go(Flow.OyenteTestScene, "PRUEBAS DE EL OYENTE"));
                return;
            }

            // Ruleta: rueda del ratón o ←→ la giran; clic en una opción la gira hasta ella y, si ya está arriba, la elige.
            // (Pasar el ratón no la gira: la opción se movería bajo el puntero.)
            float wheel = Input.mouseScrollDelta.y;
            if (wheel > 0.01f) Select(sel - 1);
            else if (wheel < -0.01f) Select(sel + 1);
            if (Left) Select(sel - 1);
            if (Right) Select(sel + 1);

            if (click)
            {
                int i = StationAt(mouse);
                if (i >= 0 && i != sel) { Select(i); return; }
                if (i == sel || (mode == Mode.Main && Vector2.Distance(mouse, KnobC) < KnobR))
                {
                    audio.Click();
                    stations[sel].action();
                    return;
                }
            }
            if (mode == Mode.Main && Accept)
            {
                audio.Click();
                stations[sel].action();
            }
        }

        void StartNight(int n)
        {
            audio.Click();
            Leave(() =>
            {
                Flow.SelectNight(n);
                Flow.Continue();
            });
        }

        void UpdateSettings(Vector2 mouse, bool click)
        {
            if (Pressed(KeyCode.Escape, KeyCode.Return, KeyCode.KeypadEnter))
            {
                audio.Click(0.8f);
                mode = Mode.Main;
                return;
            }
            int n = SettingKeys.Length;
            if (Pressed(KeyCode.UpArrow, KeyCode.W)) settingSel = (settingSel + n - 1) % n;
            if (Pressed(KeyCode.DownArrow, KeyCode.S)) settingSel = (settingSel + 1) % n;
            float cur = GameSettings.Get(SettingKeys[settingSel]);
            if (GameSettings.IsToggle(SettingKeys[settingSel]))
            {
                if (Left || Right) { GameSettings.Toggle(SettingKeys[settingSel]); audio.Click(1.1f); }
            }
            else
            {
                if (Left) SetSetting(settingSel, cur - 0.05f);
                if (Right) SetSetting(settingSel, cur + 0.05f);
            }

            // Ratón: clic o arrastre sobre la barra (clic en el interruptor).
            for (int i = 0; i < n; i++)
            {
                var r = SliderRect(i);
                if (SliderHit(r).Contains(mouse))
                {
                    settingSel = i;
                    if (GameSettings.IsToggle(SettingKeys[i])) { if (click) { GameSettings.Toggle(SettingKeys[i]); audio.Click(1.1f); } }
                    else if (Input.GetMouseButton(0)) SetSetting(i, (mouse.x - r.x) / r.width);
                }
            }
            if (click && BackRect().Contains(mouse))
            {
                audio.Click(0.8f);
                mode = Mode.Main;
            }
        }

        void SetSetting(int i, float value)
        {
            string key = SettingKeys[i];
            float before = GameSettings.Get(key);
            GameSettings.Set(key, value);
            if (Mathf.Approximately(GameSettings.Get(key), before)) return;
            audio.Click(1.1f);
            // Muestra de voz al tocar el volumen de voces (no más de una cada 2,5 s).
            if (key == "voices" && time > voicePreviewAt)
            {
                voicePreviewAt = time + 2.5f;
                audio.PlayPreview(audio.LoadVoice("menu_kilo_0"), 0.3f);
            }
        }

        /// <summary>De vez en cuando, uno de los tres del escenario dice algo (con su voz grabada).</summary>
        void UpdateSpeech()
        {
            float t = time;
            if (speaking && t > speechUntil)
            {
                speaking = false;
                nextLineAt = t + 14f + UnityEngine.Random.value * 10f;
            }
            if (speaking || t < nextLineAt) return;
            // Nunca el mismo dos veces seguidas (ni la misma frase).
            var pool = new List<int>();
            for (int k = 0; k < MenuLines.All.Length; k++)
                if (k != lastLine && (!hasLastWho || MenuLines.All[k].who != lastWho)) pool.Add(k);
            int i = pool[UnityEngine.Random.Range(0, pool.Count)];
            lastLine = i;
            lastWho = MenuLines.All[i].who;
            hasLastWho = true;
            var line = MenuLines.All[i];
            var clip = audio.LoadVoice(line.voice);
            if (clip == null) { nextLineAt = t + 4f; return; }
            MenuLines.Speaker(line.who, out _, out _, out float pan);
            float dur = audio.PlayVoice(clip, pan);
            speaking = true;
            speechWho = line.who;
            speechText = line.text;
            speechUntil = t + dur + 0.6f;
        }

        // ------------------------------------------------------------------ Dibujo
        void OnGUI()
        {
            GUI.depth = 10;
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            var baseMatrix = GUI.matrix;
            float t = time;

            GuiKit.Fill(GuiKit.FullScreen, GuiKit.Hex("#050304"));
            DrawBackground(t);
            DrawTracking(t);
            DrawHorror(t);
            DrawLogo(t, baseMatrix);
            GUI.matrix = baseMatrix;
            DrawSpeech();
            DrawOsd(t);
            DrawDial();
            DrawStations(t);
            if (Pruebas && mode == Mode.Main && Application.CanStreamedLevelBeLoaded(Flow.CellarScene))
                GuiKit.MinimalButton(CellarRect, "PRUEBA: SÓTANO", 13, CellarRect.Contains(GuiKit.Mouse));
            if (Pruebas && mode == Mode.Main && Application.CanStreamedLevelBeLoaded(Flow.OyenteTestScene))
                GuiKit.MinimalButton(OyenteTestRect, "PRUEBA: OYENTE", 13, OyenteTestRect.Contains(GuiKit.Mouse));
            if (mode == Mode.Nights) DrawNights();
            if (mode == Mode.Credits) DrawCredits();
            if (mode == Mode.Settings) DrawSettings();
            MenuGfx.PostFx(0.06f);
        }

        Rect BgRect(float t)
        {
            float z = 1.035f + 0.02f * Mathf.Sin(t * 0.06f);
            float w = W * z, h = H * z;
            float jitter = Mathf.Sin(t * 91f) > 0.985f ? 2f : 0f;
            return new Rect((W - w) / 2 + Mathf.Sin(t * 0.045f) * 10f, (H - h) / 2 + jitter, w, h);
        }

        void DrawBackground(float t)
        {
            var r = BgRect(t);
            if (bg != null) GUI.DrawTexture(r, bg, ScaleMode.StretchToFill, false);

            // El cartel ON AIR late; a veces falla un instante.
            float sx = r.x + OnAir.x / W * r.width;
            float sy = r.y + OnAir.y / H * r.height;
            bool fail = Mathf.Sin(t * 13.7f) > 0.97f || Mathf.Sin(t * 3.3f) > 0.995f;
            if (fail) GuiKit.Fill(new Rect(sx - 105, sy - 30, 210, 60), new Color(10 / 255f, 0, 0, 0.75f));
            else MenuGfx.Glow(sx, sy, 260, new Color(1f, 40 / 255f, 20 / 255f, 0.16f + 0.06f * Mathf.Sin(t * 2.2f)));

            // Sombras para que se lean el logo (izquierda) y el dial (abajo).
            GUI.BeginGroup(new Rect(0, 0, 720, 420));
            MenuGfx.Draw(new Rect(150 - 560, 120 - 560, 1120, 1120), MenuGfx.ShadowLeft, Color.black);   // la textura es blanca con alfa: se tiñe de negro
            GUI.EndGroup();
            var full = GuiKit.FullScreen;
            MenuGfx.Draw(new Rect(full.x, 470, full.width, full.yMax - 470), MenuGfx.BottomShade, Color.white);
        }

        /// <summary>Banda de "tracking" de VHS que baja por la imagen de vez en cuando.</summary>
        void DrawTracking(float t)
        {
            if (t > trackingAt + 0.9f) trackingAt = t + 5f + UnityEngine.Random.value * 6f;
            float k = (t - trackingAt) / 0.9f;
            if (k < 0 || k > 1 || bg == null) return;
            float y = H + 40 - k * (H + 120);
            const float h = 46;
            var r = BgRect(t);
            GUI.BeginGroup(new Rect(0, y, W, h));
            GUI.DrawTexture(new Rect(r.x + 14 + UnityEngine.Random.value * 10, r.y - y, r.width, r.height), bg, ScaleMode.StretchToFill, false);
            GuiKit.Fill(new Rect(0, 0, W, h), new Color(1, 1, 1, 0.08f));
            for (int i = 0; i < 24; i++)
                GuiKit.Fill(new Rect(UnityEngine.Random.value * W, UnityEngine.Random.value * h, 30 + UnityEngine.Random.value * 160, 1),
                    new Color(1, 1, 1, UnityEngine.Random.value * 0.35f));
            GUI.EndGroup();
        }

        static readonly float[] ChromePos = { 0f, 0.42f, 0.5f, 0.53f, 0.78f, 1f };
        static readonly Color[] ChromeCols =
        {
            GuiKit.Hex("#ffffff"), GuiKit.Hex("#9fb8dc"), GuiKit.Hex("#140b26"),
            GuiKit.Hex("#4a1838"), GuiKit.Hex("#e2508a"), GuiKit.Hex("#ffd8e8"),
        };

        void DrawLogo(float t, Matrix4x4 baseMatrix)
        {
            float glitch = Mathf.Sin(t * 17f) > 0.96f ? (UnityEngine.Random.value - 0.5f) * 14f : 0f;
            // Al ritmo de la música: el logo crece un poco en cada golpe.
            float s = 1f + 0.06f * Mathf.Min(1f, beat);
            var shear = Matrix4x4.identity;
            shear.m01 = -0.2f; // x' = x - 0,2·y (cursiva del logo)
            GUI.matrix = baseMatrix
                * Matrix4x4.Translate(new Vector3(330, 210, 0))
                * Matrix4x4.Scale(new Vector3(s, s, 1))
                * Matrix4x4.Translate(new Vector3(-330 + 78, -210, 0))
                * shear;
            LogoLine("DEAD", 166, 132, glitch, t);
            LogoLine("FREQUENCY", 254, 92, glitch, t);
            GUI.matrix = baseMatrix;

            // Neón: "Estación Kilohercio".
            float on = Mathf.Sin(t * 29f) > 0.9f && Mathf.Sin(t * 3.1f) > 0.6f ? 0.35f : 1f;
            GUI.matrix = baseMatrix * Matrix4x4.Translate(new Vector3(150, 350, 0)) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, -0.07f * Mathf.Rad2Deg));
            var f = MenuGfx.ScriptFont;
            const string neon = "Estación Kilohercio";
            const int size = 52;
            var glowC = GuiKit.Hex("#ff2d7a");
            // Halo (shadowBlur 22) con copias desplazadas; un pelín más intenso con los golpes.
            float glowA = (0.07f + 0.04f * Mathf.Min(1f, beat)) * on;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                float rad = i % 2 == 0 ? 7f : 12f;
                MenuGfx.Text(f, neon, Mathf.Cos(a) * rad, Mathf.Sin(a) * rad, size, new Color(glowC.r, glowC.g, glowC.b, glowA));
            }
            // Trazo rosa de 4 px.
            var strokeC = GuiKit.Hex("#ff4f9a", on);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                MenuGfx.Text(f, neon, Mathf.Cos(a) * 2f, Mathf.Sin(a) * 2f, size, strokeC);
            }
            MenuGfx.Text(f, neon, 0, 0, size, GuiKit.Hex("#ffe3ef", on));
            GUI.matrix = baseMatrix;
        }

        /// <summary>Una línea del logo cromado (coordenadas locales ya inclinadas): aberración, halo, cromo, trazo y destello.</summary>
        void LogoLine(string text, float y, int size, float glitch, float t)
        {
            var f = MenuGfx.LogoFont;
            // Aberración cromática.
            MenuGfx.Text(f, text, -4 + glitch, y, size, GuiKit.Hex("#ff1f4a", 0.55f));
            MenuGfx.Text(f, text, 4 - glitch, y, size, GuiKit.Hex("#18d8ff", 0.55f));

            // Halo rosa (shadowBlur 26 + 34·golpe).
            float blur = 26f + 34f * Mathf.Min(1f, beat);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                float rad = blur * (i % 2 == 0 ? 0.25f : 0.5f);
                MenuGfx.Text(f, text, Mathf.Cos(a) * rad, y + Mathf.Sin(a) * rad, size, new Color(1f, 40 / 255f, 110 / 255f, 0.05f + 0.03f * Mathf.Min(1f, beat)));
            }
            // Trazo blanco (detrás del relleno para que quede como borde).
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                MenuGfx.Text(f, text, Mathf.Cos(a) * 1.6f, y + Mathf.Sin(a) * 1.6f, size, new Color(1, 1, 1, 0.65f));
            }

            // Cromo: cielo, horizonte y "atardecer" — degradado vertical por franjas recortadas.
            float top = y - size * 0.8f;
            float height = y + size * 0.05f - top;
            const int Bands = 28;
            float bandH = height / Bands;
            for (int b = 0; b < Bands; b++)
            {
                float by = top + b * bandH;
                float k = (b + 0.5f) / Bands;
                var c = MenuGfx.Sample(ChromePos, ChromeCols, Mathf.Clamp01(k * height / (size * 0.8f)));
                GUI.BeginGroup(new Rect(-400, by, 2400, bandH + 0.6f));
                MenuGfx.Text(f, text, 400, y - by, size, c);
                GUI.EndGroup();
            }
            // Lo que quede por encima/debajo de la franja (acentos, descendentes) en los colores de los extremos.
            GUI.BeginGroup(new Rect(-400, top - size, 2400, size));
            MenuGfx.Text(f, text, 400, y - (top - size), size, ChromeCols[0]);
            GUI.EndGroup();
            float below = top + Bands * bandH;
            GUI.BeginGroup(new Rect(-400, below, 2400, size * 0.5f));
            MenuGfx.Text(f, text, 400, y - below, size, ChromeCols[ChromeCols.Length - 1]);
            GUI.EndGroup();

            // Destello que recorre la parte de arriba.
            float wText = MenuGfx.Width(f, text, size);
            float sp = t * 0.25f % 1f;
            MenuGfx.Glow(wText * sp, top + size * 0.12f, 22f, new Color(1, 1, 1, 0.9f));
        }

        /// <summary>Rótulo sobre el animatrónico que habla.</summary>
        void DrawSpeech()
        {
            if (!speaking || mode != Mode.Main) return;
            MenuLines.Speaker(speechWho, out float px, out float py, out _);
            var f = MenuGfx.OsdFont;
            const int size = 20;
            var lines = new List<string>();
            string cur = "";
            foreach (var w in speechText.Split(' '))
            {
                string next = cur.Length > 0 ? cur + " " + w : w;
                if (MenuGfx.Width(f, next, size, true) > 340 && cur.Length > 0) { lines.Add(cur); cur = w; }
                else cur = next;
            }
            if (cur.Length > 0) lines.Add(cur);
            float h = lines.Count * 26 + 16;
            float wMax = 0;
            foreach (var l in lines) wMax = Mathf.Max(wMax, MenuGfx.Width(f, l, size, true));
            float bw = wMax + 28;
            float x = Mathf.Max(16, Mathf.Min(W - bw - 16, px - bw / 2));
            float y = py - h;
            var r = new Rect(x, y, bw, h);
            GuiKit.Fill(r, new Color(0, 0, 0, 0.7f));
            GuiKit.Stroke(r, new Color(239 / 255f, 1f, 240 / 255f, 0.6f), 1.5f);
            for (int k = 0; k < lines.Count; k++) MenuGfx.Osd(lines[k], x + bw / 2, y + 30 + k * 26, size, GuiKit.Hex("#effff0"), 1);
        }

        void DrawOsd(float t)
        {
            var fg = GuiKit.Hex("#effff0");
            float rx = W - 60;
            if (t % 1f < 0.75f) MenuGfx.Osd("PLAY ▶", rx, 72, 34, fg, 2);
            MenuGfx.Osd("SP", rx, 106, 22, fg, 2);
            int secs = 58 * 60 + 40 + Mathf.FloorToInt(t);
            int hh = (23 + secs / 3600) % 24;
            int mm = secs % 3600 / 60;
            int ss = secs % 60;
            MenuGfx.Osd("DOM 13-NOV-1983", rx, 146, 20, fg, 2);
            MenuGfx.Osd($"{hh:00}:{mm:00}:{ss:00}", rx, 172, 20, fg, 2);
            bool done = Flow.Save.completed;
            if (done) MenuGfx.Osd("✓ EMISIÓN COMPLETADA", rx, 206, 16, GuiKit.Hex("#7dff9a"), 2);
            MenuGfx.Osd("v" + GameVersion, rx, 196 + (done ? 34 : 0), 14, new Color(240 / 255f, 1f, 240 / 255f, 0.55f), 2);
        }

        /// <summary>Prueba -dfmenu &lt;carpeta&gt;: capturas del menú 1.2 (ruleta girada, silueta, noches) y estado.txt.</summary>
        System.Collections.IEnumerator TestMenu(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            var log = new System.Text.StringBuilder();
            int errs = 0;
            Application.LogCallback cb = (m, st, ty) => { if (ty == LogType.Exception || ty == LogType.Error) { errs++; log.AppendLine("   error: " + m); } };
            Application.logMessageReceived += cb;
            yield return new WaitForSecondsRealtime(2.5f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(dir, "menu_1.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            int s0 = sel;
            Select(sel + 2);
            yield return new WaitForSecondsRealtime(1.2f);
            float turned = dialPos;
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(dir, "menu_2_girada.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            ghostX = 820f; ghostUntil = time + 2f;   // en la prueba se queda 2 s para que salga en la captura
            yield return new WaitForSecondsRealtime(0.4f);
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(dir, "menu_3_silueta.png"));
            yield return new WaitForSecondsRealtime(0.5f);
            log.Insert(0, (stations.Count >= 3 ? "PASS" : "FAIL") + $"  ruleta con {stations.Count} opciones\n"
                + (Mathf.Abs(turned - (s0 + 2)) < 0.2f && sel == s0 + 2 ? "PASS" : "FAIL") + $"  la ruleta gira 2 opciones (pos {turned:F2}, elegida {stations[sel].label})\n"
                + (ghostTex != null ? "PASS" : "FAIL") + "  silueta de El Oyente cargada\n"
                + (!MenuVoices ? "PASS" : "FAIL") + "  sin frases en el menú\n"
                + (GameVersion == "1.3" && Application.version == "1.3" ? "PASS" : "FAIL") + $"  versión {GameVersion} (ejecutable {Application.version})\n"
                + (!Pruebas ? "PASS" : "FAIL") + "  sin botones de prueba en el menú\n");
            log.AppendLine($"errores/excepciones: {errs}");
            if (errs > 0) log.Insert(0, "FAIL  errores en el menú\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "estado.txt"), log.ToString());
            Application.logMessageReceived -= cb;
            Application.Quit();
        }

        void UpdateBackground(float dt)
        {
            for (int i = 0; i < dripLen.Length; i++) dripLen[i] = Mathf.Min(dripMax[i], dripLen[i] + dt * dripSpeed[i]);
            if (time > nextGhostAt)
            {
                ghostUntil = time + 0.16f;
                ghostX = UnityEngine.Random.value < 0.5f ? 760f + UnityEngine.Random.value * 260f : 80f + UnityEngine.Random.value * 140f;
                nextGhostAt = time + 12f + UnityEngine.Random.value * 12f;
            }
        }

        /// <summary>1.2: tinte rojo, sangre que chorrea, viñeta y la silueta subliminal de El Oyente.</summary>
        void DrawHorror(float t)
        {
            var full = GuiKit.FullScreen;
            GuiKit.Fill(full, new Color(0.02f, 0f, 0f, 0.35f));
            GuiKit.Fill(full, new Color(0.35f, 0f, 0.02f, 0.2f));
            if (ghostTex != null && time < ghostUntil)
            {
                var keep = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.85f);
                GUI.DrawTexture(new Rect(ghostX, 150f, 520f, 520f), ghostTex, ScaleMode.ScaleToFit, true);
                GUI.color = keep;
            }
            var drip = HorrorFx.Drip;
            var kc = GUI.color;
            for (int i = 0; i < dripLen.Length; i++)
            {
                float w = 9f + (i * 7 % 11);
                GUI.color = new Color(0.4f, 0.02f, 0.03f, 0.92f);
                GUI.DrawTexture(new Rect(full.x + dripX[i] * full.width - w / 2, full.yMin - 4f, w, dripLen[i] * full.height), drip, ScaleMode.StretchToFill, true);
            }
            GUI.color = kc;
            GuiKit.Fill(new Rect(full.x, full.yMin, full.width, 8f), new Color(0.3f, 0.01f, 0.02f, 1f));
            GUI.DrawTexture(full, HorrorFx.Vignette, ScaleMode.StretchToFill, true);
        }

        void DrawDial()
        {
            var bm = GUI.matrix;
            MenuGfx.Draw(new Rect(KnobC.x - 170, KnobC.y - 170, 340, 340), MenuGfx.RadialGlow, new Color(1f, 0.08f, 0.04f, 0.35f));
            GUI.matrix = bm * Matrix4x4.Translate(KnobC) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, -dialPos * Step)) * Matrix4x4.Translate(-KnobC);
            GUI.DrawTexture(new Rect(KnobC.x - KnobR, KnobC.y - KnobR, KnobR * 2, KnobR * 2), HorrorFx.Knob, ScaleMode.StretchToFill, true);
            GUI.matrix = bm;
            // marcas de cada opción alrededor (giran con la ruleta)
            for (int i = 0; i < stations.Count; i++)
            {
                GUI.matrix = bm * Matrix4x4.Translate(KnobC) * Matrix4x4.Rotate(Quaternion.Euler(0, 0, StationAngle(i))) * Matrix4x4.Translate(-KnobC);
                GuiKit.Fill(new Rect(KnobC.x - 1.5f, KnobC.y - KnobR - 16, 3, 10), new Color(0.9f, 0.85f, 0.8f, 0.7f * StationAlpha(i)));
                GUI.matrix = bm;
            }
            // indicador fijo arriba
            MenuGfx.TriangleDown(KnobC.x, KnobC.y - KnobR - 30, 9, 14, GuiKit.Hex("#e01a0c"));
            return;
#pragma warning disable CS0162
            var d = Dial;
            // Marco de madera y cristal iluminado por detrás.
            GuiKit.Fill(new Rect(d.x - 14, d.y - 12, d.width + 28, d.height + 24), GuiKit.Hex("#1a0e07"));
            // shadowBlur 28 del cristal: halo ámbar alrededor.
            for (int i = 1; i <= 4; i++)
            {
                float g = i * 5f;
                GuiKit.Fill(new Rect(d.x - g, d.y - g, d.width + g * 2, d.height + g * 2), new Color(1f, 170 / 255f, 60 / 255f, 0.06f));
            }
            MenuGfx.Draw(d, MenuGfx.DialGlass, Color.white);
            MenuGfx.Draw(d, MenuGfx.DialVignette, Color.white);

            // Escala.
            var ink = GuiKit.Hex("#3a1e0a");
            var f = MenuGfx.OsdFont;
            for (int fq = 540; fq <= (int)FMax; fq += 10)
            {
                float x = FreqX(fq);
                bool major = fq % 100 == 0;
                float lw = major ? 2 : 1;
                float th = major ? 16 : fq % 50 == 0 ? 10 : 6;
                GuiKit.Fill(new Rect(x - lw / 2, d.yMax - th, lw, th), ink);
                if (major && x < d.xMax - 24) MenuGfx.Text(f, (fq / 10).ToString(), x, d.y + 21, 15, ink, 1, true);
            }
            var amber = new Color(246 / 255f, 212 / 255f, 138 / 255f, 0.8f);
            MenuGfx.Text(f, "AM", d.x - 22, d.y + 26, 13, amber, 2, true);
            MenuGfx.Text(f, "kHz×10", d.xMax + 22, d.y + 26, 13, amber, 0, true);

            // Emisoras marcadas en el dial.
            var mark = GuiKit.Hex("#8a1a10");
            foreach (var s in stations) MenuGfx.TriangleDown(FreqX(s.freq), d.y, 6, 9, mark);

            // Aguja.
            float nx = FreqX(needle);
            MenuGfx.Draw(new Rect(nx - 10, d.y - 12, 20, d.height + 24), MenuGfx.RadialGlow, new Color(1f, 42 / 255f, 16 / 255f, 0.5f));
            GuiKit.Fill(new Rect(nx - 1.5f, d.y - 6, 3, d.height + 12), GuiKit.Hex("#d01808"));
#pragma warning restore CS0162
        }

        void DrawStations(float t)
        {
            var f = MenuGfx.OsdFont;
            for (int i = 0; i < stations.Count; i++)
            {
                var r = StationRect(i);
                var s = stations[i];
                float al = StationAlpha(i);
                if (al <= 0.02f) continue;
                if (i != sel) { MenuGfx.Osd(s.label, r.x + r.width / 2, r.y + 25, 18, new Color(235 / 255f, 225 / 255f, 220 / 255f, 0.75f * al), 1); continue; }
                if (i == sel)
                {
                    // Selección en vídeo inverso, como los menús de un vídeo VHS.
                    GuiKit.Fill(r, new Color(240 / 255f, 1f, 240 / 255f, 0.95f));
                    MenuGfx.Text(f, s.label, r.x + r.width / 2, r.y + 25, 20, GuiKit.Hex("#0a0a0a"), 1, true);
                    if (t % 0.8f < 0.55f) MenuGfx.Osd("▼", r.x + r.width / 2, r.yMax + 12, 12, GuiKit.Hex("#effff0"), 1);
                }
                else MenuGfx.Osd(s.label, r.x + r.width / 2, r.y + 25, 20, new Color(235 / 255f, 245 / 255f, 235 / 255f, 0.8f), 1);
            }
            MenuGfx.Text(f, "RUEDA o ◀ ▶  GIRAR   ·   CLIC o ENTER  ELEGIR   ·   JUEGA CON AURICULARES", W / 2, H - 8, 12,
                new Color(200 / 255f, 200 / 255f, 190 / 255f, 0.55f), 1);
        }

        void DrawNights()
        {
            int highest = Flow.Save.highestNight;
            var f = MenuGfx.OsdFont;
            var fg = GuiKit.Hex("#effff0");
            MenuGfx.Osd("ELIGE CANAL  ·  ESC VOLVER", W / 2, 486, 18, fg, 1);
            for (int n = 1; n <= 10; n++)
            {
                var r = NightRect(n);
                bool open = n <= highest;
                bool isSel = open && n == nightSel;
                bool boss = n == 5 || n == 10;
                GuiKit.Fill(r, isSel ? new Color(240 / 255f, 1f, 240 / 255f, 0.95f) : new Color(0, 0, 0, 0.65f));
                GuiKit.Stroke(r, open ? (boss ? GuiKit.Hex("#ff4a3a") : new Color(240 / 255f, 1f, 240 / 255f, 0.7f)) : new Color(240 / 255f, 1f, 240 / 255f, 0.15f), 2);
                MenuGfx.Text(f, "CH", r.x + r.width / 2, r.y + 15, 11, isSel ? GuiKit.Hex("#333333") : new Color(240 / 255f, 1f, 240 / 255f, 0.5f), 1, true);
                var c = !open ? new Color(240 / 255f, 1f, 240 / 255f, 0.2f) : isSel ? GuiKit.Hex("#0a0a0a") : boss ? GuiKit.Hex("#ff6a5a") : fg;
                MenuGfx.Text(f, open ? n.ToString("00") : "--", r.x + r.width / 2, r.y + 42, 24, c, 1, true);
            }
        }

        /// <summary>Al volver al menú tras el final del juego se abren los créditos (04-12-2026).</summary>
        public static bool ShowCreditsOnOpen;
        CreditsRoll credits;

        void DrawCredits()
        {
            if (credits == null) credits = new CreditsRoll();
            credits.Draw();
            return;
#pragma warning disable CS0162
            var p = CreditsPanel;
            GuiKit.Fill(p, new Color(0, 0, 8 / 255f, 0.88f));
            GuiKit.Stroke(p, new Color(240 / 255f, 1f, 240 / 255f, 0.6f), 2);
            for (int i = 0; i < Credits.Length; i++)
                MenuGfx.Osd(Credits[i], W / 2, p.y + 52 + i * 28, i == 0 ? 26 : 17, i == 0 ? GuiKit.Hex("#ff7ab0") : GuiKit.Hex("#effff0"), 1);
            MenuGfx.Osd("PULSA PARA VOLVER", W / 2, p.yMax - 18, 13, new Color(240 / 255f, 1f, 240 / 255f, 0.6f), 1);
#pragma warning restore CS0162
        }

        void DrawSettings()
        {
            var p = SettingsPanel;
            var fg = GuiKit.Hex("#effff0");
            var dim = new Color(239 / 255f, 1f, 240 / 255f, 0.6f);
            GuiKit.Fill(p, new Color(0, 0, 8 / 255f, 0.9f));
            GuiKit.Stroke(p, new Color(240 / 255f, 1f, 240 / 255f, 0.6f), 2);
            MenuGfx.Osd("AJUSTES", W / 2, p.y + 52, 28, GuiKit.Hex("#ff7ab0"), 1);
            for (int i = 0; i < SettingKeys.Length; i++)
            {
                var r = SliderRect(i);
                float v = GameSettings.Get(SettingKeys[i]);
                bool isSel = i == settingSel;
                MenuGfx.Osd((isSel ? "▶ " : "") + SettingLabels[i], r.x - 30, r.y + 20, 20, isSel ? fg : dim, 2);
                if (GameSettings.IsToggle(SettingKeys[i]))
                {
                    bool on = v > 0.5f;
                    var sw = new Rect(r.x, r.y, 120, r.height);
                    GuiKit.Fill(sw, on ? (isSel ? GuiKit.Hex("#7dffb0") : GuiKit.Hex("#4fae78")) : new Color(239 / 255f, 1f, 240 / 255f, 0.12f));
                    GuiKit.Stroke(sw, isSel ? fg : new Color(239 / 255f, 1f, 240 / 255f, 0.5f), 1);
                    MenuGfx.Osd(on ? "SÍ" : "NO", sw.x + sw.width / 2, r.y + 20, 20, on ? GuiKit.Hex("#06140c") : fg, 1);
                    continue;
                }
                GuiKit.Fill(r, new Color(239 / 255f, 1f, 240 / 255f, 0.12f));
                GuiKit.Fill(new Rect(r.x, r.y, r.width * v, r.height), isSel ? GuiKit.Hex("#7dffb0") : GuiKit.Hex("#4fae78"));
                for (int k = 1; k < 10; k++) GuiKit.Fill(new Rect(r.x + r.width * k / 10 - 1, r.y, 2, r.height), new Color(0, 0, 0, 0.35f));
                GuiKit.Stroke(r, isSel ? fg : new Color(239 / 255f, 1f, 240 / 255f, 0.5f), 1);
                MenuGfx.Osd(Mathf.RoundToInt(v * 100) + "%", r.xMax + 18, r.y + 20, 20, fg, 0);
            }
            MenuGfx.Osd("↑↓ ELEGIR  ·  ←→ AJUSTAR  ·  ESC VOLVER", W / 2, p.yMax - 76, 14, dim, 1);
            var b = BackRect();
            GuiKit.Stroke(b, new Color(239 / 255f, 1f, 240 / 255f, 0.7f), 1);
            MenuGfx.Osd("VOLVER", b.x + b.width / 2, b.y + 26, 18, fg, 1);
        }
    }
}
