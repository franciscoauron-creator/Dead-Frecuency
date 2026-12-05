// Dibujo OnGUI de la narrativa (intro e interludios), equivalente a draw.ts + PostFX.ts de la web.
// Coordenadas del lienzo virtual 1280x720 de GuiKit (llamar a GuiKit.BeginVirtual() antes).
// Texto: (x, y) = línea base como en canvas; sin sombra (como drawText de la web).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class StoryGui
    {
        public const float W = GuiKit.W, H = GuiKit.H;

        /// <summary>Multiplicador global de alfa (globalAlpha del canvas).</summary>
        public static float Alpha = 1f;

        // ------------------------------------------------------------------ Fuente monoespaciada
        static Font _font;
        static bool _fontTried;
        public static Font Font
        {
            get
            {
                if (_font == null && !_fontTried)
                {
                    _fontTried = true;
                    try { _font = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New", "Segoe UI Symbol", "Arial" }, 24); }
                    catch { _font = null; }
                }
                return _font != null ? _font : GuiKit.Font;
            }
        }

        static readonly Dictionary<int, GUIStyle> _styles = new Dictionary<int, GUIStyle>();
        public static GUIStyle Style(int size, bool bold, TextAnchor anchor)
        {
            int key = size * 100 + (bold ? 50 : 0) + (int)anchor;
            if (!_styles.TryGetValue(key, out var st) || st == null)
            {
                st = new GUIStyle
                {
                    font = Font, fontSize = size, fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    alignment = anchor, wordWrap = false, richText = false, clipping = TextClipping.Overflow,
                };
                st.normal.textColor = Color.white;
                _styles[key] = st;
            }
            return st;
        }

        public static float Measure(string s, int size, bool bold = false) =>
            string.IsNullOrEmpty(s) ? 0f : Style(size, bold, TextAnchor.LowerLeft).CalcSize(new GUIContent(s)).x;

        public static Color Hex(string hex, float a = 1f) => GuiKit.Hex(hex, a);
        public static Color Rgba(int r, int g, int b, float a) => new Color(r / 255f, g / 255f, b / 255f, a);

        // ------------------------------------------------------------------ Primitivas
        public static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * Alpha);
            GUI.DrawTexture(r, GuiKit.White);
            GUI.color = prev;
        }

        public static void Tex(Rect r, Texture t, Color c)
        {
            if (t == null) return;
            var prev = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * Alpha);
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            GUI.color = prev;
        }

        public static void StrokeRect(Rect r, Color c, float w = 1f)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
        }

        /// <summary>Segmento de grosor w.</summary>
        public static void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.01f) return;
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one);
            Fill(new Rect(0f, -w * 0.5f, len + w * 0.3f, w), c);
            GUI.matrix = m;
        }

        /// <summary>Arco (ángulos en radianes, 0 = derecha, sentido horario en pantalla).</summary>
        public static void Arc(Vector2 c, float r, float from, float sweep, float w, Color col)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(sweep) * r / 3f));
            Vector2 prev = c + new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * r;
            for (int i = 1; i <= n; i++)
            {
                float a = from + sweep * i / n;
                Vector2 p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                Line(prev, p, w, col);
                prev = p;
            }
        }

        /// <summary>Rotación (radianes, como ctx.rotate) alrededor de un punto. Devuelve la matriz anterior.</summary>
        public static Matrix4x4 PushRotation(Vector2 pivot, float rad)
        {
            var m = GUI.matrix;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(pivot.x, pivot.y, 0f), Quaternion.Euler(0f, 0f, rad * Mathf.Rad2Deg), Vector3.one)
                           * Matrix4x4.Translate(new Vector3(-pivot.x, -pivot.y, 0f));
            return m;
        }

        // ------------------------------------------------------------------ Texto
        static void Label(string s, float x, float y, int size, Color c, int align, bool bold)
        {
            var anchor = align == 1 ? TextAnchor.LowerCenter : align == 2 ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            var st = Style(size, bold, anchor);
            const float bw = 1600f;
            float h = size * 1.5f;
            float left = align == 1 ? x - bw / 2 : align == 2 ? x - bw : x;
            var prev = GUI.color;
            GUI.color = new Color(c.r, c.g, c.b, c.a * Alpha);
            GUI.Label(new Rect(left, y - h + size * 0.28f, bw, h), s, st);
            GUI.color = prev;
        }

        /// <summary>drawText: align 0 izq, 1 centro, 2 der. glow = halo de color (shadowBlur ~12).</summary>
        public static void Text(string s, float x, float y, int size, Color c, int align = 0, bool bold = false, float alpha = 1f, Color? glow = null, float glowBlur = 12f)
        {
            if (string.IsNullOrEmpty(s)) return;
            c.a *= alpha;
            if (glow.HasValue && glowBlur > 0f)
            {
                Color g = glow.Value;
                g.a *= c.a;
                Soft(s, x, y, size, g, align, bold, glowBlur * 0.5f, g.a * 0.75f);
            }
            Label(s, x, y, size, c, align, bold);
        }

        static readonly Vector2[] _disk = BuildDisk();
        static Vector2[] BuildDisk()
        {
            var l = new List<Vector2> { Vector2.zero };
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI * 2f / 6f; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f); }
            for (int i = 0; i < 10; i++) { float a = (i + 0.5f) * Mathf.PI * 2f / 10f; l.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a))); }
            return l.ToArray();
        }

        /// <summary>Texto "desenfocado" (aprox. de ctx.filter = blur): varias copias en un disco de radio r.
        /// coverage = opacidad final aproximada en el centro del trazo.</summary>
        public static void Soft(string s, float x, float y, int size, Color c, int align, bool bold, float radius, float coverage)
        {
            if (string.IsNullOrEmpty(s) || coverage <= 0f) return;
            if (radius < 0.6f) { c.a = coverage; Label(s, x, y, size, c, align, bold); return; }
            int n = _disk.Length;
            float a = 1f - Mathf.Pow(1f - Mathf.Clamp01(coverage), 1f / n);
            c.a = a;
            for (int i = 0; i < n; i++) Label(s, x + _disk[i].x * radius, y + _disk[i].y * radius, size, c, align, bold);
        }

        static readonly Dictionary<string, List<string>> _wrapCache = new Dictionary<string, List<string>>();

        /// <summary>Partición en líneas igual que drawWrappedText (palabras separadas por espacio, \n = párrafo).</summary>
        public static List<string> Wrap(string text, float maxWidth, int size, bool bold = false)
        {
            string key = size + (bold ? "b" : "n") + (int)maxWidth + "|" + text;
            if (_wrapCache.TryGetValue(key, out var cached)) return cached;
            var lines = new List<string>();
            foreach (var paragraph in (text ?? "").Split('\n'))
            {
                string line = "";
                foreach (var word in paragraph.Split(' '))
                {
                    string test = line.Length > 0 ? line + " " + word : word;
                    if (Measure(test, size, bold) > maxWidth && line.Length > 0) { lines.Add(line); line = word; }
                    else line = test;
                }
                lines.Add(line);
            }
            if (_wrapCache.Count > 512) _wrapCache.Clear();
            _wrapCache[key] = lines;
            return lines;
        }

        /// <summary>drawWrappedText: y = línea base de la primera línea. Devuelve la altura usada.
        /// maxChars &gt;= 0 limita los caracteres visibles (máquina de escribir, sin que las palabras salten de línea).</summary>
        public static float Wrapped(string text, float x, float y, float maxWidth, float lineHeight, int size, Color c, bool bold = false, int maxChars = -1, Color? glow = null)
            => Wrapped(text, x, y, maxWidth, lineHeight, size, c, bold, maxChars, glow, Centered);

        /// <summary>(02-12-2026) Los textos de pantalla completa van centrados: por defecto Wrapped centra cada línea en su
        /// ancho. Cada línea se coloca según su ancho COMPLETO, así la máquina de escribir no la hace bailar.</summary>
        public static bool Centered = true;

        public static float Wrapped(string text, float x, float y, float maxWidth, float lineHeight, int size, Color c, bool bold, int maxChars, Color? glow, bool center)
        {
            var lines = Wrap(text, maxWidth, size, bold);
            int budget = maxChars;
            for (int i = 0; i < lines.Count; i++)
            {
                string l = lines[i];
                if (maxChars >= 0)
                {
                    if (budget <= 0) break;
                    if (l.Length > budget) l = l.Substring(0, budget);
                    budget -= lines[i].Length + 1; // +1: el espacio/salto que se come el corte de línea
                }
                float lx = center ? x + (maxWidth - Measure(lines[i], size, bold)) / 2f : x;
                Text(l, lx, y + i * lineHeight, size, c, 0, bold, 1f, glow);
            }
            return lines.Count * lineHeight;
        }

        // ------------------------------------------------------------------ Texturas generadas
        static Texture2D _radial, _disc, _scan, _vignette;
        static Texture2D[] _noise;

        /// <summary>Degradado radial blanco (alfa 1 en el centro -> 0 en el borde).</summary>
        public static Texture2D Radial
        {
            get
            {
                if (_radial == null)
                    _radial = Make(64, 64, (u, v) => { float d = Mathf.Clamp01(new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f); return new Color(1, 1, 1, 1f - d); }, FilterMode.Bilinear);
                return _radial;
            }
        }

        /// <summary>Círculo blanco relleno con borde suavizado.</summary>
        public static Texture2D Disc
        {
            get
            {
                if (_disc == null)
                    _disc = Make(64, 64, (u, v) => { float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 64f; return new Color(1, 1, 1, Mathf.Clamp01(31.5f - d)); }, FilterMode.Bilinear);
                return _disc;
            }
        }

        static Texture2D Make(int w, int h, System.Func<float, float, Color> f, FilterMode fm)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = fm, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        internal static Texture2D[] Noise
        {
            get
            {
                if (_noise == null)
                {
                    _noise = new Texture2D[4];
                    var rng = new System.Random(1981);
                    for (int i = 0; i < 4; i++)
                    {
                        var t = new Texture2D(320, 180, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                        var px = new Color32[320 * 180];
                        for (int k = 0; k < px.Length; k++) { byte v = (byte)rng.Next(256); px[k] = new Color32(v, v, v, 255); }
                        t.SetPixels32(px);
                        t.Apply();
                        _noise[i] = t;
                    }
                }
                return _noise;
            }
        }

        static Texture2D Scanlines
        {
            get
            {
                if (_scan == null)
                {
                    _scan = new Texture2D(1, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.HideAndDontSave };
                    // Fila superior (y = 0 en canvas) negra; la textura de Unity va de abajo arriba.
                    _scan.SetPixels(new[] { new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), Color.black });
                    _scan.Apply();
                }
                return _scan;
            }
        }

        static Texture2D Vignette
        {
            get
            {
                if (_vignette == null)
                {
                    // createRadialGradient(W/2, H/2, H*0.35, W/2, H/2, W*0.72): transparente -> rgba(0,0,0,0.85).
                    float r0 = H * 0.35f, r1 = W * 0.72f;
                    _vignette = Make(320, 180, (u, v) =>
                    {
                        float d = new Vector2((u - 0.5f) * W, (v - 0.5f) * H).magnitude;
                        return new Color(0, 0, 0, 0.85f * Mathf.Clamp01((d - r0) / (r1 - r0)));
                    }, FilterMode.Bilinear);
                }
                return _vignette;
            }
        }

        static readonly Rect Screen01 = new Rect(0, 0, W, H);

        /// <summary>PostFX.render: grano, scanlines y viñeta.</summary>
        public static void PostFx(float grain = 0.07f, float vignette = 1f)
        {
            var noise = Noise[(Time.frameCount >> 1) % 4];
            Tex(Screen01, noise, new Color(1, 1, 1, grain * 0.4f));
            var prev = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.08f * Alpha);
            GUI.DrawTextureWithTexCoords(Screen01, Scanlines, new Rect(0, 0, 1, H / 3f));
            GUI.color = prev;
            Tex(Screen01, Vignette, new Color(1, 1, 1, vignette));
        }

        /// <summary>PostFX.renderStatic: estática a pantalla completa.</summary>
        public static void Static(float alpha)
        {
            Tex(Screen01, Noise[Random.Range(0, 4)], new Color(1, 1, 1, alpha));
        }

        /// <summary>Fondo de toda la pantalla real (incluidas las bandas fuera del 16:9).</summary>
        public static void Clear(Color c)
        {
            float a = Alpha; Alpha = 1f;
            Fill(GuiKit.FullScreen, c);
            Alpha = a;
        }

        public static bool InRect(Vector2 p, Rect r) => p.x >= r.x && p.x <= r.xMax && p.y >= r.y && p.y <= r.yMax;
    }
}
