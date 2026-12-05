// Llamadas de radio y cintas con guion (port de src/game/data/transmissions.ts + communicationEvents de nights.ts).
// Las cintas ("auto") suenan solas por el altavoz (TutorialTape); las llamadas hay que sintonizarlas a tiempo en su
// frecuencia (RadioController) y, a veces, contestar. Voces: Resources/Audio/voice/{id}_{i} y {id}_c{elección}_{i}.
using System.Collections.Generic;

namespace DeadFrequency
{
    public enum EffectType { Anger, Calm, Retreat, ToDoor, Power, Flag, OpenDoor, Kill, Message }

    public sealed class RadioEffect
    {
        public EffectType Type;
        public CharId Who;
        public float Amount;   // anger: delta · calm: cantidad · power: delta (+ enfría, - gasta)
        public float Seconds;  // calm
        public string Text;    // flag / message
        public Side Side;      // openDoor

        public static RadioEffect Anger(CharId c, float d) => new RadioEffect { Type = EffectType.Anger, Who = c, Amount = d };
        public static RadioEffect Calm(CharId c, float a, float s) => new RadioEffect { Type = EffectType.Calm, Who = c, Amount = a, Seconds = s };
        public static RadioEffect Retreat(CharId c) => new RadioEffect { Type = EffectType.Retreat, Who = c };
        public static RadioEffect ToDoor(CharId c) => new RadioEffect { Type = EffectType.ToDoor, Who = c };
        public static RadioEffect Power(float d) => new RadioEffect { Type = EffectType.Power, Amount = d };
        public static RadioEffect Flag(string f) => new RadioEffect { Type = EffectType.Flag, Text = f };
        public static RadioEffect OpenDoor(Side s) => new RadioEffect { Type = EffectType.OpenDoor, Side = s };
        public static RadioEffect Kill(CharId c) => new RadioEffect { Type = EffectType.Kill, Who = c };
        public static RadioEffect Message(string t) => new RadioEffect { Type = EffectType.Message, Text = t };
    }

    public sealed class RadioChoice
    {
        public string Label;
        public RadioEffect[] Effects = new RadioEffect[0];
        public string[] Reply;
    }

    public sealed class Transmission
    {
        public string Id;
        /// <summary>Momento de la noche (0..1 del total) en que entra la señal.</summary>
        public float At;
        public float Freq;
        public string Caller;
        public float Pitch;
        /// <summary>Segundos para sintonizar antes de que se pierda.</summary>
        public float Window;
        /// <summary>Solo aparece si se cumple (flag de partida).</summary>
        public string RequiresFlag;
        /// <summary>Cinta: suena sola por el altavoz, sin sintonizar.</summary>
        public bool Auto;
        public string[] Lines;
        public RadioChoice[] Choices;
        /// <summary>Si no contestas a tiempo (o no sintonizas).</summary>
        public RadioEffect[] Missed = new RadioEffect[0];
    }

    public static class Transmissions
    {
        static Transmission Tape(string id, string caller, params string[] lines) =>
            new Transmission { Id = id, At = 0.01f, Freq = 870, Caller = caller, Pitch = 140, Window = 600, Auto = true, Lines = lines };

        static RadioEffect[] E(params RadioEffect[] e) => e;

        public static readonly Dictionary<string, Transmission> All = Build();

        /// <summary>communicationEvents de nights.ts (por si la NightConfig de Core no los trae).</summary>
        public static readonly string[][] DefaultEvents =
        {
            new[] { "tutorial_n1" },
            new[] { "briefing_n2", "locutor_n2" },
            new string[0],                                   // noche 3: minijuego del archivo (sin llamada)
            new[] { "briefing_n3", "coro_n3", "anonimo_n4" },   // noche 4: la antigua noche 3
            new[] { "briefing_n5", "boss1_intro" },
            new[] { "briefing_n6", "r_n6" },
            new[] { "briefing_n7", "fantasma_n7" },
            new[] { "briefing_n8", "cinta_n8", "fantasma_n8" },
            new[] { "briefing_n9", "r_n9", "fantasma_n9" },
        };

        /// <summary>Eventos de comunicación de la noche: los de la NightConfig activa o, si no hay, los de nights.ts.</summary>
        public static string[] EventsForNight(int night)
        {
            var clock = Night.Clock as NightClock;
            if (clock != null && clock.Config != null && clock.Config.CommunicationEvents != null
                && clock.Config.CommunicationEvents.Length > 0 && clock.Config.NightNumber == night)
                return clock.Config.CommunicationEvents;
            if (night >= 1 && night <= DefaultEvents.Length) return DefaultEvents[night - 1];
            return new string[0];
        }

