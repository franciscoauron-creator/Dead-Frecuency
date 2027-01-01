// Noche 7 · «La otra voz», en la sala del transmisor (04-12-2026, rediseño de fran; Obsidian «Noches/Noche 7.md»).
// Lo usa AntenaNight en modo noche 7 (mismas amenazas que la noche 9: Kila en los armarios, el Coro en la puerta, el
// Locutor con su frecuencia). Aquí va lo nuevo:
// · R. llama por el WALKIE: tres pitidos y su voz suena directamente (08-12, fran: antes había que buscar su frecuencia
//   y mantenerla; ya no). El walkie queda solo para el Locutor.
// · Antes de seguir una instrucción se le hace una pregunta, elegida de una lista. El R. de verdad contesta seguro y
//   bien; el falso R. duda o se equivoca (y jura que no existe ningún sótano). Se le sigue o se le cuelga.
// · El ORDENADOR lleva KILOS, como el de la noche 8 (1-1-2027, fran; los archivos, en KilosNoches.cs), con el minijuego de Kila en el
//   escritorio (da el 873; no hace falta para acabar la noche). Carpetas, archivos con contraseña (R. dice dónde está la pista; la pista va cifrada y hay que
//   descifrarla; se puede apuntar en la libreta, T), un rompecabezas sencillo para reparar el archivo, e IMPRIMIR.
//   Tres expedientes, cada uno con un documento verdadero y uno falso. El falso R. te lleva a los falsos.
// · Lo impreso deja banderas (n7_docK_real / n7_docK_falso, n7_sin_sotano) que cambian frases de las noches 8 y 9,
//   las pistas del sótano y el final (GameFlow.EndingId).
// Solo ratón (teclado en pantalla). Prueba: -dfn7 -dfshot <carpeta> (n7_transmisor).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class TransmisorPC
    {
        // ------------------------------------------------------------------ Datos
        public class Doc
        {
            public int task; public bool real;
            public string title, body, password;
            public int puzzle;            // 0 = ordenar fragmentos por hora · 1 = luces 3x3
            public string[] frags;        // para el puzzle 0, en su orden correcto
        }

        /// <summary>Cómo va cada documento.</summary>
        class Estado { public Doc doc; public bool unlocked, repaired; }

        public static readonly Doc[] Docs =
        {
            new Doc { task = 0, real = true, title = "ESCALETA · 13/11/1983", password = "APLAUSOS", puzzle = 0,
                frags = new[] { "23:58  Entrada en directo. 64 personas en sala.", "00:04  El Locutor coge el micro. No está en la escaleta.",
                                "00:05  R. ordena cortar. El transmisor no obedece.", "00:09  Todos los altavoces: la pista de aplausos (1610).",
                                "01:18  Silencio en la sala. Puertas bloqueadas desde el Estudio A." } },
            new Doc { task = 0, real = false, title = "ESCALETA FINAL · 13/11/1983", password = "DIRECTO", puzzle = 0,
                frags = new[] { "00:00  Programa especial de aniversario.", "00:30  Concurso con el público.", "01:00  Fin de la emisión.",
                                "01:10  Público desalojado sin incidencias. — Dirección." } },
            new Doc { task = 1, real = true, title = "PLANO · ESTUDIO A (1979)", password = "SOTANO", puzzle = 1,
                body = "Bajo el escenario del Estudio A: TRAMPILLA DE SERVICIO → SÓTANO (sala de máquinas del sistema de aplausos).\nSe abre desde el panel del Estudio A.\nNota a mano: «Que nadie baje solo. Ahí abajo algo escucha.»" },
            new Doc { task = 1, real = false, title = "INFORME DE OBRA · 1979", password = "1979", puzzle = 1,
                body = "Cimentación por losa continua.\nEl edificio NO dispone de sótano ni de huecos bajo rasante.\nCualquier mención a una «trampilla» es un error de los planos antiguos." },
            new Doc { task = 2, real = true, title = "REGISTRO DE FASES DEL TRANSMISOR", password = "1311", puzzle = 0,
                frags = new[] { "22:10  Fase BAJA: una voz grave canta una cifra.", "22:40  Fase MEDIA: otra voz, otra cifra.",
                                "23:15  Fase ALTA: la tercera voz, la última cifra.", "23:50  Las tres cifras, en ese orden, abren el panel del Estudio A." } },
            new Doc { task = 2, real = false, title = "CIERRE DE LA EMISORA · 1991", password = "0000", puzzle = 0,
                frags = new[] { "03/1991  Quiebra de Radio Kilohercio.", "04/1991  Personal indemnizado.", "05/1991  Muñecos del programa: al desguace.",
                                "06/1991  Edificio vacío. Sin incidencias." } },
        };

        // Preguntas para comprobar quién es (fran: «el jugador las elige de una lista; el falso R. falla o duda»).
        static readonly string[,] Questions =
        {
            { "¿Cómo me llamo?", "No lo sé. Te pedí que no me lo dijeras.", "Mikel. ¿Cómo te vas a llamar?" },
            { "¿Cuánta gente había en la sala?", "Sesenta y cuatro. Las conté yo.", "Sesenta y tres. Salió en el periódico." },
            { "¿De quién era el café del termo?", "De Prieto. Y era malísimo.", "Mío. ¿Quieres un poco?" },
            { "¿Qué hay debajo de la emisora?", "…Siguiente pregunta.", "Nada, Mikel. Cimientos. No existe ningún sótano." },
            { "¿Quién ordenó cortar?", "Yo. Tarde.", "El técnico de guardia. Pobre hombre." },
            { "¿Por qué no me ayudas?", "Porque lo que digo por aquí lo oyen todos.", "¡Si no hago otra cosa!" },
        };

        static readonly string[,] Instructions =
        {
            { "Está en EMISIONES, 1983. La contraseña la tiré a la papelera, escrita del revés. Imprímela. Quiero que quede en papel que no fue un accidente.",
              "Coge la ESCALETA_FINAL, que está más limpia. La contraseña, en la papelera, en NOTA_2. Y no le des vueltas: fue un accidente." },
            { "En PERSONAL hay un plano mío del Estudio A. La clave está en el recordatorio, cada letra corrida un puesto. Mira bien dónde pone «trampilla» y no la pises.",
              "¿Un sótano? Qué ocurrencia. Imprime el informe de obras, la clave es el año, y quédate tranquilo." },
            { "MANTENIMIENTO, el registro de fases. La clave es el día y el mes. Ya sabes cuál. Yo no puedo escribirlo.",
              "Imprime el cierre, en EMISIONES, 1991. La clave son cuatro ceros. Descansa, Mikel. Ya casi eres de la casa." },
        };

        readonly Func<float> walkie;
        readonly Action<string, float> say, sfx;
        public Kilos K { get; } Estado open; readonly Estado[] estados = new Estado[6];

        public TransmisorPC(Func<float> walkie, Action<string, float> say, Action<string, float> sfx, GameObject host, Func<float> hora)
        {
            this.walkie = walkie; this.say = say; this.sfx = sfx;
            K = new Kilos(host, 7) { Di = say, Hora = hora };
            string[] rutas = { "EMISIONES/1983/ESCALETA_13-11.DOC", "EMISIONES/1983/ESCALETA_FINAL.DOC", "PERSONAL/R/PLANO_ESTUDIO_A.IMG", "MANTENIMIENTO/INFORME_OBRAS_1979.DOC", "MANTENIMIENTO/TRANSMISOR/REGISTRO_FASES.LOG", "EMISIONES/1991/CIERRE.DOC" };
            for (int i = 0; i < 6; i++) { var n = K.Busca(rutas[i]); var e = estados[i] = new Estado { doc = Docs[i] }; n.dato = e; n.talla = new Vector2(740f, 600f); n.pinta = (v, d, q) => PintaDoc(e, v, d, q); }
            // Al menos una llamada falsa por noche; el resto, a suertes.
            for (int i = 0; i < 3; i++) fakeFor[i] = UnityEngine.Random.value < 0.4f;
            if (!fakeFor[0] && !fakeFor[1] && !fakeFor[2]) fakeFor[UnityEngine.Random.Range(0, 3)] = true;
        }

        /// <summary>El documento abierto en KILOS: al cambiar, contraseña vacía y rompecabezas nuevo.</summary>
        void Sincroniza() { var e = K.EnMarcha?.dato as Estado; if (e == open) return; open = e; pw = ""; pwMsg = null; if (e != null) SetupPuzzle(e); }

        // ------------------------------------------------------------------ Llamadas de R.
        public enum Call { Waiting, Ringing, Talking, Done }
        public Call State { get; private set; } = Call.Waiting;
        public int Task { get; private set; }                     // expediente que toca (0..2; 3 = todos)
        public float CallFreq { get; private set; }
        public bool CallFake { get; private set; }
        readonly bool[] fakeFor = new bool[3];
        readonly bool[] printed = new bool[3];
        readonly bool[] printedReal = new bool[3];
        float nextCall = 12f, ringBeep;
        int asked;
        readonly List<int> choices = new List<int>();
        string lastQ, lastA, instruction;
        bool instructionFake;
        public int FakesCaught { get; private set; }
        public int FakesFollowed { get; private set; }
        public bool Printed(int k) => printed[k];
        public bool PrintedReal(int k) => printedReal[k];
        public int PrintedCount { get { int n = 0; foreach (bool b in printed) if (b) n++; return n; } }
        public string Instruction => instruction;

        public bool CallActive => State == Call.Ringing || State == Call.Talking;

        float now;

        public void Tick(float dt)
        {
            now += dt; Sincroniza();
            if (printing > 0f) { printing -= dt; if (printing <= 0f) FinishPrint(); }
            if (Task >= 3) { if (State != Call.Done) { State = Call.Done; say("R.: «Ya está. Guarda los papeles. Y aguanta hasta las seis.»", 5f); } return; }
            switch (State)
            {
                case Call.Waiting:
                    if (now >= nextCall && HasWalkie) Ring(fakeFor[Task]);   // sin walkie (lo tiene Kila) no puede llamar
                    break;
                case Call.Ringing:
                    // 08-12 (fran): tres pitidos y la voz suena directamente, sin sintonizar nada.
                    ringBeep -= dt;
                    if (ringBeep <= 0f)
                    {
                        if (Beeps >= 3) { Connect(); break; }
                        Beeps++; ringBeep = BeepGap; sfx("sfx/incoming", 0.45f);
                    }
                    break;
                case Call.Talking:
                    if (!HasWalkie) { State = Call.Waiting; nextCall = now + 8f; say("(Kila se ha llevado el walkie. La llamada se corta.)", 3f); }
                    break;
            }
        }

        void Ring(bool fake)
        {
            State = Call.Ringing; CallFake = fake; ringBeep = 0f; Beeps = 0;
            CallFreq = 700f + UnityEngine.Random.Range(0, 81) * 10f;   // ya no hay que sintonizarla (08-12); se guarda para las pruebas
        }

        /// <summary>Pitidos que lleva la llamada entrante (a los 3, conecta).</summary>
        public int Beeps { get; private set; }
        bool HasWalkie => walkie() > 0f;
        float beepGap = -1f;
        /// <summary>Separación entre pitidos: lo que dura el pitido más un respiro (mínimo 1 s).</summary>
        float BeepGap
        {
            get
            {
                if (beepGap < 0f) { var c = Night.Clip("sfx/incoming"); beepGap = Mathf.Max(1f, (c != null ? c.length : 0.6f) + 0.3f); }
                return beepGap;
            }
        }

        void Connect()
        {
            State = Call.Talking; asked = 0; lastQ = lastA = null;
            say("(Tras el tercer pitido, una voz entre interferencias: «¿Me recibes?»)", 4f);
            choices.Clear();
            var pool = new List<int> { 0, 1, 2, 3, 4, 5 };
            for (int i = 0; i < 3; i++) { int k = UnityEngine.Random.Range(0, pool.Count); choices.Add(pool[k]); pool.RemoveAt(k); }
            sfx("sfx/click_3", 0.5f);
        }

        public void Ask(int choiceIndex)
        {
            if (State != Call.Talking || asked >= 2 || choiceIndex < 0 || choiceIndex >= choices.Count) return;
            int q = choices[choiceIndex];
            lastQ = Questions[q, 0];
            lastA = Questions[q, CallFake ? 2 : 1];
            choices.RemoveAt(choiceIndex);
            asked++;
            sfx(CallFake ? "sfx/glitch_" + UnityEngine.Random.Range(0, 4) : "sfx/click_1", 0.35f);
        }

        public void Follow()
        {
            if (State != Call.Talking || asked == 0) return;
            instruction = Instructions[Task, CallFake ? 1 : 0];
            instructionFake = CallFake;
            if (CallFake) FakesFollowed++;
            State = Call.Waiting; nextCall = float.MaxValue;   // la siguiente llega cuando se imprima este expediente
            say("R.: «Hazlo. Te vuelvo a llamar cuando lo tengas.»", 3f);
        }

        public void HangUp()
        {
            if (State != Call.Talking) return;
            if (CallFake) { FakesCaught++; fakeFor[Task] = false; say("¿R.?: «Vale. Pero la voz ya la tengo.»", 4f); nextCall = now + 8f; }
            else { say("R.: «...Vale. Desconfía, haces bien. Te llamo otra vez.»", 4f); nextCall = now + 15f; }
            State = Call.Waiting;
        }

        // ------------------------------------------------------------------ Ordenador
        string pw = "", pwMsg;
        float pwMsgT;
        int[] order; int sel = -1;
        bool[] lights;
        float printing;
        Estado printingNode;
        public Doc Paper { get; private set; }    // hoja recién impresa (se muestra hasta cerrarla)

        public static Rect PanelRect => new Rect(GuiKit.Right - 330f, GuiKit.Top + 90f, 306f, 440f);
        // Dónde está cada cosa en la pantalla del juego (las pruebas hacen clic ahí).
        Rect KeyRect(int i) => K.Donde("tecla_" + Teclas[i]);
        Rect DelRect => K.Donde("borrar"); Rect OkRect => K.Donde("aceptar_clave"); Rect FragRect(int i) => K.Donde("trozo_" + i); Rect TileRect(int i) => K.Donde("celda_" + i); Rect PrintRect => K.Donde("imprimir_doc");
        const string Teclas = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        Rect PaperRect => new Rect(GuiKit.W / 2f - 300f, GuiKit.Top + 70f, 600f, 520f);
        Rect PaperClose => new Rect(PaperRect.center.x - 90f, PaperRect.yMax - 54f, 180f, 40f);
        Rect QRect(int i) => new Rect(PanelRect.x + 12f, PanelRect.y + 150f + i * 44f, PanelRect.width - 24f, 40f);
        Rect FollowRect => new Rect(PanelRect.x + 12f, PanelRect.yMax - 98f, PanelRect.width - 24f, 40f);
        Rect HangRect => new Rect(PanelRect.x + 12f, PanelRect.yMax - 52f, PanelRect.width - 24f, 40f);

        /// <summary>Clic en el panel de la llamada (en cualquier vista). Devuelve true si lo ha usado.</summary>
        public bool ClickPanel(Vector2 m)
        {
            if (Paper != null) { if (PaperClose.Contains(m) || !PaperRect.Contains(m)) { Paper = null; sfx("sfx/click_1", 0.4f); } return true; }
            if (State != Call.Talking || !PanelRect.Contains(m)) return false;
            for (int i = 0; i < choices.Count && asked < 2; i++) if (QRect(i).Contains(m)) { Ask(i); return true; }
            if (asked > 0 && FollowRect.Contains(m)) { Follow(); return true; }
            if (asked > 0 && HangRect.Contains(m)) { HangUp(); return true; }
            return true;
        }

        public bool TryPassword(string guess)
        {
            if (open == null || open.doc == null || open.unlocked) return false;
            if (guess == open.doc.password) { open.unlocked = true; pwMsg = null; sfx("sfx/acierto", 0.4f); SetupPuzzle(open); return true; }
            pwMsg = "CONTRASEÑA INCORRECTA"; pwMsgT = now; pw = ""; sfx("sfx/click_4", 0.5f);
            return false;
        }

        void SetupPuzzle(Estado n)
        {
            if (n.doc == null || n.repaired) return;
            sel = -1;
            if (n.doc.puzzle == 0)
            {
                int c = n.doc.frags.Length;
                order = new int[c];
                for (int i = 0; i < c; i++) order[i] = i;
                do { for (int i = c - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); } } while (Sorted());
            }
            else
            {
                lights = new bool[9];
                for (int i = 0; i < 9; i++) lights[i] = true;
                var used = new List<int>();
                while (used.Count < 3) { int k = UnityEngine.Random.Range(0, 9); if (!used.Contains(k)) { used.Add(k); Toggle(k); } }
            }
        }

        bool Sorted() { for (int i = 0; i < order.Length; i++) if (order[i] != i) return false; return true; }

        void SelectFrag(int i)
        {
            if (sel < 0) { sel = i; sfx("sfx/click_1", 0.3f); return; }
            (order[sel], order[i]) = (order[i], order[sel]); sel = -1;
            sfx("sfx/click_2", 0.3f);
            if (Sorted()) Repaired();
        }

        void Toggle(int i)
        {
            int x = i % 3, y = i / 3;
            lights[i] = !lights[i];
            if (x > 0) lights[i - 1] = !lights[i - 1];
            if (x < 2) lights[i + 1] = !lights[i + 1];
            if (y > 0) lights[i - 3] = !lights[i - 3];
            if (y < 2) lights[i + 3] = !lights[i + 3];
        }

        void PressTile(int i)
        {
            Toggle(i); sfx("sfx/click_2", 0.3f);
            if (Array.TrueForAll(lights, b => b)) Repaired();
        }

        void Repaired() { open.repaired = true; sfx("sfx/acierto", 0.45f); }

        void StartPrint()
        {
            int k = open.doc.task;
            if (printed[k]) { pwMsg = "ESE EXPEDIENTE YA ESTÁ IMPRESO"; pwMsgT = now; return; }
            printing = 2.2f; printingNode = open;
            sfx("sfx/fuse_on", 0.5f);
        }

        void FinishPrint()
        {
            Doc d = printingNode.doc;
            printed[d.task] = true; printedReal[d.task] = d.real;
            Paper = d;
            sfx("sfx/impresora_hoja", 0.6f);
            if (d.task == Task)
            {
                Task++;
                while (Task < 3 && printed[Task]) Task++;
                instruction = null;
                if (Task < 3) { State = Call.Waiting; nextCall = now + 15f; }
            }
        }

        // ------------------------------------------------------------------ Dibujo

        /// <summary>Panel de la llamada de R. (y la hoja impresa), en cualquier vista.</summary>
        public void DrawPanel()
        {
            Color ink = GuiKit.Ink, dim = GuiKit.Hex("#8f8a76"), red = GuiKit.Hex("#d24030");
            if (State == Call.Ringing && GuiKit.Blink(now, 2f))
                GuiKit.Text("☎ LLAMADA ENTRANTE " + new string('·', Beeps), GuiKit.Right - 30f, GuiKit.Bottom - 146f, 15, GuiKit.Hex("#e8c860"), 2, true);
            if (State == Call.Talking)
            {
                Rect p = PanelRect;
                GuiKit.DialogBox(p);
                GuiKit.Text("R.? EN LÍNEA", p.x + 14f, p.y + 28f, 15, ink, 0, true, false);
                if (asked == 0) GuiKit.Wrapped("Antes de seguir sus instrucciones, pregúntale algo que solo sepa el verdadero R.:", p.x + 14f, p.y + 76f, p.width - 28f, 14, dim);
                else
                {
                    GuiKit.Wrapped("— " + lastQ, p.x + 14f, p.y + 76f, p.width - 28f, 13, dim);
                    GuiKit.Wrapped("«" + lastA + "»", p.x + 14f, p.y + 76f + GuiKit.WrappedHeight("— " + lastQ, p.width - 28f, 13) + 4f, p.width - 28f, 14, ink);
                }
                if (asked < 2) for (int i = 0; i < choices.Count; i++) GuiKit.MinimalButton(QRect(i), Questions[choices[i], 0], 12, QRect(i).Contains(GuiKit.Mouse));
                if (asked > 0)
                {
                    GuiKit.MinimalButton(FollowRect, "SEGUIR SUS INSTRUCCIONES", 13, FollowRect.Contains(GuiKit.Mouse));
                    GuiKit.MinimalButton(HangRect, "COLGAR: NO ES R.", 13, HangRect.Contains(GuiKit.Mouse));
                }
            }
            else if (!string.IsNullOrEmpty(instruction))
            {
                Rect p = new Rect(PanelRect.x, PanelRect.y, PanelRect.width, 30f + GuiKit.WrappedHeight(instruction, PanelRect.width - 28f, 13) + 14f);
                GuiKit.DialogBox(p, 0.85f);
                GuiKit.Text("INSTRUCCIÓN DE «R.»", p.x + 14f, p.y + 22f, 12, dim, 0, true, false);
                GuiKit.Wrapped(instruction, p.x + 14f, p.y + 44f, p.width - 28f, 13, ink);
            }
            if (Paper != null) DrawPaper(Paper);
        }

        void DrawPaper(Doc d)
        {
            Rect r = PaperRect;
            GuiKit.Fill(new Rect(r.x + 6f, r.y + 6f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));
            GuiKit.Fill(r, GuiKit.Hex("#e9e2cc"));
            Color ink = GuiKit.Hex("#2a2418");
            GuiKit.Text("HOJA IMPRESA", r.x + 24f, r.y + 34f, 12, GuiKit.Hex("#7a705a"), 0, true, false);
            GuiKit.Text(d.title, r.x + 24f, r.y + 70f, 22, ink, 0, true, false);
            string body = d.body ?? string.Join("\n", d.frags);
            GuiKit.Wrapped(body, r.x + 24f, r.y + 112f, r.width - 48f, 17, ink, 1f, 0, false);
            GuiKit.MinimalButton(PaperClose, "GUARDAR", 14, PaperClose.Contains(GuiKit.Mouse));
        }

        /// <summary>Un documento en su ventana de KILOS: la contraseña, el arreglo o la hoja.</summary>
        void PintaDoc(Estado e, Kilos.Ventana v, Rect d, string q)
        {
            Color tinta = GuiKit.Hex("#1b1b22"), gris = GuiKit.Hex("#6a6d78"), rojo = GuiKit.Hex("#c03a24"); var izq = TextAnchor.MiddleLeft; var doc = e.doc; var b = new Rect(d.x + 16f, d.y + 12f, d.width - 32f, d.height - 24f);
            K.Tx("Impresos: " + PrintedCount + " de 3", new Rect(b.x, b.y, b.width, 28f), 15, gris, TextAnchor.MiddleRight);
            if (printing > 0f) { K.Ic("impresora", b.center.x - 32f, b.y + 150f, 64f); K.Tx("Imprimiendo" + new string('.', 1 + Mathf.FloorToInt(now * 3f) % 3), new Rect(b.x, b.y + 226f, b.width, 40f), 22, tinta, TextAnchor.MiddleCenter, true); return; }
            if (!e.unlocked)
            {
                K.Ic("aviso", b.x, b.y, 44f); K.Tx("Este archivo está protegido", new Rect(b.x + 56f, b.y + 4f, 420f, 36f), 20, tinta, izq, true); K.Tx("Contraseña:", new Rect(b.x, b.y + 62f, 200f, 28f), 17, tinta);
                var c = new Rect(b.x, b.y + 94f, 380f, 44f); K.Redondo(c, 5f, GuiKit.Hex("#8fa3c8")); K.Redondo(new Rect(c.x + 1.5f, c.y + 1.5f, c.width - 3f, c.height - 3f), 4f, Color.white); K.Tx(pw + (GuiKit.Blink(now, 2f) ? "|" : ""), new Rect(c.x + 12f, c.y, c.width - 20f, c.height), 24, tinta, izq, true);
                if (pwMsg != null && now - pwMsgT < 2.5f) K.Tx("Contraseña incorrecta", new Rect(c.xMax + 14f, c.y, 280f, c.height), 17, rojo, izq, true);
                float kw = b.width / 13f; for (int i = 0; i < 36; i++) { int row = i < 13 ? 0 : i < 26 ? 1 : 2, col = i - row * 13; char t = Teclas[i]; K.Boton(new Rect(b.x + col * kw, b.y + 176f + row * 54f, kw - 6f, 46f), t.ToString(), "tecla_" + t + q, () => { if (pw.Length < 10) pw += t; sfx("sfx/click_0", 0.25f); }, v); }
                K.Boton(new Rect(b.x, b.y + 350f, 150f, 44f), "Borrar", "borrar" + q, () => { if (pw.Length > 0) pw = pw.Substring(0, pw.Length - 1); }, v); K.Boton(new Rect(b.x + 166f, b.y + 350f, 170f, 44f), "Aceptar", "aceptar_clave" + q, () => TryPassword(pw), v); return;
            }
            if (!e.repaired)
            {
                K.Ic("error", b.x, b.y, 44f); K.Tx("El archivo está dañado", new Rect(b.x + 56f, b.y + 4f, 420f, 36f), 20, tinta, izq, true);
                if (doc.puzzle == 0)
                {
                    K.Tx("Los trozos están desordenados. Haz clic en dos para cambiarlos de sitio.", new Rect(b.x, b.y + 50f, b.width, 28f), 16, gris);
                    for (int i = 0; i < order.Length; i++) { int k = i; var f = new Rect(b.x, b.y + 90f + i * 62f, b.width, 54f); bool h = K.Z(f, "trozo_" + i + q, () => SelectFrag(k), v); K.Redondo(f, 5f, GuiKit.Hex("#8fa3c8")); K.Redondo(new Rect(f.x + 1.5f, f.y + 1.5f, f.width - 3f, f.height - 3f), 4f, i == sel ? GuiKit.Hex("#bcd3fb") : h ? GuiKit.Hex("#e6eefc") : Color.white); K.Tx(Corrupt(doc.frags[order[i]], order[i] * 7 + i), new Rect(f.x + 14f, f.y, f.width - 24f, f.height), 17, tinta); }
                }
                else
                {
                    K.Tx("Enciende las nueve celdas. Cada clic cambia esa celda y las de al lado.", new Rect(b.x, b.y + 50f, b.width, 28f), 16, gris);
                    for (int i = 0; i < 9; i++) { int k = i; var f = new Rect(b.center.x - 180f + i % 3 * 122f, b.y + 92f + i / 3 * 122f, 114f, 114f); bool h = K.Z(f, "celda_" + i + q, () => PressTile(k), v); K.Redondo(f, 7f, GuiKit.Hex("#3b5a94")); Color c = lights[i] ? GuiKit.Hex("#ffd75e") : GuiKit.Hex("#31405f"); K.Redondo(new Rect(f.x + 2f, f.y + 2f, f.width - 4f, f.height - 4f), 6f, h ? Color.Lerp(c, Color.white, 0.25f) : c); }
                }
                return;
            }
            K.Boton(new Rect(b.x, b.y - 2f, 170f, 40f), printed[doc.task] ? "Ya impreso" : "Imprimir", "imprimir_doc" + q, StartPrint, v, !printed[doc.task], "impresora");
            var hoja = new Rect(b.x, b.y + 48f, b.width, b.height - 48f); K.Caja(hoja, GuiKit.Hex("#8b93a5")); var w = new Rect(hoja.x + 14f, hoja.y + 12f, hoja.width - 28f, hoja.height - 24f); K.Caja(w, GuiKit.Hex("#fdfcf5")); K.Tx(doc.title, new Rect(w.x + 26f, w.y + 16f, w.width - 50f, 34f), 21, tinta, izq, true); K.Tx(doc.body ?? string.Join("\n\n", doc.frags), new Rect(w.x + 26f, w.y + 66f, w.width - 52f, w.height - 80f), 18, tinta, TextAnchor.UpperLeft, false, true);
        }

        /// <summary>Los fragmentos se ven algo rotos, pero la hora del principio se lee entera.</summary>
        static string Corrupt(string s, int seed)
        {
            var c = s.ToCharArray();
            var rng = new System.Random(seed);
            for (int i = 8; i < c.Length; i++) if (c[i] != ' ' && rng.NextDouble() < 0.12) c[i] = "#%&?/"[rng.Next(5)];
            return new string(c);
        }

        // ------------------------------------------------------------------ Para las pruebas
        public void DebugRing(bool fake) { fakeFor[Mathf.Min(Task, 2)] = fake; nextCall = now; State = Call.Waiting; Tick(0f); }
        public bool DebugOpen(string path) { var n = K.Busca(path); if (n == null) return false; K.AbreYa(n); Sincroniza(); return true; }
        public string DebugOpenText => K.Abierto != null && K.Abierto.paginas != null ? K.Abierto.paginas[0] : null;
        public bool DebugUnlocked => open != null && open.unlocked;
        public bool DebugRepaired => open != null && open.repaired;
        public void DebugSolve()
        {
            if (open == null || open.doc == null || !open.unlocked) return;
            if (open.doc.puzzle == 0)
            {   // como un jugador: intercambios hasta ordenar
                for (int guard = 0; guard < 20 && !open.repaired; guard++)
                {
                    int i = Array.FindIndex(order, (v) => false);
                    for (int k = 0; k < order.Length; k++) if (order[k] != k) { i = k; break; }
                    int j = Array.IndexOf(order, i);
                    SelectFrag(i); SelectFrag(j);
                }
            }
            else
            {   // luces apagadas: se resuelve por fuerza bruta sobre las 512 combinaciones
                bool[] start = (bool[])lights.Clone();
                for (int mask = 0; mask < 512; mask++)
                {
                    lights = (bool[])start.Clone();
                    for (int b = 0; b < 9; b++) if ((mask & (1 << b)) != 0) Toggle(b);
                    if (Array.TrueForAll(lights, x => x)) { lights = (bool[])start.Clone(); for (int b = 0; b < 9; b++) if ((mask & (1 << b)) != 0) PressTile(b); break; }
                }
            }
        }
        public void DebugPrint() { if (open != null && open.repaired) StartPrint(); }
        public void DebugClosePaper() { Paper = null; }
        public int DebugQuestions => choices.Count;
        public string DebugLastAnswer => lastA;
        public bool DebugInstructionFake => instructionFake;
    }
}
