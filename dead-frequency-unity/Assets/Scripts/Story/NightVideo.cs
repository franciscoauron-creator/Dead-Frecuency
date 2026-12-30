// Vídeos entre noches (30-12-2026): sustituyen a las viñetas. Página PageKind.Video de NarrativeData.
// Assets/StreamingAssets/Noches/<id>.mp4, sin sonido; la voz de Mikel, los rótulos y los ruidos los pone esta tabla por tiempo.
// Avanza solo al acabar. Mantener el botón derecho lo salta. Si el archivo no existe o no carga, la página se pasa sin más.
// Los planos salen de Arte/nuevo/scripts/noche*.py y de Scripts/Story/Editor; si cambian, cambia aquí la tabla.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace DeadFrequency
{
    public class NightVideo
    {
        const float LoadTimeout = 6f, StallTimeout = 4f, SkipHold = 1.2f;

        class Line { public float t, len; public string voice, text; public Line(float t, float len, string voice, string text) { this.t = t; this.len = len; this.voice = voice; this.text = text; } }
        class Cue { public float t, gain, pitch; public string sfx; public Cue(float t, string sfx, float gain, float pitch = 1f) { this.t = t; this.sfx = sfx; this.gain = gain; this.pitch = pitch; } }
        class Bed { public float from, to, gain; public string sfx; public Bed(float from, float to, string sfx, float gain) { this.from = from; this.to = to; this.sfx = sfx; this.gain = gain; } }
        class Data { public Line[] lines = new Line[0]; public Cue[] cues = new Cue[0]; public Bed[] beds = new Bed[0]; }

        static readonly Dictionary<string, Data> All = new Dictionary<string, Data>
        {
            // 0 el libro bajo la linterna · 6 la línea de Irene, sin hora de salida
            ["noche1"] = new Data
            {
                cues = new[] { new Cue(0.5f, "Sfx/paper_turn", 0.7f) },
                beds = new[] { new Bed(0f, 99f, "Sfx/ambience", 0.4f) },
            },
            // 0 Irene en el fregadero, 1981 · 6 Kila en el pasillo · 12,5 el tubo de planos en la cocina
            ["noche2"] = new Data
            {
                lines = new[]
                {
                    new Line(0.9f, 4.4f, "comic_noche2_1", "Mi hermana tarareaba esa canción fregando los platos."),
                    new Line(6.6f, 5.2f, "comic_noche2_2", "Al escondite inglés siempre ganaba yo. Tardé años en saber que se dejaba."),
                    new Line(13.0f, 5.8f, "comic_noche2_3", "No le conté a mi madre lo de los planos. Le dije que aquello estaba lleno de ratas."),
                },
                cues = new[] { new Cue(3.2f, "Sfx/intro_plato", 0.45f) },
                beds = new[] { new Bed(0f, 5.9f, "Sfx/intro_cocina", 0.4f), new Bed(6f, 12.4f, "Sfx/ambience", 0.45f), new Bed(12.5f, 99f, "Sfx/intro_cocina", 0.4f) },
            },
            // 0 la llave en la mano · 5,5 la fachada de noche
            ["noche4"] = new Data
            {
                lines = new[]
                {
                    new Line(0.7f, 4.7f, "comic_noche4_1", "No había puesto. No había contrato. Había una llave que no existía."),
                    new Line(6.3f, 4.2f, "comic_noche4_2", "Entrar, abrir un cajón y salir. Diez minutos."),
                },
                cues = new[] { new Cue(0.3f, "Sfx/intro_llavero", 0.6f) },
                beds = new[] { new Bed(0f, 5.4f, "Sfx/ambience", 0.35f), new Bed(5.5f, 99f, "Sfx/street_rain", 0.45f) },
            },
            // 0 la puerta que no abre · 5 la caja · 12 la cocina a las tres
            ["noche5"] = new Data
            {
                lines = new[]
                {
                    new Line(1.0f, 3.4f, "comic_noche5_1", "Empujé. Luego golpeé. Luego grité."),
                    new Line(5.4f, 6.4f, "comic_noche5_2", "En la oficina había una caja con agua, latas, pilas y una manta. Alguien había hecho la compra para mí."),
                    new Line(12.7f, 4.8f, "comic_noche5_3", "Los domingos comía con mi madre. Pensé: a las tres se dará cuenta."),
                },
                cues = new[] { new Cue(0.7f, "Sfx/intro_portazo", 0.45f), new Cue(2.2f, "Sfx/intro_portazo", 0.7f), new Cue(2.8f, "Sfx/intro_portazo", 0.7f, 0.94f), new Cue(3.5f, "Sfx/intro_portazo", 0.85f, 0.9f) },
                beds = new[] { new Bed(0f, 11.9f, "Sfx/ambience", 0.4f), new Bed(12f, 99f, "Sfx/intro_cocina", 0.4f) },
            },
            // 0 el auricular · 6 la foto de Irene
            ["noche6"] = new Data
            {
                lines = new[]
                {
                    new Line(0.7f, 5.2f, "comic_noche6_1", "Eran mis palabras del día anterior. Las que le dije a un teléfono que no funcionaba."),
                    new Line(6.8f, 4.6f, "comic_noche6_2", "«Estoy bien.» Con esas mismas palabras mi hermana dejó de existir."),
                },
                cues = new[] { new Cue(0.2f, "Sfx/intro_descolgar", 0.6f) },
                beds = new[] { new Bed(0f, 5.9f, "Sfx/intro_linea", 0.5f), new Bed(6f, 99f, "Sfx/intro_cocina", 0.3f) },
            },
            // 0 la libreta: 612 y, debajo, 1590
            ["noche7"] = new Data
            {
                lines = new[]
                {
                    new Line(0.8f, 6.6f, "comic_noche7_1", "En mi libreta había un 612. Debajo, con mi letra pero más apretada, ponía 1590."),
                    new Line(8.2f, 2.6f, "comic_noche7_2", "Yo no lo había escrito. Creo."),
                },
                cues = new[] { new Cue(0.2f, "Sfx/paper_pickup", 0.7f) },
                beds = new[] { new Bed(0f, 99f, "Sfx/ambience", 0.4f) },
            },
            // 0 la radio en el 1610 · 7,5 la cinta con el nombre de Irene
            ["noche8"] = new Data
            {
                lines = new[]
                {
                    new Line(0.6f, 6.8f, "comic_noche8_1", "Cuarto día dentro. La radio estaba en el 1610. Yo la había dejado en el 1590. ¿O no?"),
                    new Line(8.1f, 5.0f, "comic_noche8_2", "Había dicho su nombre. Diez años esperando a que alguien de allí dijera su nombre."),
                },
                beds = new[] { new Bed(0f, 7.4f, "Sfx/static", 0.22f), new Bed(0f, 99f, "Sfx/ambience", 0.35f) },
            },
            // 0 el walkie se queda mudo · 4 la rejilla
            ["noche9"] = new Data
            {
                lines = new[]
                {
                    new Line(0.7f, 2.9f, "comic_noche9_1", "Quise odiarle. Me salió a medias."),
                    new Line(4.7f, 5.2f, "comic_noche9_2", "Cuando se cortó la voz siguió sonando algo, debajo del suelo. Como un fuelle."),
                },
                beds = new[] { new Bed(0f, 3.4f, "Sfx/static", 0.25f), new Bed(0f, 99f, "Sfx/ambience", 0.4f) },
            },
            // 0 tres platos · 4,6 suena el teléfono · 7,2 lo coge ella
            ["noche10"] = new Data
            {
                cues = new[] { new Cue(1.2f, "Sfx/intro_plato", 0.6f), new Cue(4.5f, "Sfx/intro_timbre", 0.75f), new Cue(6.3f, "Sfx/intro_timbre", 0.7f), new Cue(7.25f, "Sfx/intro_descolgar", 0.8f) },
                beds = new[] { new Bed(0f, 99f, "Sfx/intro_cocina", 0.45f), new Bed(0f, 99f, "Sfx/street_rain", 0.08f) },
            },
        };

        static string PathOf(string id) => Path.Combine(Application.streamingAssetsPath, "Noches", id + ".mp4");
        public static bool Exists(string id) => All.ContainsKey(id) && File.Exists(PathOf(id));

        readonly Data _d;
        readonly StoryAudio _audio;
        readonly StorySound[] _bedS;
        GameObject _go;
        VideoPlayer _vp;
        RenderTexture _rt;
        bool _prepared, _errored, _ended;
        float _load, _v, _stuck, _skipHeld, _shownT;
        double _last = -1;
        int _line, _cue;
        Line _shown;
        StorySound _voice;

        /// <summary>Ha acabado, se ha saltado o no se puede ver: toca pasar de página.</summary>
        public bool Done { get; private set; }
        /// <summary>Se ha visto hasta el final y ha dicho todas sus voces y sonidos. Para InterludeTest.</summary>
        public bool Complete { get; private set; }
        public float Time_ => _v;
        public string Report => $"{_v:F1} s, voces {_line}/{_d.lines.Length}, sonidos {_cue}/{_d.cues.Length}" + (_errored ? ", ERROR de vídeo" : "");

        public NightVideo(string id, StoryAudio audio)
        {
            _d = All[id];
            _audio = audio;
            _bedS = new StorySound[_d.beds.Length];
            foreach (var l in _d.lines) if (StoryAudio.Clip("Comic/Voz/" + l.voice) == null) Debug.LogError("[NightVideo] Falta la voz " + l.voice);
            foreach (var c in _d.cues) StoryAudio.Clip(c.sfx);
            foreach (var b in _d.beds) StoryAudio.Clip(b.sfx);
            _go = new GameObject("NightVideo_" + id);
            _vp = _go.AddComponent<VideoPlayer>();
            _vp.playOnAwake = false;
            _vp.waitForFirstFrame = true;
            _vp.isLooping = false;
            _vp.skipOnDrop = true;
            _vp.audioOutputMode = VideoAudioOutputMode.None;
            _vp.renderMode = VideoRenderMode.RenderTexture;
            _vp.source = VideoSource.Url;
            _vp.prepareCompleted += OnPrepared;
            _vp.errorReceived += (_, msg) => { _errored = true; Debug.LogWarning("[NightVideo] " + id + ": " + msg); };
            _vp.loopPointReached += _ => _ended = true;
            _vp.url = PathOf(id);
            _vp.Prepare();
        }

        void OnPrepared(VideoPlayer p)
        {
            if (_go == null) return;
            _rt = new RenderTexture(Mathf.Max(16, (int)p.width), Mathf.Max(16, (int)p.height), 0, RenderTextureFormat.ARGB32) { name = "NightVideo" };
            _rt.Create();
            var prev = RenderTexture.active;
            RenderTexture.active = _rt;
            GL.Clear(false, true, Color.black);
            RenderTexture.active = prev;
            p.targetTexture = _rt;
            _prepared = true;
            p.Play();
        }

        public void Update(float dt)
        {
            if (Done) return;
            if (Input.GetMouseButton(1)) { _skipHeld += dt; if (_skipHeld >= SkipHold) { Done = true; return; } }
            else _skipHeld = 0f;
            if (_errored) { Done = true; return; }
            if (!_prepared) { _load += dt; if (_load > LoadTimeout) { Debug.LogWarning("[NightVideo] no carga"); Done = true; } return; }
            double now = _vp.time;
            _stuck = now == _last ? _stuck + dt : 0f;
            _last = now;
            _v = Mathf.Max(_v, (float)now);
            while (_cue < _d.cues.Length && _v >= _d.cues[_cue].t) { var c = _d.cues[_cue++]; _audio?.Play(c.sfx, c.gain, c.pitch); }
            while (_line < _d.lines.Length && _v >= _d.lines[_line].t)
            {
                _shown = _d.lines[_line++]; _shownT = 0f;
                _voice?.Stop(0.15f);
                _voice = _audio?.Play("Comic/Voz/" + _shown.voice, 1f, 1f, false, 0f, StoryBus.Voice);
            }
            if (_shown != null) _shownT = _v - _shown.t;   // el subtítulo va con el reloj del vídeo, aunque el juego se pare
            for (int i = 0; i < _d.beds.Length; i++)
            {
                var b = _d.beds[i];
                if (_bedS[i] == null && _v >= b.from && _v < b.to) _bedS[i] = _audio?.Play(b.sfx, b.gain, 1f, true, 0.6f, StoryBus.Music);
                else if (_bedS[i] != null && _v >= b.to && !_bedS[i].stopAtEnd) _bedS[i].Stop(0.3f);
            }
            if (_ended || _stuck > StallTimeout)
            {
                Complete = _ended && _line == _d.lines.Length && _cue == _d.cues.Length;
                Done = true;
            }
        }

        /// <summary>Suelta el vídeo, su textura y sus sonidos. Se puede llamar más de una vez.</summary>
        public void Close()
        {
            Done = true;
            _voice?.Stop(0.2f);
            foreach (var s in _bedS) s?.Stop(0.5f);
            if (_vp != null) _vp.Stop();
            if (_go != null) UnityEngine.Object.Destroy(_go);
            _go = null; _vp = null;
            if (_rt != null) { _rt.Release(); UnityEngine.Object.Destroy(_rt); _rt = null; }
        }

        // ------------------------------------------------------------------ Dibujo
        public void Draw()
        {
            StoryGui.Alpha = 1f;
            StoryGui.Clear(Color.black);
            if (_rt != null && _v > 0f)
            {
                float s = Mathf.Min(StoryGui.W / _rt.width, StoryGui.H / _rt.height), w = _rt.width * s, h = _rt.height * s;
                StoryGui.Tex(new Rect((StoryGui.W - w) / 2, (StoryGui.H - h) / 2, w, h), _rt, Color.white);
            }
            if (_shown != null && _shownT < _shown.len)
            {
                var rows = StoryGui.Wrap(_shown.text, 900f, 24);
                float w = 0f;
                foreach (var r in rows) w = Mathf.Max(w, StoryGui.Measure(r, 24));
                float top = StoryGui.H - 54f - rows.Count * 32f;
                StoryGui.Alpha = Mathf.Clamp01(Mathf.Min(_shownT / 0.25f, (_shown.len - _shownT) / 0.4f));
                StoryGui.Fill(new Rect(StoryGui.W / 2 - w / 2 - 20, top - 6, w + 40, rows.Count * 32f + 18), new Color(0, 0, 0, 0.55f));
                for (int i = 0; i < rows.Count; i++) StoryGui.Text(rows[i], StoryGui.W / 2, top + 24 + i * 32, 24, StoryGui.Hex("#f2ead2"), 1);
                StoryGui.Alpha = 1f;
            }
            if (_skipHeld > 0.12f)
            {
                var c = new Vector2(StoryGui.W - 44, 44);
                StoryGui.Tex(new Rect(c.x - 19, c.y - 19, 38, 38), StoryGui.Disc, new Color(0, 0, 0, 0.55f));
                StoryGui.Arc(c, 14, 0f, Mathf.PI * 2f, 3f, StoryGui.Rgba(233, 230, 214, 0.2f));
                StoryGui.Arc(c, 14, -Mathf.PI / 2f, Mathf.Min(1f, _skipHeld / SkipHold) * Mathf.PI * 2f, 3f, StoryGui.Hex("#d8b040"));
                StoryGui.Text("Mantén el botón para saltar", c.x - 30, c.y + 6, 15, StoryGui.Hex("#e9e6d6"), 2, false, 0.85f);
            }
        }
    }
}
