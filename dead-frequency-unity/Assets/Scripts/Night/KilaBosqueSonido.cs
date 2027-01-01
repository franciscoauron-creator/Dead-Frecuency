// El sonido de «Kila y la miel» (1-1-2027), hecho entero aquí con ondas sencillas y un eco corto, como el de una consola de 16 bits: la
// música de cada bosque, lo que se oye de fondo y los efectos. Sin archivos ni Unity, para poder oírlo fuera del editor
// (herramientas/kila_bosque_prueba). Lo toca KilaBosque.cs. La melodía es la misma en los tres bosques: la noche 6, entera; la 7, más lenta
// y en menor; la 8, solo trozos de cajita de música.
using System;
using System.Collections.Generic;

namespace DeadFrequency
{
    public static class KilaBosqueSonido
    {
        public const int Hz = 32000;
        static float Nota(int midi) => 440f * (float)Math.Pow(2, (midi - 69) / 12.0);

        enum Voz { Caja, Cuadrada, Triangulo, Flauta }
        /// <summary>Una nota sumada en d. vuelta: lo que se sale por el final entra por el principio (para los bucles).</summary>
        static void Toca(float[] d, float en, float dura, float hz, float vol, Voz v, bool vuelta, float hacia = 0f)
        {
            int a = (int)(en * Hz), n = (int)((dura + (v == Voz.Caja ? 1.1f : .06f)) * Hz); double f = 0;
            for (int i = 0; i < n; i++)
            {
                int k = a + i; if (k >= d.Length) { if (!vuelta) return; k %= d.Length; } float t = i / (float)Hz, h = hacia > 0f ? hz + (hacia - hz) * Math.Min(1f, t / dura) : hz;
                if (v == Voz.Flauta) h *= 1f + .006f * (float)Math.Sin(t * 34f) * Math.Min(1f, t * 4f); f += h / Hz; float p = (float)(f - Math.Floor(f)), s, e = Math.Min(1f, t * 250f);
                switch (v)
                {
                    case Voz.Caja: s = (float)Math.Sin(p * 6.28318f) + .4f * (float)Math.Sin(p * 25.1327f) * (float)Math.Exp(-t * 9f) + .16f * (float)Math.Sin(p * 43.98f) * (float)Math.Exp(-t * 22f); e *= (float)Math.Exp(-t * 3.4f) * Math.Min(1f, (n - i) / 900f); break;
                    case Voz.Cuadrada: s = (p < .25f ? .9f : -.3f) * .6f; e *= Math.Min(1f, Math.Max(0f, (dura - t) * 60f + 1f)) * (.55f + .45f * (float)Math.Exp(-t * 6f)); break;
                    case Voz.Triangulo: s = (float)Math.Round((4f * Math.Abs(p - .5f) - 1f) * 7.5f) / 7.5f; e *= Math.Min(1f, Math.Max(0f, (dura - t) * 60f + 1f)); break;
                    default: s = (float)Math.Sin(p * 6.28318f) + .22f * (float)Math.Sin(p * 12.5664f); e = Math.Min(1f, t * 22f) * Math.Min(1f, Math.Max(0f, (dura - t) * 20f + 1f)); break;
                }
                d[k] += s * e * vol;
            }
        }
        static void Eco(float[] d, float s, float k, bool vuelta) { int r = (int)(s * Hz); float lp = 0f; if (vuelta) { var c = (float[])d.Clone(); for (int g = 1; g <= 4; g++) { float a = (float)Math.Pow(k, g); for (int i = 0; i < d.Length; i++) d[(i + r * g) % d.Length] += c[i] * a; } } else for (int i = r; i < d.Length; i++) { lp += (d[i - r] - lp) * .5f; d[i] += lp * k; } }
        static float[] Ajusta(float[] d, float pico) { float m = .0001f; foreach (var x in d) m = Math.Max(m, Math.Abs(x)); for (int i = 0; i < d.Length; i++) d[i] *= pico / m; return d; }

