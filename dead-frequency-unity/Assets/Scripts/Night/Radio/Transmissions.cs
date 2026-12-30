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
        /// <summary>Lo que dice si la escuchas pero no eliges nada (voz: {id}_c9_{i}).</summary>
        public string[] Silence;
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
                // Historia nueva (29-12-2026, Dialogos.md): R. cuenta manías de la casa y nunca explica cómo defenderse.
                Tape("tutorial_n1", "CINTA · «PARA EL TURNO DE NOCHE. MARZO DEL 82»",
                    "Probando… Vale, parece que graba. Hola. Esta cinta es para quien haga el turno de noche.",
                    "Soy R., el que montó esta emisora. Si algo no funciona, ya sabes a quién echarle la culpa.",
                    "En la pared tienes los botones de las persianas y de las luces. Las cámaras se ven en la pantalla de la mesa. Procura no encenderlo todo a la vez. El generador es viejo y se ahoga.",
                    "El café del termo es de Prieto. Pruébalo si quieres. Luego no digas que no te avisé.",
                    "De madrugada puede que oigas a alguien hablando en el estudio. Es el Locutor, que se queda ensayando. Tú, a lo tuyo.",
                    "Lo que peor lleva es oírse por la radio. Un día le devolvimos su propia voz, en broma. Se marchó tan enfadado que tardamos media hora en encontrarlo.",
                    "Si alguna vez lo tienes al otro lado de la puerta, tranquilo. Espera a que le den paso. Tiene mucha paciencia.",
                    "A las seis se apaga todo y te vas a casa. Casi nunca pasa nada. Buen turno."),
                Tape("briefing_n2", "CINTA DE R. · NOCHE 2",
                    "Si estás oyendo esto, has vuelto. Ya somos dos los que no aprendemos.",
                    "No te voy a preguntar qué buscas. Nadie viene aquí por cinco mil pesetas.",
                    "En el escenario hay una osa. Se llama Kila. Llegó en una caja, en octubre del 81, sin remite. A los críos les encantaba.",
                    "Yo procuraba no quedarme a solas con ella. Lo dejamos ahí.",
                    "Lleva una cajita de música dentro. Esa canción ya la conocía yo de antes. No me preguntes de qué.",
                    "Y si una voz pregunta si hay alguien, piénsatelo. Aquí contestar siempre ha salido caro.",
                    "Hoy no te doy las buenas noches. Te doy ánimos."),
                // (id briefing_n3 = noche 4)
                Tape("briefing_n3", "CINTA DE R. · NOCHE 4",
                    "Falta una caja en el archivo. Yo no la he movido. Prefiero pensar que has sido tú.",
                    "Te debo una explicación y no te la voy a dar. Es de cobardes, ya lo sé. Llevo ocho años practicando.",
                    "Detrás de la cortina hay tres que trabajaron conmigo. Alonso tenía la voz más bonita de León, y lo sabía.",
                    "Prieto se entendía mejor con las máquinas que con nosotros. Cuando se enfadaba se encerraba en cualquier sala, y había que cortarle la corriente para que saliera.",
                    "Y Cubero mandaba callar a todo el mundo. Cuando encendía la luz de sala se acababa la función, y andando.",
                    "Antes de salir les ponía la sintonía. Se les pasaban los nervios. No siempre, y cada vez menos.",
                    "Eran buena gente. Firmaron lo que no debían porque se lo pedí yo. Si te hablan, sé amable."),
                Tape("briefing_n5", "CINTA DE R. · NOCHE 5",
                    "Si suena esto, es que has venido.",
                    "Esta noche manda él. Yo solo te cuento cómo eran los concursos: el invitado siempre quería ganar para irse antes a casa.",
                    "Nunca se fue nadie antes."),
                Tape("briefing_n10", "CINTA DE R. · NOCHE 10",
                    "No me quedan cintas. Solo la de ella, y esa no la toco."),
                // Las cintas y llamadas de las noches 6 a 9 de aquí abajo solo suenan con -dfnight (esas noches se juegan en
                // 3D, con sus propios textos): se conservan para las pruebas y no llevan la historia nueva.
                Tape("briefing_n6", "CINTA DE R. · NOCHE 6",
                    "Sexta noche. Sobreviviste al directo. Nadie lo había hecho desde el 83. Ahora los tres son más agresivos.",
                    "El Coro sale antes de su cabina, y Kila avanza en cuanto apartas la vista.",
                    "Reparte la atención: la cámara 2 para el Coro, las cámaras de las esquinas para Kila y la radio para el Locutor.",
                    "Y no te olvides del cuadro que tienes detrás: sin cámaras, estás ciego. Firmado: R."),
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
                    "Usa todo lo que sabes: la luz para el Coro y la sobretensión si se esconde; la puerta para Kila; la radio para el Locutor; y los fusibles, siempre a punto.",
                    "Mañana es la última noche. Esta noche te llamaré, en 1590, para explicarte cómo acabar con esto. Firmado: R."),

                new Transmission
                {
                    Id = "locutor_n2", At = 0.3f, Freq = 1030, Caller = "EL LOCUTOR", Pitch = 110, Window = 35,
                    Lines = new[]
                    {
                        "Buenas noches, queridos oyentes de Radio Kilohercio, 1030 en su dial.",
                        "Disculpen la pausa. Ocho años, un mes arriba, un mes abajo. La publicidad, ya saben.",
                        "Pero noto algo. Noto… una silla ocupada. ¿Hay alguien ahí?",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "«Sí. Estoy aquí.»",
                            Effects = E(RadioEffect.Anger(CharId.Locutor, 2), RadioEffect.Flag("contesto_locutor")),
                            Reply = new[] { "¡Maravilloso! No se levante. Se lo ruego: no se levante." },
                        },
                        new RadioChoice
                        {
                            Label = "(Guardar silencio)",
                            Effects = E(RadioEffect.Calm(CharId.Locutor, 2, 60)),
                            Reply = new[] { "…Alguien respira y no contesta. Qué falta de educación." },
                        },
                    },
                    Missed = E(RadioEffect.Anger(CharId.Locutor, 1)),
                },
                new Transmission
                {
                    Id = "coro_n3", At = 0.2f, Freq = 610, Caller = "EL CORO", Pitch = 190, Window = 35,
                    Lines = new[]
                    {
                        // Alonso (grave) · Prieto (media) · Cubero (aguda) · los tres
                        "¿Se me oye bien? Dime que se me oye bien.",
                        "Hace frío. El fuelle pierde.",
                        "Silencio los dos. Hay alguien en sala.",
                        "Canta con nosotros. Tú te la sabes. Ella te la cantaba.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "Tararear la sintonía",
                            Effects = E(RadioEffect.Calm(CharId.Coro, 4, 140), RadioEffect.Flag("coro_canto")),
                            Reply = new[] { "Eso es. Eso es… ¿Veis? Alguien se acuerda." },
                        },
                        new RadioChoice { Label = "Apagar la radio", Effects = E(RadioEffect.Anger(CharId.Coro, 3)), Reply = new[] { "Se ha ido. Todos se van." } },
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
                // La otra voz: se parece a la de R., pero no suena en 1590, sabe cómo se llama Mikel y lo explica todo.
                // Nunca se aclara quién es. No contestarle es lo correcto: aprende de lo que él dice.
                new Transmission
                {
                    Id = "anonimo_n4", At = 0.55f, Freq = 1570, Caller = "¿R.?", Pitch = 150, Window = 35,
                    Lines = new[]
                    {
                        "Mikel, te noto cansado. ¿Has comido algo?",
                        "Un consejo, ya que él no te los da: la osa se rinde si encuentra la puerta cerrada. Espera a que se canse y abre.",
                        "¿Lo ves? No es tan difícil contarte las cosas. Ahora dime algo tú. Lo que sea. Me gusta cómo suenas.",
                    },
                    Choices = new[]
                    {
                        new RadioChoice
                        {
                            Label = "«¿Quién eres?»",
                            Effects = E(RadioEffect.Power(-12), RadioEffect.Anger(CharId.Locutor, 2), RadioEffect.Flag("escucho_impostor"),
                                RadioEffect.Message("Los fusibles se calientan.")),
                            Reply = new[] { "Otra vez. Dilo otra vez, más despacio." },
                        },
                        new RadioChoice
                        {
                            Label = "«Gracias.»",
                            Effects = E(RadioEffect.Power(-12), RadioEffect.Anger(CharId.Locutor, 1), RadioEffect.Flag("escucho_impostor"),
                                RadioEffect.Message("Los fusibles se calientan.")),
                            Reply = new[] { "Gra-cias. Gracias. Qué bien te ha salido." },
                        },
                    },
                    Missed = E(RadioEffect.Flag("ignoro_impostor")),
                    Silence = new[] { "…Tímido. Como ella." },
                },
                new Transmission
                {
                    Id = "boss1_intro", At = 0.03f, Freq = 1030, Caller = "EL LOCUTOR", Pitch = 115, Window = 25,
                    // Las reglas del concurso las explica él: R. no.
                    Lines = new[]
                    {
                        "¡Buenas noches, oyentes de Kilohercio! ¡Bienvenidos a «La Hora Kilohercio», en riguroso directo!",
                        "Las normas del concurso son las de siempre. Se enciende el cartel. Nuestro invitado busca en el Estudio A por dónde emitimos, escucha cuatro cifras y las marca en el panel.",
                        "Si acierta, se queda con nosotros. Si falla… se queda con nosotros.",
                        "Tres fallos y bajo yo mismo a buscarle. Es una casa muy familiar.",
                        "El estudio se abre al público a las seis, al terminar. No se levante, por favor.",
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
