// Utilidades de dibujo con OnGUI compartidas por la radio, el HUD y la cinta.
// Todo se dibuja en un lienzo virtual de 1280x720 (el tamaño del juego web) escalado a la pantalla.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class GuiKit
    {
        public const float W = 1280f;
        public const float H = 720f;

        static Font font;
        static Texture2D white;
        static readonly Dictionary<long, GUIStyle> styles = new Dictionary<long, GUIStyle>();

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Texture2D White
        {
            get
            {
                if (white == null)
                {
                    white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                    white.hideFlags = HideFlags.HideAndDontSave;
                }
                return white;
            }
        }

        /// <summary>Escala y desplazamiento del lienzo virtual (centrado, sin deformar).</summary>
        public static float Scale => Mathf.Min(Screen.width / W, Screen.height / H);
        public static Vector2 Offset
        {
            get
            {
                float s = Scale;
                return new Vector2((Screen.width - W * s) * 0.5f, (Screen.height - H * s) * 0.5f);
            }
        }

        /// <summary>Llamar al principio de cada OnGUI.</summary>
        public static void BeginVirtual()
        {
            float s = Scale;
            Vector2 o = Offset;
            GUI.matrix = Matrix4x4.TRS(new Vector3(o.x, o.y, 0f), Quaternion.identity, new Vector3(s, s, 1f));
        }

        /// <summary>Posición del ratón en coordenadas virtuales (origen arriba a la izquierda). Válida fuera de OnGUI.</summary>
        public static Vector2 Mouse
        {
            get
            {
                float s = Scale;
                Vector2 o = Offset;
                Vector3 m = Input.mousePosition;
                return new Vector2((m.x - o.x) / s, (Screen.height - m.y - o.y) / s);
            }
        }

        /// <summary>Rectángulo que cubre toda la pantalla real (para fundidos a negro) en coordenadas virtuales.</summary>
        public static Rect FullScreen
        {
            get
            {
                float s = Scale;
                Vector2 o = Offset;
                return new Rect(-o.x / s, -o.y / s, Screen.width / s, Screen.height / s);
            }
        }

        // ---- Bordes reales de la pantalla en coordenadas virtuales (si el aspecto no es 16:9, el lienzo 1280x720
        //      queda centrado y estos bordes llegan hasta el borde físico; a 16:9 son 0 / 1280 / 0 / 720).
        public static float Left => FullScreen.xMin;
        public static float Right => FullScreen.xMax;
        public static float Top => FullScreen.yMin;
        public static float Bottom => FullScreen.yMax;

        /// <summary>Margen lateral común del HUD (unidades virtuales).</summary>
        public const float Margin = 20f;
        /// <summary>Alto del bloque de fusibles (abajo a la izquierda).</summary>
        public const float FuseBlockHeight = 54f;
        /// <summary>Borde superior del bloque de fusibles: lo que vaya abajo (cinta...) debe quedar por encima.</summary>
        public static float FusesTop => Bottom - 14f - FuseBlockHeight;

        /// <summary>Convierte un rectángulo en píxeles de pantalla (origen arriba a la izquierda) a coordenadas virtuales.</summary>
        public static Rect ScreenToVirtual(Rect r)
        {
            float s = Scale;
            Vector2 o = Offset;
            return new Rect((r.x - o.x) / s, (r.y - o.y) / s, r.width / s, r.height / s);
        }

        public static Color Hex(string hex, float alpha = 1f)
        {
            Color c;
            if (!ColorUtility.TryParseHtmlString(hex, out c)) c = Color.magenta;
            c.a *= alpha;
            return c;
        }

        public static void Fill(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = prev;
        }

        public static void Stroke(Rect r, Color c, float w)
        {
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y, w, r.height), c);
            Fill(new Rect(r.xMax - w, r.y, w, r.height), c);
        }

        /// <summary>Caja de diálogo minimalista (02-12-2026), del mismo estilo que los fusibles y el minimapa: fondo negro
        /// translúcido y un trazo fino claro. Sin franjas ni colores.</summary>
        public static readonly Color Ink = new Color(0.90f, 0.89f, 0.85f, 1f);
        public static void DialogBox(Rect r, float alpha = 1f)
        {
            Fill(r, new Color(0f, 0f, 0f, 0.62f * alpha));
            Stroke(r, new Color(Ink.r, Ink.g, Ink.b, 0.35f * alpha), 1f);
        }

        /// <summary>Botón minimalista: trazo fino; con el ratón encima se rellena de claro.</summary>
        public static void MinimalButton(Rect r, string label, int size, bool hot)
        {
            Fill(r, hot ? new Color(Ink.r, Ink.g, Ink.b, 0.92f) : new Color(0f, 0f, 0f, 0.55f));
            Stroke(r, new Color(Ink.r, Ink.g, Ink.b, hot ? 1f : 0.5f), 1f);
            Text(label, r.center.x, r.center.y + size * 0.4f, size, hot ? new Color(0.05f, 0.05f, 0.04f, 1f) : Ink, 1, true, false);
        }

        public static GUIStyle Style(int size, bool bold, TextAnchor anchor, bool wrap = false)
        {
            long key = size * 1000L + (bold ? 100 : 0) + (int)anchor * 2 + (wrap ? 1 : 0);
            GUIStyle st;
            if (!styles.TryGetValue(key, out st) || st == null)
            {
                st = new GUIStyle();
                st.font = Font;
                st.fontSize = size;
                st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                st.alignment = anchor;
                st.wordWrap = wrap;
                st.richText = false;
                st.clipping = TextClipping.Overflow;
                st.normal.textColor = Color.white;
                styles[key] = st;
            }
            return st;
        }

        /// <summary>
        /// Texto al estilo drawText del juego web: (x, y) es la línea base aproximada; align 0 izq, 1 centro, 2 der.
        /// </summary>
        public static void Text(string text, float x, float y, int size, Color color, int align = 0, bool bold = false, bool shadow = true, float alpha = 1f)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextAnchor anchor = align == 1 ? TextAnchor.LowerCenter : align == 2 ? TextAnchor.LowerRight : TextAnchor.LowerLeft;
            GUIStyle st = Style(size, bold, anchor);
            float w = 1400f;
            float h = size * 1.5f;
            float left = align == 1 ? x - w / 2 : align == 2 ? x - w : x;
            // La base del texto queda ~0.25*size por encima del borde inferior de la caja.
            Rect r = new Rect(left, y - h + size * 0.28f, w, h);
            Color prev = GUI.color;
            if (shadow)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.85f * alpha * color.a);
                st.normal.textColor = Color.white;
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, st);
            }
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
            GUI.Label(r, text, st);
            GUI.color = prev;
        }

        /// <summary>Texto con salto de línea dentro de un ancho (como drawWrappedText; y = arriba del bloque).</summary>
        public static void Wrapped(string text, float x, float y, float width, int size, Color color, float alpha = 1f, int align = 0, bool shadow = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            TextAnchor anchor = align == 1 ? TextAnchor.UpperCenter : align == 2 ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            GUIStyle st = Style(size, false, anchor, true);
            Rect r = new Rect(x, y - size, width, 400f);
            Color prev = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.85f * alpha);
            if (shadow) GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, st);
            GUI.color = new Color(color.r, color.g, color.b, color.a * alpha);
            GUI.Label(r, text, st);
            GUI.color = prev;
        }

        /// <summary>Alto que ocupa un texto con salto de línea dentro de un ancho (llamar desde OnGUI).</summary>
        public static float WrappedHeight(string text, float width, int size)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return Style(size, false, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(text), width);
        }

        public static float TextWidth(string text, int size, bool bold = false)
        {
            return Style(size, bold, TextAnchor.UpperLeft).CalcSize(new GUIContent(text)).x;
        }

        public static bool Blink(float t, float hz)
        {
            return Mathf.FloorToInt(t * hz) % 2 == 0;
        }
    }
}