        // Vals de dieciséis compases, de (nota, tiempos). 0 = silencio.
        static readonly int[] Canto =
        {
            76,2, 79,1,  77,1, 76,1, 74,1,  72,2, 67,1,  67,3,   69,2, 72,1,  71,1, 69,1, 67,1,  74,3,  0,3,
            76,2, 79,1,  77,1, 76,1, 74,1,  72,2, 67,1,  69,3,   74,1, 72,1, 71,1,  69,1, 71,1, 74,1,  72,3,  0,3,
        };
        static readonly int[][] Acordes = { new[] { 48, 64, 67 }, new[] { 43, 62, 65 }, new[] { 45, 60, 64 }, new[] { 40, 59, 64 }, new[] { 41, 60, 65 }, new[] { 48, 60, 64 }, new[] { 43, 59, 65 }, new[] { 43, 59, 62 }, new[] { 48, 64, 67 }, new[] { 43, 62, 65 }, new[] { 45, 60, 64 }, new[] { 41, 60, 65 }, new[] { 38, 57, 65 }, new[] { 43, 59, 65 }, new[] { 48, 60, 64 }, new[] { 48, 60, 64 } };
        /// <summary>De mayor a menor: bajan el mi, el la y el si.</summary>
        static int Menor(int n) { int c = n % 12; return c == 4 || c == 9 || c == 11 ? n - 1 : n; }

        public static float[] Musica(int miedo)
        {
            float t = miedo == 0 ? .36f : miedo == 1 ? .52f : .62f; var d = new float[(int)(48 * t * Hz)]; float en = 0f; int baja = miedo == 0 ? 0 : miedo == 1 ? -3 : -5;
            for (int i = 0; i < Canto.Length; i += 2)
            {
                int n = Canto[i]; float l = Canto[i + 1] * t; bool falta = miedo == 2 && (i / 2 % 7 == 3 || i / 2 % 5 == 4 || i > 40);      // de noche, a la cajita le faltan púas
                if (n > 0 && !falta) { int m = (miedo > 0 ? Menor(n) : n) + baja; Toca(d, en + (miedo == 2 ? (i * 37 % 11) * .012f : 0f), l * .92f, Nota(m) * (miedo == 2 ? 1f - .004f * (i % 5) : 1f), miedo == 0 ? .30f : .34f, Voz.Caja, true); if (miedo == 0) Toca(d, en, l * .9f, Nota(m - 12), .10f, Voz.Flauta, true); else if (miedo == 1) Toca(d, en, l * .9f, Nota(m - 12), .09f, Voz.Flauta, true); }
                en += l;
            }
            for (int c = 0; c < 16; c++)
            {
                var a = Acordes[c]; int N(int k) => (miedo > 0 ? Menor(a[k]) : a[k]) + baja; float b = c * 3 * t;
                if (miedo < 2) { Toca(d, b, t * (miedo == 0 ? .8f : 2.6f), Nota(N(0)), .24f, Voz.Triangulo, true); for (int q = 1; q < 3; q++) for (int k = 1; k < 3; k++) Toca(d, b + q * t, t * .35f, Nota(N(k)), miedo == 0 ? .055f : .035f, Voz.Cuadrada, true); }
                else if (c % 4 == 0) { Toca(d, b, t * 11.6f, Nota(c % 8 == 0 ? 31 : 32), .20f, Voz.Triangulo, true); Toca(d, b + t * 4f, t * 7f, Nota(c % 8 == 0 ? 43 : 44) * 1.006f, .05f, Voz.Flauta, true); }
            }
            Eco(d, t * .75f, miedo == 0 ? .22f : miedo == 1 ? .34f : .45f, true); return Ajusta(d, .62f);
        }

        /// <summary>El bosque de fondo, en bucle: viento; de día, pájaros; al anochecer, grillos; de noche, lluvia.</summary>
        public static float[] Fondo(int miedo)
        {
            int n = Hz * 12; var d = new float[n]; var g = new Random(40 + miedo); float a = 0f, b = 0f, h = 0f;
            for (int i = 0; i < n + Hz; i++)
            {
                float r = (float)g.NextDouble() * 2f - 1f, t = i / (float)Hz, v = .55f + .45f * (float)Math.Sin(t * 6.28318f / 6f) * (float)Math.Sin(t * 6.28318f / 4f + 1f); a += (r - a) * .03f; b += (a - b) * (.02f + .03f * v); h = r - a;
                float s = b * (miedo == 2 ? 3.4f : 2.2f) * v + (miedo == 2 ? h * .035f * (.8f + .2f * v) + (g.Next(900) == 0 ? r * .25f : 0f) : 0f); if (i < n) d[i] += s * Math.Min(1f, t); else d[i - n] += s * (1f - (i - n) / (float)Hz);      // la cola se funde con el principio
            }
            if (miedo == 0) for (int k = 0; k < 9; k++) { float en = .4f + k * 1.27f + (float)g.NextDouble() * .5f, f = 2100 + g.Next(1500); int p = 2 + g.Next(4); for (int j = 0; j < p; j++) Toca(d, en + j * .11f, .06f, f, .05f, Voz.Flauta, true, f * (j % 2 == 0 ? 1.25f : .85f)); }
            if (miedo == 1) for (int k = 0; k < 24; k++) for (int j = 0; j < 3; j++) Toca(d, k * .5f + j * .045f, .03f, 4150f, .028f, Voz.Flauta, true);
            return Ajusta(d, miedo == 2 ? .5f : .36f);
        }

