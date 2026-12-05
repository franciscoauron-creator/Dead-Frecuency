// Fusibles del HUD y de la CAM 6 (pedido el 02-12-2026): un dibujo minimalista de fusible de cartucho en blanco y negro
// (vidrio, casquillos y filamento) en vez de barras de colores. El desgaste se ve en el propio dibujo: el filamento se
// ennegrece y adelgaza y el vidrio se ahúma. Fundido = filamento roto. Reiniciando = el vidrio se va rellenando.
// Desgaste ≥ 50 %: parpadea despacio en blanco/gris. ≥ 70 %: parpadea en rojo oscuro (y las luces de la oficina, FuseFlicker).
// Solo presentación: los umbrales de fundido siguen en PowerSystem.
using UnityEngine;

namespace DeadFrequency
{
    public static class FuseArt
    {
        public enum Alert { None, Warn, Hot }
        /// <summary>Desgaste (0..1) a partir del que el fusible parpadea / parpadea en rojo oscuro.</summary>
        public const float WarnAt = 0.5f, HotAt = 0.7f;

        static readonly Color Ink = new Color(0.90f, 0.89f, 0.85f, 1f);
        static readonly Color Grey = new Color(0.42f, 0.42f, 0.40f, 1f);
        static readonly Color RedA = new Color(0x5a / 255f, 0x0f / 255f, 0x0f / 255f, 1f);   // #5a0f0f
        static readonly Color RedB = new Color(0x8a / 255f, 0x1a / 255f, 0x1a / 255f, 1f);   // #8a1a1a

        public static Alert State(float wear01, bool blown, bool resetting) =>
            blown || resetting ? Alert.None : wear01 >= HotAt ? Alert.Hot : wear01 >= WarnAt ? Alert.Warn : Alert.None;

        /// <summary>Color del trazo de ese fusible ahora mismo (parpadeo incluido).</summary>
        public static Color InkFor(Alert a, float t)
        {
            float s = Mathf.Sin(t * Mathf.PI * (a == Alert.Hot ? 2.2f : 1.1f)) * 0.5f + 0.5f;
            if (a == Alert.Warn) return Color.Lerp(Ink, Grey, s);
            if (a == Alert.Hot) return Color.Lerp(RedA, RedB, s);
            return Ink;
        }

        /// <summary>Dibuja el cartucho en r (casquillos incluidos), en las coordenadas actuales de GUI.</summary>
        public static void Draw(Rect r, float wear01, bool blown, bool resetting, float resetK, float t)
        {
            wear01 = Mathf.Clamp01(wear01);
            Alert a = State(wear01, blown, resetting);
            Color ink = InkFor(a, t);
            if (blown) ink = Grey;
            float h = r.height, capW = Mathf.Round(h * 0.6f);
            float lw = Mathf.Max(1f, Mathf.Round(h / 16f));
            Rect glass = new Rect(r.x + capW, r.y + h * 0.12f, r.width - 2f * capW, h * 0.76f);

            // Vidrio: fondo oscuro, ahumado según el desgaste (o negro si se fundió) y relleno al reiniciarse.
            GuiKit.Fill(glass, new Color(0f, 0f, 0f, 0.45f));
            float soot = blown ? 0.55f : wear01 * 0.4f;
            if (soot > 0.01f) GuiKit.Fill(glass, new Color(0.08f, 0.08f, 0.07f, soot));
            if (resetting)
                GuiKit.Fill(new Rect(glass.x, glass.y, glass.width * Mathf.Clamp01(resetK), glass.height), new Color(Ink.r, Ink.g, Ink.b, 0.28f));
            GuiKit.Stroke(glass, new Color(ink.r, ink.g, ink.b, 0.85f), lw);

            // Casquillos: metal macizo con dos estrías.
            for (int side = 0; side < 2; side++)
            {
                Rect cap = new Rect(side == 0 ? r.x : r.xMax - capW, r.y, capW, h);
                GuiKit.Fill(cap, new Color(ink.r * 0.82f, ink.g * 0.82f, ink.b * 0.82f, 1f));
                for (int k = 1; k <= 2; k++)
                    GuiKit.Fill(new Rect(cap.x + cap.width * k / 3f, cap.y + 1f, lw, cap.height - 2f), new Color(0f, 0f, 0f, 0.45f));
            }

            // Filamento: una espiral (onda cuadrada) de casquillo a casquillo; se ennegrece y adelgaza con el desgaste.
            Color fil = blown ? new Color(0.30f, 0.30f, 0.28f, 1f) : Color.Lerp(ink, new Color(0.16f, 0.15f, 0.14f, 1f), wear01 * 0.85f);
            if (resetting) fil = new Color(Ink.r, Ink.g, Ink.b, 0.35f + 0.65f * Mathf.Clamp01(resetK));
            float fw = Mathf.Max(1f, Mathf.Round((h / 11f) * (1f - wear01 * 0.5f)));
            float cy = glass.center.y, amp = glass.height * 0.2f;
            const int N = 12;
            float seg = glass.width / N;
            int gapA = blown ? N / 2 - 1 : -1, gapB = blown ? N / 2 + 1 : -1;
            for (int i = 0; i < N; i++)
            {
                if (blown && i >= gapA && i < gapB) continue;
                float x0 = glass.x + i * seg;
                float y = cy + (i % 2 == 0 ? -amp : amp);
                if (blown && (i == gapA - 1 || i == gapB)) y += amp * 0.8f;   // los extremos rotos, caídos
                GuiKit.Fill(new Rect(x0, y - fw * 0.5f, seg + fw * 0.5f, fw), fil);
                if (i < N - 1 && !(blown && (i == gapA - 1 || i == gapB - 1)))
                    GuiKit.Fill(new Rect(x0 + seg - fw * 0.5f, cy - amp - fw * 0.5f, fw, amp * 2f + fw), fil);
            }
            if (blown)   // gotitas de metal fundido en el fondo del vidrio
            {
                GuiKit.Fill(new Rect(glass.center.x - 3f * lw, glass.yMax - 3f * lw, 2f * lw, 2f * lw), fil);
                GuiKit.Fill(new Rect(glass.center.x + 2f * lw, glass.yMax - 2.5f * lw, 1.5f * lw, 1.5f * lw), fil);
            }
        }
    }
}
