// Pantalla de muerte común (04-12-2026, fran: «cuando mueras tendrás una pantalla de muerte en la que se verá a quien te
// mató posando y te explicarán cómo puedes defenderte de él»). Para todas las noches y modos.
// El retrato (pose amenazante, fondo transparente) sale de Arte/nuevo/scripts/retratos_muerte.py → Resources/Muerte/<id>.png.
// Uso, dentro de OnGUI tras GuiKit.BeginVirtual(): DeathScreen.Draw(quién, segundos desde la muerte, contexto).
//   quién: "locutor", "kila" (o "mascota"), "coro", "oyente", "energia", "senal".
//   contexto: "oficina", "directo" (noche 5), "noche3", "noche6", "noche7", "noche8", "noche9", "dead" (noche 10), "sotano".
// Deja libre la franja de abajo (los botones REINTENTAR / MENÚ o el «haz clic» de cada noche van ahí).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class DeathScreen
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static string Key(string who)
        {
            if (string.IsNullOrEmpty(who)) return "locutor";
            string w = who.ToLowerInvariant();
            if (w.Contains("mascota") || w.Contains("kila")) return "kila";
            if (w.Contains("coro")) return "coro";
            if (w.Contains("oyente")) return "oyente";
            if (w.Contains("power") || w.Contains("outage") || w.Contains("energ")) return "energia";
            if (w.Contains("senal") || w.Contains("señal") || w.Contains("dead") || w.Contains("frecuencia")) return "senal";
            return "locutor";   // locutor, boss (EN DIRECTO), animatronic sin más datos
        }

        static Texture2D Portrait(string key)
        {
            string file = key == "energia" || key == "senal" ? "locutor" : key;
            if (!cache.TryGetValue(file, out var t)) { t = Resources.Load<Texture2D>("Muerte/" + file); cache[file] = t; }
            return t;
        }

        public static string Name(string key)
        {
            switch (key)
            {
                case "kila": return "KILA";
                case "coro": return "EL CORO";
                case "oyente": return "EL OYENTE";
                case "energia": return "SIN ENERGÍA";
                case "senal": return "DEAD FREQUENCY";
                default: return "EL LOCUTOR";
            }
        }

        static string Subtitle(string key)
        {
            switch (key)
            {
                case "kila": return "La mascota del programa. Juega al escondite... y nunca pierde.";
                case "coro": return "Tres voces en un mismo cuerpo. Cantan cuando se acercan.";
                case "oyente": return "No ve. Solo escucha. Cada ruido que haces le dice dónde estás.";
                case "energia": return "Sin luz, sin puertas, sin radio. En la oscuridad, el Locutor siempre llega.";
                case "senal": return "La propia señal. Cuando la corrupción llega al máximo, la emisión te traga.";
                default: return "La voz de «La Hora Kilohercio». La emisión debe continuar.";
            }
        }

        /// <summary>Cómo defenderse de cada uno, según dónde se juega.</summary>
        public static string[] Tips(string key, string ctx)
        {
            if (ctx == "pelea")
            {
                if (key == "kila") return new[] { "ACTUAR: «Apartar la vista» y, sin mirarla, girarle la llave.", "No la toques mientras la miras.", "Sus lágrimas solo avanzan si te mueves: quédate quieto." };
                if (key == "coro") return new[] { "ACTUAR: «Tararear la sintonía» los calma mucho.", "La voz grave avisa despacio; la aguda, casi nada: atento al esquivar.", "SINTONIZAR en 610 les quita señal." };
                return new[] { "ACTUAR: «Aplaudir» le calma mucho; quiere público.", "SINTONIZAR en 1030 le quita señal.", "Roza las balas sin tocarlas para cargar la SEÑAL y usar REPELER." };
            }
            switch (key)
            {
                case "kila":
                    if (ctx == "noche6") return new[] { "Se esconde bajo la consola del TERMINAL: oirás su risa.", "Mira al TERMINAL y mantén la linterna sobre sus ojos hasta que se vaya.", "Si la dejas mucho rato, ataca." };
                    if (ctx == "noche8") return new[] { "Salta de fila en fila en las BUTACAS cuando no la miras.", "Mírala un rato y retrocede. Si llega a la primera fila, ataca." };
                    if (ctx == "noche9" || ctx == "noche7") return new[] { "Se mete en un armario y desajusta una fase.", "Corta esa fase con su interruptor (OFF) y se irá.", "Si tardas, te roba el walkie: búscalo por la sala." };
                    return new[] { "Puede venir por cualquiera de las dos puertas.", "Enciende la luz para verla y CIERRA la puerta mientras esté ahí.", "La radio la CALMA o la REPELE, pero gasta más energía." };
                case "coro":
                    if (ctx == "noche3") return new[] { "Detrás de la cortina hay tres cabezas: una tiene los ojos blancos.", "Mantén la linterna quieta sobre la de ojos blancos para calmarlo.", "La cabeza equivocada lo enfada." };
                    if (ctx == "noche6" || ctx == "noche8" || ctx == "noche9" || ctx == "noche7") return new[] { "Llega cantando a la puerta.", "Mira la puerta y pulsa CALMAR (la sintonía del walkie) antes de que acabe la canción.", "CALMAR se gasta con el uso: no lo malgastes." };
                    return new[] { "Vigila la CAM 2 (Archivo). Cuando llegue a la puerta izquierda, enciéndele la luz.", "Luego irá al generador (CAM 6): sintonízalo en la radio y pulsa CALMAR.", "No le cierres la puerta mucho rato: rompe la persiana." };
                case "oyente":
                    return new[] { "No te ve: te oye. Anda despacio y no hagas ruido.", "Cuando se pare a escuchar, quédate quieto.", "En los escondites revisa dentro agachándose: no te escondas donde acaba de oír algo." };
                case "energia":
                    return new[] { "Cada puerta cerrada y cada luz encendida gasta energía.", "Usa la radio antes que las puertas.", "Cierra solo cuando haya alguien de verdad en la puerta." };
                case "senal":
                    return new[] { "La corrupción sube sola: púrgala a tiempo en el transmisor.", "Sin calibrar el transmisor en la noche 9 empiezas con más corrupción.", "No dejes de vigilar a los tres mientras purgas." };
                default:
                    if (ctx == "directo") return new[] { "Cuando se encienda el cartel ON AIR, mira la CAM 1A.", "Sintoniza su frecuencia, escucha el código de 4 cifras y tecléalo en el panel.", "Si no llegas, cierra la puerta para ganar tiempo." };
                    if (ctx == "noche6") return new[] { "Aparece al otro lado del cristal de la CABINA.", "Busca SU frecuencia en el walkie: la barra de SEÑAL se llena cuanto más cerca estés.", "Mantenla 1,5 s y se irá." };
                    if (ctx == "noche9" || ctx == "noche7") return new[] { "Llega a la puerta: lo oirás acercarse.", "Busca SU frecuencia en el walkie: la barra de SEÑAL se llena cuanto más cerca estés. Mantenla 1,5 s.", "Con la puerta cerrada tienes más tiempo." };
                    if (ctx == "noche8") return new[] { "Vigila el ESCENARIO: si deja el micro, viene a por ti.", "Mantén la cinta sonando: su propia voz lo retiene." };
                    if (ctx == "noche3") return new[] { "Habla por el walkie desde el pasillo.", "Encuentra su frecuencia y mantenla para que se vaya." };
                    return new[] { "Solo se le echa con la radio: haz clic en ella, busca su voz y pulsa REPELER.", "Las puertas no lo paran para siempre." };
            }
        }

        static Texture2D grad;

        /// <summary>Dibuja la pantalla (llamar tras GuiKit.BeginVirtual, en Repaint). t = segundos desde la muerte.</summary>
        public static void Draw(string who, float t, string ctx)
        {
            if (Event.current.type != EventType.Repaint) return;
            string key = Key(who);
            float W = GuiKit.W, H = GuiKit.H;
            GuiKit.Fill(GuiKit.FullScreen, new Color(0f, 0f, 0f, Mathf.Clamp01(t * 1.5f) * 0.96f));
            if (t < 0.25f) return;
            float a = Mathf.Clamp01((t - 0.25f) / 0.6f);
            // retrato: entra desde la derecha y «posa» (respira, se mece y parpadea como una señal mala)
            var tex = Portrait(key);
            if (tex != null)
            {
                float h = H * 0.92f, w = h * tex.width / tex.height;
                float slide = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 0.9f))) * 120f;
                float breathe = 1f + Mathf.Sin(t * 1.7f) * 0.012f;
                float sway = Mathf.Sin(t * 0.9f) * 6f;
                var r = new Rect(W * 0.70f - w * breathe / 2f + slide + sway, H * 0.04f + h * (1f - breathe), w * breathe, h * breathe);
                // halo rojo detrás
                if (grad == null) grad = MakeGlow();
                Color pc = GUI.color;
                GUI.color = new Color(0.75f, 0.08f, 0.05f, 0.55f * a);
                GUI.DrawTexture(new Rect(r.center.x - r.width * 0.75f, r.center.y - r.height * 0.55f, r.width * 1.5f, r.height * 1.1f), grad);
                bool glitch = Mathf.PerlinNoise(t * 3f, 7.3f) > 0.78f;
                GUI.color = new Color(1f, 1f, 1f, a * (glitch ? 0.6f : 1f));
                if (glitch) GUI.DrawTexture(new Rect(r.x + Random.Range(-10f, 10f), r.y, r.width, r.height), tex);
                else GUI.DrawTexture(r, tex);
                GUI.color = pc;
            }
            // texto a la izquierda
            Color ink = GuiKit.Hex("#e8e2c8"), red = GuiKit.Hex("#d24030"), dim = GuiKit.Hex("#9a9480");
            float x = GuiKit.Left + 70f;
            GuiKit.Text(key == "energia" ? "TE HAS QUEDADO" : "TE HA ATRAPADO", x, 120f, 20, dim, 0, true, true, a);
            GuiKit.Text(Name(key), x + 3f, 184f, 64, new Color(0.45f, 0.05f, 0.03f, 0.9f), 0, true, false, a);
            GuiKit.Text(Name(key), x, 181f, 64, red, 0, true, false, a);
            GuiKit.Wrapped(Subtitle(key), x, 214f, 560f, 19, ink, a);
            float b = Mathf.Clamp01((t - 1.1f) / 0.6f);
            if (b <= 0f) return;
            GuiKit.Text("CÓMO DEFENDERTE", x, 312f, 22, ink, 0, true, true, b);
            GuiKit.Fill(new Rect(x, 320f, 230f, 2f), new Color(red.r, red.g, red.b, b));
            float y = 352f;
            foreach (var line in Tips(key, ctx))
            {
                GuiKit.Text("•", x, y, 20, red, 0, true, false, b);
                GuiKit.Wrapped(line, x + 22f, y - 18f, 560f, 19, ink, b);
                y += GuiKit.WrappedHeight(line, 560f, 19) + 12f;
            }
        }

        static Texture2D MakeGlow()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float v = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)); v = v * v;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, v));
                }
            t.Apply();
            return t;
        }
    }
}