        /// <summary>Duración total de la noche en segundos reales (para programar con "at").</summary>
        public static float NightDuration(int night)
        {
            var clock = Night.Clock as NightClock;
            if (clock != null && clock.Config != null) return clock.Config.TotalDuration();
            NightConfig cfg = NightData.GetNight(night);
            if (cfg != null && cfg.NightNumber == night) return cfg.TotalDuration();
            // Por defecto (nights.ts): 60 s por hora con los multiplicadores de las horas tardías (noche 1: 45 s).
            float sum = 0f;
            foreach (float m in NightData.LateHoursLonger) sum += m;
            return (night == 1 ? 45f : 60f) * sum;
        }

        static Dictionary<string, Transmission> Build()
        {
            var list = new List<Transmission>
            {
                Tape("tutorial_n1", "CINTA · «PARA EL TURNO DE NOCHE»",
                    "Hola, hola... ¿se oye? Bien. Soy yo, el que te llamó por el anuncio. Bienvenido a la Estación Kilohercio. Te he grabado esta cinta para tu primera noche.",
                    "Lo básico: junto a cada puerta tienes una botonera. El botón de arriba cierra la persiana y la vuelve a abrir. Cerradas tiran mucho del generador, y el generador es muy viejo.",
                    "El botón de abajo enciende la luz de ese pasillo. Y para ver las cámaras, toca la pantalla de la mesa.",
                    "Tu trabajo es vigilarlos. De noche, los animatrónicos de la emisora se mueven. Esta noche solo uno: el Locutor. Una radio vieja con traje y micrófono. Fue la estrella de «La Hora Kilohercio».",
                    "Viene siempre por la izquierda. Cerrar la puerta lo frena, pero no se irá: se quedará ahí, llamando. Solo hay una forma de echarlo: la radio.",
                    "Te hablará con buenos modales. Siempre fue muy educado. Desde el último directo, hace ocho años, no ha dejado de buscar público. No se lo des.",
                    "Para evitar que llegue a tu oficina, enciende la radio de la mesa y busca su voz en el dial. Cuando la tengas, pulsa REPELER. Se marchará y saltará a otra frecuencia, así que tendrás que volver a buscarla.",
                    "El generador tiene tres fusibles: uno para las puertas, otro para las luces y otro para la radio. Cuanto más los uses, antes se funden.",
                    "Si uno se funde, ve a la cámara 6, la del generador, y reinícialo. Si se funden los tres a la vez, te quedas a oscuras.",
                    "Aguanta hasta las seis. Al amanecer vuelven a su sitio, como si no hubiera pasado nada. Mañana te dejo otra cinta. Firmado: R."),
                Tape("briefing_n2", "CINTA DE R. · NOCHE 2",
                    "Hola de nuevo, Mikel. ¿Has descansado bien? Seguro que sí.",
                    "Hoy se despierta Kila. Un oso-radio con una caja musical dentro. Llegó a la emisora en una caja, en el 81. Nadie la había pedido, pero bueno, aquí está.",
                    "Kila puede venir por cualquiera de las dos puertas. No soporta que la miren: mientras la vigiles por las cámaras, no puede moverse. Pero en cuanto apartas la mirada, empieza a correr.",
                    "Cuando llega a la puerta, se queda un buen rato esperando. Ciérrala a tiempo y te salvarás. No es muy amiga de la luz, así que no le ilumines mucho.",
                    "Sigue usando la radio. Cada uno habla en su propia frecuencia, y lo que dicen te da pistas de dónde puede estar.",
                    "Cuando tengas a alguien sintonizado, dale a CALMAR: lo tranquilizará un rato. REPELER lo apartará de la puerta. Pero recuerda: intenta reservarlo para el Locutor, ya que es la única manera de echarlo.",
                    "Si empiezas a recibir una llamada en la radio, ten cuidado con lo que contestas. Además, si oyes una caja de música, no la sigas.",
                    "Suerte esta noche. Firmado: R."),
                Tape("briefing_n3", "CINTA DE R. · NOCHE 4",
                    "Cuarto turno. Anoche lo viste tras la cortina del archivo; hoy el Coro despierta del todo: tres cabezas bajo una misma túnica. Tres voces que nunca llegan a sonar completas.",
                    "También llegó en una caja, en el 83. Fue lo último que entró en esta emisora antes del directo. No abras nunca esa túnica.",
                    "El Coro no recorre los pasillos como los otros. Vive en la cabina del archivo de cintas, la cámara 2, detrás de una cortina.",
                    "La mires o no, se va asomando poco a poco. Cuando la cabina se queda vacía, viene corriendo por el pasillo oeste. Usa CALMAR para que salga de la cortina más despacio, pero no te excedas.",
                    "Cuando llegue a tu puerta, enciéndele la luz, aunque tengas la persiana bajada: es lo único que la espanta, y se irá cantando. No la dejes detrás de la persiana mucho rato: acabará rompiéndola.",
                    "Y cuidado: cuando la echas, no vuelve a su cabina. Va a la sala del generador a destrozarlo. Búscala en la radio y pulsa CALMAR antes de que lo rompa: la sintonía la devuelve a su sitio.",
                    // 02-12: la antigua cinta briefing_n4 no sonaba en ninguna noche y la trampa de 1570 llegaba sin aviso.
                    // Su última frase (audio briefing_n4_3, copiado como briefing_n3_6) cierra ahora esta cinta.
                    "Y otra cosa: esta noche alguien te hablará con una voz muy parecida a la mía. Si no suena en 1590, ¡no la escuches! Ten cuidado, y suerte. Firmado: R."),
                Tape("briefing_n5", "CINTA DE R. · NOCHE 5",
                    "Quinta noche. Es domingo, y los domingos «La Hora Kilohercio» iba en directo. El Locutor no lo ha olvidado.",
                    "Cuando se encienda el cartel ON AIR, se cortarán todas las cámaras menos la del estudio, la 1A.",
                    "En la 1A verás en qué frecuencia emite. Sintonízala: una voz de máquina dictará un código de cuatro cifras. Apúntalo y tecléalo en el panel de la cámara 1A antes de que acabe el directo.",
                    "Si la audiencia lo abandona tres veces, vendrá a buscarte. Y Kila y el Coro siguen despiertos: no te olvides de ellos. Firmado: R."),
                Tape("briefing_n6", "CINTA DE R. · NOCHE 6",
                    "Sexta noche. Sobreviviste al directo. Nadie lo había hecho desde el 83. Ahora los tres son más agresivos.",
                    "El Coro sale antes de su cabina, y Kila avanza en cuanto apartas la vista.",
                    "Reparte la atención: la cámara 2 para el Coro, las cámaras de las esquinas para Kila y la radio para el Locutor.",
                    "Y no abuses de CALMAR: cada vez que lo usas funciona peor. Guárdalo para cuando lo necesites. Firmado: R."),
                Tape("briefing_n7", "CINTA DE R. · NOCHE 7",
                    "Séptima noche. Escucha bien: hay otra voz en el dial que se parece mucho a la mía. Demasiado.",
                    "Si una voz por la radio te pide que abras una puerta, no es la mía. Yo nunca te lo pediría. Y la mía solo suena en 1590.",
                    "Los fusibles se funden más deprisa. Cierra solo cuando veas a alguien, y vigila la cámara 6. Firmado: R."),
                Tape("briefing_n8", "CINTA DE R. · NOCHE 8",
                    "Octava noche. Están muy despiertos: todo pasa más rápido, los pasos, los golpes, los susurros.",
                    "Esta noche entrará una señal antigua: la cinta del último directo, el 13 de noviembre de 1983. Si puedes, escúchala entera.",
                    "Pero no te descuides: mientras escuchas, ellos siguen moviéndose. Firmado: R."),
                Tape("briefing_n9", "CINTA DE R. · NOCHE 9",
                    "Novena noche. Casi lo tienes. Hoy no hay nada nuevo: solo ellos tres, más rápidos que nunca.",
                    "Usa todo lo que sabes: la luz para el Coro y la sintonía si va al generador; la puerta para Kila; la radio para el Locutor; y los fusibles, siempre a punto.",
                    "Mañana es la última noche. Esta noche te llamaré, en 1590, para explicarte cómo acabar con esto. Firmado: R."),

                new Transmission
                {
                    Id = "locutor_n2", At = 0.3f, Freq = 1030, Caller = "EL LOCUTOR", Pitch = 110, Window = 35,
                    Lines = new[]
                    {
                        "Buenas noches, queridos oyentes de Radio Kilohercio, 1030 en su dial.",
                        "Perdonad el silencio de estos años. Hemos tenido algunos problemas técnicos. Pero la emisión debe continuar.",
                        "Decidme, queridos oyentes... ¿hay alguien ahí?",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "«Sí. Estoy aquí.»",
                            Effects = E(RadioEffect.Anger(CharId.Locutor, 2), RadioEffect.Flag("contesto_locutor")),
                            Reply = new[] { "¡Maravilloso! Maravilloso. Te contaré un secreto, ya que eres tan amable:", "Hay alguien en esta estación que no quiere que el programa vuelva. Pero a mí no me van a olvidar." },
                        },
                        new RadioChoice
                        {
                            Label = "(Guardar silencio)",
                            Effects = E(RadioEffect.Calm(CharId.Locutor, 2, 60)),
                            Reply = new[] { "...Silencio. Siempre he odiado el silencio en antena." },
                        },
                    },
                    Missed = E(RadioEffect.Anger(CharId.Locutor, 1)),
                },
                new Transmission
                {
                    Id = "coro_n3", At = 0.2f, Freq = 610, Caller = "EL CORO", Pitch = 190, Window = 35,
                    Lines = new[] { "Mmmmm... mmmmmm...", "Tres voces, un solo cuerpo. Y aun así... nos sentimos vacíos.", "Canta con nosotros. La sintonía. ¿Te la sabes?" },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "Tararear la sintonía",
                            Effects = E(RadioEffect.Calm(CharId.Coro, 4, 140), RadioEffect.Flag("coro_canto")),
                            Reply = new[] { "...Sí. Sí. Así... así casi estamos completos.", "Todo está frío... todo se oscurece... seguimos aquí... los tres." },
                        },
                        new RadioChoice { Label = "Apagar la radio", Effects = E(RadioEffect.Anger(CharId.Coro, 3)) },
                    },
                    Missed = E(RadioEffect.Anger(CharId.Coro, 2)),
                },
                new Transmission
                {
                    Id = "locutor_n4", At = 0.18f, Freq = 1030, Caller = "EL LOCUTOR", Pitch = 105, Window = 30,
                    Lines = new[]
                    {
                        "Buenas noticias, querido oyente. ¡Tengo buenas noticias!",
                        "«La Hora Kilohercio» vuelve. Mañana, en directo... y contigo.",
                        "Dime, oyente... ¿nos acompañarás?",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "«Te esperaré.»",
                            Effects = E(RadioEffect.Anger(CharId.Locutor, 2), RadioEffect.Anger(CharId.Mascota, 1)),
                            Reply = new[] { "¡QUÉ BUENAS NOTICIAS! Te guardaré el mejor asiento del auditorio." },
                        },
                        new RadioChoice
                        {
                            Label = "«Déjame en paz.»",
                            Effects = E(RadioEffect.Retreat(CharId.Locutor), RadioEffect.Calm(CharId.Locutor, 4, 90)),
                            Reply = new[] { "¿Por qué, oyente? ¿Por qué nos repeles? ¡¿POR QUÉ?! La emisión debe continuar." },
                        },
                    },
                    Missed = E(RadioEffect.Anger(CharId.Locutor, 2)),
                },
                // La otra voz: se parece a la de R., pero no suena en 1590 (R. avisó en su cinta: «¡No la escuches!»).
                // Nunca se aclara quién es. Ignorarla es lo correcto.
                new Transmission
                {
                    Id = "anonimo_n4", At = 0.55f, Freq = 1570, Caller = "¿R.?", Pitch = 150, Window = 35,
                    Lines = new[]
                    {
                        "Si me oyes... no te fíes de ninguna voz de esta emisora. Ni siquiera de la mía.",
                        "Soy yo. El que te llamó por el anuncio. El que te deja las cintas.",
                        "He desviado algo de corriente del transmisor a tu generador. Aguanta.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "«¿Quién eres?»",
                            Effects = E(RadioEffect.Power(-12), RadioEffect.Anger(CharId.Locutor, 2), RadioEffect.Flag("escucho_impostor"),
                                RadioEffect.Message("La voz termina en un chirrido metálico. Los fusibles se calientan. Sonaba como R... pero no estaba en 1590.")),
                            Reply = new[]
                            {
                                "Me llamaban R. Fundé esta emisora. Construí lo que ahora te persigue.",
                                "Estaba aquí la noche del directo, cuando el público dejó de aplaudir... y los altavoces siguieron aplaudiendo solos. Recuerda bien mi voz. Hay quien sabe imitarla.",
                            },
                        },
                        new RadioChoice
                        {
                            Label = "«Gracias.»",
                            Effects = E(RadioEffect.Power(-12), RadioEffect.Anger(CharId.Locutor, 1), RadioEffect.Flag("escucho_impostor"),
                                RadioEffect.Message("La voz se ríe con un zumbido metálico. Los fusibles se calientan. No sonaba en 1590.")),
                            Reply = new[] { "No me des las gracias. Solo aguanta. Hay cosas de esta casa que él no te va a contar. Yo sí. Pronto." },
                        },
                    },
                    Missed = E(RadioEffect.Flag("ignoro_impostor")),
                },
                new Transmission
                {
                    Id = "boss1_intro", At = 0.03f, Freq = 1030, Caller = "EL LOCUTOR", Pitch = 115, Window = 25,
                    Lines = new[]
                    {
                        "¡Buenas noches, oyentes de Kilohercio! ¡BIENVENIDOS A LA HORA KILOHERCIO, en directo! Ocho años sin vernos... pero la emisión debe continuar.",
                        "Hoy tenemos un invitado muy especial. Nuestro... querido... OYENTE. ¡Un aplauso, por favor!",
                        "Cuando mi cartel se encienda, sintoniza mi emisión. La frecuencia está en el Estudio A.",
                        "Te espero allí. Si me dejas sin audiencia... pasará lo mismo que la última vez. No te preocupes: solo he ampliado al personal.",
                    },
                },
                new Transmission
                {
                    Id = "r_n6", At = 0.25f, Freq = 1590, Caller = "R. · 1590", Pitch = 150, Window = 35,
                    Lines = new[]
                    {
                        "Sobreviviste al directo. Nadie lo había hecho.",
                        "Escucha: el Coro odia que no la miren. Si oyes pasos corriendo por el oeste, enciende la luz de esa puerta. Cuando se vaya cantando, sintonízala antes de que llegue al generador.",
                        "Y otra cosa: si una voz te pide que abras una puerta, no es la mía. Yo nunca te lo pediría. Yo solo hablo en 1590.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "«¿Qué pasó en el 83?»",
                            Effects = E(RadioEffect.Flag("r_historia"), RadioEffect.Flag("r_identidad")),
                            Reply = new[]
                            {
                                "Él dijo que solo había ampliado al personal. Luego, en 1610, todos los altavoces repitieron los mismos aplausos durante más de una hora.",
                                "Cuando por fin callaron, en el auditorio ya no quedaba público. Y ellos estaban otra vez en su sitio.",
                            },
                        },
                        new RadioChoice { Label = "(Cortar)" },
                    },
                },
                // Otra vez la otra voz (fuera de 1590). Ambigua a propósito.
                new Transmission
                {
                    Id = "fantasma_n7", At = 0.45f, Freq = 1580, Caller = "¿R.?", Pitch = 128, Window = 30,
                    Lines = new[]
                    {
                        "Soy yo, R. Escúchame bien, que no hay tiempo.",
                        "La persiana izquierda tiene un cortocircuito. Está cargada. Si sigue bajada, la oficina entera va a arder contigo dentro.",
                        "Ábrela. Ahora. Confía en mí... como has confiado en mis cintas.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "Abrir la puerta izquierda",
                            Effects = E(RadioEffect.OpenDoor(Side.Left), RadioEffect.ToDoor(CharId.Locutor), RadioEffect.Message("La voz se ríe. No sonaba en 1590.")),
                            Reply = new[] { "Gracias, oyente. Ya voy." },
                        },
                        new RadioChoice
                        {
                            Label = "«Tú no eres R.»",
                            Effects = E(RadioEffect.Flag("no_engañado"), RadioEffect.Power(8), RadioEffect.Anger(CharId.Locutor, 2)),
                            Reply = new[] { "...Chico listo. ¿Seguro? Quizá soy más él que él mismo.", "(La interferencia devuelve algo de corriente al generador.)" },
                        },
                    },
                    Missed = E(RadioEffect.Flag("no_engañado")),
                },
                // (02-12-2026) La otra voz vuelve en las noches 8 y 9 (propuesta: «se arrastra a la 8 y la 9»). En el
                // osciloscopio de la radio su portadora tiembla; la de R. en 1590, no.
                new Transmission
                {
                    Id = "fantasma_n8", At = 0.7f, Freq = 1570, Caller = "¿R.?", Pitch = 124, Window = 30,
                    Lines = new[]
                    {
                        "Mikel. Soy R. Esa cinta del 880 no es para ti. Apaga la radio y que no te oigan respirar.",
                        "Apágala. Yo vigilo por ti.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "Apagar la radio",
                            Effects = E(RadioEffect.Power(-10), RadioEffect.Anger(CharId.Coro, 2), RadioEffect.Message("Silencio. Demasiado silencio. En 1590 nadie ha dicho nada.")),
                            Reply = new[] { "Así me gusta. Quieto. Escuchando." },
                        },
                        new RadioChoice
                        {
                            Label = "«Tú no eres R.»",
                            Effects = E(RadioEffect.Flag("no_engañado"), RadioEffect.Power(6), RadioEffect.Anger(CharId.Locutor, 1)),
                            Reply = new[] { "(Un chasquido. La portadora se deshace en estática.)" },
                        },
                    },
                    Missed = E(RadioEffect.Flag("no_engañado")),
                },
                new Transmission
                {
                    Id = "fantasma_n9", At = 0.62f, Freq = 1580, Caller = "¿R.?", Pitch = 132, Window = 30,
                    Lines = new[]
                    {
                        "Soy yo. Escucha: el Coro va a reventar la persiana derecha desde dentro.",
                        "Súbela antes de que salte. Hazme caso esta última vez.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "Abrir la puerta derecha",
                            Effects = E(RadioEffect.OpenDoor(Side.Right), RadioEffect.ToDoor(CharId.Mascota), RadioEffect.Message("Algo pequeño se arrastra hacia la puerta. La voz no sonaba en 1590.")),
                            Reply = new[] { "Buen chico. Ya va para allá." },
                        },
                        new RadioChoice
                        {
                            Label = "«Tú no eres R.»",
                            Effects = E(RadioEffect.Flag("no_engañado"), RadioEffect.Power(8), RadioEffect.Anger(CharId.Locutor, 2)),
                            Reply = new[] { "...Pronto no habrá diferencia, Mikel. Pronto todas las voces serán la misma." },
                        },
                    },
                    Missed = E(RadioEffect.Flag("no_engañado")),
                },
                new Transmission
                {
                    Id = "cinta_n8", At = 0.35f, Freq = 880, Caller = "CINTA 13/11/1983", Pitch = 120, Window = 40,
                    Lines = new[]
                    {
                        "[Aplausos. Una sintonía.] «¡Buenas noches, Kilohercio! Esta noche, en directo, un programa muy especial.»",
                        "«Nuestro querido R. no ha podido acompañarnos. No se preocupen: he ampliado al personal.»",
                        "[Un zumbido grave en 1610. Alguien grita al fondo.] «...La emisión debe continuar.»",
                        "[Los aplausos se repiten. Cada vez más lentos. Cada vez más iguales.]",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "Seguir escuchando",
                            Effects = E(RadioEffect.Flag("cinta_escuchada"), RadioEffect.Anger(CharId.Coro, 1)),
                            Reply = new[] { "«Público, no se vayan... no se vayan...» [Debajo de los aplausos, muy lejos, alguien golpea una puerta.]" },
                        },
                        new RadioChoice { Label = "Parar la cinta" },
                    },
                },
                new Transmission
                {
                    Id = "r_n9", At = 0.3f, Freq = 1590, Caller = "R. · 1590", Pitch = 150, Window = 35,
                    Lines = new[]
                    {
                        "Mañana es la última noche. La señal vuelve cada noviembre... y mañana será más fuerte que nunca.",
                        "Cuando el transmisor se encienda solo, la señal va a intentar emitir a través de ti.",
                        "Búscala en el dial y pulsa PURGAR. Invierte su fase. Una y otra vez, hasta las seis.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice { Label = "«¿Y si falla?»", Effects = E(RadioEffect.Flag("r_plan")), Reply = new[] { "Entonces mañana el nuevo locutor serás tú. Y nadie sabrá que estuviste aquí." } },
                        new RadioChoice { Label = "«Lo haré.»", Effects = E(RadioEffect.Flag("r_plan")), Reply = new[] { "Buena suerte. Y si esa otra voz te ofrece un camino, no lo sigas. No me busques." } },
                    },
                },
            };
            var d = new Dictionary<string, Transmission>();
            foreach (var t in list) d[t.Id] = t;
            return d;
        }
    }
}
