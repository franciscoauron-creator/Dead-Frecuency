// Utilidades de dibujo del menú principal (OnGUI sobre el lienzo virtual 1280x720 de GuiKit):
// fuentes del sistema (Impact, Brush Script, Consolas), degradados y halos generados por código.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class MenuGfx
    {
        // ------------------------------------------------------------------ Fuentes
        static Font logoFont, scriptFont, osdFont;

        static Font OsFont(ref Font cache, string[] names, int size)
        {
            if (cache != null) return cache;
            try { cache = Font.CreateDynamicFontFromOSFont(names, size); } catch { cache = null; }
            if (cache == null) cache = GuiKit.Font;
            return cache;
        }

        /// <summary>Impact, como el logo de la web.</summary>
        public static Font LogoFont => OsFont(ref logoFont, new[] { "Impact", "Haettenschweiler", "Arial Black", "Arial" }, 96);
        /// <summary>Letra de neón manuscrita.</summary>
        public static Font ScriptFont => OsFont(ref scriptFont, new[] { "Segoe Script", "Lucida Handwriting", "Arial" }, 52);   // Brush Script salía como bloques blancos en OnGUI
        /// <summary>Letra del OSD del vídeo (Consolas negrita).</summary>
        public static Font OsdFont => OsFont(ref osdFont, new[] { "Consolas", "Lucida Console", "Courier New", "Segoe UI Symbol", "Arial" }, 20);

        static readonly Dictionary<string, GUIStyle> styles = new Dictionary<string, GUIStyle>();

        public static GUIStyle Style(Font f, int size, bool bold, TextAnchor anchor)
        {
            string key = (f != null ? f.GetHashCode() : 0) + "|" + size + "|" + bold + "|" + (int)anchor;
            if (!styles.TryGetValue(key, out var st) || st == null)
            {
                st = new GUIStyle
                {
                    font = f,
                    fontSize = size,
                    fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                    alignment = anchor,
                    wordWrap = false,
                    richText = false,
                    clipping = TextClipping.Overflow,
                };
                st.normal.textColor = Color.white;
                styles[key] = st;
            }
            return st;
        }

        /// <summary>Rectángulo de una línea de texto cuya base queda aprox. en y (misma convención que GuiKit.Text).</summary>
        public static Rect LineRect(float x, float y, int size, int align)
        {
            float w = 2000f, h = size * 1.5f;
            float left = align == 1 ? x - w / 2 : align == 2 ? x - w : x;
            return new Rect(left, y - h + size * 0.28f, w, h);
        }

        static TextAnchor Anchor(int align) => align == 1 ? TextAnchor.LowerCenter : align == 2 ? TextAnchor.LowerRight : TextAnchor.LowerLeft;

        /// <summary>Texto sin sombra con la fuente indicada. align 0 izq, 1 centro, 2 der.</summary>
        public static void Text(Font f, string text, float x, float y, int size, Color c, int align = 0, bool bold = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            var prev = GUI.color;
            GUI.color = c;
            GUI.Label(LineRect(x, y, size, align), text, Style(f, size, bold, Anchor(align)));
            GUI.color = prev;
        }

        /// <summary>Texto tipo menú de vídeo VHS: letra gruesa con sombra negra (osdText de la web).</summary>
        public static void Osd(string text, float x, float y, int size, Color c, int align)
        {
            Text(OsdFont, text, x + 2, y + 2, size, new Color(0, 0, 0, 0.85f * c.a), align, true);
            Text(OsdFont, text, x, y, size, c, align, true);
        }

        public static float Width(Font f, string text, int size, bool bold = false)
        {
            return Style(f, size, bold, TextAnchor.LowerLeft).CalcSize(new GUIContent(text)).x;
        }

        // ------------------------------------------------------------------ Texturas generadas
        static Texture2D radial, shadowLeft, bottomShade, glass, dialVignette, grain, scan;

        static Texture2D NewTex(int w, int h, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            return t;
        }

        static Texture2D Radial(int size, Func<float, float> alphaAt)
        {
            var t = NewTex(size, size);
            var px = new Color[size * size];
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(alphaAt(Mathf.Clamp01(d))));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        /// <summary>Gradiente de 256 pasos (vertical: fila 0 = arriba del rectángulo dibujado).</summary>
        static Texture2D Gradient(bool vertical, float[] pos, Color[] cols)
        {
            const int N = 256;
            var t = vertical ? NewTex(1, N) : NewTex(N, 1);
            var px = new Color[N];
            for (int i = 0; i < N; i++)
            {
                float k = i / (N - 1f);
                // En Unity la fila 0 de la textura es la de abajo: invertimos para que pos 0 = arriba.
                px[vertical ? N - 1 - i : i] = Sample(pos, cols, k);
            }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        public static Color Sample(float[] pos, Color[] cols, float k)
        {
            if (k <= pos[0]) return cols[0];
            for (int i = 1; i < pos.Length; i++)
                if (k <= pos[i]) return Color.Lerp(cols[i - 1], cols[i], (k - pos[i - 1]) / Mathf.Max(1e-5f, pos[i] - pos[i - 1]));
            return cols[cols.Length - 1];
        }

        /// <summary>Halo blanco radial (1 en el centro, 0 en el borde).</summary>
        public static Texture2D RadialGlow => radial != null ? radial : (radial = Radial(128, d => 1f - d));

        /// <summary>Sombra radial de la web: 0.7 → 0.35 (55 %) → 0, con radio interior 40/560.</summary>
        public static Texture2D ShadowLeft => shadowLeft != null ? shadowLeft : (shadowLeft = Radial(256, d =>
        {
            float k = Mathf.InverseLerp(40f / 560f, 1f, d);
            return k < 0.55f ? Mathf.Lerp(0.7f, 0.35f, k / 0.55f) : Mathf.Lerp(0.35f, 0f, (k - 0.55f) / 0.45f);
        }));

        public static Texture2D BottomShade => bottomShade != null ? bottomShade
            : (bottomShade = Gradient(true, new[] { 0f, 1f }, new[] { new Color(0, 0, 0, 0), new Color(0, 0, 0, 0.88f) }));

        public static Texture2D DialGlass => glass != null ? glass
            : (glass = Gradient(true, new[] { 0f, 0.55f, 1f }, new[] { GuiKit.Hex("#f6d48a"), GuiKit.Hex("#d9a856"), GuiKit.Hex("#8f6128") }));

        public static Texture2D DialVignette => dialVignette != null ? dialVignette
            : (dialVignette = Gradient(false, new[] { 0f, 0.15f, 0.85f, 1f },
                new[] { new Color(60 / 255f, 25 / 255f, 5 / 255f, 0.55f), new Color(60 / 255f, 25 / 255f, 5 / 255f, 0f), new Color(60 / 255f, 25 / 255f, 5 / 255f, 0f), new Color(60 / 255f, 25 / 255f, 5 / 255f, 0.55f) }));

        public static Texture2D Grain
        {
            get
            {
                if (grain != null) return grain;
                grain = NewTex(128, 128, TextureWrapMode.Repeat);
                grain.filterMode = FilterMode.Point;
                var px = new Color[128 * 128];
                var rnd = new System.Random(7);
                for (int i = 0; i < px.Length; i++) { float v = (float)rnd.NextDouble(); px[i] = new Color(v, v, v, 1); }
                grain.SetPixels(px);
                grain.Apply();
                return grain;
            }
        }

        /// <summary>Líneas de barrido (1 de cada 3 píxeles oscura).</summary>
        public static Texture2D Scanlines
        {
            get
            {
                if (scan != null) return scan;
                scan = NewTex(1, 3, TextureWrapMode.Repeat);
                scan.filterMode = FilterMode.Point;
                scan.SetPixels(new[] { new Color(0, 0, 0, 1), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0) });
                scan.Apply();
                return scan;
            }
        }

        public static void Draw(Rect r, Texture t, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, t, ScaleMode.StretchToFill, true);
            GUI.color = prev;
        }

        /// <summary>Halo radial centrado en (x, y) con el radio dado.</summary>
        public static void Glow(float x, float y, float radius, Color c) => Draw(new Rect(x - radius, y - radius, radius * 2, radius * 2), RadialGlow, c);

        /// <summary>Triángulo hacia abajo aproximado con franjas (marcas del dial).</summary>
        public static void TriangleDown(float cx, float top, float halfW, float h, Color c)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt(h));
            for (int i = 0; i < rows; i++)
            {
                float w = halfW * (1f - i / (float)rows);
                GuiKit.Fill(new Rect(cx - w, top + i, w * 2, 1.05f), c);
            }
        }

        /// <summary>Ruido de película + barrido (PostFX de la web con intensidad baja).</summary>
        public static void PostFx(float amount)
        {
            var full = GuiKit.FullScreen;
            var prev = GUI.color;
            GUI.color = new Color(1, 1, 1, amount);
            float u = UnityEngine.Random.value, v = UnityEngine.Random.value;
            GUI.DrawTextureWithTexCoords(full, Grain, new Rect(u, v, full.width / 256f, full.height / 256f), true);
            GUI.color = new Color(1, 1, 1, 0.16f);
            GUI.DrawTextureWithTexCoords(full, Scanlines, new Rect(0, 0, 1, full.height / 3f), true);
            GUI.color = prev;
        }
    }
}
