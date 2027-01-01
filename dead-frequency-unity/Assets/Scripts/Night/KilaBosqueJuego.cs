// «Kila y la miel» (1-1-2027, encargo de fran: «un juego pixelar 2d en el que jugaremos como kila […] explorarás un bosque […] tendrás que
// encontrar 3 tarros de miel en un mapa grande»). Aquí está el juego entero, sin nada de Unity: el bosque, las reglas y el dibujo, en una
// imagen propia de 320 x 240 con color de 15 bits. Lo enseña KilaBosque.cs; los dibujos salen de Arte/nuevo/scripts/kila_bosque_dibujos.py.
// Al no depender de Unity se puede jugar con un bot fuera del editor (herramientas/kila_bosque_prueba).
// · Se anda manteniendo el ratón hacia donde se quiere ir (o con WASD). Pulsando encima de Kila solo se gira.
// · Cada noche se busca un tarro, que puede estar en tres sitios, y con él hay que volver a la casa del centro (fran, 1-1-2027, tras ver el
//   vídeo). Al entrar, todo se queda negro y van saliendo los números, que el jugador apunta en la libreta. El marcador lleva los de las
//   tres noches. De vez en cuando una abeja pasa volando hacia el tarro; con él cogido, hacia la casa.
// · Al coger un tarro salen las abejas: si pican, Kila va despacio un momento. En la hierba alta la pierden antes.
// · Miedo 0: nadie. Miedo 1: un señor con cabeza de radio se deja ver entre los árboles y desaparece al acercarse. Miedo 2: de noche, y
//   ese señor viene. Es el escondite inglés al revés: si Kila mira hacia él, no se mueve; si le da la espalda, avanza. Si la coge, se vuelve
//   a donde estaba el tarro, sin perderlo (o a la casa, si aún no se tenía).
using System;
using System.Collections.Generic;

namespace DeadFrequency
{
    public class KilaBosqueJuego
    {
        public class Nivel { public int miedo; public string numero, empieza, tarro, casa; public string[] sitios; }
        /// <summary>Los tres bosques. Qué noche usa cada uno se decide en KilaBosque.Noches.</summary>
        public static readonly Nivel[] Niveles =
        {
            new Nivel { miedo = 0, numero = "612", sitios = new[] { "colmenar", "pantano", "merienda" }, empieza = "TENGO HAMBRE. HAY UN TARRO DE MIEL EN EL BOSQUE.", tarro = "ESTE ERA DE ALONSO. LO ESCONDIÓ BIEN. ME LO LLEVO A CASA.", casa = "HACE MUCHO QUE NO VIENE NADIE A JUGAR." },
            new Nivel { miedo = 1, numero = "873", sitios = new[] { "radios", "gigante", "pantano" }, empieza = "OTRA VEZ TENGO HAMBRE. HOY HAY MENOS LUZ.", tarro = "ESTE ERA DE PRIETO. NO QUISO BAJAR MÁS. ME LO LLEVO A CASA.", casa = "ME HA DICHO QUE NO ME VAYA." },
            new Nivel { miedo = 2, numero = "1404", sitios = new[] { "butacas", "antena", "colmenar" }, empieza = "SI LE MIRO, NO SE MUEVE. ESE JUEGO ME LO SÉ.", tarro = "ESTE ERA DE CUBERO. ESTÁ FRÍO. ME LO LLEVO A CASA.", casa = "NO SE HA MARCHADO NADIE." },
        };

        // ------------------------------------------------------------------ Dibujos
        class Dib { public int w, h, ax, ay; public ushort[] p; }
        static Dictionary<string, Dib> dibs; static byte[] dibsDe;
        static void Carga(byte[] b)
        {
            if (dibs != null && dibsDe == b) return; var d = new Dictionary<string, Dib>(); int i = 6, n = b[4] | b[5] << 8; short S() { short v = (short)(b[i] | b[i + 1] << 8); i += 2; return v; }
            for (int k = 0; k < n; k++) { int l = b[i++]; var c = new char[l]; for (int j = 0; j < l; j++) c[j] = (char)b[i++]; var q = new Dib { w = S(), h = S(), ax = S(), ay = S() }; q.p = new ushort[q.w * q.h]; for (int j = 0; j < q.p.Length; j++) q.p[j] = (ushort)S(); d[new string(c)] = q; }
            dibs = d; dibsDe = b;
        }
        static Dib D(string n) => dibs[n];
        /// <summary>Un dibujo suelto en RGBA, la fila de arriba primero.</summary>
        public static byte[] Dibujo(byte[] dibujos, string n, out int w, out int h) { Carga(dibujos); var d = D(n); w = d.w; h = d.h; var r = new byte[w * h * 4]; for (int i = 0; i < d.p.Length; i++) { int c = d.p[i]; if (c == 0) continue; r[i * 4] = (byte)((c >> 10 & 31) * 255 / 31); r[i * 4 + 1] = (byte)((c >> 5 & 31) * 255 / 31); r[i * 4 + 2] = (byte)((c & 31) * 255 / 31); r[i * 4 + 3] = 255; } return r; }
        static Dib[] Serie(string n, int c) { var r = new Dib[c]; for (int i = 0; i < c; i++) r[i] = D(n + i); return r; }

