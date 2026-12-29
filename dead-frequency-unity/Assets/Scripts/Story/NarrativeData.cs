// Port de src/game/data/narrative.ts: narrativa entre noches (titulares, recortes de prensa,
// transmisiones y escenas de investigación) y finales.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public enum PageKind { Title, Newspaper, Transmission, Investigation, Text, Comic }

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
        /// <summary>Viñetas de Mikel (sección de Resources/Story/Comic/historieta.json) entre las demás páginas.</summary>
        public static Page Comic(string section) => new Page { kind = PageKind.Comic, title = section };
        public static Page TextP(string title, string text) => new Page { kind = PageKind.Text, title = title, text = text };
    }

    public static class NarrativeData
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() { Flow.NarrativeLookup = Has; }

        public static bool Has(string id) => id != null && Interludes.TryGetValue(id, out var p) && p != null && p.Length > 0;

        /// <summary>¿Algún interludio coloca esa sección de viñetas entre sus páginas?</summary>
        public static bool PlacesComic(string section)
        {
            foreach (var pages in Interludes.Values)
                foreach (var p in pages) if (p.kind == PageKind.Comic && p.title == section) return true;
            return false;
        }

        public static Page[] Get(string id) => id != null && Interludes.TryGetValue(id, out var p) ? p : null;

        /// <summary>Orden para probar la escena suelta.</summary>
        public static readonly string[] TestOrder =
        {
            "after1", "after2", "after3", "after4", "after5", "after6", "after7", "after8", "after9",
            "ending_good", "ending_bad", "beta_end",
        };

        static InvestigationItem Item(string label, string title, string text, string flag = null) => new InvestigationItem(label, title, text, flag);

        // Historia nueva (29-12-2026): textos en Dialogos.md. Voces: Resources/Story/Voice/i_<id>_<página>_<línea> (las viñetas no cuentan como página); si cambia
        // el orden de las páginas o el número de líneas hay que renombrarlas (lista en herramientas/voces/historia.tsv).
        // En las llamadas (Page.Call) una línea que empieza por «Mikel: » la dice él.
        // La intro conserva 3 páginas (una por paso de IntroDirector: periódico, oferta, puerta).
        public static readonly Dictionary<string, Page[]> Interludes = new Dictionary<string, Page[]>
        {
            ["intro"] = new[]
            {
                Page.Newspaper(
                    "EL DIARIO DEL VALLE",
                    "San Martín del Valle (León) · Martes, 12 de noviembre de 1991 · 100 pesetas",
                    "KILOHERCIO SE DERRIBA EL DÍA 22",
                    "Mañana se cumplen ocho años del accidente que costó la vida a 63 personas durante un directo de «La Hora Kilohercio». " +
                    "El humo del generador llenó el auditorio con las puertas cerradas. El fundador, conocido como R., sigue en busca y captura. " +
                    "Los vecinos piden el derribo desde hace años. Algunos dicen que de madrugada todavía se oye música."),
                Page.TextP(
                    "Anuncio recortado la semana anterior",
                    "VIGILANTE NOCTURNO para finca en San Martín del Valle, hasta su derribo.\n" +
                    "Diez noches, de 00:00 a 06:00. 5.000 pesetas por noche, en mano.\n" +
                    "Escribir al Apartado de Correos 1030."),
                Page.TitleP(new[] { "ESTACIÓN KILOHERCIO" }),
            },

            ["after1"] = new[]
            {
                // 06:02, en la oficina: la radio de la mesa se enciende sola en 1590. R. no esperaba a nadie.
                Page.Call("RADIO DE LA OFICINA · 06:02", "1590",
                    "«¿Hola? La luz de la oficina está encendida. ¿Hay alguien ahí?»",
                    "«Espera. Mejor no me digas cómo te llamas. Por la radio escucha más gente.»",
                    "«Son más de las seis y sigues en pie. No me lo esperaba. ¿Quién te ha mandado venir?»",
                    "Mikel: «Nadie. Vi un anuncio. Buscaban vigilante.»",
                    "«¿Qué anuncio? …Déjalo. Da igual.»",
                    "«Hazme caso. Vete a casa, duerme un poco y no vuelvas esta noche.»",
                    "«Y si al final vienes, búscame en el 1590. Yo no me muevo de ahí.»"),
                Page.TextP(
                    "En el cajón",
                    "Un sobre con un billete de 5.000 pesetas. En el sobre, tu nombre.\n\n" +
                    "Debajo, el libro de visitas de 1981, abierto por el 18 de septiembre:\n\n" +
                    "«Irene. Entrada, 19:40. Salida, ________»"),
                Page.Comic("noche1"),   // el libro de visitas
                Page.TextP(
                    "Cuartel de la Guardia Civil · 8:10",
                    "Sargento Robles: «¿Otra vez tú, hijo?»\n" +
                    "Mikel: «Mi hermana entró en la emisora. Está apuntada aquí, mire.»\n" +
                    "Robles: «Tengo a tres testigos que firmaron que esa tarde no la vieron.»\n" +
                    "Mikel: «Pues mintieron.»\n\n" +
                    "Robles: «Esto lo has podido escribir tú esta noche. Tráeme algo que no se pueda escribir.»\n\n" +
                    "Ya en la puerta: «Y abre las ventanas. El humo de ese generador hace ver cosas raras.»"),
            },

            ["after2"] = new[]
            {
                Page.Investigation(
                    "EL TUBO DE PLANOS",
                    "A las seis bajas al archivo. En la estantería C, entre bobinas sin etiquetar, hay un tubo de cartón con tres planos enrollados. Ninguno está firmado. Faltan las hojas siguientes.",
                    1,
                    Item("Plano: el Locutor", "PLANO P.R.E.0.V · «EL LOCUTOR»",
                        "Presentador Robotizado de Elevado pensamiento 0 Volátil. Letra limpia, de ingeniero.\n\n" +
                        "Chasis de acero, receptor de válvulas, cinta magnética para la memoria, 46 servomotores.\n" +
                        "Método: grabar cada voz que pase por el estudio y dejar que aprenda a juntarlas.\n\n" +
                        "Al margen: «Una sola regla: que el público no se marche.»"),
                    Item("Plano: Kila", "PLANO SIN NÚMERO · «KILA»",
                        "Otra letra. Torcida, apretada, como escrita a oscuras.\n\n" +
                        "Costillas, veinticuatro. Un fémur, largo. Pelo castaño. Dos ojos que todavía sepan mirar.\n\n" +
                        "Al margen: «La cajita ya la trae ella.»",
                        "ficha_kilo"),
                    Item("Plano: el Coro", "PLANO SIN NÚMERO · «EL CORO»",
                        "La misma letra apretada.\n\n" +
                        "Tres cuellos enteros, con la garganta. Un fuelle. Una túnica larga, para que no se vean las costuras.\n\n" +
                        "Al margen: «Que sigan diciendo lo que firmaron.»",
                        "parte_coro")),
                Page.Comic("noche2"),
            },

            ["after3"] = new[]
            {
                Page.Newspaper(
                    "EL DIARIO DEL VALLE",
                    "Recortes guardados en una carpeta del archivo · 1981-1983",
                    "SIN RASTRO DE LA JOVEN QUE CANTABA EN RADIO KILOHERCIO",
                    "(Septiembre de 1981) La familia de Irene, de 24 años, sostiene que fue a los estudios el viernes 18. Tres empleados declaran que esa tarde no apareció. " +
                    "Esa noche, su madre recibió una llamada: estaba bien, que no la buscaran.\n" +
                    "(Mayo de 1982) Dos trabajadores despedidos de la emisora no han regresado a sus domicilios.\n" +
                    "(Enero de 1983) Desaparece un tercer empleado de Radio Kilohercio."),
                Page.Transmission("SEÑAL SIN IDENTIFICAR", "1610 kHz",
                    "[aplausos]",
                    "[aplausos idénticos, una y otra vez]",
                    "«Mikel… soy yo. Ya sé que esta no es mi frecuencia. Aquí se me oye mejor.»",
                    "«El del 1590 no te cuenta nada, ¿verdad? Pregúntate por qué.»"),
                Page.Transmission("RADIO KILOHERCIO", "1030 kHz",
                    "[El walkie se enciende solo. Una sintonía alegre, demasiado limpia.]",
                    "«¡Atención, oyentes! “La Hora Kilohercio” vuelve pasado mañana, en directo.»",
                    "«Y tenemos invitado. No le diremos quién es. Que se lo diga su madre.»"),
                Page.TextP(
                    "Cuartel · viernes por la mañana",
                    "La grabadora, sobre la mesa. «Pero si vino. Cantó.»\n\n" +
                    "Robles la apaga. «Ese es Alonso. Yo le tomé declaración. Le temblaba la mano y le ofrecí un cigarro.»\n" +
                    "Mikel: «Entonces me cree.»\n" +
                    "Robles: «Me traes una cinta a trozos para demostrar que otra estaba hecha a trozos. Eso no lo mira ningún juez.»\n\n" +
                    "«Tráeme la entera, la de ese día, sin un solo corte. Y date prisa. El viernes que viene ahí no queda ni el suelo.»"),
            },

            ["after4"] = new[]
            {
                Page.TextP(
                    "Cabina de teléfono · sábado por la mañana",
                    "Mikel: «Llamo por el puesto de vigilante. El de Kilohercio.»\n" +
                    "Funcionaria: «¿Vigilante? No, aquí no consta ningún vigilante. Ahí no hay nadie.»\n" +
                    "Mikel: «Tengo la llave.»\n" +
                    "Funcionaria: «Es imposible. Solo hay una y la tengo yo delante.»"),
                // Seguramente no es de R.: él ya sabía que el cajón estaba vacío. El juego no lo aclara.
                Page.Transmission("CINTA SIN ETIQUETA, EN EL BUZÓN DE CASA · firmada «R.»", null,
                    "«Mañana es domingo. No vengas. Te lo pido por favor.»",
                    "«Pero vas a venir, así que te ahorro la búsqueda. Sé lo que falta en tu caja. La cinta entera de aquel viernes.»",
                    "«Estaba en el Estudio A, en el cajón del atril. Yo nunca he tenido valor para escucharla.»",
                    "«Entra, cógela y vete. No te quedes a ver el programa.»"),
                Page.Comic("noche4"),
            },

            ["after5"] = new[]
            {
                Page.TitleP(new[] { "FIN DEL DIRECTO" }, "A las seis se abre el Estudio A."),
                Page.TextP(
                    "06:04",
                    "El cajón del atril está vacío. Solo hay una tarjeta: «IRENE · 18-9-81 · PRESTADA». Y una R.\n\n" +
                    "La puerta principal no abre.\n\n" +
                    "Locutor: «¿Ya se levanta? El invitado no se marcha hasta que termine la temporada.»\n" +
                    "Mikel: «Son las seis. Mi turno ha acabado.»\n" +
                    "Locutor: «Eso mismo dijeron ellos.»"),
                // Lo que dice aquí es lo que suena recortado en la llamada de after6.
                Page.Transmission("TELÉFONO DE LA OFICINA", null,
                    "[Da tono. Marcas el número de casa. Solo se oye un zumbido.]",
                    "Mikel: «¿Mamá? Mamá, estoy bien. Se ha atascado la puerta. No vengáis, ¿vale? No me busquéis aquí.»",
                    "[El zumbido sigue. Al colgar se oye un clic, como el de una grabadora al pararse.]"),
                Page.Comic("noche5"),
                Page.TitleP(new[] { "CAPÍTULO 2" }, "Las tres voces"),
            },

            ["after6"] = new[]
            {
                Page.Investigation(
                    "EL TERMINAL DE LA SALA DE CONTROL",
                    "El terminal ha terminado de ordenar la noche. Una lista de ficheros parpadea en verde.",
                    1,
                    Item("REGISTRO_EMISION_13-11-83.TXT", "REGISTRO DE EMISIÓN · 13/11/1983",
                        "23:58 Empieza el directo. Entradas vendidas: 64.\n" +
                        "00:04 El Locutor toma el micrófono sin pauta. «La emisión debe continuar.»\n" +
                        "00:05 R. ordena cortar. El transmisor no responde.\n" +
                        "00:06 Un señor de la fila cuatro se levanta. Se bloquean las puertas del auditorio.\n" +
                        "00:09 Aplausos por todos los altavoces.\n" +
                        "01:17 Fin de los aplausos. Sin respuesta del auditorio.\n" +
                        "08:40 Cuerpos retirados: 63.",
                        "registro_leido"),
                    Item("PLANTILLA_1980-91.TXT", "PERSONAL · RADIO KILOHERCIO",
                        "R. — fundador.\nT. Alonso — locución. BAJA 05-82.\nJ. Prieto — técnico. BAJA 05-82.\nH. Cubero — realización. BAJA 01-83.\n\n" +
                        "Añadido a mano: «Irene».\n" +
                        "Y con tinta reciente: «Mikel, vigilante nocturno. Alta 12-11-91. Baja ________»."),
                    Item("MANTENIMIENTO_ANTENA.TXT", "INFORME TÉCNICO · TRANSMISOR DE ONDA MEDIA",
                        "Se enciende solo cada noche a las 00:00 y se apaga a las 06:00. Desconectarlo de la red no sirve: tira del generador.\n\n" +
                        "Los muñecos del programa funcionan con esa señal. Sin ella se quedan quietos.\n\n" +
                        "Alguien llena el depósito cada pocos días. No consta quién.",
                        "informe_antena"),
                    // El código del panel (RadioController.SingCoroCode, noches 7-9) y por qué lo guarda el Coro.
                    Item("PARA_QUIEN_QUEDE.TXT", "PARA QUIEN QUEDE",
                        "«Las cerró con tres tonos: uno grave, uno medio y uno agudo, en ese orden. Yo no los oí.\n\n" +
                        "Ellos tres sí, y lo que han oído una vez no se les olvida.\n\n" +
                        "Cubero lo apuntaba todo en una libreta. Haz como él.\n\n— R.»",
                        "codigo_explicado")),
                Page.Transmission("TONO DE LLAMADA. DESCUELGAN.", "1610 kHz",
                    "Madre: «¿Mikel? Se te ha enfriado la comida.»",
                    "Tu voz, a trozos: «Mamá. Estoy bien. No… no me busquéis.»",
                    "[Silencio.]",
                    "Madre: «Eso ya me lo dijisteis una vez.»",
                    "[Cuelga.]"),
                Page.Comic("noche6"),
            },

            ["after7"] = new[]
            {
                Page.Transmission("R.", "1590 kHz",
                    "«Esta noche alguien ha hablado con mi voz. Lo peor es que caía mejor que yo.»",
                    "«Alonso te ha dado el suyo. No lo pierdas. Le ha costado diez años.»",
                    "«Si alguien te ofrece llevarte hasta mí, di que no. Te lo digo en serio. No soy como me imaginas.»"),
                Page.Comic("noche7"),
            },

            ["after8"] = new[]
            {
                Page.TextP(
                    "Cara B",
                    "Le das la vuelta a la cinta. Los golpes se paran. Los aplausos siguen.\n\n" +
                    "Locutor: «Gracias, R. Desde ahora el programa es mío. No se ha marchado nadie.»\n\n" +
                    "Queda una respiración. Una sola. Cerca del micrófono."),
                Page.Transmission("R.", "1590 kHz",
                    "«Ahora ya lo sabes. Te lo tenía que haber dicho yo.»",
                    "«Ese día por la tarde abrí a Kila. Quería arreglarle la cajita de música. Irene la llevaba siempre colgada del cuello.»",
                    "«Hasta aquel día quise creer que se había marchado. Le había comprado un anillo.»",
                    "[No contestas. Él tampoco cuelga.]"),
                Page.Comic("noche8"),
            },

            ["after9"] = new[]
            {
                Page.Transmission("R. · última transmisión", "1590 kHz",
                    "«Mañana, a primera hora, llegan las máquinas. Él también lo sabe. No va a dejar que se le vacíe la casa.»",
                    "«Vendrán los tres. No les guardes rencor. Dos noches de cada tres, yo tampoco sé lo que hago.»",
                    "«Si sales, ve a ver a tu madre. Dile que ella sí entró. Que cantó muy bien aquella tarde.»",
                    "«Son las seis y cuatro. Aquí R. Cierro.»"),
                Page.Comic("noche9"),
                Page.TitleP(new[] { "NOCHE 10" }, "La emisión debe continuar."),
            },

            ["ending_good"] = new[]
            {
                Page.Transmission("612 · 873 · 1404", "1590 kHz",
                    "[La puerta principal se abre. Todavía es de noche. Fuera, motores y faros: ya están descargando las máquinas.]",
                    "Mikel: «Está abierta.»",
                    "[En el 1590, muy lejos, una chica canta la canción de la caja de música. Se ríe. Es una grabación.]",
                    "Mikel: «Esa es la cinta. Está sonando ahora.»"),
                Page.Call("ESTUDIO A", "1590",
                    "«Mikel. Vete a casa.»",
                    "Mikel: «¿Dónde estás?»",
                    "«Tienes la puerta abierta. Hay gente ahí fuera. Por favor. No bajes.»",
                    "Mikel: «Es mi hermana.»"),
                Page.TextP(
                    "El sótano",
                    "Bajo la moqueta del estudio, una trampilla.\n\n" +
                    "Oscuridad. Aceite. Un fuelle que respira.\n\n" +
                    "«Te dije que no bajaras.»"),
                Page.TitleP(new[] { "DEAD FREQUENCY" }, "Final: El sótano · Continúa en el Capítulo 3"),
            },

            // Si Flow.LastNight es menor que 10: sale al ganar la última noche y vuelve al menú.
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
                    "[Las seis. La puerta no abre. Kila está en el pasillo.]",
                    "Kila: «Un… dos… tres…»",
                    "Mikel: «Al escondite inglés.»",
                    "[No apartas la mirada.]",
                    "Kila: «Has hecho trampa.»",
                    "Mikel: «Tú te dejabas.»",
                    "[Sacas el destornillador. La caja de música sigue sonando hasta que deja de sonar.]"),
                Page.Newspaper(
                    "EL DIARIO DEL VALLE",
                    "San Martín del Valle (León) · Lunes, 25 de noviembre de 1991 · 100 pesetas",
                    "PARALIZADO EL DERRIBO DE KILOHERCIO",
                    "Un vecino entregó el viernes un hueso que asegura haber sacado de uno de los muñecos. Los agentes hallaron los tres intactos y cubiertos de polvo. " +
                    "El hueso se ha enviado a León para su análisis."),
                Page.TextP(
                    "Cocina de casa",
                    "Tres platos en la mesa. Cenas con tu madre.\n\n" +
                    "Suena el teléfono. Lo coge ella."),
                Page.Comic("noche10"),   // suena el teléfono y lo coge ella
                Page.Transmission("TELÉFONO DE CASA", null,
                    "«Mamá. Estoy bien. No me busquéis.»",
                    "[Tu madre te mira. Estás sentado delante de ella.]",
                    "[Detrás de la voz, aplausos.]"),
                Page.TitleP(new[] { "DEAD FREQUENCY" }, "Final: El fémur"),
            },
        };
    }
}