        /// <summary>El zumbido de las abejas, en bucle: dice si hay un tarro cerca.</summary>
        public static float[] Abejas() { int n = Hz * 2; var d = new float[n]; for (int k = 0; k < 5; k++) { int f = 164 + k * 9; for (int i = 0; i < n; i++) { float t = i / (float)Hz, p = (f * t + .35f * (float)Math.Sin(6.28318f * (2 + k) * t)) % 1f; if (p < 0) p += 1f; d[i] += (2f * p - 1f) * (.5f + .5f * (float)Math.Sin(6.28318f * (1 + k % 3) * t + k)); } } float y = 0f; for (int v = 0; v < 2; v++) for (int i = 0; i < n; i++) { y += (d[i] - y) * .25f; if (v == 1) d[i] = y; } return Ajusta(d, .5f); }
        /// <summary>El señor cerca, en bucle: portadora grave y nieve a golpes, como una radio que no coge nada.</summary>
        public static float[] Portadora() { int n = Hz * 3; var d = new float[n]; var g = new Random(9); float a = 0f; for (int i = 0; i < n; i++) { float t = i / (float)Hz, r = (float)g.NextDouble() * 2f - 1f; a += (r - a) * .3f; float pul = (float)Math.Pow(Math.Max(0, Math.Sin(6.28318f * t)), 6); d[i] = .5f * (float)Math.Sin(6.28318f * 55f * t) + .3f * (float)Math.Sin(6.28318f * 58f * t) + a * (.25f + .8f * pul) * (i % 3 == 0 ? 1f : .7f); } return Ajusta(d, .6f); }

