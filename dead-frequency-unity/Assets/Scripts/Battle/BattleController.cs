// «LA ÚLTIMA EMISIÓN» — pelea aparte, por turnos y con esquiva (prototipo pedido el 28-11-2026, libertad creativa).
// Mikel contra el Locutor, Kila y el Coro sobre el escenario del Estudio A, en directo.
//  · Turno de Mikel: SINTONIZAR (atacar: parar la aguja del dial en la frecuencia del muñeco), ACTUAR (acciones que
//    los calman), OBJETO (lo de la caja de la noche 5) o CALMAR (apagarlo cuando su calma llega al 100 %).
//  · Turno de ellos: la señal de Mikel (el piloto del walkie) esquiva en la pantalla del osciloscopio.
//    Rozar las balas sin tocarlas carga la SEÑAL, que gasta REALIMENTAR.
//  · Final según cómo acabe cada uno: calmados («Silencio en antena»), cortados («Emisión cortada») o mezcla.
// Se dibuja todo con OnGUI (GuiKit, lienzo virtual 1280x720). Escena «Pelea» (StoryBuild.SetupBattle).
// Pruebas: -dfshot <carpeta> -dfpelea → capturas y estado.txt con PASS/FAIL.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class BattleController : MonoBehaviour
    {
        public const string SceneName = "Pelea";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void LaunchFromArgs()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfpelea") >= 0 && SceneManager.GetActiveScene().name != SceneName)
                SceneManager.LoadScene(SceneName);
        }

        // ------------------------------------------------------------------ Datos
        enum St { Intro, Menu, Target, Acts, Items, Tune, Msg, Bubbles, Dodge, End }
        enum FoeState { Active, Calm, Cut }

        class Act { public string name; public Action<Foe> run; public int cost; }

        class Foe
        {
            public string key, name, check;
            public Texture2D tex;
            public float x;
            public int maxHp, hp, atk, freq;
            public float calm;
            public FoeState state;
            public float shake, flash, fall, hpShow;
            public bool lookedAway;
            public int listened;
            public string bubble;
            public string[] angry, soft;
            public Act[] acts;
            public bool Active => state == FoeState.Active;
        }

        class Bullet
        {
            public int kind;          // 0 punto · 1 nota · 2 letra · 3 rayo · 4 lágrima · 5 llama
            public Vector2 p, v;
            public float r = 6f, t, life = 14f;
            public Color c = Color.white;
            public bool grazed, freeze;
            public Foe owner;
            public string ch;
            public float tele, active, w, ang, rad, angVel;
            public bool vertical;
            public bool halt;     // se para durante el «¡QUIETO!» de Kila
            public int idx;
        }

        class Pattern { public Foe foe; public int id; public float t, next, mult = 1f; public int n; }

        const int MaxPilas = 40;
        const float DodgeTime = 20f, PhaseTime = 7f, SoulSpeed = 175f, SoulR = 5f, Graze = 16f;
        static readonly Rect TextBox = new Rect(170f, 372f, 940f, 186f);
        static readonly Rect DodgeBox = new Rect(490f, 368f, 300f, 196f);

        readonly List<Foe> foes = new List<Foe>();
        readonly List<Bullet> bullets = new List<Bullet>();
        readonly List<Pattern> patterns = new List<Pattern>();
        readonly List<(Vector2 p, float t, string s, Color c)> pops = new List<(Vector2, float, string, Color)>();

        St st = St.Intro;
        float stT, time;
        int pilas = MaxPilas;
        float senal;              // 0..100
        int menuSel, targetSel, actSel, itemSel;
        int menuChoice;           // 0 sintonizar · 1 actuar · 2 objeto · 3 calmar
        bool manta;
        float shake, hurtT, invulT;
        Vector2 soul;
        Rect box = DodgeBox;
        bool soulMoved, god;
        bool kilaFreeze;          // «Un, dos, tres...»: moverse ahora duele
        float clock;              // reloj del directo (cabecera)
        float graze;              // destello del medidor al rozar

        static readonly Dictionary<string, string> AttackNames = new Dictionary<string, string>
        {
            { "locutor0", "Ondas de aplausos" }, { "locutor1", "La emisión debe continuar" }, { "locutor2", "El micrófono" }, { "locutor3", "Interferencia" },
            { "mascota0", "Nana" }, { "mascota1", "No mires" }, { "mascota2", "Pasitos" }, { "mascota3", "Un, dos, tres..." },
            { "coro0", "Tres voces" }, { "coro1", "Velas" }, { "coro2", "El fuelle" }, { "coro3", "Tres cabezas" },
        };
        const int PatternsPerFoe = 4;
        float tuneX, tuneSpeed = 640f;
        bool tuneDone;
        string flavor = "";
        int turn;

        // Mensajes con máquina de escribir.
        readonly Queue<string> msgs = new Queue<string>();
        string msg = "";
        float msgT;
        Action afterMsgs;

        (string name, string desc, int count, Action use)[] items;

        Texture2D mikelTex, dot, glow, cone, vignette;
        AudioSource music;
        readonly List<AudioSource> sfx = new List<AudioSource>();

        // ------------------------------------------------------------------ Arranque
        void Awake()
        {
            Flow.Boot();
            Time.timeScale = 1f;
            mikelTex = Resources.Load<Texture2D>("Story/Portraits/mikel");
            dot = MakeDot(32, 0.42f);
            glow = MakeDot(64, 0f);
            cone = MakeCone();
            vignette = MakeVignette();

            foes.Add(MakeLocutor());
            foes.Add(MakeKila());
            foes.Add(MakeCoro());

            items = new (string, string, int, Action)[]
            {
                ("Agua", "Recupera 10 de pilas.", 2, () => Heal(10, "Bebes agua. Sabe a tubería vieja.")),
                ("Conservas", "Recupera 20 de pilas.", 1, () => Heal(20, "Te comes una lata de conservas a toda prisa.")),
                ("Pilas", "Recupera 15 de pilas y carga la SEÑAL.", 2, () => { senal = Mathf.Min(100f, senal + 30f); Heal(15, "Cambias las pilas del walkie. El piloto brilla más fuerte."); }),
                ("Manta", "Este turno recibes la mitad de daño.", 1, () => { manta = true; Say(new[] { "Te echas la manta por encima. No para nada... pero abriga." }, EnemyTurn); }),
            };

            for (int i = 0; i < 6; i++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; sfx.Add(s); }
            music = gameObject.AddComponent<AudioSource>();
            music.clip = BattleMusic.Make();
            music.loop = true;
            music.volume = 0.32f * GameSettings.Music;
            music.Play();

            bool test = Array.IndexOf(Environment.GetCommandLineArgs(), "-dfshot") >= 0;
            if (test) StartCoroutine(SelfTest());
            else Say(new[]
            {
                "El cartel ON AIR se enciende. El Estudio A está lleno de butacas vacías.",
                "En el escenario te esperan los tres. Esta vez no hay puertas.",
            }, () => { foes[0].bubble = "¡Bienvenido al programa, querido oyente!"; StartCoroutine(BubblesThen(1.8f, ToMenu)); });
        }

        Foe MakeLocutor() => new Foe
        {
            key = "locutor", name = "EL LOCUTOR", x = 370f, maxHp = 90, hp = 90, atk = 4, freq = 1030,
            tex = Resources.Load<Texture2D>("Battle/locutor"),
            check = "EL LOCUTOR · ATQ 4 · SEÑAL 90. Presentador de «La Hora Kilohercio». Lleva ocho años buscando público.",
            angry = new[] { "¡Un aplauso para nuestro invitado!", "La emisión debe continuar.", "¿Me escuchas, oyente? ¿¡ME ESCUCHAS!?" },
            soft = new[] { "Qué buen público... qué buen público...", "Nadie me aplaudía desde el 83." },
            acts = new[]
            {
                A("Comprobar", f => Say(new[] { f.check }, ToMenuAfterAct)),
                A("Aplaudir", f => { Calm(f, 34); Say(new[] { "Aplaudes. El Locutor hace una reverencia exagerada.", "«¡Por fin! ¡Un público como Dios manda!»" }, EnemyTurn); }),
                A("Pedir un autógrafo", f => { Calm(f, 22); Say(new[] { "Le tiendes tu libreta. Firma despacio: «R.»", "Se queda mirando la firma mucho rato." }, EnemyTurn); }),
                A("Guardar silencio", f => { Calm(f, 8); Say(new[] { "Te quedas callado. El silencio en antena le pone nervioso.", "«...¿Hola? ¿Sigue ahí la audiencia?»" }, EnemyTurn); }),
                A("REALIMENTAR", f => Repel(f), 50),
            },
        };

        Foe MakeKila() => new Foe
        {
            key = "mascota", name = "KILA", x = 640f, maxHp = 70, hp = 70, atk = 3, freq = 1210,
            tex = Resources.Load<Texture2D>("Battle/mascota"),
            check = "KILA · ATQ 3 · SEÑAL 70. Oso-radio con caja de música. No soporta que la miren. Sus lágrimas solo avanzan si te mueves.",
            angry = new[] { "Tilín, tilín... no me mires.", "Un, dos, tres... ¡kilohercio!", "Si me miras, no puedo..." },
            soft = new[] { "...¿otra vez la nana?", "Ya casi no me acuerdo de la letra." },
            acts = new[]
            {
                A("Comprobar", f => Say(new[] { f.check }, ToMenuAfterAct)),
                A("Apartar la vista", f => { f.lookedAway = true; Calm(f, 25); Say(new[] { "Miras al suelo. Oyes unos pasitos acercarse... y pararse.", "Algo te roza el pelo. Luego, nada." }, EnemyTurn); }),
                A("Darle cuerda", f =>
                {
                    if (f.lookedAway) { Calm(f, 45); Say(new[] { "Sin mirarla, le giras la llave de la espalda.", "Suena una nana. Kila se balancea, muy despacio." }, EnemyTurn); }
                    else { Calm(f, 8); Say(new[] { "Alargas la mano mirándola a los ojos.", "Kila se gira de golpe. No le gusta que la toquen mientras la miras." }, EnemyTurn); }
                }),
                A("Decir un nombre", f => { Calm(f, 15); Say(new[] { "Dices «Irene» en voz muy baja.", "La caja de música se salta una nota. Nada más." }, EnemyTurn); }),
                A("REALIMENTAR", f => Repel(f), 50),
            },
        };

        Foe MakeCoro() => new Foe
        {
            key = "coro", name = "EL CORO", x = 910f, maxHp = 110, hp = 110, atk = 5, freq = 610,
            tex = Resources.Load<Texture2D>("Battle/coro"),
            check = "EL CORO · ATQ 5 · SEÑAL 110. Tres voces bajo una túnica. La grave avisa despacio; la aguda, casi nada.",
            angry = new[] { "Mmmmm... tres voces, un cuerpo...", "Nadie nos mira...", "¡¡AAAAAAH!!" },
            soft = new[] { "...laaa... nos escuchas...", "Casi... completos." },
            acts = new[]
            {
                A("Comprobar", f => Say(new[] { f.check }, ToMenuAfterAct)),
                A("Tararear la sintonía", f => { Calm(f, 30); Say(new[] { "Tarareas la sintonía de la emisora.", "Primero te sigue una voz. Luego dos. Luego tres." }, EnemyTurn); }),
                A("Iluminarlos", f => { Calm(f, 20); Say(new[] { "Les apuntas con la linterna. Los ojos blancos se encienden.", "Dejan de cantar un momento. Les gusta que los miren." }, EnemyTurn); }),
                A("Escuchar", f =>
                {
                    string[] n = { "La voz grave murmura: «seis... uno... dos...»", "La voz media: «ocho... siete... tres...»", "La voz aguda: «uno... cuatro... cero... cuatro...»" };
                    Calm(f, 12);
                    Say(new[] { "Pegas la oreja al walkie.", n[f.listened++ % 3] }, EnemyTurn);
                }),
                A("REALIMENTAR", f => Repel(f), 50),
            },
        };

        static Act A(string n, Action<Foe> run, int cost = 0) => new Act { name = n, run = run, cost = cost };

        // ------------------------------------------------------------------ Bucle
        void Update()
        {
            float dt = Time.deltaTime;
            time += dt; stT += dt; clock += dt;
            graze = Mathf.Max(0f, graze - dt * 2f);
            shake = Mathf.Max(0f, shake - dt * 30f);
            hurtT = Mathf.Max(0f, hurtT - dt);
            invulT = Mathf.Max(0f, invulT - dt);
            foreach (var f in foes)
            {
                f.shake = Mathf.Max(0f, f.shake - dt * 25f);
                f.flash = Mathf.Max(0f, f.flash - dt * 3f);
                f.hpShow = Mathf.Max(0f, f.hpShow - dt);
                if (f.state == FoeState.Cut) f.fall = Mathf.Min(1f, f.fall + dt * 1.2f);
            }
            for (int i = pops.Count - 1; i >= 0; i--) { var q = pops[i]; q.t += dt; q.p.y -= 30f * dt; pops[i] = q; if (q.t > 1.2f) pops.RemoveAt(i); }

            if (Input.GetKeyDown(KeyCode.Escape) && st != St.Dodge) { Flow.GoToMenu(); return; }

            switch (st)
            {
                case St.Msg: UpdateMsg(dt); break;
                case St.Menu: UpdateMenu(); break;
                case St.Target: UpdateTarget(); break;
                case St.Acts: UpdateActs(); break;
                case St.Items: UpdateItems(); break;
                case St.Tune: UpdateTune(dt); break;
                case St.Dodge: UpdateDodge(dt); break;
                case St.End: UpdateEnd(); break;
            }
        }

        static bool Ok => Input.GetKeyDown(KeyCode.Z) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space);
        static bool Back => Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.LeftShift);
        static int Horiz => (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D) ? 1 : 0) - (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A) ? 1 : 0);
        static int Vert => (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S) ? 1 : 0) - (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ? 1 : 0);

        void Go(St s) { st = s; stT = 0f; }

        // ---- Mensajes
        void Say(IEnumerable<string> lines, Action then)
        {
            msgs.Clear();
            foreach (var l in lines) msgs.Enqueue(l);
            afterMsgs = then;
            NextMsg();
            Go(St.Msg);
        }

        void NextMsg() { msg = msgs.Count > 0 ? msgs.Dequeue() : ""; msgT = 0f; }

        void UpdateMsg(float dt)
        {
            msgT += dt;
            int shown = Mathf.Min(msg.Length, Mathf.FloorToInt(msgT * 55f));
            if (shown < msg.Length && Mathf.FloorToInt((msgT - dt) * 55f) / 3 != shown / 3 && msg[Mathf.Max(0, shown - 1)] != ' ') Play("click_" + UnityEngine.Random.Range(0, 5), 0.12f, 1.6f);
            if (!Ok && !Back) return;
            if (shown < msg.Length) { msgT = 99f; return; }
            if (msgs.Count > 0) { NextMsg(); return; }
            var a = afterMsgs; afterMsgs = null; a?.Invoke();
        }

        // ---- Menú principal
        static readonly string[] MenuNames = { "SINTONIZAR", "ACTUAR", "OBJETO", "CALMAR" };

        void ToMenu()
        {
            if (CheckEnd()) return;
            turn++;
            var ready = foes.Find(f => f.Active && f.calm >= 100f);
            string[] amb =
            {
                "El cartel ON AIR parpadea.", "Los altavoces emiten aplausos que nadie da.", "Huele a ozono y a polvo de butaca.",
                "En 1590 solo se oye una respiración.", "La aguja del medidor de audiencia tiembla.", "Una butaca de la primera fila cruje sola.",
            };
            flavor = ready != null ? ready.name + " ya no quiere seguir. Puedes CALMARLO."
                   : pilas <= 12 ? "El piloto del walkie parpadea. Te quedan pocas pilas."
                   : amb[turn % amb.Length];
            Go(St.Menu);
        }

        void ToMenuAfterAct() => ToMenu();

        void UpdateMenu()
        {
            int h = Horiz;
            if (h != 0) { menuSel = (menuSel + h + 4) % 4; Play("toggle_0", 0.35f, 1.2f); }
            if (Ok)
            {
                menuChoice = menuSel; Play("click_1", 0.5f, 1f);
                if (menuChoice == 2) { itemSel = 0; Go(St.Items); }
                else { targetSel = FirstActive(); Go(St.Target); }
            }
        }

        int FirstActive() { for (int i = 0; i < foes.Count; i++) if (foes[i].Active) return i; return 0; }

        void UpdateTarget()
        {
            int v = Vert + Horiz;
            if (v != 0)
            {
                for (int k = 0; k < 3; k++) { targetSel = (targetSel + v + 3) % 3; if (foes[targetSel].Active) break; }
                Play("toggle_1", 0.35f, 1.2f);
            }
            if (Back) { Go(St.Menu); return; }
            if (!Ok) return;
            Foe f = foes[targetSel];
            Play("click_2", 0.5f, 1f);
            if (menuChoice == 0) StartTune();
            else if (menuChoice == 1) { actSel = 0; Go(St.Acts); }
            else if (menuChoice == 3) Spare(f);
        }

        void UpdateActs()
        {
            Foe f = foes[targetSel];
            int v = Vert;
            if (v != 0) { actSel = (actSel + v + f.acts.Length) % f.acts.Length; Play("toggle_0", 0.35f, 1.3f); }
            if (Back) { Go(St.Target); return; }
            if (!Ok) return;
            Act a = f.acts[actSel];
            if (a.cost > senal) { Play("fuse_pop", 0.4f, 1.4f); flavor = "No tienes SEÑAL suficiente (" + a.cost + " %)."; return; }
            senal -= a.cost;
            Play("click_3", 0.5f, 1f);
            a.run(f);
        }

        void UpdateItems()
        {
            int v = Vert;
            if (v != 0) { itemSel = (itemSel + v + items.Length) % items.Length; Play("toggle_0", 0.35f, 1.3f); }
            if (Back) { Go(St.Menu); return; }
            if (!Ok) return;
            var it = items[itemSel];
            if (it.count <= 0) { Play("fuse_pop", 0.4f, 1.4f); return; }
            items[itemSel].count--;
            Play("fuse_on", 0.5f, 1.1f);
            it.use();
        }

        // ---- Acciones
        void Calm(Foe f, float amount)
        {
            f.calm = Mathf.Clamp(f.calm + amount, 0f, 100f);
            pops.Add((new Vector2(f.x, 150f), 0f, (amount >= 0 ? "+" : "") + Mathf.RoundToInt(amount) + " CALMA", new Color(0.55f, 0.9f, 1f)));
            Play("jingle", 0.25f, 1.3f);
        }

        void Heal(int n, string line)
        {
            pilas = Mathf.Min(MaxPilas, pilas + n);
            pops.Add((new Vector2(250f, 600f), 0f, "+" + n, new Color(0.5f, 1f, 0.5f)));
            Say(new[] { line, "Recuperas " + n + " de pilas." }, EnemyTurn);
        }

        void Repel(Foe f)
        {
            int dmg = f.key == "locutor" ? 48 : 32;
            Play("feedback", 0.6f, 1f);
            Hurt(f, dmg);
            Say(new[] { "Le devuelves su propia señal por el walkie. Un acople largo, horrible.",
                f.key == "locutor" ? "El Locutor se tapa los oídos. Es lo que más odia." : f.name + " retrocede, aturdido." },
                () => { if (!CheckEnd()) EnemyTurn(); });
        }

        void Hurt(Foe f, int dmg)
        {
            f.hp = Mathf.Max(0, f.hp - dmg);
            f.shake = 10f; f.flash = 1f; f.hpShow = 2.5f;
            f.calm = Mathf.Max(0f, f.calm - 15f);   // pegarles los enfada
            pops.Add((new Vector2(f.x, 120f), 0f, "-" + dmg, new Color(1f, 0.4f, 0.3f)));
            Play("punch_" + UnityEngine.Random.Range(0, 5), 0.6f, 1f);
            if (f.hp <= 0) { f.state = FoeState.Cut; Play("powerdown", 0.6f, 1f); }
        }

        void Spare(Foe f)
        {
            if (f.calm < 100f)
            {
                Say(new[] { "Le pides a " + Article(f) + " que pare.", "Todavía no te escucha. (Calma: " + Mathf.RoundToInt(f.calm) + " %)" }, EnemyTurn);
                return;
            }
            f.state = FoeState.Calm;
            Play("chime", 0.5f, 0.9f);
            string line = f.key == "locutor" ? "El Locutor baja el micrófono. «Fin de la emisión.» Se sienta en la primera fila."
                        : f.key == "mascota" ? "Kila se sienta en el borde del escenario, con la llave girando sola."
                        : "Las tres voces se apagan a la vez. El Coro se queda quieto, por fin completo.";
            Say(new[] { line }, () => { if (!CheckEnd()) EnemyTurn(); });
        }

        static string Article(Foe f) => f.key == "mascota" ? "Kila" : f.key == "locutor" ? "el Locutor" : "el Coro";

        // ---- Sintonizar (ataque)
        void StartTune() { tuneX = 0f; tuneDone = false; Go(St.Tune); }

        static float FreqX(float k) => TextBox.x + 60f + (k - 530f) / (1610f - 530f) * (TextBox.width - 120f);

        void UpdateTune(float dt)
        {
            if (tuneDone) return;
            Foe f = foes[targetSel];
            tuneX += tuneSpeed * dt;
            float left = TextBox.x + 60f, right = TextBox.xMax - 60f;
            float nx = left + tuneX;
            if (nx > right) { tuneDone = true; Say(new[] { "La aguja se pasa de largo. Solo estática." }, EnemyTurn); return; }
            if (!Ok) return;
            tuneDone = true;
            float d = Mathf.Abs(nx - FreqX(f.freq));
            if (d > 46f) { Play("glitch_0", 0.4f, 1f); Say(new[] { "Fallas la frecuencia. Solo estática." }, EnemyTurn); return; }
            float acc = 1f - d / 46f;
            bool perfect = d < 7f;
            int dmg = Mathf.RoundToInt((10f + 20f * acc) * (perfect ? 1.5f : 1f));
            Hurt(f, dmg);
            Say(new[] { (perfect ? "¡SINTONÍA PERFECTA! " : "") + "La interferencia sacude a " + Article(f) + "." },
                () => { if (!CheckEnd()) EnemyTurn(); });
        }

        // ------------------------------------------------------------------ Turno de ellos
        void EnemyTurn()
        {
            if (CheckEnd()) return;
            foreach (var f in foes) if (f.Active) f.bubble = (f.calm >= 50f ? f.soft : f.angry)[UnityEngine.Random.Range(0, (f.calm >= 50f ? f.soft : f.angry).Length)];
            StartCoroutine(BubblesThen(1.6f, () => StartDodge(null)));
        }

        IEnumerator BubblesThen(float secs, Action then)
        {
            Go(St.Bubbles);
            yield return new WaitForSeconds(secs);
            foreach (var f in foes) f.bubble = null;
            then();
        }

        /// <summary>forced = (enemigo, patrón) para las pruebas; null = al azar entre los que siguen activos.</summary>
        void StartDodge(List<(int foe, int pat)> forced)
        {
            bullets.Clear(); patterns.Clear();
            var active = foes.FindAll(f => f.Active);
            if (forced != null) foreach (var (fi, pi) in forced) patterns.Add(new Pattern { foe = foes[fi], id = pi });
            else
            {
                for (int i = active.Count - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (active[i], active[j]) = (active[j], active[i]); }
                int n = Mathf.Min(2, active.Count);
                for (int i = 0; i < n; i++) patterns.Add(new Pattern { foe = active[i], id = UnityEngine.Random.Range(0, PatternsPerFoe) });
            }
            float together = patterns.Count > 1 ? 1.35f : 0.85f;
            foreach (var p in patterns) p.mult = together * (1f + p.foe.calm / 100f * 0.9f);
            box = DodgeBox;
            soul = box.center;
            invulT = 0f;
            dodgePhase = 0;
            Go(St.Dodge);
        }

        void UpdateDodge(float dt)
        {
            // Mover la señal de Mikel.
            Vector2 mv = Vector2.zero;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) mv.x -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) mv.x += 1f;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) mv.y -= 1f;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) mv.y += 1f;
            if (testMove != Vector2.zero) mv = testMove;
            float sp = SoulSpeed * (Input.GetKey(KeyCode.X) ? 0.5f : 1f);
            Vector2 before = soul;
            soul += mv.normalized * sp * dt;
            soul.x = Mathf.Clamp(soul.x, box.xMin + 8f, box.xMax - 8f);
            soul.y = Mathf.Clamp(soul.y, box.yMin + 8f, box.yMax - 8f);
            soulMoved = mv != Vector2.zero && (soul - before).sqrMagnitude > 0.01f;

            kilaFreeze = false;
            // Ataques largos: cada PhaseTime s cada muñeco cambia a otro de sus ataques, un poco más rápido.
            int phase = Mathf.FloorToInt(stT / PhaseTime);
            if (phase != dodgePhase && stT < DodgeTime) { dodgePhase = phase; NextPhase(); }
            if (stT < DodgeTime) foreach (var p in patterns) { p.t += dt; TickPattern(p, dt); RunPattern(p, dt); }
            else box = Rect.MinMaxRect(Mathf.MoveTowards(box.xMin, DodgeBox.xMin, 200f * dt), DodgeBox.yMin, Mathf.MoveTowards(box.xMax, DodgeBox.xMax, 200f * dt), DodgeBox.yMax);

            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                Bullet b = bullets[i];
                b.t += dt;
                bool moves = (!b.freeze || soulMoved) && !(b.halt && kilaFreeze);
                if (b.kind == 5)
                {
                    b.rad -= 62f * dt; b.ang += b.angVel * dt;
                    b.p = b.v + new Vector2(Mathf.Cos(b.ang), Mathf.Sin(b.ang)) * b.rad;   // v = centro del anillo
                    if (b.rad < 4f) b.life = 0f;
                }
                else if (b.kind == 3 || b.kind == 7 || b.kind == 8)
                {
                    if (b.t > b.tele + b.active) b.life = 0f;
                }
                else if (b.kind == 6) { }   // cadena del micrófono: la coloca TickPattern
                else if (moves)
                {
                    b.p += b.v * dt;
                    if (b.kind == 1) b.p.x += Mathf.Sin(b.t * 4f + b.ang) * 26f * dt;
                }
                if (b.t > b.life || !box.Overlaps(new Rect(b.p.x - 60f, b.p.y - 60f, 120f, 120f)) && (b.kind < 3 || b.kind == 4) && b.t > 0.5f) { bullets.RemoveAt(i); continue; }
                Collide(b);
            }

            if (stT >= DodgeTime + 0.6f || (stT >= DodgeTime && bullets.Count == 0))
            {
                bullets.Clear();
                manta = false;
                if (pilas <= 0) { Lose(); return; }
                ToMenu();
            }
        }

        void Collide(Bullet b)
        {
            if (b.kind == 3)
            {
                if (b.t < b.tele) return;
                Rect r = b.vertical ? new Rect(b.p.x - b.w / 2, box.yMin, b.w, box.height) : new Rect(box.xMin, b.p.y - b.w / 2, box.width, b.w);
                Rect hit = new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f);
                if (hit.Contains(soul)) Hit(b);
                else if (!b.grazed && new Rect(r.x - Graze, r.y - Graze, r.width + Graze * 2, r.height + Graze * 2).Contains(soul)) GrazeIt(b);
                return;
            }
            if (b.kind == 7)
            {
                if (b.t < b.tele) return;
                Rect cell = new Rect(b.p.x - b.w / 2f + 2f, b.p.y - b.w / 2f + 2f, b.w - 4f, b.w - 4f);
                if (cell.Contains(soul)) Hit(b);
                else if (!b.grazed && new Rect(cell.x - Graze, cell.y - Graze, cell.width + Graze * 2, cell.height + Graze * 2).Contains(soul)) GrazeIt(b);
                return;
            }
            if (b.kind == 8 && b.t < b.tele) return;
            float d = (b.p - soul).magnitude;
            if (d < b.r + SoulR) Hit(b);
            else if (!b.grazed && d < b.r + SoulR + Graze) GrazeIt(b);
        }

        void GrazeIt(Bullet b)
        {
            b.grazed = true;
            senal = Mathf.Min(100f, senal + 3f);
            graze = 1f;
            pops.Add((soul + new Vector2(0f, -14f), 0.6f, "+", Phosphor));
            Play("click_4", 0.15f, 2f);
        }

        void Hit(Bullet b)
        {
            if (invulT > 0f || god) return;
            int dmg = Mathf.Max(1, Mathf.RoundToInt(b.owner.atk * (manta ? 0.5f : 1f)));
            pilas = Mathf.Max(0, pilas - dmg);
            invulT = 1f; hurtT = 0.3f; shake = 8f;
            Play("bang_" + UnityEngine.Random.Range(0, 3), 0.45f, 1.3f);
            if (pilas <= 0) { bullets.Clear(); Lose(); }
        }

        Bullet Add(Pattern p, int kind, Vector2 pos, Vector2 vel, float r, Color c)
        {
            var b = new Bullet { kind = kind, p = pos, v = vel, r = r, c = c, owner = p.foe };
            bullets.Add(b);
            return b;
        }

        // ---- Patrones (dos por animatrónico)
        void RunPattern(Pattern p, float dt)
        {
            if (p.t < p.next) return;
            Rect bx = box;
            switch (p.foe.key + p.id)
            {
                case "locutor0":   // Ondas de aplausos: columnas que avanzan con un hueco que ondula
                {
                    p.next = p.t + 0.62f * p.mult;
                    float gapY = bx.center.y + Mathf.Sin(p.t * 1.6f) * (bx.height / 2f - 42f);
                    for (float y = bx.yMin + 6f; y < bx.yMax; y += 17f)
                        if (Mathf.Abs(y - gapY) > 34f) Add(p, 0, new Vector2(bx.xMax + 8f, y), new Vector2(-150f, 0f), 5f, new Color(1f, 0.85f, 0.55f));
                    break;
                }
                case "locutor1":   // «LA EMISIÓN DEBE CONTINUAR», letra a letra
                {
                    const string phrase = "LAEMISIONDEBECONTINUAR";
                    p.next = p.t + 0.24f * p.mult;
                    float x = bx.xMin + 14f + (p.n * 53f % (bx.width - 28f));
                    var b = Add(p, 2, new Vector2(x, bx.yMin - 10f), new Vector2(UnityEngine.Random.Range(-15f, 15f), UnityEngine.Random.Range(120f, 165f)), 8f, new Color(1f, 0.3f, 0.25f));
                    b.ch = phrase[p.n % phrase.Length].ToString();
                    p.n++;
                    break;
                }
                case "mascota0":   // Caja de música: notas que caen al ritmo de una nana
                {
                    int[] melody = { 0, 2, 4, 2, 5, 4, 2, 0, 1, 3, 5, 6, 5, 3, 1, 3 };
                    p.next = p.t + 0.3f * p.mult;
                    float lane = (bx.width - 40f) / 6f;
                    var b = Add(p, 1, new Vector2(bx.xMin + 20f + melody[p.n % melody.Length] * lane, bx.yMin - 8f), new Vector2(0f, 128f), 6f, new Color(1f, 0.92f, 0.75f));
                    b.ang = p.n;
                    p.n++;
                    break;
                }
                case "mascota1":   // «No mires»: dos ojos lloran; las lágrimas solo avanzan si te mueves
                {
                    p.next = p.t + 0.42f * p.mult;
                    Vector2 eye = new Vector2(p.n % 2 == 0 ? bx.xMin + bx.width * 0.28f : bx.xMin + bx.width * 0.72f, bx.yMin + 18f);
                    Vector2 dir = (soul - eye).normalized;
                    var b = Add(p, 4, eye, dir * 165f, 5f, new Color(0.7f, 0.85f, 1f));
                    b.freeze = true; b.life = 30f;
                    p.n++;
                    break;
                }
                case "coro0":   // Tres voces: rayos avisados (grave ancho y lento, agudo fino y rápido)
                {
                    int voice = p.n % 3;
                    float[] w = { 46f, 28f, 13f }, tele = { 1.0f, 0.75f, 0.5f };
                    p.next = p.t + (0.55f + tele[voice] * 0.6f) * p.mult;
                    var b = Add(p, 3, soul, Vector2.zero, 0f, voice == 0 ? new Color(0.9f, 0.3f, 0.25f) : voice == 1 ? new Color(1f, 0.6f, 0.3f) : new Color(1f, 0.95f, 0.8f));
                    b.vertical = p.n % 2 == 0; b.w = w[voice]; b.tele = tele[voice]; b.active = 0.32f; b.life = 5f;
                    Play("chime", 0.18f, voice == 0 ? 0.6f : voice == 1 ? 0.9f : 1.35f);
                    p.n++;
                    break;
                }
                case "locutor2":   // El micrófono: péndulo con cable (lo mueve TickPattern); aquí solo lo cuelga
                {
                    p.next = 999f;
                    for (int k = 0; k <= 8; k++)
                    {
                        var b = Add(p, 6, bx.center, Vector2.zero, k == 8 ? 13f : 4f, k == 8 ? new Color(0.75f, 0.75f, 0.8f) : new Color(0.25f, 0.25f, 0.28f));
                        b.idx = k; b.life = DodgeTime + 1f;
                    }
                    break;
                }
                case "locutor3":   // Interferencia: medio tablero de estática se avisa y luego quema
                {
                    p.next = p.t + 1.05f * p.mult;
                    const float cs = 50f;
                    int cols = Mathf.CeilToInt(bx.width / cs), rows = Mathf.CeilToInt(bx.height / cs);
                    for (int cx = 0; cx < cols; cx++)
                        for (int cy = 0; cy < rows; cy++)
                        {
                            if ((cx + cy + p.n) % 2 != 0) continue;
                            var b = Add(p, 7, new Vector2(bx.xMin + cs * (cx + 0.5f), bx.yMin + cs * (cy + 0.5f)), Vector2.zero, 0f, new Color(0.85f, 0.85f, 0.9f));
                            b.w = cs; b.tele = 0.65f; b.active = 0.35f; b.life = 2f;
                        }
                    Play("glitch_" + UnityEngine.Random.Range(0, 4), 0.15f, 1.2f);
                    p.n++;
                    break;
                }
                case "mascota2":   // Pasitos: huellas que se acercan desde un borde, paso a paso
                {
                    p.next = p.t + 0.3f * p.mult;
                    if (p.n % 7 == 0)
                    {
                        int side = UnityEngine.Random.Range(0, 4);
                        p.foe.bubble = null;
                        trailFrom = side == 0 ? new Vector2(bx.xMin + 6f, UnityEngine.Random.Range(bx.yMin, bx.yMax))
                                  : side == 1 ? new Vector2(bx.xMax - 6f, UnityEngine.Random.Range(bx.yMin, bx.yMax))
                                  : side == 2 ? new Vector2(UnityEngine.Random.Range(bx.xMin, bx.xMax), bx.yMin + 6f)
                                  : new Vector2(UnityEngine.Random.Range(bx.xMin, bx.xMax), bx.yMax - 6f);
                        trailDir = (soul - trailFrom).normalized;
                    }
                    int step = p.n % 7;
                    Vector2 side2 = new Vector2(-trailDir.y, trailDir.x) * (step % 2 == 0 ? 9f : -9f);
                    var paw = Add(p, 8, trailFrom + trailDir * (step * 34f) + side2, Vector2.zero, 8f, new Color(0.95f, 0.75f, 0.45f));
                    paw.tele = 0.12f; paw.active = 1.1f; paw.life = 2f; paw.ang = Mathf.Atan2(trailDir.y, trailDir.x);
                    Play("knock_" + (p.n % 2), 0.08f, 2.2f);
                    p.n++;
                    break;
                }
                case "mascota3":   // Un, dos, tres...: borra que va a la deriva; en «¡QUIETO!» todo se para y moverse duele
                {
                    p.next = p.t + 0.16f * p.mult;
                    if (kilaFreeze) break;
                    Vector2 from = new Vector2(UnityEngine.Random.value < 0.5f ? bx.xMin - 6f : bx.xMax + 6f, UnityEngine.Random.Range(bx.yMin, bx.yMax));
                    Vector2 to = new Vector2(UnityEngine.Random.Range(bx.xMin + 40f, bx.xMax - 40f), UnityEngine.Random.Range(bx.yMin + 30f, bx.yMax - 30f));
                    var b = Add(p, 0, from, (to - from).normalized * 70f, 6f, new Color(1f, 0.95f, 0.85f));
                    b.halt = true; b.life = 8f;
                    break;
                }
                case "coro2":   // El fuelle: la pantalla respira (la encoge TickPattern) y entran soplos laterales
                {
                    p.next = p.t + 0.42f * p.mult;
                    bool left = p.n % 2 == 0;
                    float y = UnityEngine.Random.Range(bx.yMin + 10f, bx.yMax - 10f);
                    Add(p, 0, new Vector2(left ? bx.xMin - 6f : bx.xMax + 6f, y), new Vector2(left ? 120f : -120f, 0f), 6f, new Color(0.85f, 0.25f, 0.25f));
                    p.n++;
                    break;
                }
                case "coro3":   // Tres cabezas: disparan por turnos, grave (gorda y lenta), media (abanico), aguda (ráfaga)
                {
                    int head = p.n % 3;
                    p.next = p.t + 0.62f * p.mult;
                    Vector2 from = HeadPos(head);
                    Vector2 dir = (soul - from).normalized;
                    if (head == 0) Add(p, 0, from, dir * 105f, 12f, new Color(0.9f, 0.3f, 0.25f));
                    else if (head == 1) for (int k = -1; k <= 1; k++) Add(p, 0, from, Rot(dir, k * 0.3f) * 150f, 7f, new Color(1f, 0.6f, 0.3f));
                    else for (int k = 0; k < 4; k++) Add(p, 0, from - dir * k * 14f, dir * 230f, 4f, new Color(1f, 0.95f, 0.85f));
                    Play("chime", 0.14f, head == 0 ? 0.6f : head == 1 ? 0.9f : 1.35f);
                    p.n++;
                    break;
                }
                case "coro1":   // Velas: un anillo de llamas que se cierra girando, con un hueco
                {
                    p.next = p.t + 1.7f * p.mult;
                    int count = 12, gap = UnityEngine.Random.Range(0, count);
                    float spin = (p.n % 2 == 0 ? 1f : -1f) * 0.55f;
                    for (int i = 0; i < count; i++)
                    {
                        if (i == gap || i == (gap + 1) % count) continue;
                        var b = Add(p, 5, soul, soul, 6f, new Color(1f, 0.75f, 0.3f));
                        b.ang = i * Mathf.PI * 2f / count; b.rad = 150f; b.angVel = spin; b.life = 4f;
                    }
                    p.n++;
                    break;
                }
            }
        }

        Vector2 trailFrom, trailDir;
        int dodgePhase;

        void NextPhase()
        {
            if (dodgePhase == 0) return;
            bullets.RemoveAll(b => b.kind == 6 || b.kind == 7);   // el micrófono y la estática no se quedan colgados
            box = DodgeBox;
            foreach (var p in patterns)
            {
                p.id = (p.id + 1 + UnityEngine.Random.Range(0, PatternsPerFoe - 1)) % PatternsPerFoe;
                p.t = 0f; p.next = 0.6f; p.n = 0;
                p.mult *= 0.88f;
            }
            Play("glitch_" + UnityEngine.Random.Range(0, 4), 0.3f, 0.8f);
        }

        Vector2 HeadPos(int i) => new Vector2(box.xMin + box.width * (0.25f + 0.25f * i), box.yMin + 18f);
        static Vector2 Rot(Vector2 v, float a) => new Vector2(v.x * Mathf.Cos(a) - v.y * Mathf.Sin(a), v.x * Mathf.Sin(a) + v.y * Mathf.Cos(a));

        /// <summary>Lo que se mueve cada fotograma (no por oleadas): el péndulo, la respiración del fuelle y el «¡QUIETO!».</summary>
        void TickPattern(Pattern p, float dt)
        {
            switch (p.foe.key + p.id)
            {
                case "locutor2":
                {
                    Vector2 pivot = new Vector2(box.center.x, box.yMin - 70f);
                    float a = Mathf.Sin(p.t * 1.9f) * 0.72f;
                    float len = box.height + 40f;
                    foreach (var b in bullets)
                        if (b.kind == 6) b.p = pivot + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (len * (0.35f + 0.65f * b.idx / 8f));
                    break;
                }
                case "mascota3":
                {
                    float c = p.t % 2.6f;
                    kilaFreeze = c > 1.75f;
                    if (kilaFreeze && soulMoved && invulT <= 0f) { var dummy = new Bullet { owner = p.foe }; Hit(dummy); }
                    break;
                }
                case "coro2":
                {
                    float k = 0.5f + 0.5f * Mathf.Cos(p.t * 1.5f);          // 1 abierto · 0 cerrado
                    float w = DodgeBox.width * Mathf.Lerp(0.42f, 1f, k);
                    box = new Rect(DodgeBox.center.x - w / 2f, DodgeBox.y, w, DodgeBox.height);
                    soul.x = Mathf.Clamp(soul.x, box.xMin + 8f, box.xMax - 8f);
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ Final
        bool CheckEnd()
        {
            if (st == St.End) return true;
            if (foes.Exists(f => f.Active)) return false;
            int calmed = foes.FindAll(f => f.state == FoeState.Calm).Count;
            Play("sting", 0.5f, 1f);
            endTitle = calmed == 3 ? "SILENCIO EN ANTENA" : calmed == 0 ? "EMISIÓN CORTADA" : "INTERFERENCIA";
            endText = calmed == 3
                ? "Los tres se sientan en la primera fila. Por primera vez desde el 83, nadie aplaude.\nEl cartel ON AIR se apaga solo. En 1590, alguien suspira de alivio... o de pena."
                : calmed == 0
                ? "El escenario se queda en silencio. Tres muñecos tirados, sin señal.\nA las doce menos dos, el transmisor vuelve a encenderse solo. En 1590, alguien se ríe muy bajito."
                : "Unos callan y otros duermen. La emisión se corta a medias.\nEn el dial queda una estática que suena casi a aplausos.";
            music.Stop();
            Go(St.End);
            return true;
        }

        string endTitle = "", endText = "", loseKey = "locutor";

        void Lose()
        {
            if (st == St.End) return;
            Play("scream", 0.5f, 1f);
            music.Stop();
            endTitle = "SIN PILAS";
            // 04-12 (pantalla de muerte): el que más fuerte sigue (menos calmado) es quien te atrapa
            var killer = foes.Find(f => f.Active);
            foreach (var f in foes) if (f.Active && killer != null && f.calm < killer.calm) killer = f;
            loseKey = killer != null ? killer.key : "locutor";
            endText = "El piloto del walkie se apaga. En la oscuridad, alguien te pone un micrófono delante.\n«La emisión debe continuar.»";
            Go(St.End);
        }

        void UpdateEnd()
        {
            if (stT < 1.5f) return;
            if (Ok) SceneManager.LoadScene(SceneName);
            else if (Back) Flow.GoToMenu();
        }

        // ------------------------------------------------------------------ Dibujo
        void OnGUI()
        {
            GuiKit.BeginVirtual();
            Vector2 sh = shake > 0f ? UnityEngine.Random.insideUnitCircle * shake : Vector2.zero;
            GUI.matrix *= Matrix4x4.Translate(new Vector3(sh.x, sh.y, 0f));

            DrawStage();
            DrawHeader();
            foreach (var f in foes) DrawFoe(f);
            DrawParty();

            switch (st)
            {
                case St.Intro: break;
                case St.Msg: DrawTextBox(msg.Substring(0, Mathf.Min(msg.Length, Mathf.FloorToInt(msgT * 55f)))); break;
                case St.Menu: DrawTextBox(flavor); break;
                case St.Target: DrawTargets(); break;
                case St.Acts: DrawActs(); break;
                case St.Items: DrawItems(); break;
                case St.Tune: DrawTune(); break;
                case St.Bubbles: DrawTextBox(""); break;
                case St.Dodge: DrawDodge(); break;
            }
            foreach (var f in foes) if (!string.IsNullOrEmpty(f.bubble)) DrawBubble(f);
            foreach (var q in pops)
                GuiKit.Text(q.s, q.p.x, q.p.y, 22, q.c, 1, true, true, Mathf.Clamp01(1.3f - q.t));

            // Viñeta, líneas de vídeo viejo y destello de daño.
            GUI.DrawTexture(new Rect(0, 0, GuiKit.W, GuiKit.H), vignette);
            for (float y = 0; y < GuiKit.H; y += 3f) GuiKit.Fill(new Rect(0, y, GuiKit.W, 1f), new Color(0f, 0f, 0f, 0.09f));
            if (hurtT > 0f) GuiKit.Fill(new Rect(0, 0, GuiKit.W, GuiKit.H), new Color(0.8f, 0f, 0f, hurtT * 0.5f));
            if (st == St.End) DrawEnd();
            GUI.matrix = Matrix4x4.identity;
        }

        static readonly Color Ink = new Color(0.94f, 0.97f, 0.92f);
        static readonly Color Phosphor = new Color(0.45f, 1f, 0.55f);

        void DrawStage()
        {
            GuiKit.Fill(new Rect(0, 0, GuiKit.W, GuiKit.H), new Color(0.03f, 0.025f, 0.035f));
            // Pared del fondo con franjas de papel pintado.
            for (int i = 0; i < 40; i++) GuiKit.Fill(new Rect(i * 32f, 0, 16f, 340f), new Color(0.09f, 0.04f, 0.05f, 0.6f));
            // Focos sobre cada muñeco.
            foreach (var f in foes)
            {
                float a = !f.Active ? 0.08f : st == St.Dodge && patterns.Exists(q => q.foe == f) ? 0.42f : 0.22f;
                GUI.DrawTexture(new Rect(f.x - 150f, 0f, 300f, 350f), cone, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.85f, 0.6f, a), 0, 0);
            }
            // Escenario (tablones) y borde.
            GuiKit.Fill(new Rect(0, 318f, GuiKit.W, 34f), new Color(0.22f, 0.13f, 0.08f));
            for (float x = 0; x < GuiKit.W; x += 64f) GuiKit.Fill(new Rect(x, 318f, 2f, 34f), new Color(0.1f, 0.06f, 0.04f));
            GuiKit.Fill(new Rect(0, 350f, GuiKit.W, 4f), new Color(0.05f, 0.03f, 0.02f));
            // Telones.
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < 6; i++)
                {
                    float x = side == 0 ? i * 22f : GuiKit.W - (i + 1) * 22f;
                    float hgt = 352f - i * 6f;
                    GuiKit.Fill(new Rect(x, 0, 22f, hgt), i % 2 == 0 ? new Color(0.42f, 0.04f, 0.06f) : new Color(0.3f, 0.02f, 0.04f));
                }
            for (int i = 0; i < 40; i++) GuiKit.Fill(new Rect(i * 32f, 0, 32f, 26f + (i % 2) * 6f), i % 2 == 0 ? new Color(0.42f, 0.04f, 0.06f) : new Color(0.32f, 0.03f, 0.05f));
            // Cartel ON AIR.
            bool on = st != St.End && GuiKit.Blink(time, 1.1f);
            Rect sign = new Rect(580f, 30f, 120f, 30f);
            GuiKit.Fill(sign, on ? new Color(0.75f, 0.06f, 0.05f) : new Color(0.25f, 0.04f, 0.04f));
            if (on) GUI.DrawTexture(new Rect(sign.x - 40, sign.y - 30, sign.width + 80, sign.height + 60), glow, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.2f, 0.1f, 0.35f), 0, 0);
            GuiKit.Stroke(sign, new Color(0.1f, 0.02f, 0.02f), 3f);
            GuiKit.Text("ON AIR", sign.center.x, sign.yMax - 7f, 19, on ? Color.white : new Color(0.6f, 0.4f, 0.4f), 1, true);
        }

        void DrawFoe(Foe f)
        {
            if (f.tex == null) return;
            float scale = 2.4f;
            float w = f.tex.width * scale, h = f.tex.height * scale;
            float bob = f.Active ? Mathf.Sin(time * 2f + f.x) * 3f : 0f;
            float sx = f.shake > 0f ? UnityEngine.Random.Range(-f.shake, f.shake) : 0f;
            Rect r = new Rect(f.x - w / 2f + sx, 336f - h + bob, w, h);
            Color tint = f.state == FoeState.Calm ? new Color(0.55f, 0.65f, 0.85f, 0.85f) : Color.white;
            if (f.state == FoeState.Cut)
            {
                tint = new Color(0.4f, 0.4f, 0.4f, 1f - f.fall * 0.5f);
                Matrix4x4 m = GUI.matrix;
                GUIUtility.RotateAroundPivot(f.fall * 78f * (f.x < 640f ? -1f : 1f), new Vector2(f.x, 336f));
                GUI.DrawTexture(r, f.tex, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
                GUI.matrix = m;
            }
            else GUI.DrawTexture(r, f.tex, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
            if (f.flash > 0f) GUI.DrawTexture(r, f.tex, ScaleMode.StretchToFill, true, 0, new Color(1f, 1f, 1f, f.flash * 0.7f), 0, 0);

            // Placa: nombre, calma (y señal al recibir daño).
            Rect card = new Rect(f.x - 84f, 326f, 168f, 38f);
            bool ready = f.Active && f.calm >= 100f;
            bool targeted = (st == St.Target || st == St.Acts || st == St.Tune) && foes[targetSel] == f;
            GuiKit.Fill(card, new Color(0.02f, 0.02f, 0.03f, 0.9f));
            GuiKit.Stroke(card, targeted ? new Color(1f, 0.85f, 0.35f) : ready ? new Color(1f, 0.9f, 0.3f, GuiKit.Blink(time, 2f) ? 1f : 0.4f) : new Color(0.3f, 0.35f, 0.32f), 2f);
            if (f.state == FoeState.Cut) { GuiKit.Text(f.name, card.center.x, card.y + 17f, 13, new Color(0.55f, 0.55f, 0.55f), 1, true); GuiKit.Text("SIN SEÑAL", card.center.x, card.y + 33f, 12, new Color(0.9f, 0.35f, 0.3f), 1, true); }
            else if (f.state == FoeState.Calm) { GuiKit.Text(f.name, card.center.x, card.y + 17f, 13, new Color(0.6f, 0.8f, 1f), 1, true); GuiKit.Text("EN SILENCIO", card.center.x, card.y + 33f, 12, new Color(0.6f, 0.8f, 1f), 1, true); }
            else
            {
                GuiKit.Text(f.name, card.x + 8f, card.y + 16f, 12, Ink, 0, true);
                GuiKit.Text(f.freq + " kHz", card.xMax - 8f, card.y + 16f, 11, new Color(0.5f, 0.75f, 0.55f), 2);
                Rect cb = new Rect(card.x + 8f, card.y + 23f, card.width - 16f, 8f);
                GuiKit.Fill(cb, new Color(0.08f, 0.1f, 0.14f));
                GuiKit.Fill(new Rect(cb.x, cb.y, cb.width * f.calm / 100f, cb.height), ready ? new Color(1f, 0.9f, 0.3f) : new Color(0.45f, 0.8f, 1f));
                for (int i = 1; i < 4; i++) GuiKit.Fill(new Rect(cb.x + cb.width * i / 4f, cb.y, 1f, cb.height), new Color(0f, 0f, 0f, 0.6f));
                if (ready) GuiKit.Text("¡CALMAR!", card.center.x, card.y - 4f, 13, new Color(1f, 0.9f, 0.3f), 1, true);
            }
            if (f.hpShow > 0f || f.hp < f.maxHp && f.Active && (st == St.Target || st == St.Tune))
            {
                Rect hb = new Rect(f.x - 60f, 82f, 120f, 9f);
                GuiKit.Fill(new Rect(hb.x - 2f, hb.y - 2f, hb.width + 4f, hb.height + 4f), new Color(0f, 0f, 0f, 0.8f));
                GuiKit.Fill(hb, new Color(0.25f, 0.05f, 0.05f));
                GuiKit.Fill(new Rect(hb.x, hb.y, hb.width * f.hp / f.maxHp, hb.height), new Color(1f, 0.8f, 0.2f));
                GuiKit.Text("SEÑAL " + f.hp + "/" + f.maxHp, f.x, hb.y - 3f, 11, Ink, 1, true);
            }
        }

        void DrawBubble(Foe f)
        {
            float w = Mathf.Min(260f, GuiKit.TextWidth(f.bubble, 16) + 24f);
            float h = GuiKit.WrappedHeight(f.bubble, w - 20f, 16) + 18f;
            float x = Mathf.Clamp(f.x - w / 2f, 20f, GuiKit.W - w - 20f);
            Rect r = new Rect(x, 64f, w, h);
            GuiKit.Fill(r, new Color(0.96f, 0.95f, 0.9f));
            GuiKit.Stroke(r, Color.black, 2f);
            GuiKit.Fill(new Rect(f.x - 6f, r.yMax, 12f, 10f), new Color(0.96f, 0.95f, 0.9f));
            GuiKit.Wrapped(f.bubble, r.x + 10f, r.y + 24f, w - 20f, 16, new Color(0.08f, 0.05f, 0.06f), 1f, 0);
        }

        void DrawHeader()
        {
            // «EN DIRECTO» con su reloj, y el turno.
            int secs = Mathf.FloorToInt(clock);
            Rect tag = new Rect(150f, 34f, 210f, 26f);
            GuiKit.Fill(tag, new Color(0f, 0f, 0f, 0.75f));
            if (GuiKit.Blink(time, 1f)) GUI.DrawTexture(new Rect(tag.x + 8f, tag.y + 7f, 12f, 12f), dot, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.15f, 0.1f), 0, 0);
            GuiKit.Text("EN DIRECTO  " + (secs / 3600).ToString("00") + ":" + (secs / 60 % 60).ToString("00") + ":" + (secs % 60).ToString("00"), tag.x + 28f, tag.y + 19f, 15, Ink, 0, true);
            Rect tn = new Rect(GuiKit.W - 300f, 34f, 150f, 26f);
            GuiKit.Fill(tn, new Color(0f, 0f, 0f, 0.75f));
            GuiKit.Text("TURNO " + Mathf.Max(1, turn), tn.center.x, tn.y + 19f, 15, Ink, 1, true);
        }

        void DrawParty()
        {
            Rect panel = new Rect(0, 578f, GuiKit.W, 142f);
            GuiKit.Fill(panel, new Color(0.015f, 0.025f, 0.02f, 0.97f));
            GuiKit.Fill(new Rect(0, 578f, GuiKit.W, 2f), new Color(0.3f, 0.6f, 0.38f));
            GuiKit.Fill(new Rect(0, 582f, GuiKit.W, 1f), new Color(0.3f, 0.6f, 0.38f, 0.3f));

            // Tarjeta de Mikel: retrato, nombre y pilas (batería por celdas).
            Rect cardM = new Rect(64f, 590f, 470f, 120f);
            GuiKit.Fill(cardM, new Color(0.04f, 0.06f, 0.05f));
            GuiKit.Stroke(cardM, hurtT > 0f ? new Color(1f, 0.3f, 0.2f) : new Color(0.25f, 0.45f, 0.3f), 2f);
            Rect port = new Rect(cardM.x + 8f, cardM.y + 8f, 104f, 104f);
            if (mikelTex != null) GUI.DrawTexture(port, mikelTex, ScaleMode.ScaleAndCrop, true, 0, hurtT > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white, 0, 0);
            GuiKit.Stroke(port, new Color(0.25f, 0.45f, 0.3f), 2f);
            GuiKit.Text("MIKEL", port.xMax + 14f, cardM.y + 30f, 24, Ink, 0, true);
            GuiKit.Text("vigilante nocturno", port.xMax + 108f, cardM.y + 28f, 13, new Color(0.5f, 0.65f, 0.55f));
            GuiKit.Text("PILAS", port.xMax + 14f, cardM.y + 62f, 14, new Color(0.7f, 0.8f, 0.7f), 0, true);
            Rect bat = new Rect(port.xMax + 14f, cardM.y + 68f, 250f, 26f);
            GuiKit.Fill(bat, new Color(0.08f, 0.08f, 0.06f));
            GuiKit.Stroke(bat, new Color(0.75f, 0.78f, 0.72f), 2f);
            GuiKit.Fill(new Rect(bat.xMax, bat.y + 7f, 6f, 12f), new Color(0.75f, 0.78f, 0.72f));
            int cells = 10, lit = Mathf.CeilToInt(cells * pilas / (float)MaxPilas);
            for (int i = 0; i < cells; i++)
            {
                Rect c = new Rect(bat.x + 5f + i * 24f, bat.y + 5f, 20f, 16f);
                bool on = i < lit;
                Color col = pilas <= 12 ? new Color(1f, 0.3f, 0.2f) : pilas <= 24 ? new Color(1f, 0.75f, 0.2f) : new Color(0.5f, 0.95f, 0.4f);
                if (on && pilas <= 12 && !GuiKit.Blink(time, 3f) && i == lit - 1) on = false;
                GuiKit.Fill(c, on ? col : new Color(0.15f, 0.15f, 0.12f));
            }
            GuiKit.Text(pilas + "/" + MaxPilas, bat.xMax + 34f, bat.y + 20f, 18, Ink, 1, true);
            if (manta) GuiKit.Text("MANTA: daño a la mitad", port.xMax + 14f, cardM.y + 113f, 12, new Color(0.6f, 0.8f, 1f));

            // SEÑAL: medidor de aguja por segmentos; a partir del 50 % se puede REALIMENTAR.
            Rect vu = new Rect(18f, 590f, 34f, 120f);
            GuiKit.Fill(vu, new Color(0.03f, 0.06f, 0.04f));
            GuiKit.Stroke(vu, graze > 0f ? Phosphor : new Color(0.25f, 0.45f, 0.3f), 2f);
            int segs = 12, segOn = Mathf.FloorToInt(segs * senal / 100f + 0.001f);
            for (int i = 0; i < segs; i++)
            {
                Rect sg = new Rect(vu.x + 5f, vu.yMax - 6f - (i + 1) * 9.2f, vu.width - 10f, 7f);
                Color col = i >= 9 ? new Color(1f, 0.35f, 0.25f) : i >= 6 ? new Color(1f, 0.85f, 0.3f) : Phosphor;
                GuiKit.Fill(sg, i < segOn ? col : new Color(col.r, col.g, col.b, 0.12f));
            }
            float half = vu.yMax - 6f - 6 * 9.2f + 1f;
            GuiKit.Fill(new Rect(vu.xMax, half, 8f, 2f), new Color(1f, 0.85f, 0.3f));
            GuiKit.Text("SEÑAL", vu.center.x, vu.y - 2f, 11, Phosphor, 1, true);
            GuiKit.Text(Mathf.RoundToInt(senal) + "%", vu.center.x, vu.yMax + 2f, 10, Phosphor, 1, true);

            // Botones con icono.
            for (int i = 0; i < 4; i++)
            {
                Rect b = new Rect(566f + i * 172f, 596f, 160f, 74f);
                bool sel = st == St.Menu && i == menuSel || (st == St.Target || st == St.Acts || st == St.Items || st == St.Tune) && i == menuChoice;
                bool dim = st == St.Dodge || st == St.Bubbles || st == St.Msg;
                if (sel) GUI.DrawTexture(new Rect(b.x - 20f, b.y - 20f, b.width + 40f, b.height + 40f), glow, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.6f, 0.15f, 0.35f), 0, 0);
                GuiKit.Fill(b, sel ? new Color(0.95f, 0.58f, 0.16f) : new Color(0.06f, 0.08f, 0.07f, dim ? 0.6f : 1f));
                GuiKit.Stroke(b, sel ? new Color(1f, 0.88f, 0.5f) : new Color(0.3f, 0.42f, 0.33f, dim ? 0.5f : 1f), 2f);
                Color ic = sel ? new Color(0.1f, 0.05f, 0.02f) : new Color(Ink.r, Ink.g, Ink.b, dim ? 0.4f : 1f);
                DrawIcon(i, new Vector2(b.center.x, b.y + 26f), ic);
                GuiKit.Text(MenuNames[i], b.center.x, b.yMax - 10f, 16, ic, 1, true, !sel);
                if (sel && st == St.Menu) DrawSoulIcon(new Vector2(b.x + 14f, b.y + 26f), 1f);
            }
            string hint = st == St.Dodge ? "Esquiva con las flechas · mantén X para ir despacio · rozar sin tocar carga la SEÑAL"
                        : st == St.Tune ? "Pulsa Z cuando la aguja pase por la zona verde"
                        : st == St.Msg ? "Z: seguir"
                        : "Flechas: elegir · Z: aceptar · X: volver · Esc: salir";
            GuiKit.Text(hint, 910f, 702f, 13, new Color(0.5f, 0.6f, 0.52f), 1);
        }

        /// <summary>Iconos de los botones, a base de rectángulos: dial, bocadillo, caja y luna.</summary>
        void DrawIcon(int i, Vector2 c, Color col)
        {
            switch (i)
            {
                case 0:   // dial con aguja
                    GuiKit.Fill(new Rect(c.x - 20f, c.y + 2f, 40f, 2f), col);
                    for (int k = -2; k <= 2; k++) GuiKit.Fill(new Rect(c.x + k * 9f - 1f, c.y - 3f, 2f, 5f), col);
                    GuiKit.Fill(new Rect(c.x + 4f, c.y - 12f, 3f, 20f), new Color(1f, 0.25f, 0.15f, col.a));
                    break;
                case 1:   // bocadillo
                    GuiKit.Stroke(new Rect(c.x - 18f, c.y - 12f, 36f, 20f), col, 2.5f);
                    GuiKit.Fill(new Rect(c.x - 10f, c.y + 8f, 4f, 6f), col);
                    for (int k = -1; k <= 1; k++) GuiKit.Fill(new Rect(c.x + k * 8f - 2f, c.y - 3f, 4f, 4f), col);
                    break;
                case 2:   // caja
                    GuiKit.Stroke(new Rect(c.x - 16f, c.y - 8f, 32f, 20f), col, 2.5f);
                    GuiKit.Fill(new Rect(c.x - 19f, c.y - 13f, 38f, 5f), col);
                    GuiKit.Fill(new Rect(c.x - 2f, c.y - 8f, 4f, 20f), col);
                    break;
                default:  // luna
                    GUI.DrawTexture(new Rect(c.x - 13f, c.y - 13f, 26f, 26f), dot, ScaleMode.StretchToFill, true, 0, col, 0, 0);
                    bool sel = col.r < 0.5f;
                    GUI.DrawTexture(new Rect(c.x - 5f, c.y - 17f, 26f, 26f), dot, ScaleMode.StretchToFill, true, 0, sel ? new Color(0.95f, 0.58f, 0.16f) : new Color(0.06f, 0.08f, 0.07f), 0, 0);
                    break;
            }
        }

        void DrawTextBox(string text)
        {
            // Marco de aparato de radio: doble borde, tornillos y una línea de fósforo.
            GuiKit.Fill(TextBox, new Color(0.005f, 0.01f, 0.008f, 0.94f));
            GuiKit.Stroke(TextBox, Ink, 3f);
            GuiKit.Stroke(new Rect(TextBox.x + 6f, TextBox.y + 6f, TextBox.width - 12f, TextBox.height - 12f), new Color(0.3f, 0.6f, 0.38f, 0.5f), 1f);
            foreach (var v in new[] { new Vector2(TextBox.x + 14f, TextBox.y + 14f), new Vector2(TextBox.xMax - 14f, TextBox.y + 14f), new Vector2(TextBox.x + 14f, TextBox.yMax - 14f), new Vector2(TextBox.xMax - 14f, TextBox.yMax - 14f) })
                GUI.DrawTexture(new Rect(v.x - 3f, v.y - 3f, 6f, 6f), dot, ScaleMode.StretchToFill, true, 0, new Color(0.6f, 0.62f, 0.58f), 0, 0);
            if (!string.IsNullOrEmpty(text)) GuiKit.Wrapped(text, TextBox.x + 32f, TextBox.y + 50f, TextBox.width - 64f, 24, Ink, 1f, 0);
            if (st == St.Msg && msgT * 55f >= msg.Length && GuiKit.Blink(time, 2f))
                GuiKit.Text("▼", TextBox.xMax - 30f, TextBox.yMax - 12f, 16, Ink, 1);
        }

        void DrawList(string title, IList<string> rows, int sel, IList<bool> enabled = null, string footer = null)
        {
            DrawTextBox("");
            GuiKit.Text(title, TextBox.x + 28f, TextBox.y + 36f, 16, new Color(0.6f, 0.75f, 0.6f), 0, true);
            for (int i = 0; i < rows.Count; i++)
            {
                int col = rows.Count > 4 ? i / 3 : 0, row = rows.Count > 4 ? i % 3 : i;
                float x = TextBox.x + 60f + col * 430f, y = TextBox.y + 74f + row * 34f;
                bool en = enabled == null || enabled[i];
                Color c = i == sel ? new Color(1f, 0.85f, 0.35f) : en ? Ink : new Color(0.45f, 0.45f, 0.45f);
                if (i == sel) DrawSoulIcon(new Vector2(x - 22f, y - 9f), 1f);
                GuiKit.Text(rows[i], x, y, 22, c);
            }
            if (footer != null) GuiKit.Text(footer, TextBox.xMax - 28f, TextBox.yMax - 14f, 15, new Color(0.6f, 0.7f, 0.6f), 2);
        }

        void DrawTargets()
        {
            var rows = new List<string>(); var en = new List<bool>();
            foreach (var f in foes)
            {
                rows.Add(f.name + (f.Active ? "   calma " + Mathf.RoundToInt(f.calm) + " %" : f.state == FoeState.Calm ? "   (en silencio)" : "   (sin señal)"));
                en.Add(f.Active);
            }
            DrawList(MenuNames[menuChoice] + " · ¿a quién?", rows, targetSel, en);
            if (foes[targetSel].Active) GUI.DrawTexture(new Rect(foes[targetSel].x - 16f, 342f - 34f, 32f, 32f), glow, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.85f, 0.3f, 0.6f), 0, 0);
        }

        void DrawActs()
        {
            Foe f = foes[targetSel];
            var rows = new List<string>(); var en = new List<bool>();
            foreach (var a in f.acts) { rows.Add(a.cost > 0 ? a.name + " (" + a.cost + " % SEÑAL)" : a.name); en.Add(a.cost <= senal); }
            DrawList("ACTUAR · " + f.name, rows, actSel, en, flavor.StartsWith("No tienes") ? flavor : null);
        }

        void DrawItems()
        {
            var rows = new List<string>(); var en = new List<bool>();
            foreach (var it in items) { rows.Add(it.name + "  x" + it.count); en.Add(it.count > 0); }
            DrawList("OBJETO · la caja de la noche 5", rows, itemSel, en, items[itemSel].desc);
        }

        void DrawTune()
        {
            Foe f = foes[targetSel];
            DrawTextBox("");
            GuiKit.Text("SINTONIZAR · " + f.name + "  —  pulsa Z cuando la aguja pase por " + f.freq + " kHz", TextBox.x + 28f, TextBox.y + 36f, 16, new Color(0.6f, 0.75f, 0.6f), 0, true);
            float y = TextBox.y + 112f, left = TextBox.x + 60f, right = TextBox.xMax - 60f;
            GuiKit.Fill(new Rect(left, y - 2f, right - left, 4f), new Color(0.3f, 0.35f, 0.3f));
            for (int k = 600; k <= 1600; k += 100)
            {
                float x = FreqX(k);
                GuiKit.Fill(new Rect(x - 1f, y - 12f, 2f, 10f), new Color(0.5f, 0.6f, 0.5f));
                GuiKit.Text(k.ToString(), x, y + 30f, 13, new Color(0.5f, 0.6f, 0.5f), 1);
            }
            float tx = FreqX(f.freq);
            GuiKit.Fill(new Rect(tx - 46f, y - 20f, 92f, 40f), new Color(0.45f, 1f, 0.55f, 0.18f));
            GuiKit.Fill(new Rect(tx - 7f, y - 20f, 14f, 40f), new Color(0.45f, 1f, 0.55f, 0.45f));
            float nx = left + tuneX;
            GuiKit.Fill(new Rect(nx - 2f, y - 34f, 4f, 68f), new Color(1f, 0.3f, 0.2f));
        }

        void DrawDodge()
        {
            // La pantalla del osciloscopio crece desde el centro al empezar.
            float k = Mathf.Clamp01(stT / 0.25f);
            Rect r = new Rect(box.center.x - box.width / 2f * k, box.center.y - box.height / 2f * k, box.width * k, box.height * k);
            GuiKit.Fill(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), Ink);
            GuiKit.Fill(r, new Color(0.01f, 0.04f, 0.02f));
            for (float gx = r.x; gx < r.xMax; gx += 30f) GuiKit.Fill(new Rect(gx, r.y, 1f, r.height), new Color(0.2f, 0.6f, 0.3f, 0.12f));
            for (float gy = r.y; gy < r.yMax; gy += 30f) GuiKit.Fill(new Rect(r.x, gy, r.width, 1f), new Color(0.2f, 0.6f, 0.3f, 0.12f));
            if (k < 1f) return;

            // Ojos de Kila (patrón «No mires»).
            foreach (var p in patterns)
                if (p.foe.key == "mascota" && p.id == 1)
                    for (int i = 0; i < 2; i++)
                    {
                        Vector2 e = new Vector2(i == 0 ? box.xMin + box.width * 0.28f : box.xMin + box.width * 0.72f, box.yMin + 12f);
                        bool open = !soulMoved || GuiKit.Blink(time, 6f);
                        GuiKit.Fill(new Rect(e.x - 12f, e.y - (open ? 6f : 1.5f), 24f, open ? 12f : 3f), Color.white);
                        if (open) GuiKit.Fill(new Rect(e.x - 4f + (soul.x - e.x) * 0.02f, e.y - 4f, 8f, 8f), Color.black);
                    }

            // Las tres cabezas del Coro (patrón «Tres cabezas»).
            foreach (var p in patterns)
                if (p.foe.key == "coro" && p.id == 3)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 h = HeadPos(i);
                        bool firing = (p.n - 1) % 3 == i && p.t - (p.next - 0.62f * p.mult) < 0.25f;
                        GUI.DrawTexture(new Rect(h.x - 12f, h.y - 14f, 24f, 28f), dot, ScaleMode.StretchToFill, true, 0, firing ? new Color(1f, 0.95f, 0.85f) : new Color(0.85f, 0.82f, 0.78f), 0, 0);
                        GuiKit.Fill(new Rect(h.x - 6f, h.y - 4f, 4f, 4f), Color.black); GuiKit.Fill(new Rect(h.x + 2f, h.y - 4f, 4f, 4f), Color.black);
                        GuiKit.Fill(new Rect(h.x - 3f, h.y + 4f, 6f, firing ? 6f : 2f), new Color(0.2f, 0f, 0f));
                    }

            // Nombre de los ataques en curso.
            float ly = box.y + 6f;
            foreach (var p in patterns)
            {
                string an;
                if (!AttackNames.TryGetValue(p.foe.key + p.id, out an)) continue;
                GuiKit.Text(p.foe.name, DodgeBox.xMax + 24f, ly + 14f, 12, new Color(0.55f, 0.7f, 0.6f), 0, true);
                GuiKit.Text("«" + an + "»", DodgeBox.xMax + 24f, ly + 34f, 18, Ink, 0, true);
                ly += 52f;
            }

            GUI.BeginClip(box);
            Vector2 o = box.position;
            foreach (var b in bullets) DrawBullet(b, o);
            if (invulT <= 0f || GuiKit.Blink(time, 12f)) DrawSoulIcon(soul - o, 1f);
            if (patterns.Exists(q => q.foe.key == "mascota" && q.id == 3))
            {
                float c = patterns.Find(q => q.foe.key == "mascota" && q.id == 3).t % 2.6f;
                string word = kilaFreeze ? "¡QUIETO!" : c < 0.55f ? "UN..." : c < 1.1f ? "DOS..." : "TRES...";
                GuiKit.Text(word, box.width / 2f, 34f, kilaFreeze ? 30 : 20, kilaFreeze ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 0.95f, 0.85f, 0.7f), 1, true);
            }
            GUI.EndClip();

            float left = Mathf.Max(0f, DodgeTime - stT);
            GuiKit.Fill(new Rect(box.x, box.yMax + 10f, box.width * left / DodgeTime, 4f), new Color(0.45f, 1f, 0.55f, 0.6f));
        }

        void DrawBullet(Bullet b, Vector2 o)
        {
            Vector2 p = b.p - o;
            switch (b.kind)
            {
                case 1:   // nota musical
                    GUI.DrawTexture(new Rect(p.x - 7f, p.y - 5f, 14f, 11f), dot, ScaleMode.StretchToFill, true, 0, b.c, 0, 0);
                    GuiKit.Fill(new Rect(p.x + 5f, p.y - 20f, 2.5f, 17f), b.c);
                    GuiKit.Fill(new Rect(p.x + 5f, p.y - 20f, 8f, 3f), b.c);
                    break;
                case 2:   // letra
                    GuiKit.Text(b.ch, p.x, p.y + 9f, 22, b.c, 1, true);
                    break;
                case 3:   // rayo del Coro
                {
                    bool live = b.t >= b.tele;
                    Rect r = b.vertical ? new Rect(p.x - b.w / 2f, 0, b.w, box.height) : new Rect(0, p.y - b.w / 2f, box.width, b.w);
                    if (!live)
                    {
                        Color c = b.c; c.a = GuiKit.Blink(b.t, 10f) ? 0.55f : 0.25f;
                        if (b.vertical) { GuiKit.Fill(new Rect(r.x, 0, 1.5f, r.height), c); GuiKit.Fill(new Rect(r.xMax - 1.5f, 0, 1.5f, r.height), c); }
                        else { GuiKit.Fill(new Rect(0, r.y, r.width, 1.5f), c); GuiKit.Fill(new Rect(0, r.yMax - 1.5f, r.width, 1.5f), c); }
                    }
                    else
                    {
                        float fade = 1f - (b.t - b.tele) / b.active;
                        GuiKit.Fill(r, new Color(b.c.r, b.c.g, b.c.b, 0.85f * fade + 0.15f));
                        GuiKit.Fill(b.vertical ? new Rect(p.x - b.w * 0.18f, 0, b.w * 0.36f, r.height) : new Rect(0, p.y - b.w * 0.18f, r.width, b.w * 0.36f), new Color(1f, 1f, 1f, fade));
                    }
                    break;
                }
                case 6:   // micrófono y su cable
                    if (b.idx == 8)
                    {
                        GUI.DrawTexture(new Rect(p.x - 13f, p.y - 13f, 26f, 26f), dot, ScaleMode.StretchToFill, true, 0, b.c, 0, 0);
                        for (int k = -2; k <= 2; k++) GuiKit.Fill(new Rect(p.x - 9f, p.y + k * 4f, 18f, 1.5f), new Color(0.3f, 0.3f, 0.35f));
                    }
                    else GUI.DrawTexture(new Rect(p.x - 5f, p.y - 5f, 10f, 10f), dot, ScaleMode.StretchToFill, true, 0, b.c, 0, 0);
                    break;
                case 7:   // casilla de estática
                {
                    Rect r = new Rect(p.x - b.w / 2f + 2f, p.y - b.w / 2f + 2f, b.w - 4f, b.w - 4f);
                    if (b.t < b.tele) GuiKit.Stroke(r, new Color(0.8f, 0.8f, 0.85f, GuiKit.Blink(b.t, 10f) ? 0.5f : 0.15f), 1.5f);
                    else
                    {
                        GuiKit.Fill(r, new Color(0.75f, 0.75f, 0.8f, 0.85f));
                        for (int k = 0; k < 10; k++)
                            GuiKit.Fill(new Rect(r.x + UnityEngine.Random.value * (r.width - 6f), r.y + UnityEngine.Random.value * (r.height - 3f), 6f, 3f), UnityEngine.Random.value < 0.5f ? Color.black : Color.white);
                    }
                    break;
                }
                case 8:   // huella de Kila
                {
                    float a = b.t < b.tele ? 0.35f : Mathf.Clamp01(1f - (b.t - b.tele - b.active + 0.3f) / 0.3f);
                    Color c = new Color(b.c.r, b.c.g, b.c.b, a);
                    GUI.DrawTexture(new Rect(p.x - 7f, p.y - 6f, 14f, 13f), dot, ScaleMode.StretchToFill, true, 0, c, 0, 0);
                    Vector2 f = new Vector2(Mathf.Cos(b.ang), Mathf.Sin(b.ang)), sd = new Vector2(-f.y, f.x);
                    for (int k = -1; k <= 1; k++)
                    {
                        Vector2 t = p + f * 10f + sd * (k * 6f);
                        GUI.DrawTexture(new Rect(t.x - 3f, t.y - 3f, 6f, 6f), dot, ScaleMode.StretchToFill, true, 0, c, 0, 0);
                    }
                    break;
                }
                case 4:   // lágrima de Kila
                    GUI.DrawTexture(new Rect(p.x - 5f, p.y - 8f, 10f, 14f), dot, ScaleMode.StretchToFill, true, 0, b.c, 0, 0);
                    break;
                case 5:   // llama de vela
                    GUI.DrawTexture(new Rect(p.x - 12f, p.y - 14f, 24f, 26f), glow, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.55f, 0.1f, 0.5f), 0, 0);
                    GUI.DrawTexture(new Rect(p.x - 5f, p.y - 8f, 10f, 14f), dot, ScaleMode.StretchToFill, true, 0, b.c, 0, 0);
                    break;
                default:  // punto (aplauso)
                    GUI.DrawTexture(new Rect(p.x - b.r, p.y - b.r, b.r * 2f, b.r * 2f), dot, ScaleMode.StretchToFill, true, 0, b.c, 0, 0);
                    break;
            }
        }

        /// <summary>La señal de Mikel: el piloto rojo del walkie, con su halo.</summary>
        void DrawSoulIcon(Vector2 c, float a)
        {
            GUI.DrawTexture(new Rect(c.x - 16f, c.y - 16f, 32f, 32f), glow, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.2f, 0.1f, 0.55f * a), 0, 0);
            GUI.DrawTexture(new Rect(c.x - 7f, c.y - 7f, 14f, 14f), dot, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.25f, 0.15f, a), 0, 0);
            GUI.DrawTexture(new Rect(c.x - 3f, c.y - 4f, 5f, 5f), dot, ScaleMode.StretchToFill, true, 0, new Color(1f, 0.85f, 0.75f, a), 0, 0);
        }

        void DrawEnd()
        {
            float a = Mathf.Clamp01(stT / 1.2f);
            if (endTitle == "SIN PILAS")
            {   // 04-12: pantalla de muerte común (quien te atrapó, posando, y cómo defenderte)
                DeathScreen.Draw(loseKey, stT, "pelea");
                if (stT > 1.5f) GuiKit.Text("Z: otra vez   ·   X: menú", GuiKit.W / 2f, GuiKit.H - 40f, 18, new Color(0.6f, 0.75f, 0.6f), 1, false, true, a);
                return;
            }
            GuiKit.Fill(new Rect(0, 0, GuiKit.W, GuiKit.H), new Color(0f, 0f, 0f, 0.86f * a));
            GuiKit.Text(endTitle, GuiKit.W / 2f, 270f, 52, endTitle == "SIN PILAS" ? new Color(1f, 0.3f, 0.25f) : Ink, 1, true, true, a);
            GuiKit.Wrapped(endText, 240f, 330f, 800f, 22, Ink, a, 1);
            if (stT > 1.5f) GuiKit.Text("Z: otra vez   ·   X: menú", GuiKit.W / 2f, 560f, 18, new Color(0.6f, 0.75f, 0.6f), 1, false, true, a);
        }

        // ------------------------------------------------------------------ Audio y texturas
        void Play(string name, float vol, float pitch)
        {
            AudioClip c = Resources.Load<AudioClip>("Audio/sfx/" + name);
            if (c == null) return;
            AudioSource s = sfx.Find(x => !x.isPlaying) ?? sfx[0];
            s.pitch = pitch;
            s.PlayOneShot(c, vol * GameSettings.Voices);
        }

        static Texture2D MakeDot(int n, float hard)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - (n - 1) / 2f, y - (n - 1) / 2f).magnitude / (n / 2f);
                    float a = hard > 0f ? Mathf.Clamp01((1f - d) / (1f - hard) * 3f) : Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeCone()
        {
            const int w = 64, h = 128;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = 1f - y / (float)h;              // 0 abajo (GUI: textura invertida), 1 arriba
                    float half = Mathf.Lerp(0.12f, 0.5f, 1f - v);
                    float u = Mathf.Abs(x / (w - 1f) - 0.5f);
                    float a = Mathf.Clamp01((half - u) / 0.08f) * Mathf.Lerp(1f, 0.35f, 1f - v);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        static Texture2D MakeVignette()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x / (n - 1f) - 0.5f, y / (n - 1f) - 0.5f).magnitude * 1.45f;
                    t.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.Clamp01((d - 0.45f) * 1.6f)));
                }
            t.Apply();
            return t;
        }

        // ------------------------------------------------------------------ Prueba automática (-dfshot <dir> -dfpelea)
        Vector2 testMove;
        readonly List<string> report = new List<string>();

        void Check(string what, bool ok) { report.Add((ok ? "PASS  " : "FAIL  ") + what); Debug.Log("[DF] PELEA " + (ok ? "PASS " : "FAIL ") + what); }

        IEnumerator Shot(string dir, string name)
        {
            yield return new WaitForEndOfFrame();
            DeadFrequency.DFFpsLog.Shot(Path.Combine(dir, name + ".png"));
            yield return null;
        }

        IEnumerator SelfTest()
        {
            var args = Environment.GetCommandLineArgs();
            int di = Array.IndexOf(args, "-dfshot");
            string dir = di >= 0 && di + 1 < args.Length ? args[di + 1] : ".";
            Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(1f);
            Check("sprites de los tres cargados", foes.TrueForAll(f => f.tex != null));
            Check("retrato de Mikel cargado", mikelTex != null);

            ToMenu();
            foes[2].calm = 100f; foes[1].calm = 55f; senal = 64f; pilas = 26;
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, "p01_menu");
            foes[2].calm = 0f; foes[1].calm = 0f; senal = 0f; pilas = MaxPilas;

            menuChoice = 1; targetSel = 2; actSel = 1; Go(St.Acts);
            yield return new WaitForSeconds(0.3f);
            yield return Shot(dir, "p02_actuar_coro");

            menuChoice = 0; targetSel = 0; StartTune();
            yield return new WaitForSeconds(0.55f);
            yield return Shot(dir, "p03_sintonizar");
            tuneX = FreqX(foes[0].freq) - (TextBox.x + 60f);   // la aguja justo encima: sintonía perfecta
            tuneDone = true;
            int before = foes[0].hp;
            float nx = TextBox.x + 60f + tuneX;
            Hurt(foes[0], Mathf.RoundToInt(30f * 1.5f) * (Mathf.Abs(nx - FreqX(foes[0].freq)) < 7f ? 1 : 0));
            Check("SINTONIZAR quita señal al Locutor", foes[0].hp < before);
            yield return new WaitForSeconds(0.2f);
            yield return Shot(dir, "p04_golpe");

            // Cada patrón, solo, durante 2,6 s y con la señal quieta en el centro (sin daño para seguir).
            string[] names = { "locutor_aplausos", "locutor_letras", "locutor_microfono", "locutor_interferencia",
                               "kila_nana", "kila_no_mires", "kila_pasitos", "kila_un_dos_tres",
                               "coro_voces", "coro_velas", "coro_fuelle", "coro_cabezas" };
            for (int i = 0; i < names.Length; i++)
            {
                god = true;
                StartDodge(new List<(int, int)> { (i / PatternsPerFoe, i % PatternsPerFoe) });
                testMove = i == 5 ? new Vector2(1f, 0.3f) : Vector2.zero;
                yield return new WaitForSeconds(i == 7 ? 1.95f : i == 10 ? 1.9f : 2.6f);
                Check("patrón " + names[i] + " lanza balas", bullets.Count > 0);
                if (i == 10) Check("el fuelle estrecha la pantalla", box.width < DodgeBox.width - 20f);
                yield return Shot(dir, "p" + (10 + i) + "_" + names[i]);
                bullets.Clear(); patterns.Clear(); testMove = Vector2.zero;
            }

            // Kila «No mires»: si la señal no se mueve, las lágrimas no avanzan.
            StartDodge(new List<(int, int)> { (1, 1) });
            yield return new WaitForSeconds(1.2f);
            var still = bullets.ConvertAll(b => b.p);
            yield return new WaitForSeconds(0.5f);
            bool frozen = still.Count > 0 && bullets.Count >= still.Count;
            for (int i = 0; i < still.Count && i < bullets.Count; i++) if ((bullets[i].p - still[i]).sqrMagnitude > 0.01f) frozen = false;
            Check("las lágrimas de Kila se paran si no te mueves", frozen);
            bullets.Clear(); patterns.Clear();
            god = false;

            // Ataques largos: a los PhaseTime s el patrón cambia por otro del mismo muñeco.
            StartDodge(new List<(int, int)> { (0, 0) });
            stT = PhaseTime - 0.1f;
            yield return new WaitForSeconds(0.4f);
            Check("a los " + PhaseTime + " s el ataque cambia de patrón", patterns.Count == 1 && patterns[0].id != 0 && st == St.Dodge);
            bullets.Clear(); patterns.Clear();

            // «Un, dos, tres»: moverse durante «¡QUIETO!» quita pilas; quedarse quieto, no.
            StartDodge(new List<(int, int)> { (1, 3) });
            yield return new WaitForSeconds(1.85f);
            int q0 = pilas;
            testMove = new Vector2(1f, 0f);
            yield return new WaitForSeconds(0.2f);
            testMove = Vector2.zero;
            Check("moverse en «¡QUIETO!» quita pilas", pilas < q0);
            pilas = MaxPilas;
            bullets.Clear(); patterns.Clear();

            // Daño real: rayo encima de la señal.
            StartDodge(new List<(int, int)>());
            int p0 = pilas;
            var beam = new Bullet { kind = 3, p = soul, vertical = true, w = 40f, tele = 0f, active = 0.5f, life = 2f, owner = foes[2], c = Color.white };
            bullets.Add(beam);
            yield return null; yield return null;
            Check("un rayo quita pilas", pilas < p0);
            bullets.Clear();

            // Ruta pacífica: calmar a los tres → «Silencio en antena».
            foreach (var f in foes) { f.calm = 100f; f.hp = f.maxHp; f.state = FoeState.Active; }
            msgs.Clear(); afterMsgs = null;
            foreach (var f in foes) f.state = FoeState.Calm;
            CheckEnd();
            yield return new WaitForSeconds(2f);
            Check("calmar a los tres da «Silencio en antena»", st == St.End && endTitle == "SILENCIO EN ANTENA");
            yield return Shot(dir, "p40_final_silencio");

            File.WriteAllLines(Path.Combine(dir, "estado.txt"), report);
            Application.Quit();
        }
    }
}
