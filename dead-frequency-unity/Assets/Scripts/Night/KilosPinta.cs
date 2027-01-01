// El dibujo de KILOS (1-1-2027). Todo se pinta en una imagen de 1024 × 768 (Tela), que va al cristal del monitor de la sala y, al sentarse,
// a la pantalla entera con el shader DF/Tubo. Cada cosa que se puede pulsar apunta aquí su zona (Z): así el ratón y el dibujo no se separan.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public partial class Kilos
    {
        static readonly string[] Ico = "carpeta texto sonido plano luz panel equipo papelera papelera_llena impresora aviso info error bateria enchufe atras subir apagar flecha reloj_arena logo".Split(' ');
        internal static readonly Color Azul = GuiKit.Hex("#1f5fd0"), AzulOsc = GuiKit.Hex("#123f9a"), AzulCl = GuiKit.Hex("#5b97f2"), Apagado = GuiKit.Hex("#7d95c4"), Crema = GuiKit.Hex("#eceadb"), Tinta = GuiKit.Hex("#1b1b22"), Gris = GuiKit.Hex("#6a6d78"), Sel = GuiKit.Hex("#2f66c9"), Verde = GuiKit.Hex("#3f9a35"), Rojo = GuiKit.Hex("#d5432a");
        Texture2D[] fondos; Texture2D iconos, disco16, degrada; Material tubo; float K = 1f; bool listoTela;
        public RenderTexture Tela { get; private set; }

        void Prepara()
        {
            if (listoTela) return; listoTela = true;
            fondos = new[] { Resources.Load<Texture2D>("UI/Kilos/fondo_0"), Resources.Load<Texture2D>("UI/Kilos/fondo_1"), Resources.Load<Texture2D>("UI/Kilos/fondo_2") }; iconos = Resources.Load<Texture2D>("UI/Kilos/iconos");
            const int n = 64; disco16 = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(31.5f - new Vector2(x - 31.5f, y - 31.5f).magnitude + 0.5f)); disco16.SetPixels(px); disco16.Apply();
            degrada = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; for (int y = 0; y < 32; y++) degrada.SetPixel(0, y, new Color(1f, 1f, 1f, y / 31f)); degrada.Apply();
            var sh = Resources.Load<Shader>("Render/DFTubo"); if (sh != null) tubo = new Material(sh); tubo?.SetFloat("_Curva", CurvaK);
        }
        /// <summary>La imagen, del tamaño con el que se va a ver: las letras salen nítidas.</summary>
        public RenderTexture Lienzo()
        {
            int alto = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.9f), 768, 1536), ancho = alto * 4 / 3;
            if (Tela != null && Tela.height == alto) return Tela;
            if (Tela != null) Tela.Release(); Tela = new RenderTexture(ancho, alto, 0, RenderTextureFormat.ARGB32) { name = "kilos", useMipMap = true, autoGenerateMips = true }; Tela.Create(); return Tela;
        }
        public void Suelta() { if (Tela != null) Tela.Release(); Tela = null; }

        // ---- trazos, en unidades de la imagen
        Rect P(Rect r) => new Rect(r.x * K, r.y * K, r.width * K, r.height * K);
        internal void Caja(Rect r, Color c) => GuiKit.Fill(P(r), c);
        internal void Tira(Rect r, Color c, bool arriba = true) { var p = GUI.color; GUI.color = c; GUI.DrawTextureWithTexCoords(P(r), degrada, arriba ? new Rect(0f, 0f, 1f, 1f) : new Rect(0f, 1f, 1f, -1f)); GUI.color = p; }
        internal void Redondo(Rect r, float q, Color c, bool abajo = true)
        {
            var p = GUI.color; GUI.color = c; var w = GuiKit.White; void E(float x, float y, float u, float v) => GUI.DrawTextureWithTexCoords(P(new Rect(x, y, q, q)), disco16, new Rect(u, v, 0.5f, 0.5f));
            E(r.x, r.y, 0f, 0.5f); E(r.xMax - q, r.y, 0.5f, 0.5f); GUI.DrawTexture(P(new Rect(r.x + q, r.y, r.width - 2f * q, q)), w);
            if (abajo) { E(r.x, r.yMax - q, 0f, 0f); E(r.xMax - q, r.yMax - q, 0.5f, 0f); GUI.DrawTexture(P(new Rect(r.x + q, r.yMax - q, r.width - 2f * q, q)), w); }
            GUI.DrawTexture(P(new Rect(r.x, r.y + q, r.width, r.height - (abajo ? 2f : 1f) * q)), w); GUI.color = p;
        }
        internal void Ic(string id, float x, float y, float s, float a = 1f) { int i = Array.IndexOf(Ico, id); if (i < 0 || iconos == null) return; var p = GUI.color; GUI.color = new Color(1f, 1f, 1f, a); GUI.DrawTextureWithTexCoords(P(new Rect(x, y, s, s)), iconos, new Rect(i % 8 / 8f, 1f - (i / 8 + 1) / 6f, 1f / 8f, 1f / 6f)); GUI.color = p; }
        static readonly Dictionary<int, GUIStyle> letras = new Dictionary<int, GUIStyle>();
        internal void Tx(string s, Rect r, int tam, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool negra = false, bool parte = false)
        {
            int px = Mathf.Max(8, Mathf.RoundToInt(tam * K)), k = px * 100 + (int)a * 4 + (negra ? 2 : 0) + (parte ? 1 : 0);
            if (!letras.TryGetValue(k, out var st)) letras[k] = st = new GUIStyle { font = GuiKit.Font, fontSize = px, alignment = a, fontStyle = negra ? FontStyle.Bold : FontStyle.Normal, wordWrap = parte, richText = false, clipping = TextClipping.Overflow };
            st.normal.textColor = c; GUI.Label(P(r), s, st);
        }
        void Sombra(string s, Rect r, int tam, TextAnchor a, bool negra = false) { Tx(s, new Rect(r.x + 1.2f, r.y + 1.4f, r.width, r.height), tam, new Color(0f, 0f, 0f, 0.75f), a, negra, true); Tx(s, r, tam, Color.white, a, negra, true); }
        internal bool Z(Rect r, string id, Action clic, Ventana v = null, Ventana tira = null, bool mano = true) { zonas.Add(new Zona { r = r, id = id, clic = clic, v = v, tira = tira, mano = mano }); return sobre == id && r.Contains(cursor); }
        string sobre;                                       // lo que estaba debajo del ratón en el dibujo anterior
        internal void Boton(Rect r, string s, string id, Action clic, Ventana v, bool vale = true, string icono = null)
        {
            bool h = Z(r, id, vale ? clic : null, v) && vale; Redondo(r, 5f, vale ? GuiKit.Hex("#3b5a94") : GuiKit.Hex("#a9adb8")); var d = new Rect(r.x + 1.2f, r.y + 1.2f, r.width - 2.4f, r.height - 2.4f); Redondo(d, 4f, h ? GuiKit.Hex("#fff3d2") : GuiKit.Hex("#f4f3ec")); Tira(new Rect(d.x + 3f, d.yMax - 12f, d.width - 6f, 10f), new Color(0.35f, 0.4f, 0.55f, 0.16f), false);
            float x = icono != null ? 30f : 0f; if (icono != null) Ic(icono, r.x + 8f, r.center.y - 12f, 24f, vale ? 1f : 0.4f); Tx(s, new Rect(r.x + x, r.y, r.width - x, r.height), 17, vale ? Tinta : Gris, TextAnchor.MiddleCenter);
        }

        /// <summary>Pinta la imagen. Solo desde OnGUI, en Repaint.</summary>
        public void Dibuja(bool sentado)
        {
            Prepara(); var t = Lienzo(); K = t.height / Al; var antes = RenderTexture.active; var m = GUI.matrix;
            RenderTexture.active = t; GUI.matrix = Matrix4x4.identity;      // al cambiar de destino, la proyección de la GUI ya es la de la textura
            int b = Bajo(cursor); sobre = sentado && b >= 0 ? zonas[b].id : null; bool mano = b >= 0 && zonas[b].mano && zonas[b].clic != null; zonas.Clear();
            if (!Listo) PintaArranque();
            else if (Jugando) { GUI.DrawTexture(P(new Rect(0f, 0f, An, Al)), Bosque.Imagen); if (sentado && !Bosque.Encerrado) Ic("flecha", cursor.x - 3.6f, cursor.y - 3f, 32f); }
            else
            {
                Escritorio(); foreach (var v in ventanas) if (!v.min) PintaVentana(v, v == Encima); Barra(); if (menu) Menu(); PintaGlobo(); if (HayAviso) PintaAviso();
                if (sentado) { if (leyendo > 0f || Rearmando) Ic("reloj_arena", cursor.x - 15f, cursor.y - 15f, 34f); else Ic("flecha", cursor.x - 3.6f, cursor.y - 3f, 32f); }
            }
            RenderTexture.active = antes; GUI.matrix = m;
        }
        /// <summary>Sentado: la imagen sobre el cristal (Marco), con la curva y el brillo del tubo.</summary>
        public void Muestrate()
        {
            if (Tela == null) return; var m = GUI.matrix; GUI.matrix = Matrix4x4.identity; float s = GuiKit.Scale; var o = GuiKit.Offset; var r = new Rect(o.x + Marco.x * s, o.y + Marco.y * s, Marco.width * s, Marco.height * s);
            if (tubo != null) { tubo.SetFloat("_Alto", Mathf.Min(768f, r.height * 0.5f)); tubo.SetFloat("_Reflejo", Bosque != null && Bosque.Negro ? 0f : 0.035f); tubo.SetFloat("_Latido", 1f - 0.018f * Mathf.PerlinNoise(ahora * 2.3f, 0.4f) - (SinLuz ? 0.10f + 0.03f * Mathf.PerlinNoise(ahora * 1.1f, 7f) : 0f)); Graphics.DrawTexture(r, Tela, tubo); } else GUI.DrawTexture(r, Tela);
            GUI.matrix = m;
        }

        void PintaArranque()
        {
            Caja(new Rect(0f, 0f, An, Al), GuiKit.Hex("#05070d")); Tira(new Rect(0f, 430f, An, 338f), new Color(0.5f, 0.16f, 0.1f, 0.35f), false); Ic("logo", 437f, 190f, 150f);
            Tx("KILOS", new Rect(0f, 350f, An, 80f), 66, Color.white, TextAnchor.MiddleCenter, true); Tx("Sistema de archivo de Radio Kilohercio", new Rect(0f, 426f, An, 30f), 19, GuiKit.Hex("#b9c2d8"), TextAnchor.MiddleCenter);
            var r = new Rect(372f, 520f, 280f, 20f); Redondo(r, 6f, GuiKit.Hex("#8f98ad")); Redondo(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), 5f, GuiKit.Hex("#0b0f1a"));
            if (raton >= 0) for (int i = 0; i < 14; i++) if (1f - arranque / Arranca > i / 14f) Caja(new Rect(r.x + 5f + i * 19.4f, r.y + 4f, 16f, 12f), i % 2 == 0 ? GuiKit.Hex("#e2583c") : GuiKit.Hex("#ef7a52"));
            Tx("Mil treinta de onda media", new Rect(0f, 706f, An, 26f), 15, GuiKit.Hex("#6c7690"), TextAnchor.MiddleCenter);
        }

        void Escritorio()
        {
            var f = fondos[FondoDe]; if (f != null) GUI.DrawTexture(P(new Rect(0f, 0f, An, Al)), f); else Caja(new Rect(0f, 0f, An, Al), AzulOsc);
            Z(new Rect(0f, 0f, An, Al), "fondo", null, null, null, false); var l = Sitios;
            int fila = 0; for (int i = 0; i < l.Length; i++) { var (ic, s, n) = l[i]; var r = new Rect(10f, 14f + fila++ * 104f, 112f, 98f); if (Z(r, "icono:" + n.nombre, () => Abre(n))) Redondo(r, 6f, new Color(0.25f, 0.45f, 0.95f, 0.4f)); Ic(ic, r.center.x - 32f, r.y + 2f, 64f); Sombra(s, new Rect(r.x - 4f, r.y + 66f, r.width + 8f, 30f), 15, TextAnchor.UpperCenter); }
            if (Bosque != null) { var r = new Rect(10f, 14f + fila * 104f, 112f, 98f); if (Z(r, "icono:" + miel.nombre, () => Abre(miel))) Redondo(r, 6f, new Color(0.25f, 0.45f, 0.95f, 0.4f)); if (KilaBosque.Icono != null) GUI.DrawTexture(P(new Rect(r.center.x - 32f, r.y - 4f, 64f, 64f)), KilaBosque.Icono); Sombra("Kila y la miel", new Rect(r.x - 4f, r.y + 66f, r.width + 8f, 30f), 15, TextAnchor.UpperCenter); }
        }

        /// <summary>Lo que hay en el escritorio, en Inicio y en el panel de cada carpeta.</summary>
        (string, string, Nodo)[] Sitios => Noche == 8 ? new[] { ("equipo", "Equipo KILOS", raiz), ("panel", "Panel de control", panel), ("impresora", "Impresora", cola), ("papelera_llena", "Papelera", papelera) } : new[] { ("equipo", "Equipo KILOS", raiz), ("carpeta", Acceso.nombre, Acceso), ("papelera_llena", "Papelera", papelera) };
        const float BarraY = 732f;
        void Barra()
        {
            var r = new Rect(0f, BarraY, An, Al - BarraY); Caja(r, GuiKit.Hex("#1c53c4")); Tira(new Rect(0f, BarraY, An, 16f), new Color(0.65f, 0.8f, 1f, 0.55f)); Z(r, "barra", null, null, null, false);
            var ini = new Rect(-8f, BarraY, 122f, r.height); bool h = Z(new Rect(0f, BarraY, 114f, r.height), "menu", () => { }) || menu; Redondo(ini, 9f, h ? GuiKit.Hex("#56b548") : Verde); Tira(new Rect(0f, BarraY + 1f, 106f, 13f), new Color(1f, 1f, 1f, 0.35f)); Ic("logo", 7f, BarraY + 4f, 28f); Sombra("Inicio", new Rect(40f, BarraY, 70f, r.height), 20, TextAnchor.MiddleLeft, true);
            float an = Mathf.Min(168f, 690f / Mathf.Max(1, ventanas.Count)); var orden = new List<Ventana>(ventanas); orden.Sort((a, b) => string.CompareOrdinal(a.n.nombre, b.n.nombre));
            for (int i = 0; i < orden.Count; i++) { var v = orden[i]; var q = new Rect(122f + i * an, BarraY + 4f, an - 5f, r.height - 7f); bool act = v == Encima; bool s = Z(q, "tarea:" + v.n.nombre, () => { if (v == Encima) v.min = true; else { v.min = false; ventanas.Remove(v); ventanas.Add(v); } }); Redondo(q, 4f, act ? AzulOsc : s ? GuiKit.Hex("#5f9bf5") : GuiKit.Hex("#3d7ce4")); Ic(IconoDe(v.n), q.x + 4f, q.y + 3f, 23f); Tx(Corta(Titulo(v.n), an > 140f ? 14 : 8), new Rect(q.x + 31f, q.y, q.width - 32f, q.height), 14, Color.white); }
            var b = new Rect(872f, BarraY, 152f, r.height); Caja(b, GuiKit.Hex("#2f8fe0")); Tira(new Rect(b.x, b.y, b.width, 14f), new Color(1f, 1f, 1f, 0.35f)); Caja(new Rect(b.x, b.y, 1.5f, b.height), AzulOsc);
            if (!SinLuz || Mathf.Repeat(ahora, 1.2f) < 0.8f) Ic(SinLuz ? "bateria" : "enchufe", b.x + 44f, b.y + 5f, 26f); if (Imprimiendo) Ic("impresora", b.x + 12f, b.y + 5f, 26f); Tx(Reloj, new Rect(b.x + 72f, b.y, 70f, b.height), 18, Color.white, TextAnchor.MiddleRight);
        }

        void Menu()
        {
            var r = new Rect(0f, BarraY - 404f, 322f, 404f); Redondo(r, 9f, AzulOsc, false); Z(r, "menu_caja", null, null, null, false); Ic("logo", 12f, r.y + 9f, 44f); Sombra("Radio Kilohercio", new Rect(66f, r.y, 240f, 62f), 21, TextAnchor.MiddleLeft, true);
            Caja(new Rect(3f, r.y + 62f, 316f, 292f), Color.white); Caja(new Rect(3f, r.y + 62f, 316f, 3f), GuiKit.Hex("#e78a3a"));
            var l = Sitios;
            for (int i = 0; i < l.Length; i++) { var (ic, s, no) = l[i]; string id = no == raiz ? "equipo" : no == panel ? "panel" : no == cola ? "impresora" : no == papelera ? "papelera" : no.nombre; Action a = () => Abre(no); var q = new Rect(7f, r.y + 72f + i * 68f, 308f, 64f); bool h = Z(q, "menu:" + id, a); if (h) Redondo(q, 5f, Sel); Ic(ic, q.x + 10f, q.y + 9f, 46f); Tx(s, new Rect(q.x + 70f, q.y, 230f, q.height), 19, h ? Color.white : Tinta); }
            var ap = new Rect(190f, r.yMax - 43f, 124f, 37f); bool ha = Z(ap, "apagar", () => Avisa("Apagar", "No se puede apagar. Hay una emisión en curso.", "error")); if (ha) Redondo(ap, 5f, AzulCl); Ic("apagar", ap.x + 6f, ap.y + 4f, 29f); Sombra("Apagar", new Rect(ap.x + 42f, ap.y, 80f, ap.height), 17, TextAnchor.MiddleLeft);
        }

        void PintaGlobo()
        {
            if (ahora > globoFin || globoT == null) return; var r = new Rect(648f, BarraY - 106f, 366f, 92f); Redondo(new Rect(r.x - 1.5f, r.y - 1.5f, r.width + 3f, r.height + 3f), 9f, GuiKit.Hex("#4a4a3c")); Redondo(r, 8f, GuiKit.Hex("#ffffe2"));
            if (Z(r, "globo", () => globoFin = 0f)) Redondo(r, 8f, GuiKit.Hex("#fff6c4")); Ic(SinLuz ? "bateria" : "info", r.x + 8f, r.y + 7f, 30f); Tx(globoT, new Rect(r.x + 46f, r.y + 6f, 310f, 28f), 17, Tinta, TextAnchor.MiddleLeft, true); Tx(globoS, new Rect(r.x + 14f, r.y + 38f, r.width - 26f, 50f), 16, Tinta, TextAnchor.UpperLeft, false, true);
        }

        void PintaAviso()
        {
            Z(new Rect(0f, 0f, An, Al), "tapa", null, null, null, false); var r = new Rect(292f, 274f, 440f, 190f); Marcos(r, avisoT, true); Ic(avisoI, r.x + 22f, r.y + 50f, 56f); Tx(avisoS, new Rect(r.x + 96f, r.y + 42f, r.width - 120f, 80f), 18, Tinta, TextAnchor.MiddleLeft, false, true);
            Boton(new Rect(r.center.x - 62f, r.yMax - 52f, 124f, 36f), "Aceptar", "aceptar", () => avisoT = null, null);
        }

        void Marcos(Rect r, string titulo, bool act, string icono = null)
        {
            Redondo(new Rect(r.x + 4f, r.y + 6f, r.width, r.height), 9f, new Color(0f, 0f, 0f, 0.28f)); Redondo(r, 9f, act ? Azul : Apagado, false); Tira(new Rect(r.x + 6f, r.y + 2f, r.width - 12f, 12f), new Color(1f, 1f, 1f, 0.42f)); Tira(new Rect(r.x + 1f, r.y + 20f, r.width - 2f, 12f), new Color(0f, 0f, 0.25f, 0.28f), false);
            Caja(new Rect(r.x + 4f, r.y + 33f, r.width - 8f, r.height - 37f), Crema); float x = icono != null ? 36f : 12f; if (icono != null) Ic(icono, r.x + 7f, r.y + 4f, 26f); Sombra(titulo, new Rect(r.x + x, r.y, r.width - 140f, 33f), 17, TextAnchor.MiddleLeft, true);
        }
        static string Corta(string s, int n) => s.Length <= n ? s : s.Substring(0, n - 1) + "…";
        string Titulo(Nodo n) => n == raiz ? "Equipo KILOS" : n == papelera ? "Papelera" : n == panel ? "Panel de control" : n == cola ? "Impresora" : Nombre(n);
        string IconoDe(Nodo n) => n.icono != null ? n.icono : n == raiz ? "equipo" : n == papelera ? "papelera_llena" : n.que == Que.Carpeta ? "carpeta" : n.que == Que.Texto ? "texto" : n.que == Que.Audio ? "sonido" : n.que == Que.Plano ? "plano" : n.que == Que.Cola ? "impresora" : "panel";

        void PintaVentana(Ventana v, bool act)
        {
            if (v.max) v.r = new Rect(0f, 0f, An, BarraY); var r = v.r; Z(r, "ventana", null, v, null, false); string q = act ? "" : "_atras"; var n = v.n;
            Marcos(r, Titulo(n) + (n.que == Que.Audio ? " - Reproductor" : n.que == Que.Texto ? " - Visor" : n.que == Que.Plano ? " - Planos" : ""), act, IconoDe(n)); Z(new Rect(r.x, r.y, r.width, 33f), "titulo" + q, null, v, v, false);
            void Cuadro(float d, string id, Color c, Action a, int k)
            {
                var b = new Rect(r.xMax - d, r.y + 4f, 26f, 25f); bool h = Z(b, id + q, a, v); Redondo(b, 5f, new Color(1f, 1f, 1f, 0.9f)); var i = new Rect(b.x + 1.3f, b.y + 1.3f, b.width - 2.6f, b.height - 2.6f); Redondo(i, 4f, act ? h ? Color.Lerp(c, Color.white, 0.25f) : c : Color.Lerp(c, Apagado, 0.6f)); Tira(new Rect(i.x + 2f, i.y + 1f, i.width - 4f, 9f), new Color(1f, 1f, 1f, 0.4f));
                if (k == 0) Caja(new Rect(b.x + 7f, b.y + 17f, 9f, 3f), Color.white); else if (k == 1) { Caja(new Rect(b.x + 7f, b.y + 7f, 12f, 11f), Color.white); Caja(new Rect(b.x + 8.5f, b.y + 10f, 9f, 6.5f), c); }
                else { var m = GUI.matrix; foreach (float g in new[] { 45f, -45f }) { GUI.matrix = m * Matrix4x4.Translate(b.center * K) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, g)) * Matrix4x4.Translate(-b.center * K); Caja(new Rect(b.center.x - 7.5f, b.center.y - 1.5f, 15f, 3f), Color.white); } GUI.matrix = m; }
            }
            Cuadro(92f, "minimizar", AzulCl, () => v.min = true, 0); Cuadro(62f, "maximizar", AzulCl, () => { if (v.max) { v.max = false; v.r = v.antes; } else { v.antes = v.r; v.max = true; } }, 1); Cuadro(32f, "cerrar", Rojo, () => Cierra(v), 2);
            var d = new Rect(r.x + 4f, r.y + 33f, r.width - 8f, r.height - 37f);
            switch (n.que) { case Que.Carpeta: PintaCarpeta(v, d, q); break; case Que.Texto: PintaTexto(v, d, q); break; case Que.Audio: PintaAudio(v, d, q); break; case Que.Plano: PintaPlano(v, d); break; case Que.Cola: PintaCola(d); break; case Que.Programa: Caja(d, Crema); n.pinta?.Invoke(v, d, q); break; default: PintaPanel(v, d, q); break; }
        }

        void PintaCarpeta(Ventana v, Rect d, string q)
        {
            var n = v.n; Caja(new Rect(d.x, d.y, d.width, 46f), GuiKit.Hex("#f3f1e6")); bool puede = n.padre != null;
            void Sube(float x, float w, string ic, string s, string id) { var b = new Rect(x, d.y + 3f, w, 40f); if (Z(b, id + q, puede ? Atras : (Action)null, v) && puede) { Redondo(b, 5f, GuiKit.Hex("#9db4de")); Redondo(new Rect(b.x + 1f, b.y + 1f, b.width - 2f, b.height - 2f), 4f, Color.white); } Ic(ic, x + 5f, b.y + 4f, 32f, puede ? 1f : 0.35f); Tx(s, new Rect(x + 42f, b.y, w - 42f, 40f), 17, puede ? Tinta : Gris); }
            Sube(d.x + 6f, 104f, "atras", "Atrás", "atras"); Sube(d.x + 118f, 96f, "subir", "Subir", "subir");
            string ruta = ""; for (var x = n; x != null; x = x.padre) ruta = Nombre(x) + (ruta == "" ? "" : "\\" + ruta); var dr = new Rect(d.x, d.y + 46f, d.width, 32f); Caja(dr, GuiKit.Hex("#e6e3d2")); Tx("Dirección", new Rect(dr.x + 10f, dr.y, 80f, 32f), 15, Gris); Caja(new Rect(dr.x + 88f, dr.y + 3f, dr.width - 96f, 26f), GuiKit.Hex("#8fa3c8")); Caja(new Rect(dr.x + 89f, dr.y + 4f, dr.width - 98f, 24f), Color.white); Ic(IconoDe(n), dr.x + 92f, dr.y + 5f, 22f); Tx(ruta, new Rect(dr.x + 120f, dr.y, dr.width - 130f, 32f), 16, Tinta);
            var c = new Rect(d.x, d.y + 78f, d.width, d.height - 78f); Caja(c, Color.white); const float iz = 196f; Caja(new Rect(c.x, c.y, iz, c.height), GuiKit.Hex("#7ba2e7")); Tira(new Rect(c.x, c.y, iz, c.height), new Color(0.25f, 0.4f, 0.78f, 0.75f), false);
            void Panelito(float y, float h, string s) { var b = new Rect(c.x + 11f, c.y + y, iz - 22f, h); Redondo(b, 6f, GuiKit.Hex("#dbe5fb")); Redondo(new Rect(b.x, b.y, b.width, 27f), 6f, Color.white, false); Tx(s, new Rect(b.x + 10f, b.y, b.width, 27f), 15, AzulOsc, TextAnchor.MiddleLeft, true); }
            Panelito(12f, 148f, "Otros sitios"); var l = Sitios;
            for (int i = 0; i < l.Length; i++) { var (ic, s, no) = l[i]; var b = new Rect(c.x + 15f, c.y + 43f + i * 28f, iz - 30f, 27f); bool h = Z(b, "sitio:" + no.nombre + q, () => Abre(no), v); Ic(ic, b.x + 2f, b.y + 2f, 23f); Tx(s, new Rect(b.x + 30f, b.y, b.width, 27f), 14, h ? Rojo : AzulOsc); }
            var hijos = Dentro(n); Nodo sel = hijos.Find(x => sobre == "fila:" + x.nombre + q) ?? n; Panelito(174f, 126f, "Detalles"); Tx(Corta(Titulo(sel), 19), new Rect(c.x + 21f, c.y + 206f, iz - 40f, 24f), 14, Tinta, TextAnchor.MiddleLeft, true);
            Tx((sel.que == Que.Carpeta ? sel == raiz ? "Disco del archivo" : "Carpeta" : sel.que == Que.Audio ? "Sonido" : sel.que == Que.Plano ? "Plano" : sel.que == Que.Luz ? "Programa" : sel.que == Que.Programa ? sel.tipo : "Texto") + "\n" + (sel.que == Que.Carpeta ? Dentro(sel).Count + " elementos" : sel.que == Que.Audio ? "Duración: " + sel.tam : "Tamaño: " + sel.tam) + "\n" + (sel.fecha == "" || sel.fecha == "--" ? "Sin fecha" : "Fecha: " + sel.fecha), new Rect(c.x + 21f, c.y + 230f, iz - 36f, 70f), 14, Tinta, TextAnchor.UpperLeft);
            float x0 = c.x + iz, w = c.width - iz; Caja(new Rect(x0, c.y, w, 26f), GuiKit.Hex("#ebe9da")); Caja(new Rect(x0, c.y + 25f, w, 1.3f), GuiKit.Hex("#b9b6a2")); float cT = x0 + w * 0.53f, cF = x0 + w * 0.76f; Tx("Nombre", new Rect(x0 + 14f, c.y, 120f, 26f), 14, Gris); Tx("Duración / tamaño", new Rect(cT, c.y, 130f, 26f), 14, Gris); Tx("Fecha", new Rect(cF + 14f, c.y, 90f, 26f), 14, Gris);
            for (int i = 0; i < hijos.Count; i++)
            {
                var x = hijos[i]; var f = new Rect(x0 + 5f, c.y + 31f + i * 38f, w - 10f, 37f); bool h = Z(f, "fila:" + x.nombre + q, () => Abre(x), v); if (h) Redondo(f, 4f, Sel); Color co = h ? Color.white : Tinta, cg = h ? Color.white : Gris;
                Ic(IconoDe(x), f.x + 4f, f.y + 1f, 35f); Tx(Nombre(x), new Rect(f.x + 46f, f.y, 260f, f.height), 17, co); Tx(x.que == Que.Carpeta ? Dentro(x).Count + " elementos" : x.tam, new Rect(cT, f.y, 120f, f.height), 16, cg); Tx(x.fecha == "" ? "--" : x.fecha, new Rect(cF + 14f, f.y, 90f, f.height), 16, cg);
            }
        }

        void PintaTexto(Ventana v, Rect d, string q)
        {
            var n = v.n; Caja(new Rect(d.x, d.y, d.width, 48f), GuiKit.Hex("#f3f1e6")); Boton(new Rect(d.x + 8f, d.y + 6f, 136f, 36f), Imprimiendo && n.imprimible ? "Imprimiendo" : "Imprimir", "imprimir" + q, () => Imprime(n), v, !(Imprimiendo && n.imprimible), "impresora");
            if (n.paginas.Length > 1) { Boton(new Rect(d.xMax - 326f, d.y + 6f, 112f, 36f), "Anterior", "menos" + q, () => { v.pag--; Rasguea(0.2f); }, v, v.pag > 0); Tx("Página " + (v.pag + 1) + " de " + n.paginas.Length, new Rect(d.xMax - 212f, d.y + 6f, 90f, 36f), 14, Gris, TextAnchor.MiddleCenter); Boton(new Rect(d.xMax - 120f, d.y + 6f, 112f, 36f), "Siguiente", "mas" + q, () => { v.pag++; Rasguea(0.2f); }, v, v.pag < n.paginas.Length - 1); }
            var a = new Rect(d.x, d.y + 48f, d.width, d.height - 48f); Caja(a, GuiKit.Hex("#8b93a5")); float w = Mathf.Min(a.width - 24f, 640f); var h = new Rect(a.center.x - w / 2f, a.y + 10f, w, a.height - 20f); Caja(new Rect(h.x + 3f, h.y + 3f, h.width, h.height), new Color(0f, 0f, 0f, 0.35f)); Caja(h, GuiKit.Hex("#fdfcf5")); Tx(n.paginas[v.pag], new Rect(h.x + 32f, h.y + 24f, h.width - 60f, h.height - 40f), 18, Tinta, TextAnchor.UpperLeft, false, true);
        }

        static float Segs(string s) { float t = 0f; foreach (var x in s.Split(':')) t = t * 60f + (int.TryParse(x, out int k) ? k : 0); return t; }
        static string MinSeg(float s) { int t = Mathf.FloorToInt(s); return t >= 3600 ? t / 3600 + ":" + (t / 60 % 60).ToString("00") + ":" + (t % 60).ToString("00") : t / 60 + ":" + (t % 60).ToString("00"); }
        void PintaAudio(Ventana v, Rect d, string q)
        {
            var n = v.n; bool va = sonando && pista == n; Caja(d, GuiKit.Hex("#39465f")); Tira(new Rect(d.x, d.y, d.width, 40f), new Color(0.7f, 0.8f, 1f, 0.35f)); var e = new Rect(d.x + 14f, d.y + 14f, d.width - 28f, d.height - 124f); Redondo(e, 7f, GuiKit.Hex("#0c1018")); Tx(n.nombre, new Rect(e.x, e.y + 6f, e.width, 34f), 21, GuiKit.Hex("#9fd0ff"), TextAnchor.MiddleCenter, true);
            for (int i = 0; i < 32; i++) { float a = va ? 5f + 78f * Mathf.PerlinNoise(i * 0.43f, ahora * 4f) * (voz.isPlaying ? 1f : 0.35f) : 3f, w = (e.width - 60f) / 32f; Caja(new Rect(e.x + 30f + i * w, e.y + 128f - a, w - 3f, a), Color.Lerp(GuiKit.Hex("#3fae57"), GuiKit.Hex("#e9b23c"), a / 80f)); }
            Tx(va ? subt : "", new Rect(e.x + 18f, e.y + 138f, e.width - 36f, e.height - 142f), 17, Color.white, TextAnchor.UpperCenter, false, true);
            float k = Mathf.Clamp01(n.siguiente / Mathf.Max(1f, n.pasos.Length)); var b = new Rect(d.x + 16f, d.yMax - 96f, d.width - 32f, 12f); Redondo(b, 5f, GuiKit.Hex("#1a2233")); if (k > 0.02f) Redondo(new Rect(b.x + 1.5f, b.y + 1.5f, Mathf.Max(10f, (b.width - 3f) * k), 9f), 4f, GuiKit.Hex("#6fb0ff")); Redondo(new Rect(b.x + (b.width - 14f) * k, b.y - 4f, 14f, 20f), 5f, GuiKit.Hex("#e7ecf7"));
            Boton(new Rect(d.x + 16f, d.yMax - 68f, 176f, 46f), va ? "Parar" : n.siguiente > 0 ? "Seguir" : "Reproducir", "accion" + q, () => Suena(n), v, true, "sonido"); Tx(MinSeg(Segs(n.tam) * k) + "  /  " + n.tam, new Rect(d.xMax - 260f, d.yMax - 68f, 244f, 46f), 20, Color.white, TextAnchor.MiddleRight);
        }

        void PintaPlano(Ventana v, Rect d)
        {
            Caja(d, GuiKit.Hex("#1d4b94")); for (float x = d.x + 20f; x < d.xMax; x += 20f) Caja(new Rect(x, d.y, 1f, d.height), new Color(1f, 1f, 1f, 0.05f)); for (float y = d.y + 20f; y < d.yMax; y += 20f) Caja(new Rect(d.x, y, d.width, 1f), new Color(1f, 1f, 1f, 0.05f));
            Color l = GuiKit.Hex("#e6f0ff"); Tx("RADIO KILOHERCIO · PLANTA -1 · 1979", new Rect(d.x + 22f, d.y + 10f, 500f, 26f), 17, l, TextAnchor.MiddleLeft, true);
            // el sótano de verdad (DFSotanoBuild): x −3..20, z −4..18
            const float k = 20.5f; float ox = d.center.x - 11.5f * k, oy = d.yMax - 20f; Rect Sala(float x0, float x1, float z0, float z1) => new Rect(ox + (x0 + 3f) * k, oy - (z1 + 4f) * k, (x1 - x0) * k, (z1 - z0) * k);
            void Una(string s, float x0, float x1, float z0, float z1, int t) { var r = Sala(x0, x1, z0, z1); bool h = s == "TRASTERO" && Z(r, "trastero", () => Abre(material), v); Caja(r, h ? new Color(1f, 1f, 1f, 0.3f) : new Color(1f, 1f, 1f, 0.07f)); Raya(r, l, 2f); Tx(s, r, t, l, TextAnchor.MiddleCenter, false, true); }
            Una("PASILLO", 3f, 12f, -1f, 1f, 14); Una("TIRO", 15f, 17f, 4f, 12f, 13); Una("PASO", 6f, 12.5f, 14f, 16f, 14); Una("", 6f, 8f, 10f, 14f, 12); Una("CALDERAS", 12f, 20f, -4f, 4f, 17); Una("LAVADERO", 12.5f, 19.5f, 12f, 18f, 17); Una("TRASTERO", 4f, 10f, 1f, 10f, 17); Una("", -3f, 3f, -3f, 3f, 12);
            var e = Sala(-3f, 3f, -3f, 3f); for (int i = 0; i < 7; i++) Caja(new Rect(e.x + 12f + i * 15f, e.y + 7f, 1.6f, 26f), l); Tx("BAJADA DESDE\nLA TRAMPILLA\nDEL ESTUDIO A", new Rect(e.x, e.y + 34f, e.width, 86f), 13, l, TextAnchor.MiddleCenter); Tx("A lápiz:\n«Aquí abajo no\nllega la señal.\nLlega otra cosa.»", new Rect(d.x + 24f, d.y + 54f, 230f, 100f), 17, GuiKit.Hex("#a9c4f2"), TextAnchor.UpperLeft);
        }
        void Raya(Rect r, Color c, float w) { Caja(new Rect(r.x, r.y, r.width, w), c); Caja(new Rect(r.x, r.yMax - w, r.width, w), c); Caja(new Rect(r.x, r.y, w, r.height), c); Caja(new Rect(r.xMax - w, r.y, w, r.height), c); }

        void PintaPanel(Ventana v, Rect d, string q)
        {
            Caja(d, GuiKit.Hex("#6c8fdb")); Tira(d, new Color(0.2f, 0.32f, 0.68f, 0.7f), false); var b = new Rect(d.x + 16f, d.y + 16f, d.width - 32f, 212f); Redondo(b, 8f, GuiKit.Hex("#f6f5ee")); Ic("luz", b.x + 16f, b.y + 16f, 68f); Tx("Corriente de la sala de control", new Rect(b.x + 100f, b.y + 16f, 380f, 30f), 20, AzulOsc, TextAnchor.MiddleLeft, true);
            Tx(Rearmando ? "Reiniciando la luz…" : SinLuz ? "Ha saltado el diferencial. No hay luz." : "Todo en orden.", new Rect(b.x + 100f, b.y + 48f, 380f, 28f), 18, SinLuz && !Rearmando ? Rojo : Tinta); var r = new Rect(b.x + 20f, b.y + 104f, b.width - 40f, 22f); Redondo(r, 5f, GuiKit.Hex("#8a93a8")); Redondo(new Rect(r.x + 1.5f, r.y + 1.5f, r.width - 3f, r.height - 3f), 4f, Color.white);
            float k = Rearmando ? 1f - rearme / Rearme : SinLuz ? 0f : 1f; int t = Mathf.FloorToInt((r.width - 8f) / 15f); for (int i = 0; i < t; i++) if (i < t * k) Caja(new Rect(r.x + 5f + i * 15f, r.y + 4f, 12f, 14f), GuiKit.Hex("#4cae3f")); Boton(new Rect(b.center.x - 110f, b.yMax - 62f, 220f, 46f), Rearmando ? "Reiniciando" : "Reiniciar la luz", "accion" + q, Reinicia, v, !Rearmando);
            var c = new Rect(d.x + 16f, b.yMax + 14f, d.width - 32f, d.yMax - b.yMax - 30f); Redondo(c, 8f, GuiKit.Hex("#dfe7fa")); Ic(SinLuz ? "bateria" : "enchufe", c.x + 16f, c.y + 12f, 44f); Tx(SinLuz ? "El ordenador va con la batería." : "El ordenador va enchufado.", new Rect(c.x + 76f, c.y + 8f, 400f, 28f), 17, Tinta); Tx("La sala de control no tiene otra.", new Rect(c.x + 76f, c.y + 36f, 400f, 26f), 15, Gris);
        }

        void PintaCola(Rect d)
        {
            Caja(d, Color.white); Caja(new Rect(d.x, d.y, d.width, 92f), GuiKit.Hex("#f3f1e6")); Ic("impresora", d.x + 18f, d.y + 14f, 64f); Tx("Impresora de la sala de control", new Rect(d.x + 100f, d.y + 14f, 400f, 30f), 19, AzulOsc, TextAnchor.MiddleLeft, true); Tx(SinLuz ? "Sin corriente." : DiarioImpreso ? "No queda papel." : "Papel para un documento.", new Rect(d.x + 100f, d.y + 46f, 400f, 28f), 17, Tinta);
            Caja(new Rect(d.x, d.y + 92f, d.width, 27f), GuiKit.Hex("#e0ddca")); Tx("Documento", new Rect(d.x + 16f, d.y + 92f, 200f, 27f), 14, Gris); Tx("Estado", new Rect(d.x + 300f, d.y + 92f, 200f, 27f), 14, Gris);
            if (Imprimiendo || DiarioImpreso) { Ic("texto", d.x + 10f, d.y + 124f, 32f); Tx("CUADERNO_R", new Rect(d.x + 48f, d.y + 122f, 240f, 36f), 17, Tinta); Tx(Imprimiendo ? "Imprimiendo " + Mathf.RoundToInt((1f - imprime / 6f) * 100f) + " %" : "Terminado", new Rect(d.x + 300f, d.y + 122f, 220f, 36f), 17, Tinta); } else Tx("No hay nada en la cola.", new Rect(d.x + 16f, d.y + 122f, 400f, 36f), 17, Gris);
        }
    }
}
