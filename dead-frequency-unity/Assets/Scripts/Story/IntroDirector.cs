// Port de src/game/scenes/IntroScene.ts (escena "Intro", noche 1):
//  1. periodico_1.mp4: coges el periódico -> portada (se queda en el último fotograma).
//     ENTER o clic en la esquina (Resources/Story/intro.json "corner") -> pasa página.
//  2. periodico_2.mp4: página de anuncios con la oferta de empleo. ENTER / clic -> continuar.
//  3. puerta.mp4: la puerta se abre y entras al vestíbulo. Desde intro_door.json "holdStart" aparece,
//     borroso como un recuerdo, «ESTACIÓN KILOHERCIO». Fundido a negro -> Flow.StartNight().
// Mantener TAB 3 s salta toda la intro.
// Robustez: si un vídeo no carga (error o 4 s sin datos) se usa la imagen fija *_fin.jpg y, si tampoco
// existe, la página equivalente del interludio de texto "intro". Los vídeos van sin audio.
// Vídeos: Assets/StreamingAssets/Intro/*.mp4 reproducidos por URL (H.264, Media Foundation en Windows).
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace DeadFrequency
{
    [RequireComponent(typeof(StoryAudio))]
    public class IntroDirector : MonoBehaviour
    {
        const float LoadTimeout = 4f, StallTimeout = 4f, SkipHold = 3f, FadeOut = 0.9f;

        // ------------------------------------------------------------------ Configuración (intro.json / intro_door.json)
        [Serializable] class RectCfg { public float x = 1040, y = 560, w = 200, h = 140; }
        [Serializable] class IntroCfg { public RectCfg corner; }
        [Serializable] class DoorCfg { public float holdStart = 8f, duration = 11f, stepsStart = float.NaN, stepsEnd = float.NaN, ambienceAt = float.NaN; }

        static T ReadJson<T>(string path) where T : class, new()
        {
            try
            {
                var ta = Resources.Load<TextAsset>(path);
                if (ta != null) { var v = new T(); JsonUtility.FromJsonOverwrite(ta.text, v); return v; }
            }
            catch { /* por defecto */ }
            return new T();
        }

        // ------------------------------------------------------------------ Vídeo con timeout
        enum ClipState { Loading, Ready, Playing, Ended, Failed }

        class Clip
        {
            public readonly VideoPlayer vp;
            public RenderTexture rt;
            public ClipState state = ClipState.Loading;
            float _waited, _stuck;
            double _lastTime = -1;
            bool _needed, _prepared, _errored, _ended;

            public Clip(GameObject host, string file)
            {
                vp = host.AddComponent<VideoPlayer>();
                vp.playOnAwake = false;
                vp.waitForFirstFrame = true;
                vp.isLooping = false;
                vp.skipOnDrop = true;
                vp.audioOutputMode = VideoAudioOutputMode.None;
                vp.renderMode = VideoRenderMode.RenderTexture;
                vp.source = VideoSource.Url;
                vp.prepareCompleted += OnPrepared;
                vp.errorReceived += (_, msg) => { _errored = true; Debug.LogWarning("[Intro] Vídeo " + file + ": " + msg); };
                vp.loopPointReached += _ => _ended = true;
                string path = Path.Combine(Application.streamingAssetsPath, "Intro", file);
                vp.url = path;
                vp.Prepare();
            }

            void OnPrepared(VideoPlayer p)
            {
                int w = Mathf.Max(16, (int)p.width), h = Mathf.Max(16, (int)p.height);
                rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "IntroVideo" };
                rt.Create();
                // Negro hasta que llegue el primer fotograma.
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                GL.Clear(false, true, Color.black);
                RenderTexture.active = prev;
                p.targetTexture = rt;
                _prepared = true;
            }

            public ClipState Tick(float dt)
            {
                if (state == ClipState.Loading)
                {
                    if (_errored) Fail();
                    else if (_prepared) state = ClipState.Ready;
                    else if (_needed) { _waited += dt; if (_waited > LoadTimeout) Fail(); }
                }
                else if (state == ClipState.Playing)
                {
                    // Vigilante: si el vídeo se atasca, se da por terminado (se queda en el último fotograma).
                    double t = vp.time;
                    if (t == _lastTime && !vp.isPaused) _stuck += dt; else _stuck = 0;
                    _lastTime = t;
                    if (_errored) Fail();
                    else if (_ended) state = ClipState.Ended;
                    else if (_stuck > StallTimeout) { vp.Pause(); state = vp.frame > 0 ? ClipState.Ended : ClipState.Failed; }
                }
                return state;
            }

            public void Need() => _needed = true;

            public void Play()
            {
                if (state != ClipState.Ready) return;
                state = ClipState.Playing;
                vp.Play();
                Debug.Log($"[Intro] vídeo {System.IO.Path.GetFileName(vp.url)} empieza a los {Time.timeSinceLevelLoad:F1} s");
            }

            public float VTime => vp != null ? (float)vp.time : 0f;
            public float Duration => vp != null && vp.length > 0 ? (float)vp.length : 0f;

            public bool Drawable => state != ClipState.Failed && rt != null && (vp.frame > 0 || _ended);

            void Fail()
            {
                state = ClipState.Failed;
                if (vp != null) vp.Stop();
            }

            // (05-12) Cebado: el primer Play de cada vídeo paraba la tarjeta ~175 ms (arranque del decodificador). Los vídeos
            // que aún no tocan se ponen en marcha un instante en cuanto están preparados (pintan en su propia textura, que
            // no se ve) y se paran al primer fotograma; cuando les toca, siguen desde el principio.
            const bool PrimeVideos = false;
            int _primeFrames = -1; bool _primed;
            public void Prime()
            {
                if (!PrimeVideos) return;   // APAGADO hasta probarlo (fran paró las pruebas el 05-12 a las 19:14)
                if (_primed || _needed || !_prepared || state != ClipState.Loading) return;
                if (_primeFrames < 0) { vp.Play(); _primeFrames = 0; return; }
                if (++_primeFrames >= 2 && (vp.frame > 0 || _primeFrames > 30))
                {
                    vp.Pause(); vp.frame = 0; _primed = true;
                    Debug.Log($"[Intro] vídeo {System.IO.Path.GetFileName(vp.url)} cebado ({_primeFrames} fotogramas)");
                }
            }

            public void Dispose()
            {
                if (vp != null) vp.Stop();
                if (rt != null) { rt.Release(); UnityEngine.Object.Destroy(rt); rt = null; }
            }
        }

        // ------------------------------------------------------------------ Estado
        enum Step { Paper1 = 0, Paper2 = 1, Door = 2 }
        enum Phase { Wait, Play, Hold, Fallback, Outro }

        Rect _corner;
        DoorCfg _door;
        Clip[] _clips;
        Texture2D[] _stills;

        Step _step = Step.Paper1;
        Phase _phase = Phase.Wait;
        float _t, _time;
        Texture _backdrop, _holdImage;
        InterludePlayer _fallback;
        bool _fallbackDone;

        float _tabHeld;
        bool _skipping;
        float _outroT, _outroLen = FadeOut;
        bool _finished, _hoverCorner, _queuedAdvance;

        StoryAudio _audio;
        ComicPlayer _comic;   // viñetas de la intro (carta, buzón, teléfono) entre el periódico y la puerta, 04-12-2026
        StorySound _street;
        bool _ambienceStarted;
        float _nextStepAt;

        void Awake()
        {
            _audio = GetComponent<StoryAudio>();
            var ic = ReadJson<IntroCfg>("Story/intro");
            var c = ic.corner ?? new RectCfg();
            _corner = new Rect(c.x, c.y, c.w, c.h);
            _door = ReadJson<DoorCfg>("Story/intro_door");
            // Prueba (04-12-2026): -dfintro <carpeta> avanza sola, hace capturas de cada paso y sale.
            var a = Environment.GetCommandLineArgs();
            int ai = Array.IndexOf(a, "-dfintro");
            if (ai >= 0 && ai + 1 < a.Length) { _testDir = a[ai + 1]; System.IO.Directory.CreateDirectory(_testDir); }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TestBoot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfintro") < 0) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != Flow.IntroScene)
                UnityEngine.SceneManagement.SceneManager.LoadScene(Flow.IntroScene);
        }

        string _testDir;
        readonly System.Text.StringBuilder _testLog = new System.Text.StringBuilder();
        readonly System.Collections.Generic.HashSet<string> _shots = new System.Collections.Generic.HashSet<string>();
        float _testNext = 2.5f, _testShotAt = -1f, _testAdvanceAt = -1f;

        void TestShot(string name)
        {
            if (_testDir == null || !_shots.Add(name)) return;
            DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(_testDir, name + ".png"));
            _testLog.AppendLine($"captura {name} a {_time:F1} s");
        }

        /// <summary>Modo prueba: pulsa por el jugador cuando toca y captura.</summary>
        void TestTick()
        {
            if (_testDir == null) return;
            if (_comic != null)
            {
                // completa el texto, espera, captura y, en otro fotograma, pasa de viñeta
                if (_time > _testNext && _testShotAt < 0f && _testAdvanceAt < 0f) { _comic.Click(); _testShotAt = _time + 0.9f; }
                else if (_testShotAt > 0f && _time > _testShotAt) { TestShot("historieta_" + (_comic.Index + 1)); _testShotAt = -1f; _testAdvanceAt = _time + 0.2f; }
                else if (_testAdvanceAt > 0f && _time > _testAdvanceAt) { _testAdvanceAt = -1f; _comic.Click(); _testNext = _time + 1.0f; }
                return;
            }
            if (_phase == Phase.Hold && _t > 1.2f && _time > _testNext)
            {
                if (_testAdvanceAt < 0f) { TestShot(_step == Step.Paper1 ? "periodico_1" : "periodico_2"); _testAdvanceAt = _time + 0.25f; }
                else if (_time > _testAdvanceAt) { _testAdvanceAt = -1f; Advance(); _testNext = _time + 1.6f; }
            }
            if (_phase == Phase.Fallback && _t > 1.2f) TestShot("sin_video_" + _step);
            if (_step == Step.Door && _phase == Phase.Play)
            {
                float vt = CurClip.VTime;
                if (vt > 1.0f) TestShot("puerta_1");
                if (vt > 4.5f) TestShot("puerta_2");
                if (vt > 8.5f) TestShot("puerta_3");
            }
        }

        void TestFinish()
        {
            bool door = _shots.Contains("puerta_1") && _shots.Contains("puerta_3");
            bool papers = _shots.Contains("periodico_1") && _shots.Contains("periodico_2");
            bool comic = _shots.Contains("historieta_1");
            string s = (papers ? "PASS" : "FAIL") + "  periódico: las dos páginas\n"
                     + (comic ? "PASS" : "FAIL") + "  historieta de la intro entre el periódico y la puerta\n"
                     + (door ? "PASS" : "FAIL") + "  vídeo de la puerta (mapa v3) de principio a fin\n" + _testLog;
            System.IO.File.WriteAllText(System.IO.Path.Combine(_testDir, "estado.txt"), s);
            Application.Quit();
        }

        void Start()
        {
            Flow.Boot(); // volúmenes guardados aunque la escena se abra suelta
            Time.timeScale = 1f;
            _clips = new[]
            {
                new Clip(gameObject, "periodico_1.mp4"),
                new Clip(gameObject, "periodico_2.mp4"),
                new Clip(gameObject, "puerta.mp4"),
            };
            _stills = new[]
            {
                Resources.Load<Texture2D>("Story/Intro/periodico_1_fin"),
                Resources.Load<Texture2D>("Story/Intro/periodico_2_fin"),
                null,
            };
            _clips[0].Need();
            _street = _audio.Play("Sfx/street_rain", 0.5f, 1f, true, 2f, StoryBus.Music);
        }

        void OnDestroy()
        {
            _fallback?.Exit();
            _fallback = null;
            if (_clips != null) foreach (var c in _clips) c.Dispose();
        }

        Clip CurClip => _clips[(int)_step];

        // ------------------------------------------------------------------ Sonido
        void OnStepStart(Step step)
        {
            if (step == Step.Paper1) _audio.Play("Sfx/paper_pickup", 0.9f);
            if (step == Step.Paper2) _audio.Play("Sfx/paper_turn", 0.9f);
            if (step == Step.Door)
            {
                _audio.Play("Sfx/door_creak", 1f);
                _street?.Stop(3f);
                _nextStepAt = float.IsNaN(_door.stepsStart) ? 1.8f : _door.stepsStart;
            }
        }

        /// <summary>Pasos y zumbido del vestíbulo mientras se entra.</summary>
        void UpdateDoorAudio(float videoTime)
        {
            float ambAt = float.IsNaN(_door.ambienceAt) ? 1.2f : _door.ambienceAt;
            if (!_ambienceStarted && videoTime >= ambAt)
            {
                _ambienceStarted = true;
                _audio.Play("Sfx/ambience", 0.4f, 1f, true, 3f, StoryBus.Music);
            }
            float end = float.IsNaN(_door.stepsEnd) ? _door.holdStart : _door.stepsEnd;
            if (videoTime >= _nextStepAt && videoTime < end)
            {
                _audio.PlayBank(StoryAudio.Steps, 0.32f, 0.95f + UnityEngine.Random.value * 0.1f);
                _nextStepAt = videoTime + 0.55f + UnityEngine.Random.value * 0.08f;
            }
        }

        // ------------------------------------------------------------------ Lógica
        void SetPhase(Phase p) { _phase = p; _t = 0f; }

        void GoTo(Step step)
        {
            _queuedAdvance = false;
            var prev = CurClip;
            if (prev.Drawable) _backdrop = prev.rt;
            else if (_holdImage != null) _backdrop = _holdImage;
            _step = step;
            _holdImage = null;
            CurClip.Need();
            SetPhase(Phase.Wait);
        }

        void StartOutro(float len)
        {
            if (_phase == Phase.Outro) return;
            _outroLen = len;
            _outroT = 0f;
            SetPhase(Phase.Outro);
            _audio.StopAll(len + 0.4f);
        }

        void Advance()
        {
            _audio.Click(0.5f);
            if (_step == Step.Paper1) GoTo(Step.Paper2);
            else if (_step == Step.Paper2) StartComicOrDoor();
            else StartOutro(FadeOut);
        }

        /// <summary>Tras los anuncios: la historieta de la intro (si hay viñetas) y después la puerta.</summary>
        void StartComicOrDoor()
        {
            if (!ComicPlayer.Has("intro")) { GoTo(Step.Door); return; }
            _queuedAdvance = false;
            _clips[(int)Step.Door].Need();
            _comic = new ComicPlayer("intro", _audio, null);
        }

        static bool EnterDown => Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        /// <summary>¿Este clic cuenta para pasar del paso actual? (en la portada solo la esquina).</summary>
        bool ClickCounts(Vector2 m) => _step != Step.Paper1 || StoryGui.InRect(m, _corner);

        void Update()
        {
            if (_finished) return;
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            _t += dt;
            _time += dt;
            if (_clips != null) foreach (var c in _clips) c.Prime();
            TestTick();

            // Saltar: TAB mantenido 3 s (soltar antes cancela).
            if (!_skipping && _phase != Phase.Outro)
            {
                if (Input.GetKey(KeyCode.Tab))
                {
                    _tabHeld += dt;
                    if (_tabHeld >= SkipHold) { _skipping = true; _tabHeld = 0f; StartOutro(0.5f); }
                }
                else _tabHeld = 0f;
            }

            // Los demás clips siguen preparándose (precarga).
            for (int i = 0; i < _clips.Length; i++) if (i != (int)_step) _clips[i].Tick(0f);

            if (_comic != null && _phase != Phase.Outro)
            {
                _clips[(int)Step.Door].Tick(0f);
                _comic.Update(dt);
                if (_comic.Done) { _comic = null; GoTo(Step.Door); }
                return;
            }

            switch (_phase)
            {
                case Phase.Wait: UpdateWait(dt); break;
                case Phase.Play: UpdatePlay(dt); break;
                case Phase.Hold: UpdateHold(); break;
                case Phase.Fallback: UpdateFallback(dt); break;
                case Phase.Outro:
                    _outroT += dt;
                    if (_outroT >= _outroLen + 0.25f) { _finished = true; Finish(); }
                    break;
            }
        }

        void Finish()
        {
            if (_testDir != null) { TestFinish(); return; }
            if (Flow.Active || Application.CanStreamedLevelBeLoaded(Flow.NightScene)) Flow.StartNight();
            else Debug.Log("[Intro] Fin de la intro (escena '" + Flow.NightScene + "' no está en Build Settings).");
        }

        /// <summary>ENTER/clic mientras el periódico carga o se mueve: se guarda y pasa en cuanto se queda quieto.</summary>
        void QueueInput()
        {
            if (_step == Step.Door) return;
            if (EnterDown) _queuedAdvance = true;
            if (Input.GetMouseButtonDown(0) && ClickCounts(GuiKit.Mouse)) _queuedAdvance = true;
        }

        void UpdateWait(float dt)
        {
            var clip = CurClip;
            var st = clip.Tick(dt);
            QueueInput();
            if (st == ClipState.Ready)
            {
                clip.Play();
                OnStepStart(_step);
                SetPhase(Phase.Play);
                return;
            }
            if (st != ClipState.Failed) return;
            // Sin vídeo: imagen fija o la página de texto antigua.
            var still = _stills[(int)_step];
            if (_step != Step.Door && still != null)
            {
                _holdImage = still;
                OnStepStart(_step);
                SetPhase(Phase.Hold);
            }
            else StartFallback();
        }

        void UpdatePlay(float dt)
        {
            var clip = CurClip;
            var st = clip.Tick(dt);
            QueueInput();
            if (_step == Step.Door)
            {
                UpdateDoorAudio(clip.VTime);
                float dur = clip.Duration > 0f ? clip.Duration : _door.duration;
                // El fundido a negro empieza un poco antes del final del vídeo.
                if (st == ClipState.Ended || st == ClipState.Failed || clip.VTime >= dur - FadeOut * 0.6f)
                    StartOutro(st == ClipState.Playing ? FadeOut : 0.6f);
                return;
            }
            if (st == ClipState.Ended) SetPhase(Phase.Hold);
            else if (st == ClipState.Failed)
            {
                var still = _stills[(int)_step];
                if (still != null) { _holdImage = still; SetPhase(Phase.Hold); }
                else StartFallback();
            }
        }

        void UpdateHold()
        {
            bool click = Input.GetMouseButtonDown(0);
            Vector2 m = GuiKit.Mouse;
            bool enter = EnterDown || (_queuedAdvance && _t >= 0.3f);
            if (enter) _queuedAdvance = false;
            if (_step == Step.Paper1)
            {
                _hoverCorner = StoryGui.InRect(m, _corner);
                if (_t < 0.3f) return;
                if (enter || (click && StoryGui.InRect(m, _corner)))
                {
                    _hoverCorner = false;
                    Advance();
                }
                return;
            }
            if (_t < 0.3f) return;
            if (enter || click) Advance();
        }

        void StartFallback()
        {
            var pages = NarrativeData.Get("intro");
            int idx = (int)_step;
            if (pages == null || idx >= pages.Length)
            {
                // Ni vídeo, ni imagen, ni texto: se pasa al siguiente paso sin bloquear.
                if (_step == Step.Door) StartOutro(0.6f);
                else GoTo(_step == Step.Paper1 ? Step.Paper2 : Step.Door);
                return;
            }
            _fallbackDone = false;
            _fallback = new InterludePlayer(new[] { pages[idx] }, () => _fallbackDone = true, "", _audio, false);
            _fallback.Enter();
            _backdrop = null;
            SetPhase(Phase.Fallback);
        }

        void UpdateFallback(float dt)
        {
            _fallback?.Update(dt);
            if (!_fallbackDone) return;
            _fallback?.Exit();
            _fallback = null;
            if (_step == Step.Paper1) GoTo(Step.Paper2);
            else if (_step == Step.Paper2) StartComicOrDoor();
            else StartOutro(0.6f);
        }

        // ------------------------------------------------------------------ Dibujo
        static void DrawMedia(Texture tex)
        {
            if (tex == null || tex.width <= 0 || tex.height <= 0) return;
            float s = Mathf.Min(StoryGui.W / tex.width, StoryGui.H / tex.height);
            float dw = tex.width * s, dh = tex.height * s;
            StoryGui.Tex(new Rect((StoryGui.W - dw) / 2, (StoryGui.H - dh) / 2, dw, dh), tex, Color.white);
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _clips == null) return;
            GuiKit.BeginVirtual();
            GUI.depth = 0;
            StoryGui.Alpha = 1f;
            StoryGui.Clear(Color.black);

            if (_comic != null)
            {
                _comic.Draw();
            }
            else if (_phase == Phase.Fallback && _fallback != null)
            {
                _fallback.Draw();
            }
            else
            {
                var clip = CurClip;
                if (_holdImage != null) DrawMedia(_holdImage);
                else if (clip.Drawable && clip.state != ClipState.Loading && clip.state != ClipState.Ready) DrawMedia(clip.rt);
                else if (_backdrop != null) DrawMedia(_backdrop);

                if (_phase == Phase.Hold) DrawHoldUi();
                if (_step == Step.Door && (_phase == Phase.Play || _phase == Phase.Outro)) DrawTitle();
                if (_phase == Phase.Wait && _t > 0.8f)
                {
                    string dots = new string('.', 1 + Mathf.FloorToInt(_time * 2f) % 3);
                    StoryGui.Text(dots, StoryGui.W - 40, StoryGui.H - 28, 18, StoryGui.Rgba(200, 195, 175, 0.5f), 2);
                }
            }

            if (_phase == Phase.Outro)
            {
                float a = Mathf.Min(1f, _outroT / Mathf.Max(0.01f, _outroLen));
                StoryGui.Fill(GuiKit.FullScreen, new Color(0, 0, 0, a));
            }

            DrawSkip();
        }

        void Hint(string text)
        {
            float a = Mathf.Clamp01((_t - 0.6f) / 0.8f) * (0.82f + 0.15f * Mathf.Sin(_time * 2.2f));
            if (a <= 0f) return;
            StoryGui.Alpha = a;
            // Banda oscura para que se lea sobre el papel claro.
            float w = StoryGui.Measure(text, 18, true) + 36f;
            StoryGui.Fill(new Rect(StoryGui.W / 2 - w / 2, StoryGui.H - 50, w, 32), new Color(0, 0, 0, 0.62f));
            StoryGui.Text(text, StoryGui.W / 2, StoryGui.H - 28, 18, StoryGui.Hex("#f2ead2"), 1, true);
            StoryGui.Alpha = 1f;
        }

        void DrawHoldUi()
        {
            if (_step == Step.Paper1)
            {
                // Brillo suave en la esquina del periódico (más intenso al pasar el ratón).
                var c = _corner;
                float k = _hoverCorner ? 1f : 0.25f + 0.15f * (0.5f + 0.5f * Mathf.Sin(_time * 2f));
                float rad = Mathf.Max(c.width, c.height) * 0.85f;
                float lx = c.width * 0.7f, ly = c.height * 0.7f;
                GUI.BeginGroup(c); // recorta al rectángulo de la esquina
                StoryGui.Tex(new Rect(lx - rad, ly - rad, rad * 2, rad * 2), StoryGui.Radial, StoryGui.Rgba(255, 236, 190, 0.4f * k));
                GUI.EndGroup();
                Hint("[ENTER] o pulsa la esquina para pasar página");
            }
            else if (_step == Step.Paper2)
            {
                Hint("[ENTER] continuar");
            }
        }

        static readonly Color TitleGlow = StoryGui.Rgba(190, 40, 30, 0.7f);

        /// <summary>«ESTACIÓN KILOHERCIO», borroso como un recuerdo que se enfoca a medias.</summary>
        void DrawTitle()
        {
            float since = _clips[(int)Step.Door].VTime - _door.holdStart;
            if (since < 0f) return;
            float fadeIn = Mathf.Min(1f, since / 1.4f);
            float focus = Mathf.Min(1f, since / 2.6f);
            float ease = 1f - (1f - focus) * (1f - focus);
            float blur = 14f - 10.5f * ease; // 14 px -> 3.5 px: nunca del todo nítido
            // Halo muy difuso + imagen principal + un "eco" desplazado que tiembla (memoria).
            TitleLayer(blur * 2.2f, 0.35f * fadeIn, 0f);
            TitleLayer(blur, 0.85f * fadeIn, 0f);
            TitleLayer(blur * 1.4f, 0.18f * fadeIn, Mathf.Sin(_time * 1.7f) * 6f);
        }

        void TitleLayer(float b, float alpha, float dx)
        {
            const float y = 118f;
            float cx = StoryGui.W / 2;
            // canvas blur(b) ~ desenfoque gaussiano de sigma b/2; el disco de muestras cubre ~b.
            StoryGui.Soft("ESTACIÓN KILOHERCIO", cx + dx, y, 58, TitleGlow, 1, true, b + 9f, alpha * 0.7f * 0.6f);
            StoryGui.Soft("ESTACIÓN KILOHERCIO", cx + dx, y, 58, StoryGui.Hex("#e6dfc4"), 1, true, b, alpha);
        }

        void DrawSkip()
        {
            if (_tabHeld < 0.12f || _skipping) return;
            float p = Mathf.Min(1f, _tabHeld / SkipHold);
            var c = new Vector2(StoryGui.W - 44, 44);
            StoryGui.Tex(new Rect(c.x - 19, c.y - 19, 38, 38), StoryGui.Disc, new Color(0, 0, 0, 0.55f));
            StoryGui.Arc(c, 14, 0f, Mathf.PI * 2f, 3f, StoryGui.Rgba(233, 230, 214, 0.2f));
            if (p > 0f) StoryGui.Arc(c, 14, -Mathf.PI / 2f, p * Mathf.PI * 2f, 3f, StoryGui.Hex("#d8b040"));
            StoryGui.Text("Mantén TAB para saltar", c.x - 30, c.y + 6, 15, StoryGui.Hex("#e9e6d6"), 2, false, 0.85f);
        }
    }
}

