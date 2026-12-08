// Noche 7 · «La otra voz», en la sala del transmisor (04-12-2026, rediseño de fran; Obsidian «Noches/Noche 7.md»).
// Lo usa AntenaNight en modo noche 7 (mismas amenazas que la noche 9: Kila en los armarios, el Coro en la puerta, el
// Locutor con su frecuencia). Aquí va lo nuevo:
// · R. llama por el WALKIE: tres pitidos y su voz suena directamente (08-12, fran: antes había que buscar su frecuencia
//   y mantenerla; ya no). El walkie queda solo para el Locutor.
// · Antes de seguir una instrucción se le hace una pregunta, elegida de una lista. El R. de verdad contesta seguro y
//   bien; el falso R. duda o se equivoca (y jura que no existe ningún sótano). Se le sigue o se le cuelga.
// · El ORDENADOR: carpetas, archivos con contraseña (R. dice dónde está la pista; la pista va cifrada y hay que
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

        class Node
        {
            public string name; public List<Node> kids; public Node parent;
            public string text;           // archivo de texto
            public Doc doc;               // documento imprimible (con contraseña y puzle)
            public bool unlocked, repaired;
            public bool Folder => kids != null;
            public Node Add(Node n) { n.parent = this; kids.Add(n); return n; }
        }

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
            { "¿Qué día fue el último directo?", "El 13 de noviembre de 1983. Un domingo. No se me olvida.", "Eh... en el 84, ¿no? O el 85. ¿Qué más da eso ahora?" },
            { "¿Cuántas personas había en la sala?", "Sesenta y cuatro. Las conté yo desde la cabina.", "Muchas. La sala llena... como siempre, ¿no?" },
            { "¿Qué sonó por todos los altavoces?", "La pista de aplausos. La 1610. Hora y pico sin parar.", "Música. La sintonía, creo. Había... interferencias." },
            { "¿Qué hay debajo de la estación?", "El sótano. Hay una trampilla bajo el Estudio A. No bajes todavía.", "Nada. Cimientos. No existe ningún sótano, Mikel. Olvídalo." },
            { "¿Quién ordenó cortar la emisión?", "Yo. A las doce y cinco. Y el transmisor no me obedeció.", "El... el técnico de guardia. No recuerdo cómo se llamaba." },
            { "¿En qué frecuencia emite el Locutor?", "En la 1030. La de «La Hora Kilohercio».", "¿En la... 1300? Se mueve mucho, ya lo sabes." },
        };

        static readonly string[,] Instructions =
        {
            { "Busca en EMISIONES › 1983 el archivo ESCALETA_13-11. La contraseña la tiré a la PAPELERA, en NOTA.TXT: está escrita al revés. Imprímela: es la prueba de lo que pasó.",
              "Abre EMISIONES › 1983 › ESCALETA_FINAL. La contraseña está en PAPELERA › NOTA_2.TXT. Imprímela: es la versión buena, la oficial." },
            { "En PERSONAL › R hay un plano: PLANO_ESTUDIO_A. La clave está en RECORDATORIO.TXT, cifrada: cada letra, una hacia atrás en el abecedario. Apúntala en la libreta.",
              "Olvida eso del sótano: no existe. Imprime MANTENIMIENTO › INFORME_OBRAS_1979. La contraseña es el año de la obra." },
            { "En MANTENIMIENTO › TRANSMISOR está REGISTRO_FASES. La clave son el día y el mes del último directo, cuatro cifras. Apúntala.",
              "Imprime EMISIONES › 1991 › CIERRE. Contraseña: cuatro ceros, la de fábrica. Y luego descansa, que aquí no pasa nada." },
        };

        readonly Func<float> walkie;
        readonly Action<string, float> say, sfx;
        Node root, cwd, open;

        public TransmisorPC(Func<float> walkie, Action<string, float> say, Action<string, float> sfx)
        {
            this.walkie = walkie; this.say = say; this.sfx = sfx;
            BuildFiles();
            // Al menos una llamada falsa por noche; el resto, a suertes.
            for (int i = 0; i < 3; i++) fakeFor[i] = UnityEngine.Random.value < 0.4f;
            if (!fakeFor[0] && !fakeFor[1] && !fakeFor[2]) fakeFor[UnityEngine.Random.Range(0, 3)] = true;
        }

        void BuildFiles()
        {
            Node F(string n) => new Node { name = n, kids = new List<Node>() };
            Node T(string n, string t) => new Node { name = n, text = t };
            Node D(string n, int i) => new Node { name = n, doc = Docs[i] };
            root = F("C:");
            var em = root.Add(F("EMISIONES"));
            var y83 = em.Add(F("1983"));
            y83.Add(D("ESCALETA_13-11.DOC", 0));
            y83.Add(D("ESCALETA_FINAL.DOC", 1));
            y83.Add(T("AUDIENCIA.TXT", "Programa del 13/11/1983.\nEntradas vendidas: 64.\nSala llena. Público de todas las edades."));
            var y91 = em.Add(F("1991"));
            y91.Add(D("CIERRE.DOC", 5));
            var pe = root.Add(F("PERSONAL"));
            var r = pe.Add(F("R"));
            r.Add(D("PLANO_ESTUDIO_A.IMG", 2));
            r.Add(T("RECORDATORIO.TXT", "Clave del plano: TPUBOP\n(cada letra, una hacia atrás en el abecedario)"));
            pe.Add(T("MIKEL.TXT", "Vigilante nocturno. Turno de 00:00 a 06:00.\nNo tocar el transmisor sin instrucciones.\nNo bajar al... [ilegible]"));
            var ma = root.Add(F("MANTENIMIENTO"));
            ma.Add(D("INFORME_OBRAS_1979.DOC", 3));
            var tx = ma.Add(F("TRANSMISOR"));
            tx.Add(D("REGISTRO_FASES.LOG", 4));
            tx.Add(T("CLAVE.TXT", "Clave del registro: día y mes del último directo.\nFormato DDMM."));
            var pa = root.Add(F("PAPELERA"));
            pa.Add(T("NOTA.TXT", "No la olvides otra vez:\n\nS O S U A L P A"));
            pa.Add(T("NOTA_2.TXT", "Contraseña de la escaleta final: DIRECTO"));
            cwd = root;
        }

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
            now += dt;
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
            say("(Tras el tercer pitido, una voz entre interferencias: «¿Mikel? Soy... R.»)", 4f);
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
            if (CallFake) { FakesCaught++; fakeFor[Task] = false; say("(Cuelgas. Al otro lado, algo imita una risa... y se corta.)", 4f); nextCall = now + 8f; }
            else { say("R.: «...Vale. Desconfía, haces bien. Te llamo otra vez.»", 4f); nextCall = now + 15f; }
            State = Call.Waiting;
        }

        // ------------------------------------------------------------------ Ordenador
        string pw = "", pwMsg;
        float pwMsgT;
        int[] order; int sel = -1;
        bool[] lights;
        float printing;
        Node printingNode;
        public Doc Paper { get; private set; }    // hoja recién impresa (se muestra hasta cerrarla)

        public static Rect ScreenRect => new Rect(GuiKit.Left + 24f, GuiKit.Top + 74f, Mathf.Min(900f, GuiKit.W - 380f), 552f);
        public static Rect PanelRect => new Rect(GuiKit.Right - 330f, GuiKit.Top + 90f, 306f, 440f);
        Rect ListRect => new Rect(ScreenRect.x + 14f, ScreenRect.y + 56f, 250f, ScreenRect.height - 100f);
        Rect ViewRect => new Rect(ScreenRect.x + 278f, ScreenRect.y + 56f, ScreenRect.width - 292f, ScreenRect.height - 100f);
        Rect Row(int i) => new Rect(ListRect.x, ListRect.y + 8f + i * 34f, ListRect.width, 30f);
        Rect KeyRect(int i)
        {
            const string keys = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            int row = i < 13 ? 0 : i < 26 ? 1 : 2, col = i < 13 ? i : i < 26 ? i - 13 : i - 26;
            _ = keys;
            float kw = Mathf.Min(40f, (ViewRect.width - 20f) / 13f);
            return new Rect(ViewRect.x + 10f + col * kw, ViewRect.y + 150f + row * 40f, kw - 4f, 34f);
        }
        static char KeyChar(int i) => "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789"[i];
        Rect DelRect => new Rect(ViewRect.x + 10f + 10 * Mathf.Min(40f, (ViewRect.width - 20f) / 13f), ViewRect.y + 230f, 100f, 34f);
        Rect OkRect => new Rect(DelRect.xMax + 8f, DelRect.y, 120f, 34f);
        Rect FragRect(int i) => new Rect(ViewRect.x + 10f, ViewRect.y + 70f + i * 46f, ViewRect.width - 20f, 40f);
        Rect TileRect(int i) => new Rect(ViewRect.center.x - 150f + (i % 3) * 102f, ViewRect.y + 70f + (i / 3) * 102f, 96f, 96f);
        Rect PrintRect => new Rect(ViewRect.center.x - 110f, ViewRect.yMax - 60f, 220f, 46f);
        Rect PaperRect => new Rect(GuiKit.W / 2f - 300f, GuiKit.Top + 70f, 600f, 520f);
        Rect PaperClose => new Rect(PaperRect.center.x - 90f, PaperRect.yMax - 54f, 180f, 40f);
        Rect QRect(int i) => new Rect(PanelRect.x + 12f, PanelRect.y + 150f + i * 44f, PanelRect.width - 24f, 40f);
        Rect FollowRect => new Rect(PanelRect.x + 12f, PanelRect.yMax - 98f, PanelRect.width - 24f, 40f);
        Rect HangRect => new Rect(PanelRect.x + 12f, PanelRect.yMax - 52f, PanelRect.width - 24f, 40f);

        List<Node> Listing()
        {
            var l = new List<Node>();
            if (cwd.parent != null) l.Add(null);   // «..»
            l.AddRange(cwd.kids);
            return l;
        }

        string PathOf(Node n) { string p = ""; for (var x = n; x != null; x = x.parent) p = x.name + (p.Length > 0 ? "\\" + p : ""); return p; }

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

        /// <summary>Clic en la pantalla del ordenador (vista ORDENADOR).</summary>
        public void ClickScreen(Vector2 m)
        {
            if (printing > 0f) return;
            var list = Listing();
            for (int i = 0; i < list.Count; i++)
                if (Row(i).Contains(m))
                {
                    sfx("sfx/click_" + UnityEngine.Random.Range(0, 3), 0.3f);
                    Node n = list[i];
                    if (n == null) { cwd = cwd.parent; open = null; }
                    else if (n.Folder) { cwd = n; open = null; }
                    else { open = n; pw = ""; pwMsg = null; SetupPuzzle(n); }
                    return;
                }
            if (open == null || open.doc == null) return;
            if (!open.unlocked)
            {
                for (int i = 0; i < 36; i++) if (KeyRect(i).Contains(m)) { if (pw.Length < 10) pw += KeyChar(i); sfx("sfx/click_0", 0.25f); return; }
                if (DelRect.Contains(m) && pw.Length > 0) { pw = pw.Substring(0, pw.Length - 1); return; }
                if (OkRect.Contains(m)) TryPassword(pw);
                return;
            }
            if (!open.repaired)
            {
                if (open.doc.puzzle == 0) { for (int i = 0; i < order.Length; i++) if (FragRect(i).Contains(m)) { SelectFrag(i); return; } }
                else for (int i = 0; i < 9; i++) if (TileRect(i).Contains(m)) { PressTile(i); return; }
                return;
            }
            if (PrintRect.Contains(m)) StartPrint();
        }

        public bool TryPassword(string guess)
        {
            if (open == null || open.doc == null || open.unlocked) return false;
            if (guess == open.doc.password) { open.unlocked = true; pwMsg = null; sfx("sfx/chime", 0.4f); SetupPuzzle(open); return true; }
            pwMsg = "CONTRASEÑA INCORRECTA"; pwMsgT = now; pw = ""; sfx("sfx/click_4", 0.5f);
            return false;
        }

        void SetupPuzzle(Node n)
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

        void Repaired() { open.repaired = true; sfx("sfx/chime", 0.45f); }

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
            sfx("sfx/toggle_1", 0.6f);
            if (d.task == Task)
            {
                Task++;
                while (Task < 3 && printed[Task]) Task++;
                instruction = null;
                if (Task < 3) { State = Call.Waiting; nextCall = now + 15f; }
            }
        }

        // ------------------------------------------------------------------ Dibujo
        static readonly Color Green = new Color(0.55f, 0.95f, 0.62f), DimG = new Color(0.3f, 0.6f, 0.36f), Bg = new Color(0.02f, 0.06f, 0.03f, 0.96f);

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
            GuiKit.Wrapped(body, r.x + 24f, r.y + 112f, r.width - 48f, 17, ink);
            GuiKit.MinimalButton(PaperClose, "GUARDAR", 14, PaperClose.Contains(GuiKit.Mouse));
        }

        /// <summary>Pantalla del ordenador (vista ORDENADOR).</summary>
        public void DrawScreen()
        {
            Rect s = ScreenRect;
            GuiKit.Fill(new Rect(s.x - 10f, s.y - 10f, s.width + 20f, s.height + 20f), GuiKit.Hex("#2b2a26"));
            GuiKit.Fill(s, Bg);
            GuiKit.Text("KILOHERCIO-OS 2.1 · TERMINAL DE EMISIÓN", s.x + 14f, s.y + 24f, 14, Green, 0, true, false);
            GuiKit.Text(PathOf(open ?? cwd), s.x + 14f, s.y + 46f, 13, DimG, 0, false, false);
            GuiKit.Text("IMPRESOS " + PrintedCount + "/3", s.xMax - 14f, s.y + 24f, 13, Green, 2, true, false);
            var list = Listing();
            for (int i = 0; i < list.Count; i++)
            {
                Rect r = Row(i);
                Node n = list[i];
                bool hot = r.Contains(GuiKit.Mouse), isOpen = n != null && n == open;
                if (hot || isOpen) GuiKit.Fill(r, new Color(Green.r, Green.g, Green.b, isOpen ? 0.25f : 0.12f));
                string label = n == null ? "‹ .." : n.Folder ? "▸ " + n.name : (n.doc != null ? (n.unlocked ? "  " : "▪ ") : "  ") + n.name;
                GuiKit.Text(label, r.x + 8f, r.y + 21f, 14, Green, 0, n != null && n.Folder, false);
            }
            GuiKit.Fill(new Rect(ViewRect.x - 8f, ViewRect.y, 1f, ViewRect.height), DimG);
            if (printing > 0f)
            {
                GuiKit.Text("IMPRIMIENDO" + new string('.', 1 + Mathf.FloorToInt(now * 3f) % 3), ViewRect.center.x, ViewRect.center.y, 20, Green, 1, true, false);
                return;
            }
            if (open == null) { GuiKit.Wrapped("Elige una carpeta o un archivo de la lista.", ViewRect.x + 10f, ViewRect.y + 30f, ViewRect.width - 20f, 15, DimG); return; }
            if (open.doc == null) { GuiKit.Wrapped(open.text, ViewRect.x + 10f, ViewRect.y + 30f, ViewRect.width - 20f, 16, Green); return; }
            Doc d = open.doc;
            if (!open.unlocked)
            {
                GuiKit.Text("ARCHIVO PROTEGIDO", ViewRect.x + 10f, ViewRect.y + 30f, 16, Green, 0, true, false);
                GuiKit.Text("Contraseña:", ViewRect.x + 10f, ViewRect.y + 70f, 14, DimG, 0, false, false);
                var box = new Rect(ViewRect.x + 10f, ViewRect.y + 82f, 300f, 40f);
                GuiKit.Fill(box, new Color(0f, 0f, 0f, 0.6f));
                GuiKit.Text(pw + (GuiKit.Blink(now, 2f) ? "_" : ""), box.x + 10f, box.y + 28f, 22, Green, 0, true, false);
                if (pwMsg != null && now - pwMsgT < 2.5f) GuiKit.Text(pwMsg, box.xMax + 14f, box.y + 26f, 13, GuiKit.Hex("#e06050"), 0, true, false);
                for (int i = 0; i < 36; i++) DrawKey(KeyRect(i), KeyChar(i).ToString());
                DrawKey(DelRect, "BORRAR");
                DrawKey(OkRect, "ACEPTAR");
                return;
            }
            if (!open.repaired)
            {
                GuiKit.Text("ARCHIVO DAÑADO · REPÁRALO", ViewRect.x + 10f, ViewRect.y + 30f, 16, Green, 0, true, false);
                if (d.puzzle == 0)
                {
                    GuiKit.Wrapped("Los fragmentos están desordenados. Haz clic en dos para cambiarlos de sitio hasta que vayan en orden.", ViewRect.x + 10f, ViewRect.y + 52f, ViewRect.width - 20f, 12, DimG);
                    for (int i = 0; i < order.Length; i++)
                    {
                        Rect r = FragRect(i);
                        GuiKit.Fill(r, new Color(Green.r, Green.g, Green.b, i == sel ? 0.35f : r.Contains(GuiKit.Mouse) ? 0.18f : 0.08f));
                        GuiKit.Text(Corrupt(d.frags[order[i]], order[i] * 7 + i), r.x + 10f, r.y + 26f, 14, Green, 0, false, false);
                    }
                }
                else
                {
                    GuiKit.Wrapped("Enciende las nueve celdas. Cada clic cambia esa celda y las de al lado.", ViewRect.x + 10f, ViewRect.y + 52f, ViewRect.width - 20f, 12, DimG);
                    for (int i = 0; i < 9; i++)
                    {
                        Rect r = TileRect(i);
                        GuiKit.Fill(r, lights[i] ? new Color(Green.r, Green.g, Green.b, r.Contains(GuiKit.Mouse) ? 0.9f : 0.7f) : new Color(0.1f, 0.2f, 0.12f, r.Contains(GuiKit.Mouse) ? 0.9f : 0.7f));
                    }
                }
                return;
            }
            GuiKit.Text(d.title, ViewRect.x + 10f, ViewRect.y + 30f, 17, Green, 0, true, false);
            GuiKit.Wrapped(d.body ?? string.Join("\n", d.frags), ViewRect.x + 10f, ViewRect.y + 70f, ViewRect.width - 20f, 14, Green);
            if (pwMsg != null && now - pwMsgT < 2.5f) GuiKit.Text(pwMsg, ViewRect.center.x, PrintRect.y - 12f, 13, GuiKit.Hex("#e06050"), 1, true, false);
            GuiKit.MinimalButton(PrintRect, printed[d.task] ? "YA IMPRESO" : "IMPRIMIR", 16, PrintRect.Contains(GuiKit.Mouse));
        }

        static void DrawKey(Rect r, string s)
        {
            bool hot = r.Contains(GuiKit.Mouse);
            GuiKit.Fill(r, new Color(Green.r, Green.g, Green.b, hot ? 0.3f : 0.12f));
            GuiKit.Text(s, r.center.x, r.y + r.height * 0.7f, 14, Green, 1, true, false);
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
        public bool DebugOpen(string path)
        {
            Node n = root;
            foreach (string part in path.Split('/'))
            {
                Node next = null;
                if (n.kids != null) foreach (var k in n.kids) if (k.name == part) next = k;
                if (next == null) return false;
                n = next;
            }
            if (n.Folder) { cwd = n; open = null; } else { cwd = n.parent; open = n; pw = ""; SetupPuzzle(n); }
            return true;
        }
        public string DebugOpenText => open != null ? open.text : null;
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
