// Port de src/game/data/narrative.ts: narrativa entre noches (titulares, recortes de prensa,
// transmisiones y escenas de investigación) y finales.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public enum PageKind { Title, Newspaper, Transmission, Investigation, Text }

    public class InvestigationItem
    {
        public string label, title, text;
        /// <summary>Flag de partida que se activa al leerlo (puede ser null).</summary>
        public string flag;

        public InvestigationItem(string label, string title, string text, string flag = null)
        {
            this.label = label; this.title = title; this.text = text; this.flag = flag;
        }
    }

    /// <summary>Página de un interludio. Solo se usan los campos de su tipo.</summary>
    public class Page
    {
        public PageKind kind;
        // title / transmission
        public string[] lines;
        public string sub;
        // newspaper
        public string paper, date, headline, body;
        // transmission
        public string from, freq;
        /// <summary>Llamada por radio cara a cara: retrato de R (silueta) a la izquierda y de Mikel a la derecha.</summary>
        public bool call;
        // investigation / text
        public string title, intro, text;
        public InvestigationItem[] items;
        public int minRead;

        public static Page TitleP(string[] lines, string sub = null) => new Page { kind = PageKind.Title, lines = lines, sub = sub };
        public static Page Newspaper(string paper, string date, string headline, string body) =>
            new Page { kind = PageKind.Newspaper, paper = paper, date = date, headline = headline, body = body };
        public static Page Transmission(string from, string freq, params string[] lines) =>
            new Page { kind = PageKind.Transmission, from = from, freq = freq, lines = lines };
        public static Page Call(string from, string freq, params string[] lines) =>
            new Page { kind = PageKind.Transmission, from = from, freq = freq, lines = lines, call = true };
        public static Page Investigation(string title, string intro, int minRead, params InvestigationItem[] items) =>
            new Page { kind = PageKind.Investigation, title = title, intro = intro, minRead = minRead, items = items };
        public static Page TextP(string title, string text) => new Page { kind = PageKind.Text, title = title, text = text };
    }

    public static class NarrativeData
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { Flow.NarrativeLookup = Has; }

        public static bool Has(string id) => id != null && Interludes.TryGetValue(id, out var p) && p != null && p.Length > 0;

        public static Page[] Get(string id) => id != null && Interludes.TryGetValue(id, out var p) ? p : null;

        /// <summary>Orden para probar la escena suelta.</summary>
        public static readonly string[] TestOrder =
        {
            "after1", "after2", "after3", "after4", "after5", "after6", "after7", "after8", "after9",
            "ending_good", "ending_bad", "beta_end",
        };

        static InvestigationItem Item(string label, string title, string text, string flag = null) => new InvestigationItem(label, title, text, flag);

        // Textos según Docs/guion_fase1.md (guion nuevo). Las páginas de tipo Transmission con voz grabada
        // (Resources/Story/Voice/i_<id>_<página>_<línea>) conservan su índice y su número de líneas:
        // after1[0]·6, after3[1]·4, after4[0]·4, after7[0]·4, after9[0]·4, ending_good[0]·3, ending_bad[0]·3.
        // La intro conserva 3 páginas (una por paso de IntroDirector: periódico, oferta, puerta).
        public static readonly Dictionary<string, Page[]> Interludes = new Dictionary<string, Page[]>
        {
            ["intro"] = new[]
            {
                Page.Newspaper(
                    "EL DIARIO DEL VALLE",
                    "San Martín del Valle (León) · Martes, 12 de noviembre de 1991 · 100 pesetas",
                    "OCHO AÑOS DEL SILENCIO DE KILOHERCIO",
                    "Mañana se cumplen ocho años de la última emisión de «La Hora Kilohercio». La noche del 13 de noviembre de 1983, " +
                    "durante un directo con público en el auditorio de la emisora, todos los receptores sintonizados en el 1030 de onda media " +
                    "emitieron la misma pista de aplausos durante más de una hora. Cuando la Guardia Civil entró en el edificio, no encontró supervivientes ni a nadie que pudiera explicar lo ocurrido. " +
                    "El fundador de la emisora, conocido en antena como «R», desapareció esa noche y sigue en busca y captura como principal sospechoso. " +
                    "El juzgado de Ponferrada precintó el estudio y la Estación Kilohercio permanece cerrada desde entonces. Los vecinos aseguran que, algunas madrugadas, todavía se oye música dentro."),
                Page.TextP(
                    "Anuncios por palabras · El Diario del Valle",
                    "SE BUSCA VIGILANTE NOCTURNO para la antigua Estación Kilohercio.\n" +
                    "Turno de 00:00 a 06:00. Vigilancia por circuito cerrado. Se valorará experiencia con equipos de radio. Pago semanal.\n" +
                    "Los muñecos del espectáculo permanecen en el edificio. No es necesario tocarlos.\n" +
                    "Interesados, escribir al Apartado de Correos 1030, San Martín del Valle (León).\n\n" +
                    "Echaste la carta al buzón esa misma tarde.\n" +
                    "Al llegar a casa, el teléfono ya estaba sonando.\n" +
                    "Una voz vieja, cansada, con un zumbido de fondo:\n" +
                    "«Mikel. Estás contratado. Empiezas esta noche.»\n\n" +
                    "No le habías dado tu número a nadie."),
                Page.TitleP(new[] { "ESTACIÓN KILOHERCIO" }, "Ocho años después"),
            },

            ["after1"] = new[]
            {
                // 06:02, en la oficina: la radio de la mesa se enciende sola en 1590 (por eso «el cheque en el cajón»).
                Page.Call("RADIO DE LA OFICINA · 06:02", "1590",
                    "«¿Hola? ¿Hola? ¿Se me escucha? Felicidades, has aguantado la primera noche. Sabía que tú serías el indicado.»",
                    "«Como habrás notado, ese viejo generador casi no aguanta ya: apenas usas un poco la electricidad y ya se funde. Así que recuerda: no tengas mucho tiempo cerradas esas puertas.»",
                    "«Esta noche la radio hará ruidos. Hay más de una voz en el dial. Si oyes susurrar desde un pasillo, es que probablemente estará ahí. Siempre dice dónde está, así que estate atento.»",
                    "«Yo siempre andaré por la frecuencia 1590. Siempre. Apúntalo donde no se te borre.»",
                    "«Sé que probablemente tendrás bastantes preguntas, Mikel. Pero no te preocupes: todo se irá contestando a su debido tiempo. Descansa. Nos vemos.»",
                    "«Ah, y antes de que se me olvide: te he dejado tu primer cheque en el cajón. Cógelo cuando termines. Descansa, mañana será un día duro.»"),
                // Por qué vuelve: nadie le cree y le pagan. (Sin voz grabada: se puede tocar.)
                Page.TextP(
                    "Cuartel de la Guardia Civil · 8:10",
                    "Antes de dormir pasaste por el cuartel. El guardia de la puerta te escuchó, miró el reloj y te dijo que en Kilohercio " +
                    "solo quedan muñecos viejos y ratas, y que el edificio está precintado por el juzgado: si no te gusta el trabajo, no vuelvas.\n\n" +
                    "Al salir le oíste reírse con el otro guardia: «El de los muñecos». Mañana lo sabrá medio pueblo.\n\n" +
                    "En el bolsillo llevas el cheque que había en el cajón de la oficina. Cinco mil pesetas, al portador, y una nota: «Por la primera noche. — R.»\n\n" +
                    "Llevas ocho meses en el paro. Y si no vuelves, el loco serás tú. Esta noche vuelves."),
            },

            ["after2"] = new[]
            {
                // Mikel encuentra el tubo en el archivo (guion definitivo); en la noche 3 vuelve a por las hojas que faltan (ArchivoNight).
                Page.Investigation(
                    "EL TUBO DE PLANOS",
                    "A las seis, antes de irte, bajas al archivo de cintas. La puerta está entreabierta. En la estantería C, entre bobinas sin etiquetar, " +
                    "hay un tubo de cartón con una etiqueta vieja: «ARCHIVO · ESTANTERÍA C». Dentro, tres planos enrollados. Ninguno está firmado. Faltan las hojas siguientes.",
                    1,
                    Item("Plano: el Locutor", "PLANO P.R.E.0.V · «EL LOCUTOR»",
                        "Presentador Robotizado de Elevado pensamiento 0 Volátil. Letra limpia, de ingeniero.\n" +
                        "Materiales: chasis de acero, receptor de válvulas, cinta magnética para la memoria, 46 servomotores. Método: grabar cada programa y dejar que aprenda.\n\n" +
                        "Ficha grapada al plano: \"Se planta delante de la puerta y espera a que le des paso. Cerrarle no basta. " +
                        "Solo se marcha si le echas con la radio.\""),
                    Item("Plano: Kila", "PLANO SIN NÚMERO · «KILA»",
                        "Otra letra. Torcida, apretada, como escrita a oscuras. Oso-radio con caja de música.\n" +
                        "Materiales: costillas, veinticuatro. Un fémur, largo, para la palanca. Pelo largo, castaño. Dos ojos que todavía sepan mirar.\n\n" +
                        "Ficha grapada al plano: \"Se congela mientras la miras. Si apartas la vista, avanza. " +
                        "La luz no la detiene: no soporta sentirse observada, pero solo una puerta cerrada la para.\"",
                        "ficha_kilo"),
                    Item("Plano: el Coro", "PLANO SIN NÚMERO · «EL CORO»",
                        "La misma letra errática. Tres cabezas, una túnica.\n" +
                        "Materiales: tres cuellos enteros, con la garganta. Un fuelle. Una túnica larga, para que no se vean las costuras. Que canten. Que aplaudan.\n\n" +
                        "Ficha grapada al plano: \"Se asoma por la cortina del archivo, despacio, la mires o no. Vigílalo para verle venir. " +
                        "Le asusta la luz. Si se impacienta, rompe la persiana o sabotea el generador.\"",
                        "parte_coro")),
            },

            ["after3"] = new[]
            {
                Page.Newspaper(
                    "EL DIARIO DEL VALLE",
                    "Recortes guardados en una carpeta del archivo · 1981-1983",
                    "SIN RASTRO DE LA JOVEN VISTA POR ÚLTIMA VEZ EN RADIO KILOHERCIO",
                    "(Septiembre de 1981) Irene, de 24 años, entró en los estudios de la emisora una tarde y no volvió a salir. " +
                    "Esa misma noche alguien llamó con su nombre: dijo que estaba bien, que no la buscaran.\n" +
                    "(Mayo de 1982) La emisora reduce plantilla. Dos trabajadores despedidos no han regresado a sus domicilios.\n" +
                    "(Enero de 1983) Desaparece un tercer empleado. «La Hora Kilohercio» ha perdido la mitad de sus oyentes en un año."),
                Page.Transmission("SEÑAL SIN IDENTIFICAR", "1610 kHz",
                    "[aplausos]",
                    "[aplausos idénticos, una y otra vez]",
                    "«Mikel... soy yo. Ya sé que esta no es mi frecuencia. Aquí se me oye mejor.»",
                    "«No hagas caso a lo que oigas en 1590 esta noche. Yo puedo sacarte de ahí.»"),
                // La invitación del Locutor al directo llega al acabar la noche 3 (el archivo), por el walkie de Mikel.
                Page.Transmission("RADIO KILOHERCIO", "1030 kHz",
                    "[El walkie se enciende solo. Una sintonía alegre, demasiado limpia.]",
                    "«¡Buenas noches, oyentes de Kilohercio!»",
                    "«La Hora Kilohercio vuelve. En directo. Contigo, Mikel.»",
                    "«Pasado mañana a medianoche. Te he guardado el mejor asiento: el del invitado. La emisión debe continuar.»"),
            },

            ["after4"] = new[]
            {
                Page.Transmission("CINTA SIN ETIQUETA · firmada «R.»", null,
                    "«Si estás oyendo esto, mañana es la noche del directo. No se ha perdido ni uno desde el 83.»",
                    "«El Locutor pondrá la emisora en antena y buscará a alguien que le escuche. Si nadie le escucha... sale a buscar público.»",
                    "«Cuando se encienda el cartel ON AIR, mira la cámara del Estudio A: allí pone en qué frecuencia emite. Sintonízala, escucha el código y tecléalo en el panel del estudio.»",
                    "«Las demás cámaras no te servirán mientras emita. Escucha los pasos. Y aguanta hasta que se acabe el programa.»"),
            },

            ["after5"] = new[]
            {
                Page.TitleP(new[] { "FIN DEL DIRECTO" }, "A las seis, la puerta principal no abre."),
                Page.TextP(
                    "06:04",
                    "La puerta principal tiene cerradura eléctrica, como todas las de la emisora. No responde.\n" +
                    "En el walkie, en 1030, la voz del Locutor: «El invitado no se marcha hasta que termine la temporada. La emisión debe continuar.»\n\n" +
                    "El teléfono de la oficina da tono, pero marques el número que marques acabas oyendo el mismo zumbido. " +
                    "Las ventanas que dan a la calle están tapiadas desde el 83.\n\n" +
                    "Sobre la mesa hay una caja que anoche no estaba: agua, latas, pilas, una manta.\n" +
                    "Alguien sabía que no ibas a salir.\n\n" +
                    "Y en 1590, R. Siempre en 1590. Si alguna vez oyes su voz en otra frecuencia... no es del todo él."),
                Page.TitleP(new[] { "CAPÍTULO 2" }, "Las tres voces"),
            },

            ["after6"] = new[]
            {
                Page.Investigation(
                    "EL TERMINAL DE LA SALA DE CONTROL",
                    "El terminal ha arrancado solo. Nadie lo ha enchufado. Una lista de ficheros parpadea en verde.",
                    1,
                    Item("REGISTRO_EMISION_13-11-83.TXT", "REGISTRO DE EMISIÓN · 13/11/1983",
                        "23:58 Inicio de «La Hora Kilohercio». Público en el auditorio: 64.\n" +
                        "00:04 El Locutor toma el micrófono sin pauta: «La emisión debe continuar.»\n" +
                        "00:05 R ordena cortar la señal. El transmisor no responde.\n" +
                        "00:06 «No se preocupen. Solo he ampliado al personal.»\n" +
                        "00:09 Interferencia. Todos los altavoces emiten la misma pista de aplausos.\n" +
                        "01:17 Fin de los aplausos.\n01:18 Sin respuesta desde el auditorio.",
                        "registro_leido"),
                    Item("PLANTILLA_1980-83.TXT", "PERSONAL · RADIO KILOHERCIO",
                        "R. — fundador y locutor.\nT. Alonso — locución. BAJA 05-82.\nJ. Prieto — técnico. BAJA 05-82.\nH. Cubero — realización. BAJA 01-83.\n\n" +
                        "Al final, añadido a mano: \"Irene\". Sin cargo. Sin fecha.\n" +
                        "Debajo, con tinta reciente: \"VIGILANTE NOCTURNO · MIKEL · ALTA 12-11-91 · BAJA ________\"."),
                    Item("MANTENIMIENTO_ANTENA.TXT", "INFORME TÉCNICO · TRANSMISOR DE ONDA MEDIA",
                        "El transmisor se enciende sin intervención cada noche a las 00:00 y se apaga a las 06:00. Desconectarlo de la red no impide el arranque: " +
                        "tira del generador.\n\nLos receptores de los muñecos del programa funcionan con esa señal. Sin ella, se quedan quietos donde los dejó el último programa.\n\n" +
                        "Nota de R.: \"Los aplausos de 1610 no son una emisión. Son la misma hora del 83, repitiéndose. " +
                        "Si se les invierte la fase en el momento exacto, se cancelan. Como dos ondas iguales y opuestas.\"",
                        "informe_antena"),
                    // El código del panel (RadioController.SingCoroCode, noches 7-9) y por qué lo guarda el Coro.
                    Item("PARA_MIKEL.TXT", "PARA MIKEL",
                        "Fichero creado hoy, a las 05:12.\n\n" +
                        "\"Las cerraduras de la emisora se manejan desde el panel del Estudio A. La noche del directo, él las cerró todas con un código " +
                        "de tres frecuencias: una baja, una media y una alta. Las marcó con tonos, en antena.\n\n" +
                        "Alonso, Prieto y Cubero lo oyeron. Eran los mejores oídos de la provincia, y lo que queda de ellos todavía lo recuerda. " +
                        "Cuando calmes al Coro con la sintonía, cantará. Una voz por noche: la grave, la media y la aguda. Apunta las tres.\n\n" +
                        "Con ellas, la puerta principal se abre. Es la única puerta que te interesa.\n\n— R.\"",
                        "codigo_explicado")),
                // Guion definitivo: ambigüedad perceptiva (¿el equipo, alguien o la cabeza de Mikel?). Sin voz grabada.
                Page.TextP(
                    "Antes de dormir",
                    "Antes de dormir rebobinas la grabación de la CAM 2. A las 03:12 la cortina se mueve. Lo viste.\n\n" +
                    "En la cinta no se mueve nada. Pero el contador da un salto de cuatro segundos."),
            },

            ["after7"] = new[]
            {
                Page.Transmission("R.", "1590 kHz",
                    "«Anoche alguien habló con mi voz. Lo oí desde aquí. Se parecía tanto a mí que me dio miedo.»",
                    "«El Coro te va a cantar números. Tres voces: la grave, la media, la aguda. Baja, media, alta. Apúntalos en orden.»",
                    "«Si esa otra voz te ofrece un camino para llegar hasta mí... no lo cojas. No bajes. No me busques.»",
                    "«Quedan tres noches. En el archivo hay una cinta. Escúchala entera. Y luego cuéntaselo a todos.»"),
                Page.TextP(
                    "La libreta",
                    "En tu libreta hay un número que no recuerdas haber apuntado: 1590.\n\n" +
                    "Es tu letra. Pero más apretada, como escrita a oscuras."),
            },

            ["after8"] = new[]
            {
                Page.Investigation(
                    "LA CINTA",
                    "Sobre la mesa hay una bobina abierta con una etiqueta escrita a rotulador: \"13/11/83 — NO EMITIR\". Ayer no estaba. Alguien la ha dejado ahí para ti.",
                    1,
                    Item("Escuchar la cara A", "CARA A",
                        "«¡Buenas noches, oyentes de Kilohercio! Hoy tenemos el auditorio lleno.»\n[Risas. Algún aplauso suelto, todavía humano.]\n" +
                        "«No se preocupen por el personal. Solo lo he ampliado.»\n" +
                        "[Lejos del micrófono, la voz de R:] «¡Corta! ¡Corta la señal!»\n[Un golpe seco.]",
                        "cinta_escuchada"),
                    Item("Escuchar la cara B", "CARA B",
                        "[Aplausos. Una hora y ocho minutos. Siempre los mismos.]\n" +
                        "[Por debajo, muy bajito, una caja de música.]\n" +
                        "[Al final, la voz del Locutor, pegada al micrófono:]\n" +
                        "«Gracias, R. Desde ahora el programa es mío. La emisión debe continuar.»",
                        "cinta_escuchada")),
                Page.TextP(
                    "Tercer día dentro",
                    "Llevas tres días sin ver la luz del sol. Duermes a ratos sobre la manta.\n\n" +
                    "Al despertar, la radio está en 1610. La dejaste en 1590.\n\n" +
                    "¿O no?"),
            },

            ["after9"] = new[]
            {
                Page.Transmission("R. · última transmisión", "1590 kHz",
                    "«Esta noche vienen los tres a la vez. Y él va a emitir por todos los altavoces, como en el 83.»",
                    "«Busca los aplausos en el dial. Se mueven, nunca se quedan quietos. Cuando los tengas, PURGA: invierte su fase.»",
                    "«Van a corromper la emisora entera. Los paneles. Las cámaras. Tu cabeza. No dejes que llegue al cien.»",
                    "«Si llegas a las seis... sal como puedas. Y cuéntalo. Que todo el mundo sepa lo que son.»"),
                Page.TitleP(new[] { "NOCHE 10" }, "La emisión debe continuar."),
            },

            ["ending_good"] = new[]
            {
                Page.Transmission("PANEL DEL ESTUDIO A", "1590 kHz",
                    "[El último número del Coro encaja en el panel. Baja. Media. Alta.]",
                    "[Bajo la moqueta del estudio, algo hace clic. Una trampilla que no aparece en ningún plano.]",
                    "«...No. No bajes. Te lo pido por favor, Mikel. No bajes.»"),
                Page.TextP(
                    "El sótano",
                    "Con el mismo clic, la puerta principal se ha desbloqueado. Fuera ya es de día. Podrías irte.\n\n" +
                    "Bajas igualmente.\n\n" +
                    "Huele a aceite, a cobre, a algo que lleva ocho años sin ver la luz.\n" +
                    "Abajo hay una radio encendida, sintonizada en 1590.\n" +
                    "Y algo que respira con un fuelle.\n\n" +
                    "Desde la oscuridad, una voz que conoces, o que creías conocer:\n" +
                    "«Te dije que no bajaras.»"),
                Page.TitleP(new[] { "DEAD FREQUENCY" }, "Final: El sótano · Continúa en el Capítulo 3"),
            },

            // Mientras se rehace la noche 10 (Flow.LastNight = 9): sale al ganar la noche 9 y vuelve al menú.
            ["beta_end"] = new[]
            {
                Page.TitleP(new[] { "NOCHE 10" }, "En construcción"),
                Page.TextP(
                    "Fin de la beta",
                    "Has llegado al final de lo que se puede jugar por ahora.\n\n" +
                    "Tu partida queda guardada: cuando la noche 10 esté lista, podrás seguir desde aquí."),
            },

            ["ending_bad"] = new[]
            {
                Page.Transmission("ESTACIÓN KILOHERCIO", "06:00",
                    "[A las seis, la puerta principal sigue sin abrir.]",
                    "[Kila está quieta en el pasillo. La miras. No dejas de mirarla.]",
                    "«Tilín... tilín... ¿Me vas a abrir?»"),
                Page.TextP(
                    "El fémur",
                    "A las seis la señal se corta y los tres deberían volver a su sitio. Ella no ha podido: no has dejado de mirarla en toda la noche.\n\n" +
                    "Sin el código, la puerta no se va a abrir. Le abres el pecho con el destornillador de la oficina.\n" +
                    "Dentro no hay solo engranajes. Hay costillas. Una mandíbula. Un fémur largo, encajado como una palanca.\n\n" +
                    "La caja de música sigue sonando mientras lo arrancas.\n\n" +
                    "Con él haces saltar la cerradura. Fuera es de día. Corres hasta que no oyes nada."),
                Page.Newspaper(
                    "EL DIARIO DEL VALLE",
                    "San Martín del Valle (León) · Lunes, 25 de noviembre de 1991 · 100 pesetas",
                    "EL VIGILANTE DE KILOHERCIO ASEGURA QUE LOS MUÑECOS SON ASESINOS",
                    "Un joven vecino, contratado como vigilante nocturno de la antigua emisora, se presentó el pasado viernes en el cuartel de la Guardia Civil " +
                    "con un hueso en la mano. Según su declaración, los muñecos del espectáculo «se mueven solos» y son los responsables de lo ocurrido en 1983. " +
                    "El sábado por la mañana los agentes registraron el edificio y encontraron a los tres animatrónicos en su sitio, cubiertos de polvo e intactos: la mascota no presentaba ningún daño. " +
                    "El objeto ha sido remitido a León para su análisis. Fuentes del cuartel lo atribuyen a «una mala noche»."),
                Page.TextP(
                    "Esa misma noche",
                    "Nadie te cree.\n\n" +
                    "A las doce menos dos, la radio de tu cuarto se enciende sola.\n" +
                    "No la has tocado.\n\n" +
                    "Aplausos. Los mismos. Uno detrás de otro, idénticos.\n\n" +
                    "Y por debajo, muy bajito, una caja de música."),
                Page.TitleP(new[] { "DEAD FREQUENCY" }, "Final: El fémur"),
            },
        };
    }
}
