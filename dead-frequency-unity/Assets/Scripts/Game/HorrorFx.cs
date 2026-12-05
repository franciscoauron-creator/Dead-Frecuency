// Texturas procedurales de terror compartidas (04-12-2026, versión 1.2): gota de sangre, viñeta y la ruleta (dial
// circular) del menú. Se crean una vez y se reutilizan (pantalla de carga y menú).
using UnityEngine;

namespace DeadFrequency
{
    public static class HorrorFx
    {
        static Texture2D drip, vignette, knob;

        /// <summary>Gota que chorrea: columna blanca con alfa, punta redonda abajo (se tiñe al dibujar).</summary>
        public static Texture2D Drip
        {
            get
            {
                if (drip != null) return drip;
                drip = new Texture2D(32, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "gota" };
                var px = new Color[32 * 256];
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 32; x++)
                    {
                        float fy = y / 255f;                         // 0 abajo (punta), 1 arriba
                        float half = Mathf.Lerp(0.22f, 0.5f, Mathf.Pow(fy, 0.4f));
                        float dx = Mathf.Abs(x / 31f - 0.5f);
                        float a = Mathf.Clamp01((half - dx) * 30f);
                        float tip = Vector2.Distance(new Vector2(x / 31f, fy * 8f), new Vector2(0.5f, 0.32f));
                        a = Mathf.Max(a * (fy > 0.04f ? 1f : 0f), Mathf.Clamp01((0.3f - tip) * 20f));
                        float shine = Mathf.Clamp01(1f - Mathf.Abs(x / 31f - 0.38f) * 12f) * 0.35f;
                        px[y * 32 + x] = new Color(1f, 0.4f + shine, 0.4f + shine, a);
                    }
                drip.SetPixels(px); drip.Apply(false);
                return drip;
            }
        }

        /// <summary>Viñeta: negro en los bordes, transparente en el centro.</summary>
        public static Texture2D Vignette
        {
            get
            {
                if (vignette != null) return vignette;
                const int n = 128;
                vignette = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "vineta" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = x / (n - 1f) * 2f - 1f, v = y / (n - 1f) * 2f - 1f;
                        float d = Mathf.Sqrt(u * u * 0.8f + v * v);
                        px[y * n + x] = new Color(0, 0, 0, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.35f, d)));
                    }
                vignette.SetPixels(px); vignette.Apply(false);
                return vignette;
            }
        }

        /// <summary>Ruleta del menú: mando de metal negro con moleteado en el borde, tapa con anillos cepillados y
        /// luz de arriba a la izquierda. El indicador rojo es fijo (lo dibuja el menú).</summary>
        public static Texture2D Knob
        {
            get
            {
                if (knob != null) return knob;
                const int n = 256;
                knob = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, name = "ruleta" };
                var px = new Color[n * n];
                var rng = new System.Random(1983);
                float[] grain = new float[n * n];
                for (int i = 0; i < grain.Length; i++) grain[i] = (float)rng.NextDouble();
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;   // v hacia arriba
                        float r = Mathf.Sqrt(u * u + v * v);
                        float ang = Mathf.Atan2(u, v);                                     // 0 arriba, horario
                        float alpha = Mathf.Clamp01((0.985f - r) * n * 0.5f);
                        if (alpha <= 0f) { px[y * n + x] = new Color(0, 0, 0, 0); continue; }
                        float light = Mathf.Clamp01(0.5f + 0.5f * (-u * 0.6f + v * 0.8f));   // luz de arriba a la izquierda
                        Color c;
                        if (r > 0.80f)
                        {
                            // moleteado: 72 estrías
                            float ridge = 0.5f + 0.5f * Mathf.Cos(ang * 72f);
                            float b = 0.06f + ridge * 0.09f + light * 0.10f;
                            if (r > 0.95f) b *= 0.6f;
                            c = new Color(b, b * 0.95f, b * 0.95f);
                        }
                        else if (r > 0.76f)
                        {
                            float b = 0.02f + light * 0.06f; c = new Color(b, b, b);           // ranura
                        }
                        else
                        {
                            // tapa: anillos concéntricos cepillados y un brillo
                            float rings = 0.5f + 0.5f * Mathf.Sin(r * 140f + grain[y * n + x] * 1.5f);
                            float b = 0.07f + rings * 0.025f + light * 0.08f;
                            float spec = Mathf.Pow(Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(-0.3f, 0.38f)) * 1.6f), 3f) * 0.18f;
                            b += spec;
                            c = new Color(b * 1.05f, b * 0.95f, b * 0.92f);
                        }
                        // sombra interior abajo-derecha en el borde
                        c *= Mathf.Lerp(0.75f, 1f, light);
                        c.a = alpha;
                        px[y * n + x] = c;
                    }
                knob.SetPixels(px); knob.Apply(true);
                return knob;
            }
        }
    }
}