        // ------------------------------------------------------------------ El bosque (igual siempre: mismas semillas)
        public const int An = 320, Al = 240, T = 16, N = 160;
        enum Suelo : byte { Hierba, Maleza, Tierra, Agua, Cieno, Puente, Moqueta, Alta }
        readonly Suelo[] suelo = new Suelo[N * N]; readonly byte[] vario = new byte[N * N]; readonly bool[] libre = new bool[N * N];   // libre: claro o camino, sin árboles
        class Cosa { public Dib d, d2; public float x, y; public int hw, fondo; public bool copa; public string texto; public int luz; }
        readonly List<Cosa>[] filas = new List<Cosa>[N + 1]; readonly List<Cosa> carteles = new List<Cosa>(), luces = new List<Cosa>();
        public struct Sitio { public string id, nombre; public int x, y, r; }
        public static readonly Sitio[] Sitios =
        {
            new Sitio { id = "casa", nombre = "LA CASA", x = 80, y = 84, r = 8 }, new Sitio { id = "colmenar", nombre = "EL COLMENAR", x = 28, y = 30, r = 8 }, new Sitio { id = "butacas", nombre = "LAS BUTACAS", x = 84, y = 24, r = 11 },
            new Sitio { id = "radios", nombre = "LAS RADIOS", x = 132, y = 36, r = 9 }, new Sitio { id = "gigante", nombre = "EL ÁRBOL GRANDE", x = 24, y = 88, r = 8 }, new Sitio { id = "antena", nombre = "LA ANTENA", x = 138, y = 86, r = 8 },
            new Sitio { id = "pantano", nombre = "EL PANTANO", x = 32, y = 136, r = 12 }, new Sitio { id = "columpios", nombre = "LOS COLUMPIOS", x = 86, y = 138, r = 7 }, new Sitio { id = "merienda", nombre = "LA MERIENDA", x = 134, y = 132, r = 8 },
        };
        static Sitio Si(string id) { foreach (var s in Sitios) if (s.id == id) return s; throw new ArgumentException(id); }
        uint az = 1; int Azar(int n) { az ^= az << 13; az ^= az >> 17; az ^= az << 5; return (int)(az % (uint)n); }
        float Azarf(float a, float b) => a + (b - a) * (Azar(10000) / 10000f);
        static uint Mez(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974634777); h = (h ^ h >> 13) * 1274126177; return h ^ h >> 16; }
        static float Ruido(float x, float y, int s)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(y); float u = x - a, v = y - b; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); float R(int i, int j) => (Mez(i, j, s) & 1023) / 1023f;
            float p = R(a, b) + (R(a + 1, b) - R(a, b)) * u, q = R(a, b + 1) + (R(a + 1, b + 1) - R(a, b + 1)) * u; return p + (q - p) * v;
        }
        static float Rio(float y) => 55f + 7f * (float)Math.Sin(y / 13f) + 3f * (float)Math.Sin(y / 5.3f);
        Suelo S(int x, int y) => x < 0 || y < 0 || x >= N || y >= N ? Suelo.Maleza : suelo[y * N + x];

        void Camino(string a, string b, int sem)
        {
            Sitio p = Si(a), q = Si(b); float dx = q.x - p.x, dy = q.y - p.y, l = (float)Math.Sqrt(dx * dx + dy * dy), nx = -dy / l, ny = dx / l; int pasos = (int)(l * 3);
            for (int i = 0; i <= pasos; i++)
            {
                float t = i / (float)pasos, o = (Ruido(t * l / 11f, 0.5f, sem) - 0.5f) * 17f * (float)Math.Sin(t * Math.PI), cx = p.x + dx * t + nx * o, cy = p.y + dy * t + ny * o;
                for (int y = (int)cy - 2; y <= cy + 2; y++) for (int x = (int)cx - 2; x <= cx + 2; x++)
                    {
                        if (x < 7 || y < 7 || x >= N - 7 || y >= N - 7) continue; float d = (x + .5f - cx) * (x + .5f - cx) + (y + .5f - cy) * (y + .5f - cy); int k = y * N + x; if (d > 4f) continue; libre[k] = true;
                        if (d > 1.5f) continue; var s = suelo[k]; suelo[k] = s == Suelo.Agua || s == Suelo.Puente ? Suelo.Puente : Suelo.Tierra;
                    }
            }
        }

        void Mapa()
        {
            az = 20270101;
            for (int i = 0; i <= N; i++) filas[i] = new List<Cosa>();
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    int k = y * N + x; vario[k] = (byte)(Mez(x, y, 3) & 255); suelo[k] = Ruido(x / 9f, y / 9f, 1) > 0.58f ? Suelo.Maleza : Ruido(x / 6f, y / 6f, 7) > 0.72f ? Suelo.Alta : Suelo.Hierba;
                    if (Math.Abs(x + .5f - Rio(y)) < 2.4f + Ruido(y / 7f, 2f, 9)) suelo[k] = Suelo.Agua;
                }
            foreach (var s in Sitios) for (int y = s.y - s.r - 1; y <= s.y + s.r + 1; y++) for (int x = s.x - s.r - 1; x <= s.x + s.r + 1; x++)
                    { float d = (float)Math.Sqrt((x - s.x) * (x - s.x) + (y - s.y) * (y - s.y)) + Ruido(x / 3f, y / 3f, 11) * 2.4f; if (d < s.r + 0.6f) { int k = y * N + x; libre[k] = true; if (suelo[k] != Suelo.Agua) suelo[k] = s.id == "pantano" ? Ruido(x / 3.2f, y / 3.2f, 15) > 0.63f && d > 3f ? Suelo.Agua : Suelo.Cieno : Suelo.Hierba; } }
            // la moqueta roja de las butacas
            var bu = Si("butacas"); for (int y = bu.y - 6; y <= bu.y + 7; y++) for (int x = bu.x - 7; x <= bu.x + 7; x++) if (Math.Abs(x - bu.x) < 7 || Mez(x, y, 5) % 3 != 0) suelo[y * N + x] = Suelo.Moqueta;
            int q = 30; foreach (var c in new[] { "casa butacas", "casa gigante", "casa antena", "casa columpios", "casa colmenar", "casa radios", "butacas radios", "colmenar butacas", "columpios pantano", "columpios merienda", "antena merienda", "gigante pantano", "gigante colmenar" }) { var p = c.Split(' '); Camino(p[0], p[1], q++); }
            for (int y = bu.y - 6; y <= bu.y + 5; y++) for (int x = bu.x - 6; x <= bu.x + 6; x++) suelo[y * N + x] = Suelo.Moqueta;
            Adornos(); Arboles();
        }

        Cosa Pon(string d, float tx, float ty, int hw, int fondo, bool copa = false, string d2 = null)
        {
            var c = new Cosa { d = D(d), d2 = d2 != null ? D(d2) : null, x = (float)Math.Floor(tx * T), y = (float)Math.Floor(ty * T), hw = hw, fondo = fondo, copa = copa }; filas[Math.Max(0, Math.Min(N, (int)(c.y / T)))].Add(c); return c;
        }
        void Cartel(float tx, float ty, string s) { var c = Pon("cartel", tx, ty, 4, 4); c.texto = s; carteles.Add(c); }
        void Luz(Cosa c, int r) { c.luz = r; luces.Add(c); }

        void Adornos()
        {
            bool noche = niv.miedo == 2; var s = Si("casa"); Luz(Pon("casa", s.x, s.y - 1.5f, 32, 26), 46); Cartel(s.x + 3.5f, s.y + 1.5f, "↑ BUTACAS   ↓ COLUMPIOS\n← ÁRBOL GRANDE   → ANTENA"); for (int i = -5; i <= 5; i++) if (Math.Abs(i) > 2) Pon("valla", s.x + i, s.y + 6.4f, 8, 4); Pon("tocon", s.x - 4, s.y + 2, 8, 6);
            s = Si("colmenar"); for (int i = 0; i < 6; i++) Pon("colmena", s.x - 4 + i % 3 * 4, s.y - 2 + i / 3 * 4.5f, 11, 8); Cartel(s.x + 5, s.y + 5, noche ? "NO QUEDAN ABEJAS." : "SIN PRISA. ELLAS TAMPOCO TIENEN.");
            s = Si("butacas"); Pon("telon", s.x + .5f, s.y - 5.5f, 64, 14); for (int f = 0; f < 4; f++) for (int i = 0; i < 9; i++) { if (i == 4) continue; bool hay = niv.miedo == 2 ? Mez(i, f, 77) % 4 != 0 : niv.miedo == 1 && Mez(i, f, 77) % 9 == 0; Pon(hay ? "publico" : "butaca_det", s.x - 5.5f + i * 1.5f, s.y - 1.5f + f * 1.9f, 8, 7); } Cartel(s.x + 5.5f, s.y + 8, "64 ENTRADAS. TODAS VENDIDAS.");
            s = Si("radios"); for (int i = 0; i < 14; i++) { float x = s.x - 6 + i % 5 * 3 + (i / 5 % 2) * 1.2f, y = s.y - 4 + i / 5 * 3.6f; Pon("radio_" + i % 3, x, y, 10, 7); } Cartel(s.x - 7, s.y + 6, "AQUÍ SE DEJAN LAS QUE YA NO HABLAN.");
            s = Si("gigante"); Pon("gigante", s.x, s.y + 1, 18, 16, true); Pon("setas", s.x - 4, s.y + 3, 0, 0); Pon("setas", s.x + 4, s.y + 4, 0, 0); Cartel(s.x + 6, s.y + 3, "HAY SITIO PARA ESCONDERSE. YA ESTÁ OCUPADO.");
            s = Si("antena"); Luz(Pon("antena", s.x, s.y + 1, 24, 8), 30); Cartel(s.x - 5, s.y + 3, "MIL TREINTA DE ONDA MEDIA.");
            s = Si("pantano"); Cartel(s.x + 11, s.y - 5, "NO SE HUNDE NADA. SALE TODO."); for (int i = 0; i < 26; i++) { float x = s.x + Azarf(-11, 11), y = s.y + Azarf(-11, 11); if (S((int)x, (int)y) == Suelo.Cieno) Pon("juncos_0", x, y, 0, 0, false, "juncos_1"); }
            s = Si("columpios"); Pon("columpio", s.x - 3, s.y - 1, 26, 5); Pon("columpio", s.x + 3.5f, s.y + 1.5f, 26, 5); Cartel(s.x, s.y + 4.5f, "UNO, DOS, TRES…\nPOLLITO INGLÉS.".Replace("…", "..."));
            s = Si("merienda"); Pon("mesa", s.x, s.y, 20, 8); Pon("tocon", s.x - 3, s.y + 1.5f, 8, 6); Pon("tocon", s.x + 3, s.y + 1.5f, 8, 6); Cartel(s.x - 5, s.y + 4, "TRES PLATOS. SIEMPRE TRES.");
        }

        void Arboles()
        {
            string[] rob = { "roble_0", "roble_1", "roble_2" }, pin = { "pino_0", "pino_1", "pino_2" }, oto = { "otono_0", "otono_1", "roble_0" }, sec = { "seco_0", "seco_1", "seco_2" };
            for (int y = 1; y < N; y += 2) for (int x = 1; x < N; x += 2)
                {
                    int b = Math.Min(Math.Min(x, y), Math.Min(N - 1 - x, N - 1 - y)); int k = y * N + x; bool orilla = false; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { var su = S(x + i, y + j); orilla |= su == Suelo.Agua || su == Suelo.Puente; }
                    if (libre[k] || orilla && b > 5) continue; float d = Ruido(x / 11f, y / 11f, 21) * .7f + Ruido(x / 4f, y / 4f, 22) * .3f; if (b < 7) d = 1f;
                    float px = x + .5f + (Azar(100) / 100f - .5f) * .9f, py = y + .8f + (Azar(100) / 100f - .5f) * .7f;
                    if (d > .44f && (b < 7 || Azar(10) < 9))
                    {
                        float zo = Ruido(x / 20f, y / 20f, 31); bool sur = x > 104 && y > 104, nor = x > 108 && y < 58; var g = nor || Mez(x, y, 41) % 100 < niv.miedo * 14 || S(x, y) == Suelo.Cieno ? sec : sur ? oto : zo > .5f ? pin : rob;
                        Pon(g[Azar(3)], px, py, 5, 6, true); continue;
                    }
                    int r = Azar(100); if (r < 9) Pon("mata_" + Azar(2), px, py, 10, 7); else if (r < 12) Pon("roca_" + Azar(2), px, py, 9, 7); else if (r < 14) Pon("tocon", px, py, 8, 6); else if (r < 20) Pon("setas", px, py, 0, 0); else if (r < 42 && S(x, y) == Suelo.Hierba) { for (int i = 0; i < 3; i++) Pon("flor_" + Azar(3), px + Azarf(-.8f, .8f), py + Azarf(-.6f, .6f), 0, 0); }
                }
            for (int y = 7; y < N - 7; y++) for (int x = 7; x < N - 7; x++) if (S(x, y) == Suelo.Alta) Pon("alta_0", x + .5f + (Mez(x, y, 51) % 9 - 4f) / 16f, y + .9f - (Mez(x, y, 52) % 5) / 16f, 0, 0, false, "alta_1");
        }

        /// <summary>¿Cabe Kila con los pies ahí?</summary>
        public bool Cabe(float x, float y)
        {
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int a = (int)Math.Floor((x - 5 + i * 10) / T), b = (int)Math.Floor((y - 5 + j * 5) / T); if (a < 5 || b < 5 || a >= N - 5 || b >= N - 5 || S(a, b) == Suelo.Agua) return false; }
            int f = (int)(y / T); for (int r = Math.Max(0, f - 1); r <= Math.Min(N, f + 2); r++) { var l = filas[r]; for (int i = 0; i < l.Count; i++) { var c = l[i]; if (c.hw > 0 && x + 5 > c.x - c.hw && x - 5 < c.x + c.hw && y > c.y - c.fondo && y - 5 < c.y) return false; } }
            return true;
        }

        // ------------------------------------------------------------------ Estado
        public enum Fase { Titulo, Juego, Tarro, Cogida, Casa, Fin }
        public readonly Nivel niv; public Fase fase = Fase.Titulo; public float faseT; public bool Terminado { get; private set; }
        public class Tarro { public float x, y; public bool cogido; public string sitio; }
        public readonly Tarro tarro; public bool Tiene => tarro.cogido; public int Veces; bool saludado;
        /// <summary>Los tarros de las noches anteriores, para el marcador.</summary>
        public readonly int Previos; public float Jugado;
        public float kx, ky; public int dir; float anda; bool andando; float picada; float volverX, volverY;     // dir: 0 abajo, 1 arriba, 2 derecha, 3 izquierda
        /// <summary>Lo que hay que hacer sonar, por orden. KilaBosque lo vacía.</summary>
        public readonly List<string> Suena = new List<string>();
        public float Zumbido { get; private set; }                                                           // 0..1, según lo cerca que esté un tarro
        public float Peligro { get; private set; }                                                           // 0..1, según lo cerca que esté el señor

        struct Abeja { public float x, y, vx, vy; } readonly Abeja[] enjambre = new Abeja[9]; float enjambreT; Abeja guia; float guiaT, guiaEn = 9f;
        public bool locEsta; public float lx, ly; public bool locQuieto; float locEn, locVida, locPaso; int locDir;
        struct Mota { public float x, y, f; } readonly Mota[] motas = new Mota[22];
        int cifras; string letrero; float letreroT; float temblor; float reloj;

        public KilaBosqueJuego(byte[] dibujos, int nivel, int semilla = 1, int previos = 0)
        {
            Carga(dibujos); niv = Niveles[nivel]; Previos = previos; Mapa(); hierba = Serie("s_hierba_", 4); maleza = Serie("s_maleza_", 2); tierra = Serie("s_tierra_", 3); agua = Serie("s_agua_", 4); cieno = Serie("s_cieno_", 2); puente = D("s_puente"); moqueta = D("s_moqueta"); sS = D("sombra_s"); sM = D("sombra_m"); sL = D("sombra_l");
            kilaD = new[] { Serie("kila_abajo_", 4), Serie("kila_arriba_", 4), Serie("kila_der_", 4), Serie("kila_izq_", 4) }; locD = new[] { Serie("loc_abajo_", 4), Serie("loc_arriba_", 4) }; abejaD = Serie("abeja_", 2); letras = new Dib[9000]; foreach (var k in dibs) if (k.Key.StartsWith("l_")) letras[int.Parse(k.Key.Substring(2))] = k.Value;
            az = (uint)(semilla * 7919 + 13); for (int i = 0; i < 4; i++) Azar(9); { var s = Si(niv.sitios[Azar(3)]); tarro = new Tarro { sitio = s.id }; BuscaHueco(s, tarro); }
            kx = volverX = PuertaX; ky = volverY = PuertaY + 52; for (int i = 0; i < motas.Length; i++) motas[i] = new Mota { x = Azar(An), y = Azar(Al), f = Azarf(0, 6) };
            locEn = niv.miedo == 1 ? 22f : 1e9f; PonLuz();
        }
        /// <summary>El tarro, en el claro pero no en el centro: detrás de lo que haya.</summary>
        void BuscaHueco(Sitio s, Tarro t)
        {
            for (int i = 0; i < 400; i++) { float a = Azarf(0, 6.283f), r = Azarf(.55f, .95f) * (s.r - 2), x = (s.x + (float)Math.Cos(a) * r) * T, y = (s.y - Math.Abs((float)Math.Sin(a)) * r * .9f) * T; if (s.id == "butacas") { x = (s.x + Azarf(-5, 5)) * T; y = (s.y - Azarf(2.9f, 4.2f)) * T; } if (Cabe(x, y) && Cabe(x + 12, y) && Cabe(x - 12, y) && Cabe(x, y + 12)) { t.x = x; t.y = y; return; } }
            t.x = s.x * T; t.y = (s.y + 3) * T;
        }

        static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        static readonly float[] DX = { 0, 0, 1, -1 }, DY = { 1, -1, 0, 0 };
        /// <summary>El umbral de la casa del centro.</summary>
        public const float PuertaX = 80 * T, PuertaY = 82.5f * T + 8;
        /// <summary>Adónde hay que ir ahora: al tarro o, con él, a la casa.</summary>
        public void Meta(out float x, out float y) { x = Tiene ? PuertaX : tarro.x; y = Tiene ? PuertaY : tarro.y; }

        // ------------------------------------------------------------------ Un paso. El ratón, en píxeles de esta imagen
        public void Paso(float dt, float mx, float my, bool pulsa, bool sigue, float ejeX = 0f, float ejeY = 0f)
        {
            dt = Math.Min(dt, .05f); reloj += dt; faseT += dt; letreroT -= dt; temblor = Math.Max(0, temblor - dt);
            switch (fase)
            {
                case Fase.Titulo: if (pulsa && faseT > .6f) { Cambia(Fase.Juego); Di(niv.empieza, 6f); Suena.Add("empieza"); } return;
                case Fase.Tarro: if (faseT > 2.4f) Cambia(Fase.Juego); return;
                case Fase.Casa: if (faseT > DentroA && faseT - dt <= DentroA) { Suena.Add("puerta"); Di(niv.casa, 9f); } if (faseT > 3.6f) { Cambia(Fase.Fin); Suena.Add("fin"); } return;
                case Fase.Cogida: if (faseT > 2.2f) { kx = volverX; ky = volverY; dir = 0; locEsta = false; locEn = reloj + 7f; enjambreT = 0f; Cambia(Fase.Juego); } return;
                case Fase.Fin: if (Visibles > cifras) { cifras = Visibles; Suena.Add("cifra"); } if (faseT > Dura) Terminado = true; return;
            }
            Jugado += dt; float vx = ejeX, vy = ejeY; float l = (float)Math.Sqrt(vx * vx + vy * vy);
            if (l < .1f && sigue) { vx = mx - (kx - camX); vy = my - (ky - 14 - camY); l = (float)Math.Sqrt(vx * vx + vy * vy); if (l < 3f) l = 0f; else { Gira(vx, vy); if (l < 16f) l = 0f; } }
            andando = false; picada = Math.Max(0, picada - dt);
            if (l > .1f)
            {
                vx /= l; vy /= l; Gira(vx, vy); var su = S((int)(kx / T), (int)((ky - 2) / T)); float v = Velocidad * (su == Suelo.Cieno ? .62f : su == Suelo.Alta ? .84f : 1f) * (picada > 0 ? .55f : 1f) * dt; float ax = kx, ay = ky;
                if (Cabe(kx + vx * v, ky)) kx += vx * v; else if (Math.Abs(vy) < .5f) Rodea(0, v, vx);
                if (Cabe(kx, ky + vy * v)) ky += vy * v; else if (Math.Abs(vx) < .5f) Rodea(1, v, vy);
                andando = Dist(ax, ay, kx, ky) > v * .2f; int antes = (int)anda; if (andando) anda += dt * 7.5f * (picada > 0 ? .6f : 1f); if ((int)anda != antes && (int)anda % 2 == 1) Suena.Add(su == Suelo.Cieno ? "barro" : su == Suelo.Puente ? "madera" : "paso");
            }
            if (!andando) anda = 0f;
            if (!Tiene && Dist(kx, ky, tarro.x, tarro.y) < 15f) { Coge(); return; }
            if (Math.Abs(kx - PuertaX) < 11f && ky < PuertaY + 4f && ky > PuertaY - 8f)
            {   // la puerta de la casa
                if (Tiene) { dir = 1; anda = 0; kx = PuertaX; enjambreT = guiaT = 0f; locEsta = false; Peligro = Zumbido = 0f; Cambia(Fase.Casa); return; }
                if (letreroT < .3f) { Suena.Add("lee"); Di("SIN MIEL NO HAY MERIENDA.", 1.5f); }
            }
            foreach (var c in carteles) if (Dist(kx, ky, c.x, c.y) < 24f) { if (letrero != c.texto || letreroT < .3f) { if (letreroT < .3f) { Suena.Add("lee"); Di(c.texto, 1.2f); } } else letreroT = Math.Max(letreroT, .5f); break; }
            Zumbido = Tiene ? 0f : Math.Max(0f, 1f - Dist(kx, ky, tarro.x, tarro.y) / 210f); Abejas(dt); Senor(dt);
        }
        public const float Velocidad = 84f, DentroA = .55f;
        void Gira(float vx, float vy) => dir = Math.Abs(vx) > Math.Abs(vy) ? vx > 0 ? 2 : 3 : vy > 0 ? 0 : 1;
        /// <summary>Contra un árbol se resbala hacia el lado que esté libre.</summary>
        void Rodea(int eje, float v, float s) { for (int k = 4; k <= 12; k += 4) for (int g = -1; g <= 1; g += 2) if (eje == 0 ? Cabe(kx + Math.Sign(s) * 2, ky + g * k) && Cabe(kx, ky + g * v) : Cabe(kx + g * k, ky + Math.Sign(s) * 2) && Cabe(kx + g * v, ky)) { if (eje == 0) ky += g * v; else kx += g * v; return; } }
        void Cambia(Fase f) { fase = f; faseT = 0f; }
        void Di(string s, float t) { letrero = s; letreroT = t; }

        void Coge()
        {
            tarro.cogido = true; volverX = kx; volverY = ky; dir = 0; anda = 0; Cambia(Fase.Tarro); Suena.Add("tarro"); Di(niv.tarro, 6f); locEsta = false; PonLuz();
            enjambreT = niv.miedo == 2 && tarro.sitio == "colmenar" ? 0f : 11f; for (int i = 0; i < enjambre.Length; i++) { float a = i * .7f; enjambre[i] = new Abeja { x = tarro.x + (float)Math.Cos(a) * 90, y = tarro.y + (float)Math.Sin(a) * 90 }; }
            if (niv.miedo > 0) locEn = reloj + 7f;
        }

        void Abejas(float dt)
        {
            if (enjambreT > 0)
            {
                bool oculta = S((int)(kx / T), (int)((ky - 2) / T)) == Suelo.Alta; enjambreT -= dt * (oculta ? 3f : 1f);
                for (int i = 0; i < enjambre.Length; i++)
                {
                    var a = enjambre[i]; float tx = kx + (float)Math.Sin(reloj * 3 + i * 2.1f) * 15, ty = ky - 14 + (float)Math.Cos(reloj * 2.6f + i * 1.7f) * 11; if (enjambreT < 1.5f) { tx = a.x + (i % 3 - 1) * 200; ty = a.y - 220; }
                    float dx = tx - a.x, dy = ty - a.y, d = (float)Math.Sqrt(dx * dx + dy * dy) + .01f; a.vx += (dx / d * 74f - a.vx) * dt * 3f; a.vy += (dy / d * 74f - a.vy) * dt * 3f; a.x += a.vx * dt; a.y += a.vy * dt; enjambre[i] = a;
                    if (picada <= 0 && enjambreT > 1.5f && enjambreT < 9.6f && Dist(a.x, a.y, kx, ky - 14) < 7f) { picada = 2.6f; temblor = .25f; Suena.Add("pica"); }
                }
            }
            // la abeja que sabe el camino
            if (guiaT > 0) { guiaT -= dt; guia.x += guia.vx * dt; guia.y += guia.vy * dt + (float)Math.Sin(reloj * 9) * .5f; }
            else if (enjambreT <= 0 && reloj > guiaEn) { Meta(out float qx, out float qy); float d = Dist(kx, ky, qx, qy) + .01f; if (d < 60f) return; guia = new Abeja { x = kx - (qx - kx) / d * 20, y = ky - 24, vx = (qx - kx) / d * 78f, vy = (qy - ky) / d * 78f }; guiaT = Math.Min(3.2f, d / 78f + .4f); guiaEn = reloj + guiaT + 7.5f; Suena.Add("guia"); }
        }

        void Senor(float dt)
        {
            Peligro = 0f; if (niv.miedo == 0) return;
            if (niv.miedo == 2 && locEn > 1e8f && Jugado > 20f) locEn = reloj;
            if (!locEsta)
            {
                if (reloj < locEn) return; for (int i = 0; i < 24; i++)
                {   // por detrás de Kila si viene a por ella; delante, entre los árboles, si solo mira
                    float a = (float)Math.Atan2(DY[dir], DX[dir]) + (niv.miedo == 2 ? 3.1416f : 0f) + Azarf(-.9f, .9f), r = niv.miedo == 2 ? 215f : Azarf(105f, 135f); lx = kx + (float)Math.Cos(a) * r; ly = ky + (float)Math.Sin(a) * r * (niv.miedo == 2 ? 1f : .75f);
                    if (lx > 90 && ly > 110 && lx < N * T - 90 && ly < N * T - 90 && Cabe(lx, ly)) { locEsta = true; break; }
                }
                if (!locEsta) { locEn = reloj + 1f; return; } locVida = 0f; locDir = 0; if (niv.miedo == 1) { Suena.Add("aparece"); if (!saludado) { saludado = true; Di("HAY UN SEÑOR ENTRE LOS ÁRBOLES. NO JUEGA.", 4f); } } return;
            }
            float d = Dist(kx, ky, lx, ly); locVida += dt; locDir = ly > ky + 6 ? 1 : 0;
            if (niv.miedo == 1) { if (d < 74f || locVida > 9f || d > 230f) { if (d < 120f) { Suena.Add("nieve"); temblor = .2f; } locEsta = false; locEn = reloj + (Tiene ? Azarf(7f, 13f) : Azarf(18f, 30f)); } return; }
            Peligro = Math.Max(0f, 1f - d / 240f); bool visto = Mira(lx, ly) && d < 200f; if (visto != locQuieto) { locQuieto = visto; if (visto && d < 170f) Suena.Add("para"); }
            if (!visto) { float v = (Tiene ? 62f : 50f) * dt; lx += (kx - lx) / (d + .01f) * v; ly += (ky - ly) / (d + .01f) * v; int p = (int)locPaso; locPaso += dt * 5f; if ((int)locPaso != p && d < 200f) Suena.Add("pisa"); }
            if (d > 380f) { locEsta = false; locEn = reloj + 3f; } if (d < 13f) { Veces++; Cambia(Fase.Cogida); Suena.Add("cogida"); temblor = .8f; }
        }
        /// <summary>¿Kila mira hacia ahí? Medio plano hacia delante, abierto 120 grados.</summary>
        public bool Mira(float x, float y) { float dx = x - kx, dy = y - ky, d = (float)Math.Sqrt(dx * dx + dy * dy) + .01f; return (dx * DX[dir] + dy * DY[dir]) / d > .5f; }

        // ------------------------------------------------------------------ El camino más corto (para las pruebas y el bot)
        int[] vuelta; int vueltaA = -1;
        bool Holgado(float x, float y) => Cabe(x - 2, y - 2) && Cabe(x + 2, y - 2) && Cabe(x - 2, y + 2) && Cabe(x + 2, y + 2);
        /// <summary>Hacia dónde andar para llegar a (x, y). Devuelve falso si no hay camino.</summary>
        public bool Rumbo(float x, float y, out float vx, out float vy)
        {
            vx = vy = 0; int a = (int)(y / T) * N + (int)(x / T); if (vuelta == null || vueltaA != a)
            {
                vuelta = new int[N * N]; for (int i = 0; i < vuelta.Length; i++) vuelta[i] = -1; vueltaA = a; var c = new Queue<int>(); vuelta[a] = a; c.Enqueue(a);
                while (c.Count > 0) { int k = c.Dequeue(), px = k % N, py = k / N; for (int i = 0; i < 4; i++) { int qx = px + (int)DX[i], qy = py + (int)DY[i], k2 = qy * N + qx; if (qx < 5 || qy < 5 || qx >= N - 5 || qy >= N - 5 || vuelta[k2] >= 0 || !Holgado(qx * T + 8, qy * T + 10) || !Holgado((px + qx) * 8 + 8, (py + qy) * 8 + 10)) continue; vuelta[k2] = k; c.Enqueue(k2); } }
            }
            int yo = (int)(ky / T) * N + (int)(kx / T), sig = vuelta[yo]; if (sig < 0) { for (int i = 0; i < 9 && sig < 0; i++) { int k = yo + (i % 3 - 1) + (i / 3 - 1) * N; if (k >= 0 && k < vuelta.Length && vuelta[k] >= 0) sig = k; } if (sig < 0) return false; }
            float gx = sig % N * T + 8, gy = sig / N * T + 10; if (yo == a) { gx = x; gy = y; }
            else { float cx = yo % N * T + 8, cy = yo / N * T + 10; bool h = sig / N == yo / N; if (h && Math.Abs(ky - cy) > 1.5f) { gx = kx; gy = cy; } else if (!h && Math.Abs(kx - cx) > 1.5f) { gx = cx; gy = ky; } }
            float d = Dist(gx, gy, kx, ky); if (d < .01f) return true; vx = (gx - kx) / d; vy = (gy - ky) / d; return true;
        }
        /// <summary>Lo que haría una persona: ir al tarro y, si el señor está cerca, pararse a mirarlo de vez en cuando no hace falta: corre más.</summary>
        public void Bot(out float vx, out float vy) { vx = vy = 0; Meta(out float x, out float y); Rumbo(x, y, out vx, out vy); }
        public int Largo() { Rumbo(tarro.x, tarro.y, out _, out _); int n = 0, k = (int)(ky / T) * N + (int)(kx / T); if (vuelta[k] < 0) return -1; while (vuelta[k] != k && n < 99999) { k = vuelta[k]; n++; } return n; }

        // ------------------------------------------------------------------ Dibujo
        readonly Dib[] hierba, maleza, tierra, agua, cieno, abejaD, letras; readonly Dib[][] kilaD, locD; readonly Dib puente, moqueta;
        readonly ushort[] px = new ushort[An * Al]; readonly byte[] luz = new byte[An / 2 * (Al / 2)]; readonly uint[] lut = new uint[8 << 15]; public readonly byte[] Imagen = new byte[An * Al * 4]; public float camX, camY;
        static ushort C(int r, int g, int b) => (ushort)(0x8000 | r >> 3 << 10 | g >> 3 << 5 | b >> 3);

        /// <summary>La luz del nivel: ocho escalones, de lo más oscuro a lo que alumbra. Con el tarro, oscurece.</summary>
        void PonLuz()
        {
            float[][] lejos = { new[] { .86f, .76f, .70f }, new[] { .46f, .48f, .66f }, new[] { .07f, .09f, .19f } }, cerca = { new[] { 1.06f, .98f, .82f }, new[] { .80f, .80f, .92f }, new[] { .98f, .86f, .62f } }; var a = lejos[niv.miedo]; var b = cerca[niv.miedo]; float baja = Tiene ? .8f : 1f;
            for (int n = 0; n < 8; n++)
            {
                float t = n / 7f; float[] m = new float[3]; for (int i = 0; i < 3; i++) m[i] = (a[i] + (b[i] - a[i]) * t) * (i == 2 ? Tiene ? .9f : 1f : baja);
                for (int c = 0; c < 32768; c++) { int r = (int)((c >> 10 & 31) * m[0] + .5f), g = (int)((c >> 5 & 31) * m[1] + .5f), z = (int)((c & 31) * m[2] + .5f); if (r > 31) r = 31; if (g > 31) g = 31; if (z > 31) z = 31; lut[n << 15 | c] = (uint)(r << 3 | r >> 2 | (g << 3 | g >> 2) << 8 | (z << 3 | z >> 2) << 16); }
            }
        }

        void Pega(Dib d, int x, int y)
        {
            x -= d.ax; y -= d.ay; int x0 = Math.Max(0, -x), x1 = Math.Min(d.w, An - x), y0 = Math.Max(0, -y), y1 = Math.Min(d.h, Al - y); var p = d.p;
            for (int j = y0; j < y1; j++) { int a = j * d.w, b = (y + j) * An + x; for (int i = x0; i < x1; i++) { ushort c = p[a + i]; if (c != 0) px[b + i] = c; } }
        }
        /// <summary>Con trama alrededor de Kila, para que no se pierda detrás de las copas.</summary>
        void PegaTrama(Dib d, int x, int y, int cx, int cy)
        {
            x -= d.ax; y -= d.ay; int x0 = Math.Max(0, -x), x1 = Math.Min(d.w, An - x), y0 = Math.Max(0, -y), y1 = Math.Min(d.h, Al - y);
            for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) { ushort c = d.p[j * d.w + i]; if (c == 0) continue; int u = x + i - cx, v = y + j - cy, q = u * u + v * v; if (q < 330 && (x + i + y + j & 1) == 0 || q < 250 && (x + i & 1) == 0 || q < 560 && (x + i & 1) == 0 && (y + j & 1) == 0) continue; px[(y + j) * An + x + i] = c; }
        }
        void Sombra(Dib d, int x, int y) { x -= d.ax; y -= d.ay; for (int j = Math.Max(0, -y); j < Math.Min(d.h, Al - y); j++) for (int i = Math.Max(0, -x); i < Math.Min(d.w, An - x); i++) if (d.p[j * d.w + i] != 0) { int k = (y + j) * An + x + i; int c = px[k]; px[k] = (ushort)(0x8000 | (c >> 1 & 0x3DEF) + (c >> 3 & 0x0C63)); } }
        void Cubre(int x, int y, int w, int h, ushort c) { for (int j = Math.Max(0, y); j < Math.Min(Al, y + h); j++) for (int i = Math.Max(0, x); i < Math.Min(An, x + w); i++) px[j * An + i] = c; }
        int Ancho(string s, int k = 1) => s.Length * 6 * k - k;
        void Letra(string s, int x, int y, ushort c, int k = 1, bool borde = true)
        {
            foreach (char ch in s) { var d = ch < letras.Length ? letras[ch] : null; if (d != null) { if (borde) for (int q = 0; q < 4; q++) Glifo(d, x + (q == 0 ? 1 : q == 1 ? -1 : 0), y + (q == 2 ? 1 : q == 3 ? -1 : 0), Negro, k); Glifo(d, x, y, c, k); } x += 6 * k; }
        }
        void Glifo(Dib d, int x, int y, ushort c, int k) { for (int j = 0; j < d.h; j++) for (int i = 0; i < d.w; i++) if (d.p[j * d.w + i] != 0) Cubre(x + i * k, y + j * k, k, k, c); }
        void Centro(string s, int y, ushort c, int k = 1) => Letra(s, (An - Ancho(s, k)) / 2, y, c, k);
        static readonly ushort Negro = C(12, 8, 16), Blanco = C(248, 244, 232), Miel = C(252, 188, 56), Gris = C(150, 140, 150), Rojo = C(216, 60, 50);
        static List<string> Parte(string s, int n) { var r = new List<string>(); foreach (var par in s.Split('\n')) { string l = ""; foreach (var p in par.Split(' ')) { if (l.Length + p.Length + 1 > n) { r.Add(l); l = p; } else l = l == "" ? p : l + " " + p; } r.Add(l); } return r; }

        Dib Loseta(Suelo s, int v, int x, int y) { switch (s) { case Suelo.Maleza: return maleza[v & 1]; case Suelo.Tierra: return tierra[v % 3]; case Suelo.Agua: return agua[(int)(reloj * 3f + (v & 1)) & 3]; case Suelo.Cieno: return cieno[v & 1]; case Suelo.Puente: return puente; case Suelo.Moqueta: return moqueta; default: return hierba[v < 120 ? 0 : v < 190 ? 1 : v < 235 ? 2 : 3]; } }
        static int Alto(Suelo s) { switch (s) { case Suelo.Agua: return 0; case Suelo.Cieno: return 1; case Suelo.Tierra: return 2; case Suelo.Maleza: return 4; case Suelo.Puente: case Suelo.Moqueta: return 9; default: return 3; } }

        void PintaSuelo(int cx, int cy)
        {
            for (int ty = cy / T; ty <= (cy + Al - 1) / T; ty++) for (int tx = cx / T; tx <= (cx + An - 1) / T; tx++)
                {
                    var s = S(tx, ty); int v = tx >= 0 && ty >= 0 && tx < N && ty < N ? vario[ty * N + tx] : 0, x = tx * T - cx, y = ty * T - cy; Pega(Loseta(s, v, tx, ty), x, y); int a = Alto(s); if (a == 9) continue;
                    // lo que queda más alto muerde el borde de lo más bajo, con el canto irregular; al lado del agua, una raya de orilla
                    for (int q = 0; q < 4; q++)
                    {
                        int nx = tx + (q == 0 ? -1 : q == 1 ? 1 : 0), ny = ty + (q == 2 ? -1 : q == 3 ? 1 : 0); var o = S(nx, ny); int b = Alto(o); if (b <= a || b == 9) continue; var d = Loseta(o, v, tx, ty); int e1 = Alto(S(nx + (q > 1 ? -1 : 0), ny + (q > 1 ? 0 : -1))), e2 = Alto(S(nx + (q > 1 ? 1 : 0), ny + (q > 1 ? 0 : 1))); bool c1 = Alto(S(tx + (q > 1 ? -1 : 0), ty + (q > 1 ? 0 : -1))) > a, c2 = Alto(S(tx + (q > 1 ? 1 : 0), ty + (q > 1 ? 0 : 1))) > a;
                        for (int i = 0; i < T; i++)
                        {
                            int h = 2 + (int)(Mez(tx * T + (q > 1 ? i : 0), ty * T + (q > 1 ? 0 : i), q) % 3); if (c1 && i < 6) h += (6 - i) * (6 - i) / 5; if (c2 && i > 9) h += (i - 9) * (i - 9) / 5; h = Math.Min(h, 9);
                            for (int j = 0; j <= h; j++) { int lx = q == 0 ? j : q == 1 ? T - 1 - j : i, ly = q == 2 ? j : q == 3 ? T - 1 - j : i, u = x + lx, w = y + ly; if (u < 0 || w < 0 || u >= An || w >= Al) continue; px[w * An + u] = j < h ? d.p[ly * T + lx] : a == 0 ? q == 2 ? C(56, 40, 32) : C(116, 184, 212) : px[w * An + u]; }
                        }
                    }
                }
        }

        public void Pinta()
        {
            if (fase == Fase.Titulo) { PintaTitulo(); return; } if (fase == Fase.Fin) { PintaFin(); return; }
            camX = Math.Max(0, Math.Min(N * T - An, kx - An / 2)); camY = Math.Max(0, Math.Min(N * T - Al, ky - 14 - Al / 2)); int cx = (int)camX, cy = (int)camY; if (temblor > 0) { cx = Math.Max(0, Math.Min(N * T - An, cx + (int)(Math.Sin(reloj * 90) * 3 * temblor))); cy = Math.Max(0, Math.Min(N * T - Al, cy + (int)(Math.Cos(reloj * 77) * 3 * temblor))); }
            PintaSuelo(cx, cy); Mundo(cx, cy); Ambiente(cx, cy); Ilumina(cx, cy); Vuelca();
        }

        readonly Dib sS, sM, sL;
        void Mundo(int cx, int cy)
        {
            int f0 = Math.Max(0, cy / T - 1), f1 = Math.Min(N, (cy + Al + 120) / T), kX = (int)kx - cx, kY = (int)ky - cy; bool kila = false, loc = !locEsta;
            for (int f = f0; f <= f1; f++) { var l = filas[f]; for (int i = 0; i < l.Count; i++) { var c = l[i]; int x = (int)c.x - cx; if (c.hw == 0 || x < -70 || x > An + 70) continue; Sombra(c.copa ? c.d.w > 80 ? sL : sM : c.hw > 18 ? sL : c.hw > 8 ? sM : sS, x, (int)c.y - cy - 1); } }
            if (fase != Fase.Casa || faseT < DentroA) Sombra(sS, kX, kY); if (locEsta) Sombra(sS, (int)lx - cx, (int)ly - cy);
            var t = tarro; if (!t.cogido) Sombra(sS, (int)t.x - cx, (int)t.y - cy);
            for (int f = f0; f <= f1; f++)
            {
                var l = filas[f]; l.Sort(porY);      // las filas casi siempre ya van en orden
                for (int i = 0; i < l.Count; i++)
                {
                    var c = l[i]; if (!kila && c.y > ky) { kila = true; PintaKila(kX, kY); } if (!loc && c.y > ly) { loc = true; PintaLoc(cx, cy); } int x = (int)c.x - cx, y = (int)c.y - cy; if (x < -70 || x > An + 70) continue; var d = c.d2 != null && Math.Sin(reloj * 2.2f + c.x * .05f) > .3f ? c.d2 : c.d;
                    if (c.hw > 0 && c.y > ky && Math.Abs(x - kX) < d.w / 2 + 12 && y - d.h < kY) PegaTrama(d, x, y, kX, kY - 16); else Pega(d, x, y);
                }
                float fin = (f + 1) * T; if (!kila && ky < fin) { kila = true; PintaKila(kX, kY); } if (!loc && ly < fin) { loc = true; PintaLoc(cx, cy); }
                if (!t.cogido && (int)(t.y / T) == f) { Pega(D("tarro"), (int)t.x - cx, (int)t.y - cy - (int)(1.5 + 1.5 * Math.Sin(reloj * 3))); int b = (int)(reloj * 2) % 7; if (b < 2) { int u = (int)t.x - cx + 5, v = (int)t.y - cy - 15; Cubre(u - 2, v, 5, 1, Blanco); Cubre(u, v - 2, 1, 5, Blanco); } }
            }
            if (guiaT > 0) { Pega(abejaD[(int)(reloj * 14) & 1], (int)guia.x - cx, (int)guia.y - cy); for (int i = 1; i < 6; i++) Cubre((int)(guia.x - guia.vx * .09f * i) - cx, (int)(guia.y - guia.vy * .09f * i) - cy + (i & 1), 1, 1, Miel); }
            if (enjambreT > 0) for (int i = 0; i < enjambre.Length; i++) Pega(abejaD[(int)(reloj * 14 + i) & 1], (int)enjambre[i].x - cx, (int)enjambre[i].y - cy);
        }
        static readonly Comparison<Cosa> porY = (a, b) => a.y.CompareTo(b.y);
        void PintaKila(int x, int y)
        {
            if (fase == Fase.Tarro) { Pega(kilaD[0][0], x, y); int sube = Math.Min(16, (int)(faseT * 60)); Pega(D("tarro"), x, y - 24 - sube); return; }
            if (fase == Fase.Casa) { if (faseT < DentroA) Pega(kilaD[1][(int)(faseT * 9) & 3], x, y - (int)(faseT * 18)); return; }
            if (fase == Fase.Cogida || picada > 1.6f) { Pega(D("kila_llora"), x, y); return; }
            Pega(kilaD[dir][andando ? (int)anda & 3 : 0], x, y); int w = (int)((ky - 2) / T); if (S((int)(kx / T), w) == Suelo.Alta) Pega(D("alta_0"), x, y + 3);
        }
        void PintaLoc(int cx, int cy) { int p = niv.miedo == 2 && !locQuieto ? (int)locPaso & 3 : 0; Pega(locD[locDir][p], (int)lx - cx, (int)ly - cy); }

        void Ambiente(int cx, int cy)
        {   // hojas que caen, luciérnagas o ceniza
            for (int i = 0; i < motas.Length; i++)
            {
                int x = (int)(((motas[i].x + reloj * (niv.miedo == 0 ? 9 : 4) - cx * 1.15f) % (An + 20) + An + 20) % (An + 20)) - 10 + (int)(Math.Sin(reloj + motas[i].f) * 5), y = (int)(((motas[i].y + reloj * (niv.miedo == 1 ? -2 : 13) - cy * 1.15f) % (Al + 20) + Al + 20) % (Al + 20)) - 10;
                if (niv.miedo == 0) { if (i < 9) { Cubre(x, y, 2, 1, C(232, 156, 60)); Cubre(x + 1, y + 1, 1, 1, C(200, 106, 36)); } } else if (niv.miedo == 1) { if (Math.Sin(reloj * 1.7 + motas[i].f * 3) > .2) Cubre(x, y, 1, 1, C(220, 248, 140)); } else if (i < 14) Cubre(x, y, 1, 1, Gris);
            }
        }

        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        void Ilumina(int cx, int cy)
        {
            int W = An / 2, H = Al / 2; float amb = niv.miedo == 0 ? 3f : niv.miedo == 1 ? 1.2f : 0f; for (int i = 0; i < luz.Length; i++) luz[i] = (byte)(amb * 16);
            void Foco(float x, float y, float r, float k)
            {
                x /= 2; y /= 2; r /= 2; for (int j = Math.Max(0, (int)(y - r)); j < Math.Min(H, y + r); j++) for (int i = Math.Max(0, (int)(x - r)); i < Math.Min(W, x + r); i++) { float u = (i - x) / r, v = (j - y) / r, q = 1f - (u * u + v * v); if (q <= 0) continue; int s = luz[j * W + i] + (int)(q * k * 16f); luz[j * W + i] = (byte)Math.Min(112, s); }
            }
            float tit = (float)(Math.Sin(reloj * 7) * .5 + Math.Sin(reloj * 11.3) * .5); Foco(kx - cx, ky - 14 - cy, niv.miedo == 2 ? (Tiene ? 84 : 92) + tit * 2 : 120, niv.miedo == 2 ? 9f : 4f); var t = tarro; if (!t.cogido) Foco(t.x - cx, t.y - 8 - cy, 40 + tit, 5f);
            foreach (var c in luces) Foco(c.x - cx, c.y - (c.luz == 30 ? 112 : 22) - cy, c.luz == 30 && (int)(reloj * 1.2f) % 2 == 0 ? 8 : c.luz, 6f); if (locEsta && niv.miedo == 2) Foco(lx - cx, ly - 42 - cy, 30, locQuieto ? 4f : 2.4f);
        }

        /// <summary>De la imagen de 15 bits a la que se enseña (RGBA, la fila de abajo primero, como las texturas de Unity), con la luz; y encima, el marcador.</summary>
        void Vuelca()
        {
            bool conLuz = fase != Fase.Titulo && fase != Fase.Fin; int W = An / 2; bool cogida = fase == Fase.Cogida; int apaga = fase == Fase.Casa ? (int)((faseT - 1.9f) * 14f) : 0;
            for (int y = 0; y < Al; y++)
            {
                int o = (Al - 1 - y) * An * 4, r = y * An, b = (y & 3) * 4; for (int x = 0; x < An; x++)
                {
                    int n = conLuz ? Math.Min(7, (luz[(y >> 1) * W + (x >> 1)] + Bayer[b + (x & 3)]) >> 4) : 0, c = apaga > Bayer[b + (x & 3)] ? 0 : px[r + x] & 0x7fff; uint q = conLuz ? lut[n << 15 | c] : (uint)((c >> 10 & 31) << 3 | (c >> 10 & 31) >> 2 | ((c >> 5 & 31) << 3 | (c >> 5 & 31) >> 2) << 8 | ((c & 31) << 3 | (c & 31) >> 2) << 16);
                    Imagen[o++] = (byte)q; Imagen[o++] = (byte)(q >> 8); Imagen[o++] = (byte)(q >> 16); Imagen[o++] = 255;
                }
            }
            if (!conLuz) return; for (int i = 0; i < px.Length; i++) px[i] = 0;
            for (int i = 0; i < 3; i++) Pega(D(i < Previos + (Tiene ? 1 : 0) ? "tarro_hud" : "tarro_hueco"), 8 + i * 19, 8);
            if (letreroT > 0 && letrero != null && !cogida) { var l = Parte(letrero, 46); int h = l.Count * 12 + 9, y = Al - 12 - h; Cubre(16, y, An - 32, h, Negro); Cubre(17, y + 1, An - 34, 1, Miel); Cubre(17, y + h - 2, An - 34, 1, Miel); Cubre(17, y + 1, 1, h - 2, Miel); Cubre(An - 18, y + 1, 1, h - 2, Miel); for (int i = 0; i < l.Count; i++) Letra(l[i], (An - Ancho(l[i])) / 2, y + 3 + i * 12, Blanco, 1, false); }
            if (cogida)
            {   // nieve de televisor y la frase del Locutor
                float k = Math.Min(1f, faseT * 1.6f); for (int i = 0; i < px.Length; i++) { uint m = Mez(i, (int)(reloj * 24), 5); if ((m & 255) < k * 256) px[i] = (ushort)(0x8000 | (m >> 9 & 15) * 0x421); } if (faseT > .7f) { Cubre(0, 104, An, 32, Negro); Centro("NO SE ME VAYA NADIE", 110, Blanco, 2); }
            }
            for (int y = 0; y < Al; y++) { int o = (Al - 1 - y) * An * 4, r = y * An; for (int x = 0; x < An; x++, o += 4) { int c = px[r + x]; if (c == 0) continue; Imagen[o] = (byte)((c >> 10 & 31) * 255 / 31); Imagen[o + 1] = (byte)((c >> 5 & 31) * 255 / 31); Imagen[o + 2] = (byte)((c & 31) * 255 / 31); } }
        }

        void Cielo(int linea, ushort[] r) { for (int y = 0; y < Al; y++) for (int x = 0; x < An; x++) { float t = Math.Min(.999f, y / (float)linea) * (r.Length - 1); int i = (int)t; if ((t - i) * 16 > Bayer[(y & 3) * 4 + (x & 3)]) i++; px[y * An + x] = r[i]; } }
        static readonly ushort[][] Cielos = { new[] { C(48, 40, 88), C(104, 56, 104), C(184, 88, 96), C(240, 152, 88), C(252, 208, 128) }, new[] { C(16, 16, 48), C(32, 32, 80), C(56, 56, 112), C(96, 88, 136), C(144, 120, 144) }, new[] { C(8, 4, 16), C(16, 8, 28), C(32, 12, 32), C(56, 16, 32), C(88, 24, 32) } };
        void Fila(string[] ds, int y, int paso, float v, int sem) { int o = (int)(reloj * v); for (int i = o / paso - 1; i <= (o + An) / paso + 1; i++) Pega(D(ds[Mez(i, sem, 1) % (uint)ds.Length]), i * paso - o + (int)(Mez(i, sem, 2) % 9), y + (int)(Mez(i, sem, 3) % 6)); }
        void PintaTitulo()
        {
            Cielo(170, Cielos[niv.miedo]); int lunaX = 246; for (int y = -17; y <= 17; y++) for (int x = -17; x <= 17; x++) if (x * x + y * y < 290) px[(52 + y) * An + lunaX + x] = (x + 5) * (x + 5) + (y - 3) * (y - 3) < 14 || (x - 6) * (x - 6) + (y + 6) * (y + 6) < 9 ? C(216, 200, 160) : C(248, 240, 208);
            string[] a = niv.miedo == 0 ? new[] { "pino_0", "roble_0", "pino_1" } : niv.miedo == 1 ? new[] { "pino_0", "seco_0", "pino_1" } : new[] { "seco_0", "seco_1", "seco_2", "pino_0" }; var cielo = (ushort[])px.Clone(); Fila(a, 176, 30, 7, 1); for (int i = 90 * An; i < 190 * An; i++) { int c = px[i]; if (c != cielo[i]) px[i] = (ushort)(0x8000 | (c >> 1 & 0x3DEF)); }   // los del fondo, más oscuros
            Fila(a, 196, 46, 18, 2); for (int y = 190; y < Al; y += 16) for (int x = -((int)(reloj * 30) % 16); x < An; x += 16) Pega(y < 206 ? hierba[(int)(Mez((int)(reloj * 30 + x) / 16, y, 1) & 3)] : tierra[(int)(Mez((int)(reloj * 30 + x) / 16, y, 1) % 3)], x, y);
            Sombra(sS, 120, 224); Pega(kilaD[2][(int)(reloj * 7) & 3], 120, 224); if (niv.miedo > 0) { int k = niv.miedo == 2 ? (int)(reloj * 5) & 3 : 0; if (niv.miedo == 2 || (int)(reloj / 3) % 4 == 3) { Sombra(sS, 30, 224); Pega(locD[0][k], 30, 224); } }
            Centro("KILA", 34, Miel, 5); Centro("Y LA MIEL", 92, Blanco, 2); if (faseT > .6f && (int)(reloj * 2) % 3 != 0) Centro("HAZ CLIC PARA JUGAR", 134, Blanco); Centro("PROGRAMA DE LOS NIÑOS - RADIO KILOHERCIO - 1983", 226, Gris); Vuelca();
        }

        /// <summary>Con el tarro en casa (fran, 1-1-2027): todo a oscuras, los números van saliendo, se quedan un rato y se acaba.</summary>
        void PintaFin()
        {
            for (int i = 0; i < px.Length; i++) px[i] = 0x8000; string s = ""; for (int i = 0; i < Visibles; i++) s += niv.numero[i];
            float queda = Dura - faseT; if (s != "" && (queda > .25f || (int)(queda * 30) % 2 == 0)) Letra(s, (An - Ancho(niv.numero, 8)) / 2, 78, Miel, 8, false); Vuelca();
        }
        /// <summary>Cuántas cifras se ven ya.</summary>
        public int Visibles => fase != Fase.Fin ? 0 : Math.Max(0, Math.Min(niv.numero.Length, (int)((faseT - Negrura) / Entre) + 1)) * (faseT < Negrura ? 0 : 1);
        public const float Negrura = 1.8f, Entre = .9f, Quedan = 2.8f; float Dura => Negrura + Entre * (niv.numero.Length - 1) + Quedan;
    }
}