        public static readonly string[] Efectos = "empieza paso barro madera tarro lee guia pica aparece nieve para pisa cogida puerta fin cifra sale".Split(' ');
        public static float[] Efecto(string q)
        {
            float[] D(float s) => new float[(int)(s * Hz)]; var g = new Random(q.Length * 31 + q[0]); float[] d;
            void Ruido(float en, float dura, float corte, float vol, float cae) { float a = 0f; int o = (int)(en * Hz); for (int i = 0; i < (int)(dura * Hz) && o + i < d.Length; i++) { a += ((float)g.NextDouble() * 2f - 1f - a) * corte; d[o + i] += a * vol * (float)Math.Exp(-i / (float)Hz * cae) * Math.Min(1f, i / 60f) * Math.Min(1f, (dura * Hz - i) / 200f); } }
            switch (q)
            {
                case "empieza": d = D(.9f); int[] em = { 67, 72, 76, 79 }; for (int i = 0; i < 4; i++) Toca(d, i * .09f, .12f, Nota(em[i]), .3f, Voz.Cuadrada, false); Eco(d, .13f, .35f, false); return Ajusta(d, .5f);
                case "paso": d = D(.09f); Ruido(0f, .08f, .35f, 1f, 60f); return Ajusta(d, .22f);
                case "barro": d = D(.2f); Ruido(0f, .18f, .09f, 1f, 18f); Toca(d, .02f, .08f, 190f, .12f, Voz.Flauta, false, 90f); return Ajusta(d, .34f);
                case "madera": d = D(.12f); Toca(d, 0f, .05f, 210f, .5f, Voz.Triangulo, false, 150f); Ruido(0f, .04f, .5f, .5f, 90f); return Ajusta(d, .3f);
                case "tarro": d = D(2.3f); int[] ta = { 72, 76, 79, 84, 83, 84, 88 }; float[] tt = { 0f, .11f, .22f, .33f, .55f, .66f, .77f }; for (int i = 0; i < 7; i++) { Toca(d, tt[i], i == 6 ? .7f : .1f, Nota(ta[i]), .28f, Voz.Cuadrada, false); Toca(d, tt[i], i == 6 ? .7f : .1f, Nota(ta[i] - 12), .2f, Voz.Triangulo, false); Toca(d, tt[i], .2f, Nota(ta[i] + 12), .12f, Voz.Caja, false); } Eco(d, .16f, .35f, false); return Ajusta(d, .6f);
                case "lee": d = D(.16f); Toca(d, 0f, .03f, 880f, .3f, Voz.Cuadrada, false); Toca(d, .05f, .04f, 1175f, .3f, Voz.Cuadrada, false); return Ajusta(d, .25f);
                case "guia": d = D(.7f); for (int i = 0; i < 3; i++) Toca(d, i * .15f, .13f, 220f + i * 30f, .2f, Voz.Cuadrada, false, 300f + i * 30f); return Ajusta(d, .25f);
                case "pica": d = D(.35f); Toca(d, 0f, .22f, 900f, .35f, Voz.Cuadrada, false, 180f); Ruido(0f, .1f, .6f, .4f, 30f); return Ajusta(d, .5f);
                case "aparece": d = D(2.2f); Toca(d, 0f, 1.9f, Nota(39), .3f, Voz.Triangulo, false); Toca(d, 0f, 1.9f, Nota(45), .2f, Voz.Flauta, false); Ruido(.05f, 1.4f, .5f, .12f, 2f); Eco(d, .21f, .4f, false); return Ajusta(d, .5f);
                case "nieve": d = D(.5f); Ruido(0f, .45f, .9f, .6f, 5f); return Ajusta(d, .5f);
                case "para": d = D(.5f); Toca(d, 0f, .07f, 1030f, .4f, Voz.Cuadrada, false); Ruido(.07f, .2f, .7f, .25f, 14f); return Ajusta(d, .34f);
                case "pisa": d = D(.25f); Toca(d, 0f, .12f, 88f, .8f, Voz.Triangulo, false, 42f); Ruido(0f, .1f, .12f, .8f, 30f); return Ajusta(d, .5f);
                case "cogida": d = D(2.2f); Ruido(0f, 2.1f, .95f, .55f, .5f); Toca(d, 0f, 2f, 1030f, .16f, Voz.Cuadrada, false); Toca(d, 0f, 1.6f, 110f, .5f, Voz.Triangulo, false, 52f); return Ajusta(d, .85f);
                case "puerta": d = D(.7f); Ruido(0f, .05f, .3f, 1f, 50f); Toca(d, 0f, .08f, 130f, .5f, Voz.Triangulo, false, 80f); Ruido(.34f, .12f, .2f, 1f, 30f); Toca(d, .34f, .14f, 95f, .8f, Voz.Triangulo, false, 48f); return Ajusta(d, .55f);
                case "fin": d = D(1.6f); Toca(d, 0f, 1f, 440f, .35f, Voz.Triangulo, false, 28f); Ruido(0f, .05f, .9f, .6f, 40f); return Ajusta(d, .6f);      // se va la corriente
                case "cifra": d = D(1.4f); Toca(d, 0f, .3f, Nota(57), .5f, Voz.Caja, false); Toca(d, 0f, .9f, Nota(33), .35f, Voz.Triangulo, false); Ruido(0f, .05f, .8f, .5f, 50f); Eco(d, .24f, .45f, false); return Ajusta(d, .6f);
                default: d = D(.4f); Ruido(0f, .05f, .9f, .6f, 50f); Toca(d, .03f, .25f, 60f, .3f, Voz.Flauta, false); return Ajusta(d, .4f);      // sale: vuelve el escritorio
            }
        }

        /// <summary>Todo lo de un bosque, de una vez (tarda: se hace en otro hilo).</summary>
        public static Dictionary<string, float[]> Todo(int miedo)
        {
            var d = new Dictionary<string, float[]> { ["musica"] = Musica(miedo), ["fondo"] = Fondo(miedo), ["abejas"] = Abejas() }; if (miedo == 2) d["portadora"] = Portadora(); foreach (var e in Efectos) d[e] = Efecto(e); return d;
        }
    }
}
