// Port de src/game/scenes/InterludeScene.ts como clase reutilizable (la usan la escena Interlude y,
// de respaldo, la Intro si falta un vídeo). Páginas: titulares, recortes de prensa, transmisiones con
// texto que se escribe solo y escenas de investigación con documentos que se pueden leer.
// Clic / Espacio / Enter avanza; Tab salta toda la secuencia.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class InterludePlayer
    {
        const float TypeSpeed = 45f;
        static readonly Rect ContinueBtn = new Rect(StoryGui.W / 2 - 160, StoryGui.H - 92, 320, 46);
        const int HoverNone = -2, HoverContinue = -1;

        readonly Page[] _pages;
        readonly Action _onDone;
        readonly string _voicePrefix;
        readonly StoryAudio _audio;
        readonly bool _allowTab;

        int _index;
        float _t;
        float _chars;
        readonly HashSet<int> _read = new HashSet<int>();
        int _openDoc = -1;
        int _hover = HoverNone;
        bool _done;

        StoryAudio.Radio _radio;
        readonly List<AudioClip> _voiceQueue = new List<AudioClip>();
        float _voiceNextAt;
        int _voiceLine = -1;   // frase cuya voz suena (llamadas: el texto no se adelanta a la voz)
        bool _voiced;
        ComicPlayer _comic;   // página de viñetas

        /// <param name="voicePrefix">Prefijo de los archivos de voz (i_&lt;id&gt;), en Resources/Story/Voice/.</param>
        /// <param name="allowTab">false cuando lo usa la intro (allí TAB se mantiene 3 s).</param>
        public InterludePlayer(Page[] pages, Action onDone, string voicePrefix, StoryAudio audio, bool allowTab = true)
        {
            _pages = pages ?? new Page[0];
            _onDone = onDone;
            _voicePrefix = voicePrefix ?? "";
            _audio = audio;
            _allowTab = allowTab;
        }

        Page Current => _index < _pages.Length ? _pages[_index] : null;
        public bool Done => _done;

        // ---- Para las pruebas grabadas (InterludeDirector -dfinterludio)
        /// <summary>Se avisa con el nombre de cada voz que empieza a sonar.</summary>
        public static Action<string> VoicePlayed;
        /// <summary>La página ya lo ha dicho y escrito todo: solo espera el clic.</summary>
        public bool PageIdle
        {
            get
            {
                var p = Current;
                if (p == null) return false;
                if (p.kind == PageKind.Transmission) return _voiceQueue.Count == 0 && _t >= _voiceNextAt && _chars >= TotalChars(p);
                return p.kind != PageKind.Investigation && _t > 4f;
            }
        }
        public void Advance() => Next();

        /// <summary>Viñetas de la página actual (null si no es de viñetas). Para InterludeTest.</summary>
        public ComicPlayer TestComic => Current != null && Current.kind == PageKind.Comic ? _comic : null;
        public Page TestPage => Current;
        /// <summary>Frases de la página que no tienen su voz grabada. Para InterludeTest.</summary>
        public string TestMissingVoices()
        {
            var p = Current; string s = "";
            if (p != null && p.kind == PageKind.Transmission)
                for (int i = 0; i < p.lines.Length; i++) if (!p.lines[i].StartsWith("[")) { var n = _voicePrefix + "_" + VoicePage + "_" + i; if (StoryAudio.Clip("Voice/" + n) == null) s += n + " "; }
            return s;
        }
        /// <summary>Muestra todo el texto (y el documento doc, si es una página de objetos). Para InterludeTest.</summary>
        public void TestShowAll(int doc) { if (Current.lines != null) _chars = TotalChars(Current); _voiceLine = 99; _t = 5f; _openDoc = doc; }

        public void Enter() => StartPage();

        public void Exit()
        {
            _radio?.Stop();
            _radio = null;
            _comic?.Stop();
        }

        /// <summary>Número de página para las voces: las de viñetas no cuentan.</summary>
        int VoicePage { get { int n = 0; for (int i = 0; i < _index; i++) if (_pages[i].kind != PageKind.Comic) n++; return n; } }

        void StartPage()
        {
            _t = 0f;
            _chars = 0f;
            _read.Clear();
            _openDoc = -1;
            _radio?.Stop();
            _radio = null;
            _voiceQueue.Clear();
            var p = Current;
            if (p == null) return;
            _comic?.Stop();
            _comic = p.kind == PageKind.Comic ? new ComicPlayer(p.title, _audio, null) : null;
            if (p.kind == PageKind.Transmission)
            {
                if (_voicePrefix.Length > 0)
                    for (int i = 0; i < p.lines.Length; i++)
                    {
                        var clip = StoryAudio.Clip("Voice/" + _voicePrefix + "_" + VoicePage + "_" + i);
                        if (clip != null) _voiceQueue.Add(clip);
                    }
                _voiceNextAt = 0.6f;
                _voiceLine = -1;
                _voiced = p.call && _voiceQueue.Count == p.lines.Length && _audio != null;
                if (_audio != null)
                {
                    _radio = _audio.StartRadio();
                    _radio.SetStatic(_voiceQueue.Count > 0 ? 0.22f : 0.35f);
                    _radio.SetVoice(_voiceQueue.Count > 0 ? 0f : 0.5f, 130f);
                }
            }
            if (p.kind == PageKind.Newspaper || p.kind == PageKind.Title) _audio?.Click(0.4f);
        }

        void Next()
        {
            _index++;
            if (_index >= _pages.Length)
            {
                _radio?.Stop();
                _radio = null;
                if (!_done) { _done = true; _onDone?.Invoke(); }
                return;
            }
            StartPage();
        }

        static int TotalChars(Page p)
        {
            int n = 0;
            foreach (var l in p.lines) n += l.Length;
            return n;
        }

        public void Update(float dt)
        {
            if (_done) return;
            _t += dt;
            var p = Current;
            if (p == null) return;

            if (_allowTab && Input.GetKeyDown(KeyCode.Tab))
            {
                _index = _pages.Length - 1;
                Next();
                return;
            }

            if (p.kind == PageKind.Comic)
            {
                if (!_comic.Done) _comic.Update(dt);
                if (_comic.Done) Next();
                return;
            }

            bool advance = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool click = Input.GetMouseButtonDown(0);
            Vector2 mouse = GuiKit.Mouse;

            if (p.kind == PageKind.Transmission)
            {
                if (_radio != null && _voiceQueue.Count > 0 && _t >= _voiceNextAt)
                {
                    var clip = _voiceQueue[0];
                    _voiceQueue.RemoveAt(0);
                    _radio.PlayLine(clip);
                    VoicePlayed?.Invoke(clip.name);
                    _voiceNextAt = _t + clip.length + 0.45f;
                    _voiceLine++;
                }
                int total = TotalChars(p);
                if (_voiced)
                {
                    // Cada frase se escribe mientras suena su voz; clic = pasar a la siguiente frase.
                    int lineEnd = 0;
                    for (int i = 0; i <= _voiceLine && i < p.lines.Length; i++) lineEnd += p.lines[i].Length;
                    _chars = Mathf.Min(lineEnd, _chars + TypeSpeed * dt);
                    if (advance || click)
                    {
                        if (_voiceQueue.Count > 0) { _chars = lineEnd; _voiceNextAt = _t; }
                        else if (_chars < total) _chars = total;
                        else Next();
                    }
                    return;
                }
                _chars = Mathf.Min(total, _chars + TypeSpeed * dt);
                if (advance || click)
                {
                    if (_chars < total) _chars = total;
                    else Next();
                }
                return;
            }

            if (p.kind == PageKind.Investigation)
            {
                UpdateInvestigation(p, click, mouse, advance);
                return;
            }

            if ((advance || click) && _t > 0.4f) Next();
        }

        void UpdateInvestigation(Page p, bool click, Vector2 mouse, bool advance)
        {
            bool canLeave = _read.Count >= Mathf.Min(p.minRead, p.items.Length);

            if (_openDoc >= 0)
            {
                if (click || advance || Input.GetKeyDown(KeyCode.Escape))
                {
                    _audio?.Click(0.8f);
                    _openDoc = -1;
                }
                _hover = HoverNone;
                return;
            }

            _hover = HoverNone;
            for (int i = 0; i < p.items.Length; i++)
                if (StoryGui.InRect(mouse, ItemRect(i))) _hover = i;
            if (canLeave && StoryGui.InRect(mouse, ContinueBtn)) _hover = HoverContinue;

            if (click)
            {
                for (int i = 0; i < p.items.Length; i++)
                {
                    if (!StoryGui.InRect(mouse, ItemRect(i))) continue;
                    _audio?.Click(1.1f);
                    _openDoc = i;
                    _read.Add(i);
                    var flag = p.items[i].flag;
                    if (!string.IsNullOrEmpty(flag)) Flow.SetFlag(flag);
                    return;
                }
                if (canLeave && StoryGui.InRect(mouse, ContinueBtn)) { Next(); return; }
            }
            if (advance && canLeave) Next();
        }

        static Rect ItemRect(int i) => new Rect(StoryGui.W / 2 - 330, 260 + i * 78, 660, 62);

        // ------------------------------------------------------------------ Dibujo (dentro de OnGUI, Repaint)

        public void Draw()
        {
            const float W = StoryGui.W, H = StoryGui.H;
            StoryGui.Alpha = 1f;
            StoryGui.Clear(StoryGui.Hex("#050505"));
            var p = Current;
            if (p != null && p.kind == PageKind.Comic)
            {
                _comic?.Draw();
                if (_allowTab) StoryGui.Text("[TAB] saltar", 40, H - 28, 14, StoryGui.Hex("#4d4a40"));
                return;
            }
            float fade = Mathf.Min(1f, _t / 0.6f);

            if (p != null)
            {
                StoryGui.Alpha = fade;
                switch (p.kind)
                {
                    case PageKind.Title: DrawTitle(p); break;
                    case PageKind.Newspaper: DrawNewspaper(p); break;
                    case PageKind.Transmission: DrawTransmission(p); break;
                    case PageKind.Investigation: DrawInvestigation(p); break;
                    case PageKind.Text: DrawTextPage(p); break;
                }
                StoryGui.Alpha = 1f;
            }

            if (p == null || p.kind != PageKind.Investigation || _openDoc >= 0)
            {
                bool blink = Mathf.FloorToInt(_t * 1.5f) % 2 == 0;
                StoryGui.Text(blink ? "clic para continuar ▸" : "clic para continuar  ", W / 2, H - 28, 16, StoryGui.Hex("#6d6a5d"), 1);
            }
            if (_allowTab) StoryGui.Text("[TAB] saltar", 40, H - 28, 14, StoryGui.Hex("#4d4a40"));

            StoryGui.PostFx(0.08f, 0.45f);
        }

        static readonly Color TitleGlow = StoryGui.Rgba(190, 40, 30, 0.8f);

        void DrawTitle(Page p)
        {
            const float W = StoryGui.W, H = StoryGui.H;
            for (int i = 0; i < p.lines.Length; i++)
                StoryGui.Text(p.lines[i], W / 2, H / 2 - 20 + i * 70, 64, StoryGui.Hex("#d8d2b8"), 1, true, 1f, TitleGlow);
            if (!string.IsNullOrEmpty(p.sub))
                StoryGui.Text(p.sub, W / 2, H / 2 + 40 + (p.lines.Length - 1) * 70, 22, StoryGui.Hex("#8f8c7c"), 1);
        }

        void DrawNewspaper(Page p)
        {
            const float W = StoryGui.W, H = StoryGui.H;
            float cx = W / 2, cy = H / 2 - 20;
            var prev = StoryGui.PushRotation(new Vector2(cx, cy), -0.015f);
            const float w = 860f, h = 540f;
            float L = cx - w / 2, T = cy - h / 2;
            StoryGui.Fill(new Rect(L, T, w, h), StoryGui.Hex("#cfc4a4"));
            // Manchas de humedad.
            for (int i = 0; i < 6; i++)
            {
                float sx = cx - 300 + i * 130, sy = cy - 150 + (i * 97) % 300;
                var r = new Rect(sx - 90, sy - 90, 180, 180);
                // Recortadas al papel (los centros están dentro; solo se recorta el borde derecho/abajo).
                r.xMax = Mathf.Min(r.xMax, L + w); r.yMax = Mathf.Min(r.yMax, T + h);
                var full = new Rect(sx - 90, sy - 90, 180, 180);
                var uv = new Rect(0, 1f - r.height / full.height, r.width / full.width, r.height / full.height);
                var pc = GUI.color;
                GUI.color = StoryGui.Rgba(120, 90, 40, 0.25f * StoryGui.Alpha);
                GUI.DrawTextureWithTexCoords(r, StoryGui.Radial, uv, true);
                GUI.color = pc;
            }
            var ink = StoryGui.Hex("#1a1510");
            StoryGui.Text(p.paper, cx, T + 56, 40, ink, 1, true);
            StoryGui.Fill(new Rect(L + 30, T + 72, w - 60, 3), ink);
            StoryGui.Text(p.date, cx, T + 98, 16, StoryGui.Hex("#3a3020"), 1);
            StoryGui.Wrapped(p.headline, L + 40, T + 150, w - 80, 36, 30, StoryGui.Hex("#120e08"), true);
            StoryGui.Wrapped(p.body, L + 40, T + 290, w - 80, 26, 18, StoryGui.Hex("#2a2418"), false, -1, null, false);   // el cuerpo del periódico, en columna
            GUI.matrix = prev;
        }

        static readonly Color FreqGlow = StoryGui.Rgba(255, 190, 80, 0.6f);

        void DrawTransmission(Page p)
        {
            if (p.call) { DrawCall(p); return; }
            const float W = StoryGui.W;
            StoryGui.Static(0.06f);
            StoryGui.Text("◉ " + p.from, 120, 120, 22, StoryGui.Hex("#e05030"), 0, true);
            if (!string.IsNullOrEmpty(p.freq)) StoryGui.Text(p.freq, W - 120, 120, 22, StoryGui.Hex("#f0d890"), 2, false, 1f, FreqGlow);

            // Onda que "habla".
            int total = TotalChars(p);
            float k = _chars < total ? 1f : 0.15f;
            var col = StoryGui.Rgba(240, 216, 144, 0.5f);
            Vector2 prevPt = Vector2.zero;
            for (float x = 120; x <= W - 120; x += 6)
            {
                float y = 170 + Mathf.Sin(x * 0.05f + _t * 9f) * 10f * Mathf.Sin(_t * 3f + x * 0.004f) * k;
                var pt = new Vector2(x, y);
                if (x > 120) StoryGui.Line(prevPt, pt, 2f, col);
                prevPt = pt;
            }

            int budget = Mathf.FloorToInt(_chars);
            float yy = 240;
            var text = StoryGui.Hex("#e8e0c0");
            foreach (var line in p.lines)
            {
                if (budget <= 0) break;
                int shown = Mathf.Min(budget, line.Length);
                budget -= line.Length;
                yy += StoryGui.Wrapped(line, 120, yy, W - 240, 30, 22, text, false, shown) + 16;
            }
        }

        // ---- Llamada por radio: R (silueta) habla a la izquierda, Mikel escucha a la derecha.
        static Texture2D _rTex, _mikelTex;
        static readonly Color Amber = StoryGui.Hex("#f0d890"), AmberDim = StoryGui.Rgba(240, 216, 144, 0.35f);

        void DrawCall(Page p)
        {
            const float W = StoryGui.W;
            if (_rTex == null) _rTex = Resources.Load<Texture2D>("Story/Portraits/r");
            if (_mikelTex == null) _mikelTex = Resources.Load<Texture2D>("Story/Portraits/mikel");
            StoryGui.Static(0.04f);

            int total = TotalChars(p);
            bool talking = _chars < total || (_radio != null && _voiceQueue.Count > 0) || _t < _voiceNextAt;

            const float S = 300f, Y = 70f;
            var rRect = new Rect(70, Y, S, S);
            var mRect = new Rect(W - 70 - S, Y, S, S);
            // R habla: su retrato a plena luz y con interferencia; Mikel, en penumbra.
            float flick = talking && UnityEngine.Random.value < 0.06f ? 0.55f : 1f;
            // Quién dice la frase que se está mostrando: las que empiezan por «Mikel: » son suyas.
            int budget = Mathf.FloorToInt(_chars), line = 0, shown = 0;
            for (; line < p.lines.Length; line++)
            {
                if (budget <= p.lines[line].Length || line == p.lines.Length - 1) { shown = Mathf.Min(budget, p.lines[line].Length); break; }
                budget -= p.lines[line].Length;
            }
            const string MikelTag = "Mikel: ";
            string said = line < p.lines.Length ? p.lines[line] : "";
            bool byMikel = said.StartsWith(MikelTag);
            if (byMikel) { said = said.Substring(MikelTag.Length); shown = Mathf.Max(0, shown - MikelTag.Length); }
            DrawPortrait(rRect, _rTex, byMikel ? 0.55f : flick, 0.10f, "R.", !byMikel);
            DrawPortrait(mRect, _mikelTex, byMikel ? 1f : 0.55f, 0.03f, "MIKEL", byMikel);

            // Centro: quién llama, la frecuencia y el medidor de señal (se mueve con la voz).
            float cx = W / 2f;
            StoryGui.Text(p.from, cx, Y + 24, 15, AmberDim, 1);
            StoryGui.Text(p.freq, cx, Y + 130, 72, Amber, 1, true, 1f, FreqGlow);
            StoryGui.Text("kHz", cx, Y + 168, 18, AmberDim, 1);
            const int bars = 12;
            for (int i = 0; i < bars; i++)
            {
                float lvl = talking ? Mathf.Clamp01(0.35f + 0.65f * Mathf.PerlinNoise(_t * 7f, i * 0.37f)) : 0.12f;
                float h = 70f * lvl;
                float x = cx - bars * 9f + i * 18f;
                StoryGui.Fill(new Rect(x, Y + 270 - h, 12, h), i / (float)bars < lvl ? Amber : AmberDim);
            }

            // Subtítulos: solo la frase que se está diciendo.
            var box = new Rect(70, 420, W - 140, 190);
            StoryGui.Fill(box, StoryGui.Rgba(10, 8, 6, 0.85f));
            StoryGui.StrokeRect(box, AmberDim);
            StoryGui.Text(byMikel ? "MIKEL" : "R.", box.x + 24, box.y + 38, 20, StoryGui.Hex("#e05030"), 0, true);
            if (said.Length > 0)
                StoryGui.Wrapped(said, box.x + 24, box.y + 70, box.width - 48, 30, 22, StoryGui.Hex("#e8e0c0"), false, shown);
        }

        void DrawPortrait(Rect r, Texture2D tex, float light, float noise, string name, bool active)
        {
            StoryGui.Fill(r, Color.black);
            StoryGui.Tex(r, tex, new Color(light, light * 0.97f, light * 0.92f, 1f));
            StoryGui.Tex(r, StoryGui.Noise[UnityEngine.Random.Range(0, 4)], new Color(1, 1, 1, noise));
            for (float y = r.y; y < r.yMax; y += 3f) StoryGui.Fill(new Rect(r.x, y, r.width, 1f), new Color(0, 0, 0, 0.22f));   // líneas de barrido
            StoryGui.StrokeRect(r, active ? Amber : AmberDim, 2f);
            StoryGui.Text(name, r.center.x, r.yMax + 30, 18, active ? Amber : AmberDim, 1, true);
        }

        static readonly Color InvGlow = StoryGui.Rgba(190, 40, 30, 0.6f);

        void DrawInvestigation(Page p)
        {
            const float W = StoryGui.W, H = StoryGui.H;
            StoryGui.Text(p.title, W / 2, 110, 38, StoryGui.Hex("#d8d2b8"), 1, true, 1f, InvGlow);
            StoryGui.Wrapped(p.intro, 200, 170, W - 400, 26, 18, StoryGui.Hex("#9f9b88"));

            if (_openDoc >= 0)
            {
                var item = p.items[_openDoc];
                StoryGui.Fill(new Rect(170, 130, W - 340, H - 230), StoryGui.Rgba(210, 200, 170, 0.96f));
                StoryGui.Text(item.title, W / 2, 185, 26, StoryGui.Hex("#1a1510"), 1, true);
                StoryGui.Wrapped(item.text, 210, 240, W - 420, 28, 19, StoryGui.Hex("#221c12"));
                return;
            }

            for (int i = 0; i < p.items.Length; i++)
            {
                var r = ItemRect(i);
                bool hover = _hover == i;
                StoryGui.Fill(r, hover ? StoryGui.Rgba(200, 190, 150, 0.16f) : new Color(1, 1, 1, 0.04f));
                StoryGui.StrokeRect(r, _read.Contains(i) ? StoryGui.Rgba(122, 192, 74, 0.6f) : StoryGui.Rgba(200, 190, 150, 0.3f));
                StoryGui.Text((_read.Contains(i) ? "✓ " : "▸ ") + p.items[i].label, r.x + 24, r.y + 39, 21, StoryGui.Hex(hover ? "#f1ecd2" : "#c6c1aa"));
            }

            bool canLeave = _read.Count >= Mathf.Min(p.minRead, p.items.Length);
            if (canLeave)
            {
                bool hover = _hover == HoverContinue;
                StoryGui.Fill(ContinueBtn, StoryGui.Rgba(200, 190, 150, hover ? 0.2f : 0.08f));
                StoryGui.Text("Empezar el turno ▸", W / 2, ContinueBtn.y + 31, 20, StoryGui.Hex("#e9e6d6"), 1);
            }
            else
            {
                StoryGui.Text("Examina al menos un documento.", W / 2, ContinueBtn.y + 31, 16, StoryGui.Hex("#6d6a5d"), 1);
            }
        }

        void DrawTextPage(Page p)
        {
            const float W = StoryGui.W;
            if (!string.IsNullOrEmpty(p.title)) StoryGui.Text(p.title, W / 2, 130, 28, StoryGui.Hex("#d8d2b8"), 1, true);
            StoryGui.Wrapped(p.text, 200, 210, W - 400, 32, 21, StoryGui.Hex("#c6c1aa"));
        }
    }
}
