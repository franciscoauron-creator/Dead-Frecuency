// Pantalla de muerte común (04-12-2026, fran: «cuando mueras tendrás una pantalla de muerte en la que se verá a quien te
// mató posando y te explicarán cómo puedes defenderte de él»). Para todas las noches y modos.
// El retrato (pose de cuerpo entero, blanco y negro, fondo transparente, recortado al contorno) sale de
// Arte/nuevo/scripts/retratos_muerte.py → Resources/Muerte/<id>.png. v2 del 05-12: texto en blanco y gris, centrado.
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
                return new[] { "ACTUAR: «Aplaudir» le calma mucho; quiere público.", "SINTONIZAR en 1030 le quita señal.", "Roza las balas sin tocarlas para cargar la SEÑAL y usar REALIMENTAR." };
            }
            switch (key)
            {
                case "kila":
                    if (ctx == "noche6") return new[] { "Se esconde bajo la consola del TERMINAL: oirás su risa.", "Mira al TERMINAL y mantén la linterna sobre sus ojos hasta que se vaya.", "Si la dejas mucho rato, ataca." };
                    if (ctx == "noche8") return new[] { "Salta de fila en fila en las BUTACAS cuando no la miras.", "Mírala un rato y retrocede. Si llega a la primera fila, ataca." };
                    if (ctx == "noche9" || ctx == "noche7") return new[] { "Se mete en un armario y desajusta una fase.", "Corta esa fase con su interruptor (OFF) y se irá.", "Si tardas, te roba el walkie: búscalo por la sala." };
                    return new[] { "Puede venir por cualquiera de las dos puertas.", "Enciende la luz para verla y CIERRA la puerta mientras esté ahí.", "REALIMENTAR en la radio también la aleja, pero con ella gasta más energía." };
                case "coro":
                    if (ctx == "noche3") return new[] { "Detrás de la cortina hay tres cabezas: una tiene los ojos blancos.", "Mantén la linterna quieta sobre la de ojos blancos para calmarlo.", "La cabeza equivocada lo enfada." };
                    if (ctx == "noche6" || ctx == "noche8" || ctx == "noche9" || ctx == "noche7") return new[] { "Llega cantando a la puerta.", "Mira la puerta y mantén la linterna sobre él antes de que acabe la canción.", "Cada vez aguanta un poco más la luz: no la apartes." };
                    return new[] { "Vigila la CAM 2 (Archivo). Cuando llegue a la puerta izquierda, enciéndele la luz.", "Huirá a otra sala: búscalo por las cámaras, date la vuelta, marca esa cámara en el cuadro y tira de SOBRETENSIÓN.", "No le cierres la puerta mucho rato: rompe la persiana." };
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
                    return new[] { "Solo se le echa con la radio: haz clic en ella, busca su voz y pulsa REALIMENTAR.", "Las puertas no lo paran para siempre." };
            }
        }

        /// <summary>Primera muerte contra cada uno: lo que piensa Mikel, sin explicar los mandos. Null = directamente la explicación.</summary>
        public static string FirstHint(string key, string ctx)
        {
            switch (key)
            {
                case "kila":
                    if (ctx == "noche6") return "Se tapaba los ojos con la luz. Y yo, mirando a otro lado.";
                    if (ctx == "noche8") return "Solo se mueve cuando no la miro. Como entonces.";
                    if (ctx == "noche7" || ctx == "noche9") return "Estaba dentro del armario, enredando con una fase. Esa fase tiene interruptor.";
                    if (ctx == "pelea") return null;
                    return "Encendí la luz y me alegré de verla. La puerta seguía abierta.";
                case "coro":
                    if (ctx == "noche3") return "De las tres cabezas, solo una me miraba.";
                    if (ctx == "pelea") return null;
                    if (ctx == "noche6" || ctx == "noche7" || ctx == "noche8" || ctx == "noche9") return "Cubero les daba la luz en la cara y se callaban los tres.";
                    return "Cubero encendía la luz de sala y se acababa la función.";
                case "oyente": return ctx == "pelea" ? null : "No me vio. Me oyó.";
                case "energia": return "El generador es de segunda mano. Se lo pedí todo a la vez.";
                case "senal": return "Prieto lo dejó escrito: la misma onda, del revés.";
                default:
                    if (ctx == "pelea") return null;
                    if (ctx == "directo") return "Cuatro cifras. Las estaban diciendo por la radio.";
                    if (ctx == "noche8") return "Mientras sonaba la cinta se quedaba escuchándose.";
                    return "No soporta que le devuelvan su voz. Lo decía la cinta.";
            }
        }

        static readonly HashSet<string> seen = new HashSet<string>();
        static string curDeath;
        static float lastT = float.MaxValue;
        static bool curFirst;

        /// <summary>¿Es la primera vez que muere así en esta partida? Se decide una vez por muerte y se guarda.</summary>
        static bool First(string key, string ctx, float t)
        {
            string id = "muerte_" + key + "_" + ctx;
            if (id != curDeath || t < lastT)
            {
                curDeath = id;
                bool save = Flow.Active && !AutoShot.Active;
                curFirst = FirstHint(key, ctx) != null && !(save ? Flow.HasFlag(id) : seen.Contains(id));
                if (save) Flow.SetFlag(id); else seen.Add(id);
            }
            lastT = t;
            return curFirst;
        }

        static Texture2D grad;
        /// <summary>Dónde quedó el último texto y el último retrato (coordenadas virtuales; para la prueba -dfmuerte).</summary>
        public static Rect LastTextRect, LastPortraitRect;

        // Maquetación (05-12-2026, fran: «el texto y el modelo se ven mal»). Lienzo 1280x720; abajo queda libre la franja
        // de los botones (REINTENTAR / MENÚ a Bottom-84) o del «haz clic» (Bottom-48).
        const float TextX = 96f, TextW = 520f;          // columna del texto
        const float PicX0 = 680f, PicX1 = 1200f;        // columna del retrato
        const float AreaTop = 44f;                      // arriba de las dos columnas
        static float AreaBottom => GuiKit.Bottom - 108f; // abajo de las dos columnas (por encima de los botones)

        /// <summary>Dibuja la pantalla (llamar tras GuiKit.BeginVirtual, en Repaint). t = segundos desde la muerte.</summary>
        public static void Draw(string who, float t, string ctx)
        {
            if (Event.current.type != EventType.Repaint) return;
            string key = Key(who);
            GuiKit.Fill(GuiKit.FullScreen, new Color(0f, 0f, 0f, Mathf.Clamp01(t * 1.5f) * 0.96f));
            if (t < 0.25f) return;
            float a = Mathf.Clamp01((t - 0.25f) / 0.6f);
            float bottom = AreaBottom;
            // retrato: encajado en su columna (sin deformar, apoyado abajo), entra despacio y «posa»: respira y,
            // de vez en cuando, tiembla como una señal mala
            var tex = Portrait(key);
            LastPortraitRect = new Rect();
            if (tex != null)
            {
                float boxW = PicX1 - PicX0, boxH = bottom - AreaTop;
                float s = Mathf.Min(boxW / tex.width, boxH / tex.height) * 0.97f;   // 3 % de holgura para respirar
                float w = tex.width * s, h = tex.height * s;
                float breathe = 1f + Mathf.Sin(t * 1.7f) * 0.01f;
                float rise = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.25f) / 1.0f))) * 14f;
                float cx = (PicX0 + PicX1) / 2f;
                var r = new Rect(cx - w * breathe / 2f, bottom - h * breathe + rise, w * breathe, h * breathe);
                LastPortraitRect = r;
                // halo claro muy suave detrás, y una sombra de suelo
                if (grad == null) grad = MakeGlow();
                Color pc = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.07f * a);
                GUI.DrawTexture(new Rect(cx - boxW * 0.55f, r.center.y - r.height * 0.6f, boxW * 1.1f, r.height * 1.2f), grad);
                GUI.color = new Color(0f, 0f, 0f, 0.9f * a);
                GUI.DrawTexture(new Rect(cx - w * 0.45f, bottom - 10f, w * 0.9f, 20f), grad);
                bool glitch = Mathf.PerlinNoise(t * 3f, 7.3f) > 0.8f;
                GUI.color = new Color(1f, 1f, 1f, a * (glitch ? 0.55f : 1f));
                if (glitch) GUI.DrawTexture(new Rect(r.x + Random.Range(-6f, 6f), r.y, r.width, r.height), tex);
                else GUI.DrawTexture(r, tex);
                GUI.color = pc;
            }
            // texto: columna izquierda, centrada en vertical; blanco y gris, sin colores
            Color ink = GuiKit.Ink, dim = new Color(0.58f, 0.57f, 0.54f, 1f), faint = new Color(Ink.r, Ink.g, Ink.b, 0.35f);
            string head = key == "energia" ? "TE HAS QUEDADO" : "TE HA ATRAPADO";
            string name = Name(key), sub = Subtitle(key);
            if (key == "senal") sub = "Mikel, por la radio: «Buenas noches, Kilohercio. No se me vaya nadie.»";
            bool first = First(key, ctx, t);
            string tipHead = first ? "MIKEL" : "CÓMO DEFENDERTE";
            string[] tips = first ? new[] { "«" + FirstHint(key, ctx) + "»" } : Tips(key, ctx);
            const int HeadSz = 16, NameSz = 54, SubSz = 19, LabelSz = 15, TipSz = 19;
            float hHead = Height(head, HeadSz, true), hName = Height(name, NameSz, true), hSub = Height(sub, SubSz, false);
            float hLabel = Height(tipHead, LabelSz, true);
            float hTips = 0f;
            foreach (var line in tips) hTips += Height(line, TipSz, false, TextW - 22f) + 10f;
            float total = hHead + 4f + hName + 14f + 1f + 14f + hSub + 40f + hLabel + 14f + hTips - 10f;
            float y = Mathf.Max(AreaTop, AreaTop + (bottom - AreaTop - total) / 2f);
            float top = y, x = TextX;
            y += Label(head, x, y, HeadSz, true, dim, a) + 4f;
            y += Label(name, x, y, NameSz, true, ink, a) + 14f;
            GuiKit.Fill(new Rect(x, y, 56f, 1f), new Color(faint.r, faint.g, faint.b, faint.a * a));
            y += 1f + 14f;
            y += Label(sub, x, y, SubSz, false, new Color(0.74f, 0.73f, 0.70f, 1f), a) + 40f;
            float b = Mathf.Clamp01((t - 1.1f) / 0.6f);
            y += Label(tipHead, x, y, LabelSz, true, dim, b) + 14f;
            foreach (var line in tips)
            {
                GuiKit.Fill(new Rect(x + 1f, y + TipSz * 0.5f, 6f, 6f), new Color(ink.r, ink.g, ink.b, 0.8f * b));
                y += Label(line, x + 22f, y, TipSz, false, ink, b, TextW - 22f) + 10f;
            }
            LastTextRect = Rect.MinMaxRect(x, top, x + TextW, y - 10f);
        }

        static Color Ink => GuiKit.Ink;

        static float Height(string text, int size, bool bold, float width = TextW)
        {
            return GuiKit.Style(size, bold, TextAnchor.UpperLeft, true).CalcHeight(new GUIContent(text), width);
        }

        /// <summary>Texto con salto de línea colocado por su borde de arriba (con sombra). Devuelve el alto ocupado.</summary>
        static float Label(string text, float x, float y, int size, bool bold, Color c, float alpha, float width = TextW)
        {
            var st = GuiKit.Style(size, bold, TextAnchor.UpperLeft, true);
            float h = st.CalcHeight(new GUIContent(text), width);
            if (alpha > 0f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.85f * alpha);
                GUI.Label(new Rect(x + 2f, y + 2f, width, h), text, st);
                GUI.color = new Color(c.r, c.g, c.b, c.a * alpha);
                GUI.Label(new Rect(x, y, width, h), text, st);
                GUI.color = prev;
            }
            return h;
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
