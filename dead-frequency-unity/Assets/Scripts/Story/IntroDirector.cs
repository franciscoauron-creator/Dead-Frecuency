// Escena "Intro" (noche 1), alargada el 31-12-2026 a petición de fran: una sola película en 3D
// (Assets/StreamingAssets/Intro/intro.mp4, 149.5 s, sin sonido) con la voz, los rótulos y los sonidos puestos por tiempo.
//  Martes 5: 0 calle · 6 mesa · 14 carta · 28 correos · 35 cenas · 45 bar · 53 telefono · 60 antena · 67 buzon vacio · 71 periodico · 82.5 suena · 93.5 llamada · 101.5 llave · 108.5 puerta · 117.5 carretera · 124.5 fachada · 132.5 cerradura · 137.5 entrada.
//  Los planos y sus tiempos están en Arte/nuevo/intro2/planos.json y GUION.md.
// Se para en el anuncio y en el periódico para poder leerlos: se sigue con un clic. Mantener el botón derecho (o TAB) la salta.
// Los textos son los de Dialogos.md; las voces, Resources/Story/Comic/Voz/comic_intro_1..12.
// Si el vídeo no carga: páginas de texto de NarrativeData "intro" (periódico y oferta), el título y al vestíbulo.
// La película sale de Arte/nuevo/scripts/intro2_*.py; si cambian los planos, cambia aquí la tabla.
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace DeadFrequency
{
    [RequireComponent(typeof(StoryAudio))]
    public class IntroDirector : MonoBehaviour
    {
        const float LoadTimeout = 6f, StallTimeout = 4f, SkipHold = 2f, FadeOut = 1.0f, Duration = 149.5f, TitleAt = 142.7f;

        // ------------------------------------------------------------------ Lo que pasa en cada segundo de la película
        class Line { public float t, len; public string voice, who, text; }
        static readonly Line[] Lines =
        {
            new Line { t = 9.4f, len = 4.2f, voice = "comic_intro_1", text = "Mi madre ponía tres platos en la mesa. Éramos dos." },
            new Line { t = 18.1f, len = 8.2f, voice = "comic_intro_3", text = "Encontré el trabajo en un anuncio. Contesté esa misma noche. Puse mi nombre, la dirección y el teléfono." },
            new Line { t = 30.4f, len = 3.2f, voice = "comic_intro_8", text = "La eché antes de que abriera la panadería." },
            new Line { t = 38.6f, len = 4.2f, voice = "comic_intro_9", text = "El jueves no llamó nadie. El viernes tampoco." },
            new Line { t = 46.3f, len = 6.0f, voice = "comic_intro_10", text = "En el bar pregunté por la finca del anuncio. Nadie levantó la vista de las fichas." },
            new Line { t = 54.8f, len = 4.0f, voice = "comic_intro_11", text = "Mi madre nunca se alejaba mucho del teléfono." },
            new Line { t = 60.8f, len = 6.0f, voice = "comic_intro_12", text = "Desde mi cuarto se veía la antena de Kilohercio. Algunas noches se encendía la luz." },
            new Line { t = 76.4f, len = 6.0f, voice = "comic_intro_2", text = "El periódico decía que el día 22 tiraban Kilohercio. Ella le dio la vuelta y siguió cenando." },
            new Line { t = 85.5f, len = 6.2f, voice = "comic_intro_4", text = "Y sonó el teléfono. Lo cogió ella. Escuchó un momento y me lo pasó sin decir nada." },
            new Line { t = 94.7f, len = 6.0f, voice = "comic_intro_5", who = "VOZ AL TELÉFONO", text = "¿Mikel? El puesto es suyo. Esta noche, a las doce. Tiene la llave en el buzón." },
            new Line { t = 103.5f, len = 3.4f, voice = "comic_intro_6", text = "Le dije a mi madre que era por el dinero." },
            new Line { t = 109.9f, len = 6.2f, voice = "comic_intro_7", who = "MADRE", text = "Esa voz no la conozco. Pero el ruido de detrás… ese ruido ya lo he oído yo." },
        };

        class Cue { public float t, gain; public string sfx; public Cue(float t, string sfx, float gain) { this.t = t; this.sfx = sfx; this.gain = gain; } }
        static readonly Cue[] Cues =
        {
            new Cue(8.75f, "Sfx/intro_plato", 0.8f),
            new Cue(14f, "Sfx/paper_pickup", 0.6f),
            new Cue(18.7f, "Sfx/intro_boli", 0.45f),
            new Cue(32.15f, "Sfx/intro_carta", 0.8f),
            new Cue(43.1f, "Sfx/intro_plato", 0.45f),
            new Cue(67.95f, "Sfx/intro_buzon", 0.7f),
            new Cue(71f, "Sfx/paper_pickup", 0.7f),
            new Cue(78.6f, "Sfx/paper_turn", 0.9f),
            new Cue(82.9f, "Sfx/intro_timbre", 0.75f),
            new Cue(84.6f, "Sfx/intro_timbre", 0.6f),
            new Cue(87.05f, "Sfx/intro_descolgar", 0.8f),
            new Cue(102.45f, "Sfx/intro_buzon", 0.7f),
            new Cue(106.4f, "Sfx/intro_llavero", 0.7f),
            new Cue(114.9f, "Sfx/intro_puerta_madre", 0.7f),   // trae su propio portazo, a los 1,85 s: cae al cerrarse la hoja
            new Cue(134.25f, "Sfx/intro_llave", 0.9f),
            new Cue(138f, "Sfx/door_creak", 1f),
        };

        class Bed { public float from, to, gain, fadeIn, fadeOut; public string sfx; public StorySound s; public bool done; }
        readonly Bed[] _beds =
        {
            new Bed { sfx = "Sfx/intro_calle", from = 0f, to = 6.2f, gain = 0.4f, fadeIn = 1.5f, fadeOut = 0.8f },
            new Bed { sfx = "Sfx/intro_cocina", from = 6f, to = 27.8f, gain = 0.45f, fadeIn = 0.8f, fadeOut = 0.5f },
            new Bed { sfx = "Sfx/intro_calle", from = 28f, to = 34.9f, gain = 0.45f, fadeIn = 0.5f, fadeOut = 0.5f },
            new Bed { sfx = "Sfx/intro_cocina", from = 35f, to = 44.8f, gain = 0.42f, fadeIn = 0.5f, fadeOut = 0.4f },
            new Bed { sfx = "Sfx/intro_bar", from = 45f, to = 52.9f, gain = 0.55f, fadeIn = 0.4f, fadeOut = 0.4f },
            new Bed { sfx = "Sfx/intro_cocina", from = 53f, to = 66.9f, gain = 0.4f, fadeIn = 0.5f, fadeOut = 0.5f },
            new Bed { sfx = "Sfx/intro_calle", from = 67f, to = 70.9f, gain = 0.22f, fadeIn = 0.5f, fadeOut = 0.4f },   // el portal
            new Bed { sfx = "Sfx/intro_cocina", from = 71f, to = 101.3f, gain = 0.45f, fadeIn = 0.6f, fadeOut = 0.5f },
            new Bed { sfx = "Sfx/intro_calle", from = 101.5f, to = 108.4f, gain = 0.22f, fadeIn = 0.5f, fadeOut = 0.4f },   // el portal
            new Bed { sfx = "Sfx/intro_cocina", from = 108.5f, to = 117.3f, gain = 0.4f, fadeIn = 0.5f, fadeOut = 0.4f },
            new Bed { sfx = "Sfx/street_rain", from = 117.5f, to = 140f, gain = 0.35f, fadeIn = 2f, fadeOut = 3f },   // la lluvia, solo en la calle: fran la quiere a un volumen y fuera de casa
            new Bed { sfx = "Sfx/intro_linea", from = 93.5f, to = 101.4f, gain = 0.55f, fadeIn = 1.2f, fadeOut = 0.15f },   // el ruido de detrás
            new Bed { sfx = "Sfx/ambience", from = 139f, to = 999f, gain = 0.42f, fadeIn = 3f, fadeOut = 1f },
        };

        static readonly Vector2[] Walks = { new Vector2(0.4f, 5.6f), new Vector2(117.7f, 124.3f), new Vector2(124.9f, 132.1f), new Vector2(139.2f, 144.8f) };
        static readonly float[] Stops = { 17.5f, 76.2f };   // el anuncio y el periódico esperan un clic

        /// <summary>Lugar y fecha, abajo a la izquierda: cuentan que pasa una semana entre la carta y la llamada.</summary>
        class Rotulo { public float t, len; public string a, b; }
        static readonly Rotulo[] Rotulos =
        {
            new Rotulo { t = 1f, len = 4f, a = "San Martín del Valle", b = "Martes, 5 de noviembre de 1991" },
            new Rotulo { t = 71.6f, len = 3.6f, a = "Una semana después", b = "Martes, 12 de noviembre" },
        };

        // ------------------------------------------------------------------ Estado
        enum Phase { Loading, Play, Hold, Pages, Outro }
        Phase _phase = Phase.Loading;
        VideoPlayer _vp;
        RenderTexture _rt;
        bool _prepared, _errored, _ended, _finished, _skipping;
        float _t, _time, _v, _stuck, _skipHeld, _outroT, _nextStep;
        double _last = -1;
        int _line, _cue, _stop;
        Line _shown;
        float _shownT;
        StorySound _voice;
        StoryAudio _audio;
        StorySound _timbre;
        InterludePlayer _pages;
        bool _pagesDone, _preload;

        void Awake()
        {
            _audio = GetComponent<StoryAudio>();
            // Prueba: -dfintro <carpeta> avanza sola, hace capturas y sale. Con -dfintrofalla prueba el camino sin vídeo.
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "-dfintro");
            if (i >= 0 && i + 1 < a.Length) { _testDir = a[i + 1]; Directory.CreateDirectory(_testDir); }
            _testFail = Array.IndexOf(a, "-dfintrofalla") >= 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void TestBoot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfintro") < 0) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != Flow.IntroScene)
                UnityEngine.SceneManagement.SceneManager.LoadScene(Flow.IntroScene);
        }

        void Start()
        {
            Flow.Boot(); // volúmenes guardados aunque la escena se abra suelta
            Time.timeScale = 1f;
            // Voces y sonidos, cargados antes de empezar para que nada llegue tarde.
            foreach (var l in Lines) StoryAudio.Clip("Comic/Voz/" + l.voice);
            foreach (var c in Cues) StoryAudio.Clip(c.sfx);
            foreach (var b in _beds) StoryAudio.Clip(b.sfx);
            _vp = gameObject.AddComponent<VideoPlayer>();
            _vp.playOnAwake = false;
            _vp.waitForFirstFrame = true;
            _vp.isLooping = false;
            _vp.skipOnDrop = true;
            _vp.audioOutputMode = VideoAudioOutputMode.None;
            _vp.renderMode = VideoRenderMode.RenderTexture;
            _vp.source = VideoSource.Url;
            _vp.prepareCompleted += OnPrepared;
            _vp.errorReceived += (_, msg) => { _errored = true; Debug.LogWarning("[Intro] Vídeo: " + msg); };
            _vp.loopPointReached += _ => _ended = true;
            _vp.url = Path.Combine(Application.streamingAssetsPath, "Intro", _testFail ? "no_existe.mp4" : "intro.mp4");
            _vp.Prepare();
        }

        void OnPrepared(VideoPlayer p)
        {
            _rt = new RenderTexture(Mathf.Max(16, (int)p.width), Mathf.Max(16, (int)p.height), 0, RenderTextureFormat.ARGB32) { name = "IntroVideo" };
            _rt.Create();
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = prev;
            p.targetTexture = _rt;
            _prepared = true;
        }

        void OnDestroy()
        {
            _pages?.Exit();
            _pages = null;
            if (_vp != null) _vp.Stop();
            if (_rt != null) { _rt.Release(); Destroy(_rt); _rt = null; }
        }

        void SetPhase(Phase p) { _phase = p; _t = 0f; }

        // ------------------------------------------------------------------ Lógica
        void Update()
        {
            if (_finished) return;
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            _t += dt; _time += dt;
            if (_shown != null) _shownT = _phase == Phase.Hold ? _shownT + dt : Mathf.Max(_shownT, _v - _shown.t);   // con el reloj de la película
            TestTick();
            UpdateSkip(dt);
            switch (_phase)
            {
                case Phase.Loading:
                    if (_errored || _t > LoadTimeout) StartPages(0, 2);
                    else if (_prepared) { _vp.Play(); SetPhase(Phase.Play); }
                    break;
                case Phase.Play: UpdatePlay(dt); break;
                case Phase.Hold:
                    if (_t > 0.4f && (Clicked || _testClick)) { _testClick = false; _audio.Click(0.5f); _vp.Play(); _stuck = 0f; SetPhase(Phase.Play); }
                    break;
                case Phase.Pages:
                    _pages?.Update(dt);
                    if (_pagesDone) EndPages();
                    break;
                case Phase.Outro:
                    _outroT += dt;
                    if (_outroT >= FadeOut + 0.25f) { _finished = true; Finish(); }
                    break;
            }
        }

        static bool Clicked => Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);

        void UpdateSkip(float dt)
        {
            if (_skipping || _phase == Phase.Outro) return;
            if (Input.GetMouseButton(1) || Input.GetKey(KeyCode.Tab)) { _skipHeld += dt; if (_skipHeld >= SkipHold) { _skipping = true; StartOutro(); } }
            else _skipHeld = 0f;
        }

        void UpdatePlay(float dt)
        {
            double now = _vp.time;
            _stuck = now == _last ? _stuck + dt : 0f;
            _last = now;
            _v = Mathf.Max(_v, (float)now);
            if (!_preload && _v > 0.6f) { _preload = true; Flow.PreloadAfterIntro(); }   // el vestíbulo, de fondo
            if (_errored || (_stuck > StallTimeout && _v < 1f)) { _audio.StopAll(0.3f); StartPages(0, 2); return; }
            RunCues();
            if (_stop < Stops.Length && _v >= Stops[_stop]) { _stop++; _vp.Pause(); SetPhase(Phase.Hold); return; }
            if (_ended || _stuck > StallTimeout || _v >= Duration - FadeOut) StartOutro();
        }

        void RunCues()
        {
            while (_cue < Cues.Length && _v >= Cues[_cue].t) { _timbre = StoryAudio.Timbre(_timbre, Cues[_cue].sfx, _audio.Play(Cues[_cue].sfx, Cues[_cue].gain)); _cue++; }
            while (_line < Lines.Length && _v >= Lines[_line].t)
            {
                _shown = Lines[_line++]; _shownT = 0f;
                _voice?.Stop(0.15f);
                _voice = _audio.Play("Comic/Voz/" + _shown.voice, 1f, 1f, false, 0f, StoryBus.Voice);
            }
            foreach (var b in _beds)
            {
                if (b.s == null && !b.done && _v >= b.from) b.s = _audio.Play(b.sfx, b.gain, 1f, true, b.fadeIn, StoryBus.Music);
                if (!b.done && _v >= b.to) { b.done = true; b.s?.Stop(b.fadeOut); }
            }
            foreach (var w in Walks)
                if (_v >= w.x && _v <= w.y && _v >= _nextStep)
                {
                    _audio.PlayBank(StoryAudio.Steps, 0.34f, 0.95f + UnityEngine.Random.value * 0.1f);
                    _nextStep = _v + 0.582f;   // al paso de la cámara
                }
        }

        void StartPages(int from, int count)
        {
            if (_vp != null) _vp.Stop();
            _shown = null;
            var all = NarrativeData.Get("intro");
            if (all == null || from >= all.Length) { StartOutro(); return; }
            var pages = new Page[Mathf.Min(count, all.Length - from)];
            Array.Copy(all, from, pages, 0, pages.Length);
            _pagesDone = false;
            _pagesLast = from > 0;
            _pages = new InterludePlayer(pages, () => _pagesDone = true, "", _audio, false);
            _pages.Enter();
            SetPhase(Phase.Pages);
        }

        bool _pagesLast;
        void EndPages()
        {
            _pages?.Exit();
            _pages = null;
            if (!_pagesLast) StartPages(2, 1);
            else StartOutro();
        }

        void StartOutro()
        {
            if (_phase == Phase.Outro) return;
            _outroT = 0f;
            _audio.StopAll(FadeOut + 0.3f);
            SetPhase(Phase.Outro);
        }

        void Finish()
        {
            if (_testDir != null) { TestFinish(); return; }
            if (Flow.Active || Application.CanStreamedLevelBeLoaded(Flow.NightScene)) Flow.StartArrival();   // al vestíbulo, y andando hasta la oficina
            else Debug.Log("[Intro] Fin de la intro (escena '" + Flow.NightScene + "' no está en Build Settings).");
        }

        // ------------------------------------------------------------------ Dibujo
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            GUI.depth = 0;
            StoryGui.Alpha = 1f;
            StoryGui.Clear(Color.black);
            if (_pages != null) _pages.Draw();
            else if (_rt != null && _v > 0f)
            {
                float s = Mathf.Min(StoryGui.W / _rt.width, StoryGui.H / _rt.height), w = _rt.width * s, h = _rt.height * s;
                StoryGui.Tex(new Rect((StoryGui.W - w) / 2, (StoryGui.H - h) / 2, w, h), _rt, Color.white);
                DrawTitle();
                DrawRotulo();
                DrawLine();
                if (_phase == Phase.Hold) DrawHint();
            }
            if (_phase == Phase.Outro) StoryGui.Fill(GuiKit.FullScreen, new Color(0, 0, 0, Mathf.Clamp01(_outroT / FadeOut)));
            DrawSkip();
        }

        void DrawLine()
        {
            if (_shown == null || _shownT > _shown.len) return;
            Subtitulo.Draw(_shown.text, _shown.who, StoryAudio.Clip("Comic/Voz/" + _shown.voice), _shownT, _shown.len);
        }

        const float SombraAlto = 260f;
        static Texture2D _sombra;
        /// <summary>Sombra que sube desde abajo, detrás de los rótulos: sobre el periódico las letras se mezclaban con las suyas.</summary>
        static Texture2D Sombra
        {
            get
            {
                if (_sombra != null) return _sombra;
                _sombra = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                for (int y = 0; y < 64; y++) { float k = 1f - y / 63f; _sombra.SetPixel(0, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.5f)))); }
                _sombra.Apply();
                return _sombra;
            }
        }

        void DrawRotulo()
        {
            foreach (var r in Rotulos)
            {
                float t = _v - r.t;
                if (t < 0f || t > r.len) continue;
                float a = Mathf.Clamp01(t / 0.9f) * Mathf.Clamp01((r.len - t) / 0.7f);
                StoryGui.Alpha = 1f;
                StoryGui.Tex(new Rect(0, StoryGui.H - SombraAlto, StoryGui.W, SombraAlto), Sombra, new Color(0, 0, 0, 0.88f * a));
                Subtitulo.Put(r.a, 70, StoryGui.H - 104, 30, StoryGui.Hex("#efe7d0"), 0, true, a);
                Subtitulo.Put(r.b, 70, StoryGui.H - 72, 20, StoryGui.Hex("#d8cfb4"), 0, false, a * 0.9f);
            }
        }

        void DrawHint()
        {
            float a = Mathf.Clamp01((_t - 0.8f) / 0.8f) * (0.82f + 0.15f * Mathf.Sin(_time * 2.2f));
            if (a <= 0f) return;
            const string text = "Haz clic para seguir";
            float w = StoryGui.Measure(text, 18, true) + 36f;
            StoryGui.Alpha = a;
            StoryGui.Fill(new Rect(StoryGui.W / 2 - w / 2, StoryGui.H - 50, w, 32), new Color(0, 0, 0, 0.62f));
            StoryGui.Text(text, StoryGui.W / 2, StoryGui.H - 28, 18, StoryGui.Hex("#f2ead2"), 1, true);
            StoryGui.Alpha = 1f;
        }

        static readonly Color TitleGlow = StoryGui.Rgba(190, 40, 30, 0.7f);

        /// <summary>«ESTACIÓN KILOHERCIO», borroso como un recuerdo que se enfoca a medias.</summary>
        void DrawTitle()
        {
            float since = _v - TitleAt;
            if (since < 0f) return;
            float fadeIn = Mathf.Min(1f, since / 1.4f), focus = Mathf.Min(1f, since / 2.6f);
            float blur = 14f - 10.5f * (1f - (1f - focus) * (1f - focus)); // 14 px -> 3,5 px: nunca del todo nítido
            TitleLayer(blur * 2.2f, 0.35f * fadeIn, 0f);
            TitleLayer(blur, 0.85f * fadeIn, 0f);
            TitleLayer(blur * 1.4f, 0.18f * fadeIn, Mathf.Sin(_time * 1.7f) * 6f);
        }

        static void TitleLayer(float b, float alpha, float dx)
        {
            const float y = 560f;   // sobre el mostrador: arriba tapaba el letrero de la recepción
            StoryGui.Soft("ESTACIÓN KILOHERCIO", StoryGui.W / 2 + dx, y, 58, TitleGlow, 1, true, b + 9f, alpha * 0.42f);
            StoryGui.Soft("ESTACIÓN KILOHERCIO", StoryGui.W / 2 + dx, y, 58, StoryGui.Hex("#e6dfc4"), 1, true, b, alpha);
        }

        void DrawSkip()
        {
            if (_skipHeld < 0.12f || _skipping) return;
            float p = Mathf.Min(1f, _skipHeld / SkipHold);
            var c = new Vector2(StoryGui.W - 44, 44);
            StoryGui.Tex(new Rect(c.x - 19, c.y - 19, 38, 38), StoryGui.Disc, new Color(0, 0, 0, 0.55f));
            StoryGui.Arc(c, 14, 0f, Mathf.PI * 2f, 3f, StoryGui.Rgba(233, 230, 214, 0.2f));
            if (p > 0f) StoryGui.Arc(c, 14, -Mathf.PI / 2f, p * Mathf.PI * 2f, 3f, StoryGui.Hex("#d8b040"));
            StoryGui.Text("Mantén el botón para saltar la intro", c.x - 30, c.y + 6, 15, StoryGui.Hex("#e9e6d6"), 2, false, 0.85f);
        }

        // ------------------------------------------------------------------ Prueba automática (-dfintro)
        string _testDir;
        bool _testFail, _testClick;
        readonly System.Text.StringBuilder _testLog = new System.Text.StringBuilder();
        readonly System.Collections.Generic.HashSet<string> _shots = new System.Collections.Generic.HashSet<string>();
        static readonly float[] ShotTimes = { 3f, 11f, 20.5f, 31.2f, 40f, 49f, 57f, 65.5f, 69.6f, 79.6f, 89f, 97.5f, 105f, 111.5f, 121f, 128.5f, 135.5f, 147f };
        int _shotN, _testStops, _testVoices;
        Line _testLast;
        float _testNext = 1f;

        void TestShot(string name)
        {
            if (!_shots.Add(name)) return;
            DeadFrequency.DFFpsLog.Shot(Path.Combine(_testDir, name + ".png"));
            _testLog.AppendLine($"captura {name} a {_time:F1} s (película {_v:F2} s)");
        }

        void TestTick()
        {
            if (_testDir == null) return;
            if (_voice != null && _shown != _testLast) { _testLast = _shown; _testVoices++; }
            if (_phase == Phase.Play && _shotN < ShotTimes.Length && _v >= ShotTimes[_shotN]) TestShot($"plano_{++_shotN:00}");
            if (_phase == Phase.Play && _v >= 73.5f) TestShot("rotulo_2");
            if (_phase == Phase.Hold)
            {
                if (_t > 1.9f) TestShot("lectura_" + _stop);
                if (_t > 2.4f && !_testClick) { _testClick = true; _testStops++; }
            }
            if (_phase == Phase.Pages && _time > _testNext)
            {
                _testNext = _time + 1f;
                TestShot("sin_video_" + (_pagesLast ? "3" : "1"));
                if (_t > 3f) _pagesDone = true;
            }
        }

        void TestFinish()
        {
            string s;
            if (_testFail)
                s = (_shots.Contains("sin_video_1") && _shots.Contains("sin_video_3") ? "PASS" : "FAIL") + "  sin vídeo: páginas de texto y al vestíbulo\n";
            else
                s = (_shotN == ShotTimes.Length ? "PASS" : "FAIL") + $"  película: {_shotN}/{ShotTimes.Length} planos, de principio a fin ({_v:F1} s)\n"
                  + (_testStops == Stops.Length ? "PASS" : "FAIL") + "  se para en el periódico y en el anuncio y sigue con el clic\n"
                  + (_testVoices == Lines.Length && _cue == Cues.Length ? "PASS" : "FAIL") + $"  voces {_testVoices}/{Lines.Length} y sonidos {_cue}/{Cues.Length}\n";
            File.WriteAllText(Path.Combine(_testDir, "estado.txt"), s + _testLog);
            Application.Quit();
        }
    }
}
