// Radio de onda media (port de RadioSystem.ts + RadioView.ts del juego web).
//  - Cada animatrónico activo emite en su propia frecuencia (al azar cada noche). Sintonizarlo deja oír lo que
//    susurra, y eso revela DÓNDE está.
//  - CALMAR: Night.AI.Calm. REALIMENTAR: pico en el fusible de la radio + Night.AI.Repel. Al Locutor, si funciona,
//    le cambia la frecuencia.
//  - Llamadas con guion (Transmissions.cs): entran a una hora concreta en su frecuencia fija; hay que sintonizarlas a
//    tiempo, escuchar y a veces contestar. Sus efectos tocan la IA, la energía, las puertas y los flags de la partida
//    (se guardan con Flow.SetFlag al sobrevivir la noche, como en la web).
//  - Las cintas de R. ("auto") las reproduce TutorialTape; mientras suena una, la llamada espera.
//  - Señales de boss (SetBossSignal) y un botón especial (SetSpecial, p. ej. PURGAR) para los bosses.
//  - Easter egg de la noche 1: a las 4 AM en 1983 kHz suena «Colores Plasmados».
// Se dibuja con OnGUI en el lienzo virtual de 1280x720 (GuiKit).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class RadioController : MonoBehaviour, IRadio
    {
        public const float FREQ_MIN = 530f;
        public const float FREQ_MAX = 1700f;
        /// <summary>El dial sigue más allá de la onda media ("fuera de banda"): ahí se ajusta de 1 en 1 kHz.</summary>
        public const float DIAL_MAX = 2000f;
        /// <summary>±kHz para considerar una señal "sintonizada".</summary>
        public const float LOCK_RANGE = 10f;
        /// <summary>A partir de esta distancia ya no se oye nada de la señal.</summary>
        public const float HEAR_RANGE = 50f;
        const float CALM_COOLDOWN = 10f;
        const float REPEL_COOLDOWN = 25f;
        /// <summary>Separación mínima entre señales del dial (kHz).</summary>
        const float MIN_GAP = 90f;
        const float WHISPER_GAP = 1.4f;
        const float TYPE_SPEED = 34f;
        const float LINE_HOLD = 1.7f;
        const float CHOICE_TIME = 25f;
        /// <summary>Paneo de las voces por el altavoz de la radio (playVoice(clip, 0.35) en la web).</summary>
        const float VOICE_PAN = 0.35f;

        // Easter egg (solo noche 1).
        const int EASTER_NIGHT = 1;
        const int EASTER_HOUR = 4;
        const float EASTER_FREQ = 1983f;
        const string EASTER_FILE = "extra/colores_plasmados";

        [Header("Controles")]
        public KeyCode toggleKey = KeyCode.R;
        [Tooltip("Libera el cursor mientras la radio está abierta y lo restaura al cerrarla.")]
        public bool unlockCursorWhileOpen = true;
        [Tooltip("Frecuencias extra reservadas (además de las llamadas de la noche y los bosses).")]
        public List<float> reservedFrequencies = new List<float>();
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Tooltip("Programa las llamadas de la noche (communicationEvents) al empezar a correr el reloj.")]
        public bool scheduleCalls = true;
        [Tooltip("Piloto de la radio de la mesa (nodo radio_pilot): ámbar con cinta, rojo parpadeando con llamada.")]
        public bool pilotLight = true;

        /// <summary>Efecto 'kill' de una llamada (no lo usa ninguna transmisión actual). NightDirector puede suscribirse
        /// para matar con susto (causa "failedCommunication"). Sin suscriptores, el animatrónico va a la puerta.</summary>
        public static event Action<CharId> KillRequested;

        // ------------------------------------------------------------------ IRadio
        public bool Open { get; private set; }
        public float Freq
        {
            get
            {
                if (rawFreq > FREQ_MAX) return Mathf.Round(rawFreq);
                return Mathf.Round(rawFreq / 10f) * 10f;
            }
        }

        /// <summary>True si el ratón está sobre el panel (para que Office ignore ese clic).</summary>
        public bool PointerOverPanel => Open && Panel.Contains(GuiKit.Mouse);

        /// <summary>Señales de los animatrónicos (id -> frecuencia). Lectura para depurar / pruebas.</summary>
        public IEnumerable<KeyValuePair<CharId, float>> Stations
        {
            get { foreach (var s in animSignals) yield return new KeyValuePair<CharId, float>(s.who, s.freq); }
        }

        public bool IsDisabled => disabled;
        public bool Powered => Night.Power == null || !Night.Power.Blown(Fuse.Radio);

        // ------------------------------------------------------------------ Tipos
        enum Kind { Anim, Call, Boss }

        class Signal
        {
            public Kind kind;
            public CharId who;
            public string key;
            public string label;
            public float freq;
            public float pitch;
        }

        enum CallState { Ringing, Talking, Choosing, Replying }

        class ActiveCall
        {
            public Transmission def;
            public CallState state;
            public float ringUntil, nextBeep;
            public string[] lines;
            public int lineIndex;
            public float chars;
            public float holdUntil;
            public float choiceUntil;
            public int choiceIndex = -1;
            public int clipLine = -1;
            public float voiceUntil;
        }

        /// <summary>Botón especial de los bosses (p. ej. PURGAR en la noche 10).</summary>
        public class SpecialAction
        {
            public string Label;
            public Func<bool> Ready;
            public Action Run;
        }

        static string IdOf(CharId c)
        {
            switch (c)
            {
                case CharId.Mascota: return "mascota";
                case CharId.Coro: return "coro";
                default: return "locutor";
            }
        }

        static string NameOf(CharId c)
        {
            switch (c)
            {
                case CharId.Mascota: return "KILA";
                case CharId.Coro: return "EL CORO";
                default: return "EL LOCUTOR";
            }
        }

        static float PitchOf(CharId c) => c == CharId.Mascota ? 250f : c == CharId.Coro ? 185f : 105f;

        /// <summary>Lo que se le oye susurrar por la radio según la sala (animatronics.ts).</summary>
        static readonly Dictionary<string, string> Whispers = new Dictionary<string, string>
        {
            { "locutor:estudio", "«...probando, probando... el estudio está tan vacío sin público... la emisión debe continuar...»" },
            { "locutor:control", "«...alguien ha tocado mis faders. Él siempre los tocaba. Ahora la mesa es mía...»" },
            { "locutor:pasillo_oeste", "«...pasos en el pasillo. Mis pasos. Voy a buscarte un micrófono...»" },
            { "locutor:esquina_oeste", "«...casi en antena. Tres, dos...»" },
            { "locutor:puerta_izq", "«...¿me oyes respirar al otro lado? Ábreme. Es la hora de tu entrevista.»" },
            { "locutor:default", "«...buenas noches, oyentes...»" },

            { "mascota:estudio", "«¡SINTONIZA LA DIVERSIÓN! ¡SINTONIZA LA DIVERSIÓN!»" },
            { "mascota:vestibulo", "«...tilín, tilín... tú no mires. Si me miras, no puedo...»" },
            { "mascota:pasillo_este", "«...un, dos, tres, ¡kilohercio!... no estás mirando, ¿verdad?»" },
            { "mascota:esquina_este", "«...te veo la luz por debajo de la puerta...»" },
            { "mascota:puerta_der", "«...toc, toc. Soy yo. Ni se te ocurra encender la luz... no me gusta que me vean.»" },
            { "mascota:control", "«...aquí me dejó esperando. Dijo que volvía enseguida...»" },
            { "mascota:pasillo_oeste", "«...un, dos, tres... ¡hoy vengo por el otro lado!...»" },
            { "mascota:esquina_oeste", "«...ya casi estoy... no enciendas la luz, ¿vale?...»" },
            { "mascota:puerta_izq", "«...toc, toc. Estoy aquí. Si me enciendes la luz, me enfado.»" },
            { "mascota:default", "«...tilín, tilín... je, je...»" },

            { "coro:archivo", "«...mmmmmm... tres voces, un solo cuerpo... nadie nos mira...»" },
            { "coro:pasillo_oeste", "«¡¡AAAAAAAAH!!»" },
            { "coro:puerta_izq", "«...laaa, laaa... déjanos pasar... cantaremos solo para ti...»" },
            { "coro:generador", "«...la máquina canta más alto que nosotros... la vamos a callar... y luego, a oscuras, cantaremos...»" },
            { "coro:default", "«...mmmmmm...»" },
        };

        // ------------------------------------------------------------------ Estado
        float rawFreq = 1000f;
        readonly List<Signal> animSignals = new List<Signal>();
        readonly Dictionary<string, Signal> bossSignals = new Dictionary<string, Signal>();
        readonly Dictionary<CharId, int> calmUses = new Dictionary<CharId, int>();
        float calmReadyAt, repelReadyAt;
        string feedback;
        float feedbackUntil;
        bool dragging;
        bool assigned;
        bool disabled;
        bool hadCursorLock;
        CursorLockMode prevLock;
        bool prevVisible;
        SpecialAction special;

        // Llamadas.
        ActiveCall call;
        struct Pending { public Transmission def; public float at; }
        readonly List<Pending> pending = new List<Pending>();
        bool callsScheduled;
        float playTime;          // segundos de noche en marcha (como timers.now de la web)
        int nightNumber;
        /// <summary>Flags ganados esta noche: se guardan en Flow al sobrevivir.</summary>
        readonly HashSet<string> pendingFlags = new HashSet<string>();
        bool flagsCommitted;

        // Audio.
        AudioSource staticSrc, whisperSrc, easterSrc, lineSrc;
        readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
        AudioClip easterClip;
        bool easterLoaded;
        bool easterDone;
        float easterEndsAt = -1f;
        float whisperNextAt;

        // Piloto de la radio.
        Light pilot;
        bool pilotSearched;

        PowerSystem hookedPower;

        // Disposición (lienzo virtual 1280x720). En la web el panel iba centrado (x 240); aquí se corre 120 px a la
        // derecha para no quedar debajo de los fusibles del HUD (abajo a la izquierda, x 20..340).
        const float PANEL_X = 360f;
        static readonly Rect Panel = new Rect(PANEL_X, 384, 800, 316);
        static readonly Rect Dial = new Rect(PANEL_X + 196, 408, 400, 96);   // ventana del dial, como la radio de la mesa
        static readonly Rect CloseBtn = new Rect(PANEL_X + 760, 392, 32, 28);
        static readonly Rect CalmBtn = new Rect(PANEL_X + 30, 640, 220, 46);
        static readonly Rect RepelBtn = new Rect(PANEL_X + 270, 640, 220, 46);
        static readonly Rect SpecialBtn = new Rect(PANEL_X + 510, 640, 260, 46);
        const float BTN_Y = 640f;
        const float TEXT_Y = 574f;

        /// <summary>Borde superior del panel (coordenadas virtuales): la cinta se coloca encima cuando la radio está abierta.</summary>
        public static float PanelTop => Panel.y;

        void Awake()
        {
            Night.Radio = this;
            staticSrc = MakeSource(true);
            whisperSrc = MakeSource(false);
            easterSrc = MakeSource(false);
            lineSrc = MakeSource(false);
            lineSrc.panStereo = VOICE_PAN;
            AudioClip st = Night.Clip("loop/static");
            if (st != null) staticSrc.clip = st;
            NightDirector.NightWon += CommitFlags;
            HudController.NightEnded += OnNightEnded;
        }

        void OnDestroy()
        {
            if (ReferenceEquals(Night.Radio, this)) Night.Radio = null;
            NightDirector.NightWon -= CommitFlags;
            HudController.NightEnded -= OnNightEnded;
            if (hookedPower != null) hookedPower.Outage -= Disable;
        }

        void Start()
        {
            TryAssign();
        }

        AudioSource MakeSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = 0f;
            return s;
        }

        /// <summary>Noche en curso: la del reloj (Core); antes de que Core la fije, la del flujo de la partida.</summary>
        public static int CurrentNightNumber()
        {
            int n = Night.Clock != null ? Night.Clock.NightNumber : 0;
            if (n <= 0) n = Flow.Active ? Flow.CurrentNight : 1;
            return n;
        }

        static float VoiceVolume => GameSettings.Voices;

        // ------------------------------------------------------------------ Frecuencias

        /// <summary>Reparte frecuencias a los animatrónicos activos (si la IA aún no está, se reintenta).</summary>
        void TryAssign()
        {
            if (assigned) return;
            IAI ai = Night.AI;
            // La IA arranca al acabar la intro (NightDirector): hasta entonces no hay animatrónicos activos.
            if (ai == null || ai.Active == null || ai.Active.Count == 0) return;
            assigned = true;
            animSignals.Clear();
            foreach (CharId c in ai.Active)
            {
                float f = PickFrequency(Taken(null), null);
                animSignals.Add(new Signal { kind = Kind.Anim, who = c, key = IdOf(c), label = NameOf(c), freq = f, pitch = PitchOf(c) });
            }
        }

        /// <summary>Frecuencias ocupadas por todo lo demás (llamadas de la noche, otros animatrónicos, bosses).</summary>
        List<float> Taken(Signal except)
        {
            var t = new List<float>(reservedFrequencies);
            foreach (string id in Transmissions.EventsForNight(CurrentNightNumber()))
            {
                Transmission def;
                if (Transmissions.All.TryGetValue(id, out def) && !def.Auto) t.Add(def.Freq);
            }
            foreach (var s in animSignals) if (s != except) t.Add(s.freq);
            foreach (var s in bossSignals.Values) t.Add(s.freq);
            if (call != null) t.Add(call.def.Freq);
            return t;
        }

        /// <summary>Una frecuencia libre: a MIN_GAP kHz de todo lo ocupado y, si se indica, lejos de `awayFrom`.</summary>
        static float PickFrequency(List<float> taken, float? awayFrom)
        {
            float best = 560f;
            float bestScore = -1f;
            for (int tries = 0; tries < 300; tries++)
            {
                float f = 560f + UnityEngine.Random.Range(0, 112) * 10f;
                float gap = float.PositiveInfinity;
                foreach (float x in taken) gap = Mathf.Min(gap, Mathf.Abs(x - f));
                bool far = !awayFrom.HasValue || Mathf.Abs(f - awayFrom.Value) >= 200f;
                if (gap >= MIN_GAP && far) return f;
                if (far && gap > bestScore)
                {
                    best = f;
                    bestScore = gap;
                }
            }
            return best;
        }

        /// <summary>El animatrónico cambia de frecuencia (sin pisar a nadie y lejos de la anterior).</summary>
        public void Retune(CharId c)
        {
            Signal s = animSignals.Find(x => x.who == c);
            if (s == null) return;
            s.freq = PickFrequency(Taken(s), s.freq);
        }

        /// <summary>Señal de un boss en el dial (freq null = quitarla). Se redondea a 10 kHz como en la web.</summary>
        public void SetBossSignal(string key, float? freq, string label = "", float pitch = 80f)
        {
            if (!freq.HasValue) { bossSignals.Remove(key); return; }
            bossSignals[key] = new Signal { kind = Kind.Boss, key = key, label = label, pitch = pitch, freq = Mathf.Round(freq.Value / 10f) * 10f };
        }

        /// <summary>Frecuencia de una señal de boss (o null).</summary>
        public float? BossSignalFreq(string key)
        {
            Signal s;
            return bossSignals.TryGetValue(key, out s) ? s.freq : (float?)null;
        }

        /// <summary>Botón especial junto a CALMAR/REALIMENTAR (null = quitarlo).</summary>
        public void SetSpecial(SpecialAction action) { special = action; }

        IEnumerable<Signal> AllSignals()
        {
            foreach (var s in animSignals) yield return s;
            foreach (var s in bossSignals.Values) yield return s;
            if (call != null) yield return new Signal { kind = Kind.Call, key = "call", label = call.def.Caller, freq = call.def.Freq, pitch = call.def.Pitch };
        }

        Signal Nearest(out float distance)
        {
            Signal best = null;
            distance = float.PositiveInfinity;
            float f = Freq;
            foreach (var s in AllSignals())
            {
                float d = Mathf.Abs(s.freq - f);
                if (d < distance) { distance = d; best = s; }
            }
            return best;
        }

        /// <summary>0..1: cuánto se oye la señal más cercana.</summary>
        public float Strength()
        {
            float d;
            if (Nearest(out d) == null) return 0f;
            return Mathf.Max(0f, 1f - Mathf.Max(0f, d - LOCK_RANGE / 2f) / HEAR_RANGE);
        }

        Signal LockedSignal()
        {
            float d;
            Signal s = Nearest(out d);
            return s != null && d <= LOCK_RANGE ? s : null;
        }

        /// <summary>Animatrónico sintonizado (±LOCK_RANGE) o null.</summary>
        public CharId? Locked()
        {
            Signal s = LockedSignal();
            if (s != null && s.kind == Kind.Anim) return s.who;
            return null;
        }

        /// <summary>Clave de la señal sintonizada ("locutor", "call", una clave de boss...) o null.</summary>
        public string LockedKey()
        {
            Signal s = LockedSignal();
            return s?.key;
        }

        public bool IsTunedTo(CharId c)
        {
            if (!Open) return false;
            Signal s = animSignals.Find(x => x.who == c);
            return s != null && Mathf.Abs(s.freq - Freq) <= LOCK_RANGE;
        }

        /// <summary>¿Está la radio abierta y sintonizada en esa señal de boss?</summary>
        public bool IsTunedToBoss(string key)
        {
            Signal s;
            return Open && bossSignals.TryGetValue(key, out s) && Mathf.Abs(s.freq - Freq) <= LOCK_RANGE;
        }

        bool IsTunedToCall() => Open && call != null && Mathf.Abs(call.def.Freq - Freq) <= LOCK_RANGE;

        // ------------------------------------------------------------------ Controles

        /// <summary>Como canAct de la web: no se toca la radio durante el susto, el apagón o tras el final.</summary>
        public bool CanToggle()
        {
            var office = Night.Office as OfficeController;
            if (office != null && (office.Locked || office.IsDisabled)) return false;
            var hud = FindHud();
            return hud == null || !hud.ShowingEndScreen;
        }

        HudController hudCache;
        HudController FindHud()
        {
            if (hudCache == null) hudCache = FindAnyObjectByType<HudController>();
            return hudCache;
        }

        void Toast(string text, float seconds)
        {
            var hud = FindHud();
            if (hud != null) hud.ShowToast(text, seconds);
        }

        public void Toggle()
        {
            if (!Open && !Powered && !disabled)
            {
                AmbienceController.PlayClick(0.5f);
                Toast("La radio no tiene corriente: reinicia el fusible F3 (CAM 6).", 3f);
                return;
            }
            SetOpen(!Open);
        }

        public void SetOpen(bool open)
        {
            if (open && (disabled || !Powered))
            {
                if (!disabled) AmbienceController.PlayClick(0.5f);
                return;
            }
            if (open == Open) return;
            Open = open;
            AmbienceController.PlayClick(open ? 1.4f : 1.1f);
            if (open)
            {
                TryAssign();
                if (staticSrc.clip != null && !staticSrc.isPlaying) staticSrc.Play();
                if (unlockCursorWhileOpen)
                {
                    hadCursorLock = true;
                    prevLock = Cursor.lockState;
                    prevVisible = Cursor.visible;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
            else
            {
                staticSrc.Stop();
                whisperSrc.Stop();
                whisperSrc.clip = null;
                easterSrc.Stop();
                easterEndsAt = -1f;
                easterDone = false;
                dragging = false;
                if (hadCursorLock)
                {
                    hadCursorLock = false;
                    Cursor.lockState = prevLock;
                    Cursor.visible = prevVisible;
                }
            }
        }

        /// <summary>Apagón: la radio se apaga y deja de funcionar (las llamadas se cortan).</summary>
        public void Disable()
        {
            var tape = TutorialTape.Instance;
            if (tape != null) tape.Stop();
            SetOpen(false);
            disabled = true;
            EndCall();
            pending.Clear();
        }

        public void Tune(float deltaKHz)
        {
            SetFreq(rawFreq + deltaKHz);
        }

        public void SetFreq(float kHz)
        {
            rawFreq = Mathf.Clamp(kHz, FREQ_MIN, DIAL_MAX);
        }

        public void Say(string text)
        {
            feedback = text;
            feedbackUntil = Time.time + 4.5f;
        }

        /// <summary>Botón CALMAR (RadioSystem.doCalm).</summary>
        public void DoCalm()
        {
            float now = Time.time;
            CharId? lk = Locked();
            if (!lk.HasValue) { Say("Sintoniza la voz de un animatrónico para ponerle la sintonía."); return; }
            if (now < calmReadyAt) { Say("La cinta de la sintonía aún se está rebobinando..."); return; }
            calmReadyAt = now + CALM_COOLDOWN;
            CharId c = lk.Value;
            meterFor = c;
            string name = NameOf(c);
            var ais = Night.AI as AISystem;
            bool wandering = ais != null && ais.IsWandering(c);
            int usesBefore = ais != null ? ais.CalmUses(c) : 0;
            bool ok = Night.AI == null || Night.AI.Calm(c);
            AmbienceController.PlayOneShot("jingle", 0.8f);
            if (ok && c == CharId.Coro) SingCoroCode();
            // El Coro fuera de su cabina (camino del generador): la sintonía la devuelve a su sitio.
            if (ok && wandering)
            {
                Say("Suena la sintonía. " + name + " deja de cantar... y vuelve arrastrándose a su cabina.");
                return;
            }
            int uses;
            if (ais != null) uses = usesBefore;
            else
            {
                calmUses.TryGetValue(c, out uses);
                calmUses[c] = uses + 1;
            }
            Say(!ok || uses >= 3
                ? name + " apenas reacciona. Se está acostumbrando a la sintonía."
                : "Suena la sintonía de la emisora. " + name + " deja de moverse, escuchando.");
        }

        // Código del panel del Estudio A (lo explica PARA_QUIEN_QUEDE.TXT, tras la noche 6): tres frecuencias que el Locutor marcó
        // con tonos en el 83 y que recuerdan las tres cabezas del Coro. Una por noche al calmarlo; con las tres, final «El sótano».
        public static readonly (int night, string flag, string voice, string band, string number, string sung)[] CoroCode =
        {
            (7, "coro_baja", "grave", "BAJA", "612", "seis... uno... dos..."),
            (8, "coro_media", "media", "MEDIA", "873", "ocho... siete... tres..."),
            (9, "coro_alta", "aguda", "ALTA", "1404", "uno... cuatro... cero... cuatro..."),
        };

        void SingCoroCode()
        {
            foreach (var k in CoroCode)
            {
                if (k.night != nightNumber || HasFlag(k.flag)) continue;
                pendingFlags.Add(k.flag);
                // (02-12-2026) El número ya no sale en un aviso: Mikel lo apunta solo en la libreta de la mesa (CodeNotebook).
                Toast("El Coro canta con su voz " + k.voice + ": «..." + k.sung + "»", 8f);
                CodeNotebook.Wrote(k.flag);
            }
        }

        /// <summary>¿Se conoce ya ese código (de una noche anterior guardada o de esta)?</summary>
        public static bool KnowsCode(string flag)
        {
            var r = Night.Radio as RadioController;
            return r != null ? r.HasFlag(flag) : Flow.HasFlag(flag);
        }

        /// <summary>Solo pruebas: el Coro "canta" el código de esa noche (como al calmarlo), sin tocar la partida.</summary>
        public void DebugSingCode(int night)
        {
            int saved = nightNumber;
            nightNumber = night;
            SingCoroCode();
            nightNumber = saved;
        }

        /// <summary>Botón REALIMENTAR (RadioSystem.doRepel).</summary>
        public void DoRepel()
        {
            float now = Time.time;
            CharId? lk = Locked();
            if (!lk.HasValue) { Say("Sintoniza la voz de un animatrónico para devolverle el acople."); return; }
            if (now < repelReadyAt) { Say("El amplificador está demasiado caliente."); return; }
            repelReadyAt = now + REPEL_COOLDOWN;
            CharId c = lk.Value;
            string name = NameOf(c);
            // El acople pega un pico en el fusible de la radio; con cualquiera que no sea el Locutor, siempre el máximo.
            if (Night.Power != null) Night.Power.RepelSpike(c != CharId.Locutor);
            AmbienceController.PlayOneShot("feedback", 0.55f);
            bool ok = Night.AI != null && Night.AI.Repel(c);
            if (ok)
            {
                if (c == CharId.Locutor)
                {
                    // Se escapa a otra frecuencia: habrá que volver a buscarlo en el dial.
                    Retune(c);
                    Say("Un acople ensordecedor. " + name + " se aleja... y su voz salta a otra frecuencia.");
                }
                else
                {
                    Say("Un acople ensordecedor. " + name + " se aleja, aturdido.");
                }
            }
            else if (c == CharId.Coro)
            {
                Say(name + " ni se inmuta con el acople. La luz lo espanta; la sintonía (CALMAR) lo devuelve a su cabina.");
            }
            else
            {
                // El enfado lo aplica la IA dentro de Repel (como ai.addAnger en la web).
                Say("No estaba lo bastante cerca. " + name + " se enfada.");
            }
        }

        // ------------------------------------------------------------------ Llamadas

        bool Playing
        {
            get
            {
                if (disabled) return false;
                INightClock clock = Night.Clock;
                if (clock != null && !clock.Running) return false;
                var p = Night.Power as PowerSystem;
                if (p != null && p.IsOutage) return false;
                var hud = FindHud();
                return hud == null || !hud.ShowingEndScreen;
            }
        }

        /// <summary>Programa las llamadas de esta noche (cuando empieza a correr el reloj).</summary>
        void ScheduleCalls()
        {
            callsScheduled = true;
            nightNumber = CurrentNightNumber();
            float total = Transmissions.NightDuration(nightNumber);
            foreach (string id in Transmissions.EventsForNight(nightNumber))
            {
                Transmission def;
                if (!Transmissions.All.TryGetValue(id, out def))
                {
                    Debug.LogWarning("[radio] La llamada '" + id + "' no existe.");
                    continue;
                }
                if (def.Auto) continue; // las cintas las pone TutorialTape
                if (!string.IsNullOrEmpty(def.RequiresFlag) && !HasFlag(def.RequiresFlag)) continue;
                pending.Add(new Pending { def = def, at = def.At * total });
            }
        }

        /// <summary>Entra una llamada ya (también para bosses / depuración).</summary>
        public void StartCall(Transmission def)
        {
            if (def == null || !Playing) return;
            if (def.Auto)
            {
                var t = TutorialTape.Instance;
                if (t != null) t.PlayTransmission(def);
                return;
            }
            // Una cinta no se interrumpe: la llamada espera a que termine.
            var tape = TutorialTape.Instance;
            if (tape != null && tape.Playing)
            {
                pending.Add(new Pending { def = def, at = playTime + 4f });
                return;
            }
            if (call != null) EndCall();
            float now = Time.time;
            call = new ActiveCall
            {
                def = def,
                state = CallState.Ringing,
                ringUntil = now + def.Window,
                nextBeep = now,
                lines = def.Lines,
            };
        }

        public void StartCall(string id)
        {
            Transmission def;
            if (Transmissions.All.TryGetValue(id, out def)) StartCall(def);
        }

        void EndCall()
        {
            if (lineSrc != null) lineSrc.Stop();
            call = null;
        }

        public void Choose(int index)
        {
            ActiveCall c = call;
            if (c == null || c.state != CallState.Choosing || c.def.Choices == null) return;
            if (index < 0 || index >= c.def.Choices.Length) return;
            RadioChoice choice = c.def.Choices[index];
            AmbienceController.PlayClick();
            ApplyEffects(choice.Effects);
            if (call != c) return; // un efecto (kill) pudo cortar la llamada
            if (choice.Reply != null && choice.Reply.Length > 0)
            {
                c.state = CallState.Replying;
                c.lines = choice.Reply;
                c.lineIndex = 0;
                c.chars = 0f;
                c.holdUntil = 0f;
                c.choiceIndex = index;
                c.clipLine = -1;
                c.voiceUntil = 0f;
            }
            else EndCall();
        }

        /// <summary>¿Hay una llamada hablando que se pueda saltar?</summary>
        public bool CanSkipCall => call != null && (call.state == CallState.Talking || call.state == CallState.Replying);

        /// <summary>Salta el resto de la llamada (si tiene respuestas, pasa directamente a elegirla).</summary>
        public void SkipCall()
        {
            ActiveCall c = call;
            if (!CanSkipCall) return;
            lineSrc.Stop();
            c.clipLine = -1;
            if (c.state == CallState.Talking && c.def.Choices != null && c.def.Choices.Length > 0)
            {
                c.lineIndex = c.lines.Length - 1;
                c.chars = c.lines[c.lineIndex].Length;
                c.state = CallState.Choosing;
                c.choiceUntil = Time.time + CHOICE_TIME;
            }
            else EndCall();
        }

        /// <summary>Subtítulo de la llamada sintonizada cuando la radio está cerrada (para la caja de subtítulos).</summary>
        public bool CallSubtitle(out string caller, out string text)
        {
            caller = text = null;
            ActiveCall c = call;
            if (c == null || Open) return false;
            caller = c.def.Caller;
            if (c.state == CallState.Choosing)
            {
                text = "Espera tu respuesta... haz clic en la radio para contestar.";
                return true;
            }
            if (c.state != CallState.Talking && c.state != CallState.Replying) return false;
            if (c.lineIndex >= c.lines.Length) return false;
            string line = c.lines[c.lineIndex];
            text = line.Substring(0, Mathf.Clamp(Mathf.FloorToInt(c.chars), 0, line.Length));
            return true;
        }

        /// <summary>Hay una llamada sonando (esperando a que la sintonices).</summary>
        public bool Ringing => call != null && call.state == CallState.Ringing;

        string LineVoiceId(ActiveCall c) =>
            c.state == CallState.Replying ? c.def.Id + "_c" + c.choiceIndex + "_" + c.lineIndex : c.def.Id + "_" + c.lineIndex;

        void UpdateCall()
        {
            ActiveCall c = call;
            if (c == null) return;
            float now = Time.time;
            switch (c.state)
            {
                case CallState.Ringing:
                    if (now > c.ringUntil)
                    {
                        ApplyEffects(c.def.Missed);
                        Say("Se ha perdido la señal de " + c.def.Freq.ToString("0") + " kHz.");
                        EndCall();
                        return;
                    }
                    if (now >= c.nextBeep)
                    {
                        AmbienceController.PlayOneShot("incoming", 0.6f);
                        c.nextBeep = now + 4f;
                    }
                    if (IsTunedToCall()) c.state = CallState.Talking;
                    break;
                case CallState.Talking:
                case CallState.Replying:
                    // Una vez sintonizada, la llamada sigue hasta el final sin cortes: aunque muevas el dial,
                    // cierres la radio o mires las cámaras, se oye por el altavoz y lleva subtítulos.
                    AdvanceLines(c);
                    break;
                case CallState.Choosing:
                    if (now > c.choiceUntil)
                    {
                        ApplyEffects(c.def.Missed);
                        if (call != c) return;
                        if (c.def.Silence != null && c.def.Silence.Length > 0)
                        {
                            c.state = CallState.Replying;
                            c.lines = c.def.Silence;
                            c.lineIndex = 0; c.chars = 0f; c.holdUntil = 0f; c.choiceIndex = 9; c.clipLine = -1; c.voiceUntil = 0f;
                        }
                        else EndCall();
                    }
                    break;
            }
        }

        void AdvanceLines(ActiveCall c)
        {
            float now = Time.time;
            if (c.lineIndex >= c.lines.Length) return;
            string line = c.lines[c.lineIndex];
            if (c.chars == 0f && c.clipLine != c.lineIndex)
            {
                AudioClip clip = Voice(LineVoiceId(c));
                if (clip != null)
                {
                    lineSrc.Stop();
                    lineSrc.clip = clip;
                    lineSrc.volume = Mathf.Clamp01(1.1f * VoiceVolume * masterVolume);
                    lineSrc.Play();
                    c.clipLine = c.lineIndex;
                    c.voiceUntil = now + clip.length;
                }
                else
                {
                    c.clipLine = c.lineIndex;
                    c.voiceUntil = 0f;
                }
            }
            if (c.chars < line.Length)
            {
                c.chars = Mathf.Min(line.Length, c.chars + TYPE_SPEED * Time.deltaTime);
                // La línea no pasa hasta que termina de hablar.
                if (c.chars >= line.Length) c.holdUntil = Mathf.Max(now + LINE_HOLD, c.voiceUntil + 0.35f);
                return;
            }
            if (now < c.holdUntil) return;
            if (c.lineIndex < c.lines.Length - 1)
            {
                c.lineIndex++;
                c.chars = 0f;
                c.clipLine = -1;
                return;
            }
            c.clipLine = -1;
            // Fin de las líneas.
            if (c.state == CallState.Talking && c.def.Choices != null && c.def.Choices.Length > 0)
            {
                c.state = CallState.Choosing;
                // Hay tiempo para volver a la radio si estabas con las cámaras.
                c.choiceUntil = now + CHOICE_TIME;
            }
            else EndCall();
        }

        // ------------------------------------------------------------------ Efectos y flags

        public bool HasFlag(string f) => pendingFlags.Contains(f) || Flow.HasFlag(f);

        /// <summary>Aplica los efectos de una respuesta / llamada perdida (NightScene.applyEffects).</summary>
        public void ApplyEffects(RadioEffect[] effects)
        {
            if (effects == null) return;
            var ai = Night.AI as AISystem;
            var power = Night.Power as PowerSystem;
            var office = Night.Office as OfficeController;
            foreach (RadioEffect e in effects)
            {
                switch (e.Type)
                {
                    case EffectType.Anger:
                        if (ai != null) ai.AddAnger(e.Who, e.Amount);
                        break;
                    case EffectType.Calm:
                        if (ai != null) ai.Calm(e.Who, e.Amount, e.Seconds);
                        break;
                    case EffectType.Retreat:
                        if (ai != null) ai.Retreat(e.Who);
                        break;
                    case EffectType.ToDoor:
                        if (ai != null) ai.SendToDoor(e.Who);
                        break;
                    case EffectType.Power:
                        if (power != null)
                        {
                            if (e.Amount >= 0f) power.Add(e.Amount);
                            else power.Drain(-e.Amount, null);
                        }
                        if (e.Amount > 0f) Toast("Corriente extra: los fusibles se enfrían un poco.", 3f);
                        break;
                    case EffectType.Flag:
                        pendingFlags.Add(e.Text);
                        break;
                    case EffectType.OpenDoor:
                        if (office != null) office.SetDoor(e.Side, false);
                        break;
                    case EffectType.Kill:
                        EndCall();
                        if (KillRequested != null) KillRequested(e.Who);
                        else if (ai != null) ai.SendToDoor(e.Who);
                        break;
                    case EffectType.Message:
                        Toast(e.Text, 5f);
                        break;
                }
            }
        }

        /// <summary>Guarda en la partida los flags ganados esta noche (solo al sobrevivir, como la web).</summary>
        public void CommitFlags()
        {
            if (flagsCommitted) return;
            flagsCommitted = true;
            if (AutoShot.Active) return;   // las pruebas automáticas no tocan la partida guardada
            foreach (string f in pendingFlags) Flow.SetFlag(f);
        }

        void OnNightEnded(bool survived)
        {
            if (survived) CommitFlags();
            EndCall();
            pending.Clear();
        }

        // ------------------------------------------------------------------ Bucle

        void Update()
        {
            if (!assigned) TryAssign();
            HookPower();

            // Sin fusible de la radio, la radio se apaga.
            if (Open && !Powered) SetOpen(false);

            // La radio se abre con clic sobre ella (OfficeClicks) y se guarda con su ✕ o con clic derecho. R solo en las pruebas.
            if (AutoShot.Active && AutoShot.KeyDown(toggleKey) && CanToggle()) Toggle();
            if (Open && !AutoShot.Active && !PauseMenu.Paused && Input.GetMouseButtonDown(1)) SetOpen(false);

            if (Night.Power != null) Night.Power.SetLoad("radio", Fuse.Radio, Open);

            if (feedback != null && Time.time > feedbackUntil) feedback = null;

            bool playing = Playing;
            if (playing)
            {
                playTime += Time.deltaTime;
                if (!callsScheduled && scheduleCalls) ScheduleCalls();
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    if (playTime < pending[i].at) continue;
                    Transmission def = pending[i].def;
                    pending.RemoveAt(i);
                    StartCall(def);
                }
                UpdateCall();
            }
            else if (call != null && (disabled || (Night.Clock != null && !Night.Clock.Running && callsScheduled)))
            {
                EndCall();
            }

            if (!easterLoaded && (Night.Clock == null || Night.Clock.Running))
            {
                easterLoaded = true;
                if (CurrentNightNumber() == EASTER_NIGHT) easterClip = Night.Clip(EASTER_FILE);
            }

            UpdatePilot();

            if (!Open) return;

            HandleInput();
            UpdateAudio();
        }

        void HookPower()
        {
            if (hookedPower != null) return;
            hookedPower = Night.Power as PowerSystem;
            if (hookedPower != null) hookedPower.Outage += Disable;
        }

        // ------------------------------------------------------------------ Botones

        struct Button
        {
            public Rect rect;
            public string label;
            public bool enabled;
            public Action run;
        }

        readonly List<Button> buttons = new List<Button>();

        List<Button> Buttons()
        {
            buttons.Clear();
            ActiveCall c = call;
            if (c != null && c.state == CallState.Choosing && c.def.Choices != null)
            {
                int n = c.def.Choices.Length;
                float w = (Panel.width - 60f - (n - 1) * 16f) / n;
                for (int i = 0; i < n; i++)
                {
                    int idx = i;
                    buttons.Add(new Button
                    {
                        rect = new Rect(Panel.x + 30f + i * (w + 16f), BTN_Y, w, 46f),
                        label = c.def.Choices[i].Label,
                        enabled = true,
                        run = () => Choose(idx),
                    });
                }
                return buttons;
            }
            buttons.Add(new Button { rect = CalmBtn, label = "CALMAR", enabled = true, run = DoCalm });
            buttons.Add(new Button { rect = RepelBtn, label = "REALIMENTAR", enabled = true, run = DoRepel });
            if (special != null)
            {
                SpecialAction sp = special;
                bool ready = sp.Ready == null || sp.Ready();
                buttons.Add(new Button { rect = SpecialBtn, label = sp.Label, enabled = ready, run = () => { if (sp.Run != null) sp.Run(); } });
            }
            return buttons;
        }

        void HandleInput()
        {
            if (PauseMenu.Paused) return;
            Vector2 m = GuiKit.Mouse;
            bool fine = Freq > FREQ_MAX;
            float wheel = Input.mouseScrollDelta.y;
            // Rueda hacia arriba = sube la frecuencia. Fuera de banda, 1 kHz por paso.
            if (Mathf.Abs(wheel) > 0.01f) Tune(Mathf.Sign(wheel) * Mathf.Max(1f, Mathf.Round(Mathf.Abs(wheel))) * (fine ? 1f : 10f));
            float dt = Time.deltaTime;
            // El dial se mueve con la rueda o arrastrando la aguja (sin flechas: la noche se juega con el ratón).

            if (Input.GetMouseButtonDown(0) && Panel.Contains(m))
            {
                if (CloseBtn.Contains(m)) { SetOpen(false); return; }
                if (Dial.Contains(m)) { dragging = true; SetFromX(m.x); }
                else
                {
                    foreach (Button b in Buttons())
                    {
                        if (!b.rect.Contains(m)) continue;
                        if (b.enabled) b.run();
                        break;
                    }
                }
            }
            if (dragging)
            {
                if (Input.GetMouseButton(0)) SetFromX(m.x);
                else dragging = false;
            }
        }

        void SetFromX(float x)
        {
            float t = Mathf.Clamp01((x - Dial.x) / Dial.width);
            SetFreq(FREQ_MIN + t * (DIAL_MAX - FREQ_MIN));
        }

        // ------------------------------------------------------------------ Audio

        AudioClip Voice(string id)
        {
            AudioClip c;
            if (clipCache.TryGetValue(id, out c)) return c;
            c = Night.Clip("voice/" + id);
            clipCache[id] = c;
            return c;
        }

        void UpdateAudio()
        {
            float d;
            Signal n = Nearest(out d);
            float s = Strength();
            bool easter = UpdateEaster();
            float staticLevel = easter ? 0.06f : 0.35f + 0.65f * (1f - s);
            staticSrc.volume = Mathf.MoveTowards(staticSrc.volume, staticLevel * 0.3f * masterVolume, Time.deltaTime * 3f);

            // Susurro grabado según la sala en que está.
            AudioClip whisper = null;
            if (n != null && n.kind == Kind.Anim && Night.AI != null)
            {
                string id = IdOf(n.who);
                string room = Night.AI.RoomOf(n.who);
                whisper = (room != null ? Voice("w_" + id + "_" + room) : null) ?? Voice("w_" + id + "_default");
            }
            if (whisper != whisperSrc.clip)
            {
                whisperSrc.Stop();
                whisperSrc.clip = whisper;
                whisperNextAt = 0f;
            }
            // Bucle con 1,4 s de silencio entre repeticiones.
            if (whisper != null && Time.time >= whisperNextAt)
            {
                whisperSrc.Play();
                whisperNextAt = Time.time + whisper.length + WHISPER_GAP;
            }
            whisperSrc.volume = (whisper != null ? s * 0.9f : 0f) * VoiceVolume * masterVolume;
        }

        /// <summary>Easter egg: devuelve true mientras suena la canción.</summary>
        bool UpdateEaster()
        {
            if (easterClip == null) return false;
            INightClock clock = Night.Clock;
            bool running = clock == null || clock.Running;
            int hour = clock != null ? Mathf.FloorToInt(clock.Hour) : -1;
            bool tuned = Open && running && hour == EASTER_HOUR && Mathf.Abs(rawFreq - EASTER_FREQ) <= 1.5f;
            if (!tuned)
            {
                easterDone = false;
                easterEndsAt = -1f;
                if (easterSrc.isPlaying) easterSrc.Stop();
                return false;
            }
            if (easterEndsAt > 0f && Time.time >= easterEndsAt)
            {
                // Ya terminó en esta sintonía: no se repite hasta mover el dial.
                easterEndsAt = -1f;
                easterDone = true;
            }
            if (easterEndsAt < 0f && !easterDone)
            {
                easterSrc.clip = easterClip;
                easterSrc.volume = Mathf.Clamp01(1.1f * VoiceVolume * masterVolume);
                easterSrc.Play();
                easterEndsAt = Time.time + easterClip.length;
                Say("Entre la estática, muy lejos... suena una canción.");
            }
            return easterEndsAt > 0f;
        }

        // ------------------------------------------------------------------ Piloto (OfficeOverlay: radioPilot)

        void UpdatePilot()
        {
            if (!pilotLight) return;
            if (!pilotSearched)
            {
                pilotSearched = true;
                Transform t = StationFind.Find("radio_pilot");
                if (t != null)
                {
                    var go = new GameObject("RadioPilotLight");
                    go.transform.SetParent(t, false);
                    pilot = DFLight.Add(go, LightType.Point, 0f);
                    pilot.range = 0.35f;
                    pilot.intensity = 0f;
                    pilot.shadows = LightShadows.None;
                }
            }
            if (pilot == null) return;
            var p = Night.Power as PowerSystem;
            bool outage = disabled || (p != null && p.IsOutage);
            var tape = TutorialTape.Instance;
            float k = 0f;
            Color col = new Color(1f, 0.69f, 0.25f);
            if (!outage && tape != null && tape.Playing) k = 1.6f;
            else if (!outage && Ringing && Mathf.FloorToInt(Time.time * 3f) % 2 == 0) { k = 2f; col = new Color(1f, 0.23f, 0.16f); }
            else if (!outage && Open) k = 0.9f;
            pilot.color = col;
            DFLight.SetLegacy(pilot, k);   // intensidad heredada → candelas (HDRP)
            pilot.enabled = k > 0f;
        }

        // ------------------------------------------------------------------ Dibujo

        string WhisperText(CharId c)
        {
            string id = IdOf(c);
            string room = Night.AI != null ? Night.AI.RoomOf(c) : null;
            if (room == "oficina") return "«...detrás de ti.»";
            // El Coro en su cabina: el susurro cambia según lo asomada que esté (RadioView.renderText).
            var ais = Night.AI as AISystem;
            if (c == CharId.Coro && ais != null)
            {
                AISystem.Animatronic a = ais.Get(c);
                if (a != null && a.Running) return Whispers["coro:pasillo_oeste"];
                if (a != null && room == "archivo" && a.Stage >= NightData.CoroMaxStage - 1)
                    return "«...ya no nos miras... ya no nos miras... ya no nos miras...»";
            }
            string text;
            if (room != null && Whispers.TryGetValue(id + ":" + room, out text)) return text;
            return Whispers[id + ":default"];
        }

        void OnGUI()
        {
            if (!Open) return;
            GuiKit.BeginVirtual();
            Vector2 m = GuiKit.Mouse;
            Rect P = Panel;
            float s = Strength();
            DrawFrontPanel(P, s);
            DrawScope(new Rect(P.x + 30, P.y + 28, 142, 110));
            bool hoverClose = CloseBtn.Contains(m);
            GuiKit.Text("✕", CloseBtn.x + 16, CloseBtn.y + 21, 20, hoverClose ? Color.white : GuiKit.Hex("#8a8378"), 1, false, false);

            DrawText(P);

            // Botones con su recarga.
            float now = Time.time;
            float calmLeft = Mathf.Max(0f, calmReadyAt - now);
            float repelLeft = Mathf.Max(0f, repelReadyAt - now);
            foreach (Button b in Buttons())
            {
                string label = b.label;
                if (label == "CALMAR" && calmLeft > 0f) label += " (" + Mathf.CeilToInt(calmLeft) + ")";
                else if (label == "REALIMENTAR" && repelLeft > 0f) label += " (" + Mathf.CeilToInt(repelLeft) + ")";
                DrawButton(b.rect, label, b.enabled, m);
            }
        }

        // ---- Frontal del receptor (el mismo de la mesa de la oficina): metal oscuro, asas cromadas, rejilla del altavoz,
        // ventana del dial crema con aguja roja, mando grande de sintonía, piloto, mandos pequeños, interruptor y medidor.
        static Texture2D _disc;

        static Texture2D Disc()
        {
            if (_disc != null) return _disc;
            const int N = 64;
            _disc = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - N / 2f) * (x + 0.5f - N / 2f) + (y + 0.5f - N / 2f) * (y + 0.5f - N / 2f));
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(N / 2f - d) * 255));
                }
            _disc.SetPixels32(px);
            _disc.Apply();
            return _disc;
        }

        static void Circle(Vector2 c, float r, Color col)
        {
            var prev = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, 2 * r, 2 * r), Disc());
            GUI.color = prev;
        }

        static void Line(Vector2 a, Vector2 b, float w, Color col)
        {
            var prev = GUI.matrix;
            Vector2 d = b - a;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
            GuiKit.Fill(new Rect(a.x, a.y - w / 2f, d.magnitude, w), col);
            GUI.matrix = prev;
        }

        /// <summary>Mando redondo; deg = hacia dónde apunta su marca (0 = arriba).</summary>
        static void Knob(Vector2 c, float r, float deg, bool chrome, int ridges = 0)
        {
            Circle(c + new Vector2(2, 3), r + 2, new Color(0, 0, 0, 0.6f));
            Circle(c, r, chrome ? GuiKit.Hex("#9a948b") : GuiKit.Hex("#1d1b19"));
            for (int i = 0; i < ridges; i++)
            {
                float a = i * Mathf.PI * 2f / ridges;
                Circle(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r - 3), 2.2f, GuiKit.Hex("#0b0a09"));
            }
            Circle(c - new Vector2(r * 0.25f, r * 0.3f), r * 0.5f, new Color(1, 1, 1, chrome ? 0.22f : 0.05f));
            float rad = deg * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad));
            Line(c + dir * r * 0.35f, c + dir * r * 0.85f, chrome ? 2f : 3f, chrome ? GuiKit.Hex("#2a2826") : GuiKit.Hex("#cfc6b4"));
        }

        static void Screw(Vector2 c)
        {
            Circle(c, 5f, GuiKit.Hex("#5e5952"));
            Line(c - new Vector2(3, 0), c + new Vector2(3, 0), 1.2f, GuiKit.Hex("#2a2724"));
        }

        void DrawFrontPanel(Rect P, float s)
        {
            Color chrome = GuiKit.Hex("#bdb6ab"), chromeDark = GuiKit.Hex("#6f6a63");
            // Asas cromadas a los lados (salen del frontal arriba y abajo).
            foreach (float hx in new[] { P.x - 24f, P.xMax + 10f })
            {
                float inner = hx < P.x ? P.x : P.xMax;
                foreach (float hy in new[] { P.y + 22f, P.yMax - 34f })
                {
                    GuiKit.Fill(new Rect(Mathf.Min(hx, inner), hy, Mathf.Abs(inner - hx) + 14f, 12f), chromeDark);
                    GuiKit.Fill(new Rect(Mathf.Min(hx, inner), hy + 1f, Mathf.Abs(inner - hx) + 14f, 4f), chrome);
                }
                var bar = new Rect(hx, P.y + 22f, 14f, P.height - 44f);
                GuiKit.Fill(bar, chromeDark);
                GuiKit.Fill(new Rect(bar.x + 3f, bar.y, 5f, bar.height), chrome);
            }

            // Carcasa de metal oscuro con bisel.
            GuiKit.Fill(P, GuiKit.Hex("#1b1916", 0.98f));
            GuiKit.Fill(new Rect(P.x, P.y, P.width, 3f), GuiKit.Hex("#3a3630"));
            GuiKit.Fill(new Rect(P.x, P.yMax - 3f, P.width, 3f), GuiKit.Hex("#0a0908"));
            GuiKit.Stroke(P, GuiKit.Hex("#0c0b0a"), 2);
            Screw(new Vector2(P.x + 12, P.y + 12)); Screw(new Vector2(P.xMax - 12, P.y + 12));
            Screw(new Vector2(P.x + 12, P.yMax - 12)); Screw(new Vector2(P.xMax - 12, P.yMax - 12));

            // Rejilla del altavoz.
            var G = new Rect(P.x + 26, P.y + 24, 150, 118);
            GuiKit.Fill(G, GuiKit.Hex("#0d0c0b"));
            for (float y = G.y + 6; y < G.yMax - 4; y += 8f)
                GuiKit.Fill(new Rect(G.x + 6, y, G.width - 12, 4f), GuiKit.Hex("#25221e"));
            GuiKit.Text("KILOHERCIO · OM", G.x, G.yMax + 14, 11, GuiKit.Hex("#7d766b"), 0, true, false);

            // Ventana del dial: marco negro, cristal crema, dos filas de marcas y la aguja roja.
            GuiKit.Fill(new Rect(Dial.x - 7, Dial.y - 7, Dial.width + 14, Dial.height + 14), GuiKit.Hex("#0b0a09"));
            GuiKit.Fill(Dial, GuiKit.Hex("#c9bb96"));
            GuiKit.Fill(new Rect(Dial.x, Dial.y, Dial.width, Dial.height * 0.45f), new Color(1, 1, 1, 0.08f));
            float xBand = Dial.x + ((FREQ_MAX - FREQ_MIN) / (DIAL_MAX - FREQ_MIN)) * Dial.width;
            GuiKit.Fill(new Rect(xBand, Dial.y, Dial.xMax - xBand, Dial.height), new Color(40 / 255f, 30 / 255f, 20 / 255f, 0.25f));
            Color ink = GuiKit.Hex("#3b3226");
            for (int f = 550; f <= (int)DIAL_MAX; f += 25)
            {
                float x = Dial.x + ((f - FREQ_MIN) / (DIAL_MAX - FREQ_MIN)) * Dial.width;
                bool big = f % 100 == 0;
                GuiKit.Fill(new Rect(x, Dial.y + 10, 1f, big ? 12 : 6), ink);
                GuiKit.Fill(new Rect(x, Dial.yMax - (big ? 22 : 12), 1f, big ? 14 : 6), ink);
                if (big && f % 200 == 0 && f < DIAL_MAX) GuiKit.Text(f.ToString(), x, Dial.y + 46, 11, ink, 1, false, false);
            }
            GuiKit.Fill(new Rect(Dial.x + 8, Dial.y + Dial.height / 2f + 8, Dial.width - 16, 1f), ink);
            GuiKit.Text("FUERA DE BANDA", (xBand + Dial.xMax) / 2f, Dial.y + 68, 9, ink, 1, false, false);
            float nx = Dial.x + ((Freq - FREQ_MIN) / (DIAL_MAX - FREQ_MIN)) * Dial.width;
            GuiKit.Fill(new Rect(nx - 1.5f, Dial.y + 2, 3f, Dial.height - 4), GuiKit.Hex("#c4201c"));

            // Mando grande de sintonía (gira con la frecuencia).
            float turn = (Freq - FREQ_MIN) / (DIAL_MAX - FREQ_MIN) * 300f - 150f;
            Knob(new Vector2(P.x + 712, P.y + 76), 50f, turn, false, 28);

            // Fila de abajo: lectura, piloto rojo, mandos cromados, interruptor y medidor de aguja.
            var read = new Rect(Dial.x, Dial.yMax + 14, 140, 34);
            GuiKit.Fill(read, GuiKit.Hex("#0a0908"));
            GuiKit.Text(Freq.ToString("0") + " kHz", read.x + read.width / 2f, read.y + 25, 20, GuiKit.Hex("#f0b050"), 1, true, false);
            bool ringing = Ringing && Mathf.FloorToInt(Time.time * 3f) % 2 == 0;
            Circle(new Vector2(read.xMax + 30, read.center.y), 9f, GuiKit.Hex("#3a0c0a"));
            Circle(new Vector2(read.xMax + 30, read.center.y), 7f, ringing ? GuiKit.Hex("#ff5040") : GuiKit.Hex("#b0231b"));
            Circle(new Vector2(read.xMax + 28, read.center.y - 2), 2.5f, new Color(1, 1, 1, 0.5f));
            Knob(new Vector2(read.xMax + 72, read.center.y), 11f, -40f, true);
            Knob(new Vector2(read.xMax + 112, read.center.y), 11f, 30f, true);
            var sw = new Vector2(read.xMax + 150, read.center.y);
            Circle(sw, 8f, chromeDark);
            Line(sw, sw + new Vector2(4, -16), 5f, chrome);
            var vu = new Rect(Dial.xMax - 78, Dial.yMax + 12, 78, 36);
            GuiKit.Fill(new Rect(vu.x - 4, vu.y - 4, vu.width + 8, vu.height + 8), GuiKit.Hex("#0b0a09"));
            GuiKit.Fill(vu, GuiKit.Hex("#d2c6a2"));
            var pivot = new Vector2(vu.center.x, vu.yMax - 4);
            for (int i = 0; i <= 6; i++)
            {
                float a = (-50f + i * 100f / 6f) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                Line(pivot + d * 24f, pivot + d * 29f, 1f, i >= 5 ? GuiKit.Hex("#b02018") : ink);
            }
            float na = (-50f + 100f * Mathf.Clamp01(s + UnityEngine.Random.Range(-0.02f, 0.02f) * s)) * Mathf.Deg2Rad;
            Line(pivot, pivot + new Vector2(Mathf.Sin(na), -Mathf.Cos(na)) * 30f, 1.5f, GuiKit.Hex("#1a1612"));
            GuiKit.Text("SEÑAL", vu.x + 4, vu.yMax - 4, 8, ink, 0, false, false);
            DrawCalmMeter(new Rect(P.x + 648, P.y + 128, 124, 44), ink);
            GuiKit.Text("rueda o arrastra el dial", P.xMax - 30, TEXT_Y + 2, 10, GuiKit.Hex("#6d675e"), 2, false, false);

            // Pantallita de texto (lo que se oye) sobre los botones.
            GuiKit.Fill(new Rect(P.x + 20, TEXT_Y - 18, P.width - 40, 76), GuiKit.Hex("#0c0b09"));
            GuiKit.Stroke(new Rect(P.x + 20, TEXT_Y - 18, P.width - 40, 76), GuiKit.Hex("#2e2a25"), 1);
        }

        /// <summary>Otra fuente de portadora para el osciloscopio (0 = ninguna, 1 = R. de verdad, 2 = imitador).</summary>
        public System.Func<int> ExternalScope;

        /// <summary>Solo pruebas: forma de la portadora que dibuja ahora el osciloscopio (0 = nada, 1 = estable, 2 = tiembla).</summary>
        public int DebugScope { get; private set; }

        /// <summary>Filtro de suplantación (02-12-2026, noche 7 de la propuesta): con una llamada de «R.» sintonizada, el
        /// osciloscopio de la radio (sobre la rejilla del altavoz) dibuja su portadora. La de 1590 (el R. de verdad) es una
        /// onda limpia y quieta; la de cualquier otra frecuencia tiembla y se desvía. No hay texto: hay que mirarla.</summary>
        void DrawScope(Rect r)
        {
            ActiveCall c = call;
            DebugScope = 0;
            bool real;
            int ext = ExternalScope != null ? ExternalScope() : 0;   // las instrucciones de la noche 7 (R7Instructions)
            if (ext > 0) real = ext == 1;
            else
            {
                if (c == null || c.state == CallState.Ringing || !IsTunedToCall() || c.def.Caller == null || !c.def.Caller.Contains("R.")) return;
                real = Mathf.Abs(c.def.Freq - 1590f) < 1f;
            }
            DebugScope = real ? 1 : 2;
            GuiKit.Fill(r, GuiKit.Hex("#06140c"));
            Color grid = new Color(0.25f, 0.6f, 0.35f, 0.25f), trace = GuiKit.Hex("#8cf0a0");
            for (int i = 1; i < 4; i++) GuiKit.Fill(new Rect(r.x + r.width * i / 4f, r.y, 1f, r.height), grid);
            for (int i = 1; i < 3; i++) GuiKit.Fill(new Rect(r.x, r.y + r.height * i / 3f, r.width, 1f), grid);
            float t = Time.time, cy = r.center.y;
            Vector2 prev = Vector2.zero;
            for (int i = 0; i <= 48; i++)
            {
                float u = i / 48f;
                float amp = r.height * 0.32f, ph = u * Mathf.PI * 6f;
                if (!real)
                {
                    amp *= 0.75f + 0.35f * Mathf.PerlinNoise(t * 3f, u * 4f);
                    ph += t * 2.3f + Mathf.Sin(t * 7f) * 0.6f + (Mathf.PerlinNoise(u * 9f, t * 5f) - 0.5f) * 1.4f;
                }
                var p = new Vector2(r.x + u * r.width, cy - Mathf.Sin(ph) * amp);
                if (i > 0) Line(prev, p, 1.6f, trace);
                prev = p;
            }
            GuiKit.Stroke(r, GuiKit.Hex("#0b0a09"), 2);
        }

        /// <summary>Animatrónico al que apunta el medidor de la sintonía: el sintonizado o, si no hay, el último calmado.</summary>
        CharId? meterFor;

        /// <summary>Solo pruebas: eficacia que marca ahora el medidor de la sintonía (1 = entera).</summary>
        public float DebugCalmMeter { get; private set; } = 1f;

        /// <summary>Medidor de aguja «SINTONÍA» (02-12-2026): el desgaste de CALMAR con el animatrónico sintonizado. Cada uso
        /// baja la aguja (×0,6) y se recupera despacio si no se usa (AISystem.CalmRecovery).</summary>
        void DrawCalmMeter(Rect r, Color ink)
        {
            Signal lk = LockedSignal();
            if (lk != null && lk.kind == Kind.Anim) meterFor = lk.who;
            var ais = Night.AI as AISystem;
            float eff = meterFor.HasValue && ais != null ? ais.CalmEfficacy(meterFor.Value) : 1f;
            DebugCalmMeter = eff;
            GuiKit.Fill(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), GuiKit.Hex("#0b0a09"));
            GuiKit.Fill(r, GuiKit.Hex("#d2c6a2"));
            var pivot = new Vector2(r.center.x, r.yMax - 4);
            for (int i = 0; i <= 6; i++)
            {
                float a = (-55f + i * 110f / 6f) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Sin(a), -Mathf.Cos(a));
                Line(pivot + d * 30f, pivot + d * 36f, 1f, i <= 1 ? GuiKit.Hex("#b02018") : ink);
            }
            float na = (-55f + 110f * Mathf.Clamp01(eff)) * Mathf.Deg2Rad;
            Line(pivot, pivot + new Vector2(Mathf.Sin(na), -Mathf.Cos(na)) * 37f, 1.5f, GuiKit.Hex("#1a1612"));
            GuiKit.Text("SINTONÍA", r.x + 4, r.yMax - 4, 8, ink, 0, false, false);
            if (meterFor.HasValue) GuiKit.Text(NameOf(meterFor.Value).ToUpperInvariant(), r.xMax - 4, r.yMax - 4, 8, ink, 2, false, false);
        }

        void DrawButton(Rect r, string label, bool enabled, Vector2 m)
        {
            bool hover = enabled && r.Contains(m);
            GuiKit.Fill(r, !enabled ? GuiKit.Hex("#1e1c19") : hover ? GuiKit.Hex("#4a4640") : GuiKit.Hex("#33302b"));
            GuiKit.Fill(new Rect(r.x, r.y, r.width, 2f), enabled ? GuiKit.Hex("#8a8378") : GuiKit.Hex("#3a3631"));
            GuiKit.Stroke(r, GuiKit.Hex("#0b0a09"), 2);
            GuiKit.Text(label, r.x + r.width / 2f, r.y + 30, label.Length > 22 ? 15 : 18, enabled ? GuiKit.Hex("#e8dcc0") : GuiKit.Hex("#5e5850"), 1, true, false);
        }

        void DrawText(Rect P)
        {
            float x = P.x + 30;
            float w = P.width - 60;
            ActiveCall c = call;

            // Llamada en curso y sintonizada: las dos últimas líneas.
            if (c != null && c.state != CallState.Ringing && IsTunedToCall())
            {
                string current = c.lineIndex < c.lines.Length
                    ? c.lines[c.lineIndex].Substring(0, Mathf.Clamp(Mathf.FloorToInt(c.chars), 0, c.lines[c.lineIndex].Length))
                    : "";
                string prev = c.lineIndex > 0 && c.lineIndex - 1 < c.lines.Length ? c.lines[c.lineIndex - 1] : null;
                string shown = string.IsNullOrEmpty(prev) ? current : (string.IsNullOrEmpty(current) ? prev : prev + "\n" + current);
                GuiKit.Text("◉ " + c.def.Caller, x, TEXT_Y, 15, GuiKit.Hex("#e05030"), 0, true, false);
                GuiKit.Wrapped(shown, x, TEXT_Y + 22, w, 16, GuiKit.Hex("#f0e0b0"));
                if (c.state == CallState.Choosing) GuiKit.Text("Contesta:", x + w, TEXT_Y, 14, GuiKit.Hex("#c8b27a"), 2, false, false);
                return;
            }

            if (feedback != null)
            {
                GuiKit.Wrapped(feedback, x, TEXT_Y + 10, w, 17, GuiKit.Hex("#f0d890"));
                return;
            }

            Signal lk = LockedSignal();
            if (lk == null)
            {
                bool ringing = c != null && c.state == CallState.Ringing;
                string hint = ringing ? "Señal entrante en " + c.def.Freq.ToString("0") + " kHz..." : "· · · estática · · ·";
                GuiKit.Text(hint, x, TEXT_Y + 26, 17, c != null ? GuiKit.Hex("#e05030") : GuiKit.Hex("#8a7a5a"), 0, false, false);
                return;
            }

            if (lk.kind == Kind.Call && c != null)
            {
                GuiKit.Text("◉ " + c.def.Caller, x, TEXT_Y, 15, GuiKit.Hex("#e05030"), 0, true, false);
                GuiKit.Text("(mantén la frecuencia...)", x, TEXT_Y + 26, 16, GuiKit.Hex("#f0e0b0"), 0, false, false);
                return;
            }

            GuiKit.Text("◉ " + lk.label, x, TEXT_Y, 15, GuiKit.Hex("#e05030"), 0, true, false);
            string text = lk.kind == Kind.Anim
                ? WhisperText(lk.who)
                : lk.label == "EN DIRECTO" ? "«¡...y seguimos EN DIRECTO, oyentes de Kilohercio! La emisión debe continuar.»" : "▓▒░ ░▒▓ ▓▒░ — señal portadora 1610 — ░▒▓ ▓▒░";
            GuiKit.Wrapped(text, x, TEXT_Y + 24, w, 16, GuiKit.Hex("#f0e0b0"));
        }
    }
}
