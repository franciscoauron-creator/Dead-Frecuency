// KILOS (1-1-2027, fran: «que se parezca al Windows XP»): el sistema de los ordenadores de las noches 6, 7 y 8, cada uno con sus archivos
// (los de la 6 y la 7, y cómo se mira desde una vista fija, en KilosNoches.cs). Lo que sigue es el de la sala de control (noche 8), con escritorio, ventanas, menú
// Inicio, explorador, reproductor, visor y panel de control. Solo el aire de familia: dibujos, sonidos y nombres son propios
// (Arte/nuevo/scripts/kilos_dibujos.py). Solo ratón. Aquí está lo que hay dentro y cómo funciona; el dibujo, en KilosPinta.cs.
// Hay tres cosas que buscar: la emisión de la matanza (guardada en MUSICA como si fueran aplausos), la cinta entera de Irene (una toma
// sin nombre de DESCARTES) y el diario de R. (en la carpeta del material de abajo, a la que solo se llega por el plano del sótano).
// Nada se señala en pantalla: se deduce por fechas, duraciones y lo que cuentan los papeles.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public partial class Kilos
    {
        public enum Que { Carpeta, Texto, Audio, Plano, Luz, Cola, Juego, Programa }
        /// <summary>Una frase (o un sonido) de una grabación. secs manda si no hay voz.</summary>
        public class Paso { public string voz, texto; public float secs, espera, vol = 1f; public string fondo; }

        public class Nodo
        {
            public string nombre, tipo = "", fecha = "", tam = ""; public Que que; public List<Nodo> hijos; public Nodo padre;
            public string[] paginas; public bool imprimible, oculto; public Paso[] pasos; public int logro = -1; public int siguiente;
            /// <summary>Un programa: se pinta él (ventana, hueco y sufijo de las zonas), con este icono y este tamaño.</summary>
            internal Action<Ventana, Rect, string> pinta; public string icono; public Vector2 talla; public object dato;
            public Nodo Con(params Nodo[] ns) { hijos = new List<Nodo>(ns); foreach (var n in ns) n.padre = this; return this; }
        }

        public const int Matanza = 0, Irene = 1, Diario = 2;
        public readonly int Noche; public readonly Nodo raiz; Nodo material, registro, programas; readonly Nodo papelera, panel, cola;
        public bool PlanosVistos { get; private set; }
        /// <summary>La sala está a oscuras: el ordenador va con la batería.</summary>
        public bool SinLuz { get => sinLuz; set { if (sinLuz == value) return; sinLuz = value; if (raton >= 0) Globo(value ? "No hay corriente en la sala" : "Ha vuelto la corriente", value ? "KILOS sigue con la batería. La luz se reinicia en el Panel de control." : "La sala vuelve a tener luz."); } }
        bool sinLuz;
        public bool Rearmando => rearme > 0f;
        /// <summary>Lo que tarda en volver la luz, en segundos. Sigue aunque Mikel se levante (fran, 1-1-2027: «que tarde algo más»; eran 4).</summary>
        public const float Rearme = 8f;
        public bool Imprimiendo => imprime > 0f;
        public bool Sonando => sonando;
        public bool DiarioImpreso { get; private set; }
        readonly bool[] oido = new bool[2];
        public bool Oido(int k) => oido[k];

        /// <summary>Se ha oído entera una grabación que se buscaba (Matanza o Irene).</summary>
        public Action<int> AlOir; public Action AlImprimir, AlVerPlanos, AlRearmar;
        public Action<string, float> Di; public Func<float> Hora;

        readonly AudioSource voz, fondo, disco;
        float ahora, leyendo, rearme, imprime, pasoFin; Nodo porAbrir, pista; bool sonando;
        readonly AudioClip clic, hola, pita;

        /// <summary>«Kila y la miel», de donde sale el número de esta noche (null si no lo hay).</summary>
        public readonly KilaBosque Bosque; readonly Nodo miel = new Nodo { nombre = "KILA_Y_LA_MIEL", tipo = "PROGRAMA", que = Que.Juego };
        public bool Jugando => Bosque != null && Bosque.Abierto;

        public Kilos(GameObject host, int noche = 8)
        {
            Bosque = KilaBosque.Pon(host, noche); if (Bosque != null) Bosque.AlConseguir = () => { Rasguea(); };
            voz = StationFind.MakeSource(host, 0f, false); fondo = StationFind.MakeSource(host, 0f, true); disco = StationFind.MakeSource(host, 0f, false);
            foreach (var s in new[] { voz, fondo, disco }) { s.spatialBlend = 0.75f; s.minDistance = 1.6f; s.maxDistance = 14f; }
            Noche = noche; clic = Rasca(); hola = Notas("kilos_hola", 0.22f, 2.4f, 294f, 440f, 392f, 587f); pita = Notas("kilos_aviso", 0.13f, 0.5f, 523f, 392f); raiz = noche == 6 ? Archivos6() : noche == 7 ? Archivos7() : Archivos();
            if (noche != 8) { papelera = Papelera(noche); return; }
            papelera = C("PAPELERA", "", T("ESCALETA_BORRADOR", "11-83", "LA HORA KILOHERCIO · BORRADOR\n\n23:58  Entrada en directo\n00:10  Concurso\n00:30  Saludos\n00:45  Despedida\n\nA mano: «La despedida se quita. Dice que no hace falta.»"));
            panel = raiz.hijos[5].hijos[0]; cola = new Nodo { nombre = "IMPRESORA", tipo = "COLA", que = Que.Cola };
        }

        // ------------------------------------------------------------------ Lo que hay dentro
        static Nodo C(string n, string f, params Nodo[] h) => new Nodo { nombre = n, tipo = "CARPETA", fecha = f, que = Que.Carpeta }.Con(h);
        static Nodo T(string n, string f, params string[] p) { int l = 0; foreach (var s in p) l += s.Length; return new Nodo { nombre = n, tipo = "TEXTO", fecha = f, tam = (1 + l / 1024) + " K", que = Que.Texto, paginas = p }; }
        static Nodo A(string n, string f, string d, params Paso[] p) => new Nodo { nombre = n, tipo = "SONIDO", fecha = f, tam = d, que = Que.Audio, pasos = p };
        static Paso S(string t, float s = 3f, string voz = null, string fondo = null) => new Paso { texto = t, secs = s, voz = voz, fondo = fondo };

        Nodo Archivos()
        {
            const string clap = "voice/n8_em_aplausos", clapEq = "voice/n8_em_aplausos_iguales";
            var matanza = new List<Paso>();
            for (int i = 0; i < Emision.Length; i++) { matanza.Add(new Paso { voz = "n8_em_" + i.ToString("00"), texto = Emision[i], espera = 0.45f }); if (i == 2) matanza.Add(new Paso { voz = "n8_em_risas", texto = "", secs = 0.1f }); }
            matanza.Add(new Paso { voz = "n8_em_golpe", texto = "(Un golpe seco, junto al micrófono.)", secs = 1.9f, espera = 1f });
            matanza.Add(new Paso { texto = "(Aplausos iguales, uno detrás de otro. Debajo, golpes. Muchos golpes.)", secs = 5f, fondo = clapEq });
            matanza.Add(new Paso { voz = "n8_em_16", texto = "Locutor (cinta): «Gracias, R. Desde ahora el programa es mío. No se ha marchado nadie.»", espera = 0.4f });
            var kM = A("APLAUSOS_83", "13-11-83", "1:19:04", matanza.ToArray()); kM.logro = Matanza;

            var kI = A("TOMA_47", "", "6:02",
                S("(Un micrófono abierto. Al fondo, una puerta que se cierra.)", 3.2f),
                new Paso { voz = "n8_irene_0", texto = "Irene (cinta, llorando): «Mamá… Mamá, perdóname. Papá, perdóname tú también.»", secs = 6f, espera = 1f },
                new Paso { voz = "n8_irene_1", texto = "Irene (cinta, llorando): «No, no estoy bien. ¿Cómo voy a estar bien, si me marcho sin decíroslo a la cara?»", secs = 7f, espera = 1f },
                new Paso { voz = "n8_irene_2", texto = "Irene (cinta, llorando): «No me busquéis excusas, que no las tengo.»", secs = 5f, espera = 1.2f },
                new Paso { voz = "n8_irene_3", texto = "Irene (cinta, llorando): «Y a Mikel… decidle que lo siento. Que no me espere despierto.»", secs = 6.5f, espera = 1f }); kI.logro = Irene;

            var musica = C("MUSICA", "11-83",
                A("AMANECER_ORG", "03-80", "3:12", S("(Un órgano eléctrico, muy desafinado.)", 6f, null, "loop/musicbox")),
                A("APLAUSOS_80", "03-80", "0:11", S("(Aplausos de sala. Alguien silba.)", 4f, null, clap)),
                A("APLAUSOS_81", "09-81", "0:09", S("(Aplausos sueltos, de niños.)", 4f, null, clap)),
                A("APLAUSOS_82", "12-82", "0:12", S("(Aplausos. Se repiten iguales.)", 4f, null, clapEq)),
                kM,
                A("CORTINILLA_NOCHE", "05-82", "0:14", S("(Tres notas y un golpe de platillo.)", 3f, "sfx/jingle")),
                A("CORO_NAVIDAD", "12-82", "2:40", S("(Tres voces. Ninguna respira.)", 7f, null, "loop/coro_gregoriano")),
                A("DESPEDIDA_INFANTIL", "09-81", "2:05", S("(Una cajita de música, muy cerca del micrófono.)", 7f, null, "loop/musicbox")),
                A("LLUVIA_1", "10-80", "4:00", S("(Lluvia. O una sartén.)", 5f, null, "loop/static")));

            programas = C("PROGRAMAS", "11-83",
                T("HORA_KILOHERCIO", "13-11-83", "LA HORA KILOHERCIO · ESTUDIO A\nDomingo, 13 de noviembre de 1983\n\nEntrada en directo   23:58\nFin previsto         00:45\nPúblico en sala      64\n\nCinta de archivo: no consta.\n\nNota de continuidad: «El Locutor pide que lo de esta noche no se guarde con los programas. Dice que, bien mirado, es música.»"),
                T("INFANTIL_18-09", "18-09-81", "LA MERIENDA DE LOS NIÑOS · ESTUDIO A\nViernes, 18 de septiembre de 1981\n\nCanta la despedida: Irene.\n\nIncidencia: al terminar se quedó abierto el micro 2, de las 19:52 a las 19:58. No hay programa en esa cinta. Pasa a DESCARTES sin título."),
                T("PEDRISCO_ESPECIAL", "07-82", "ESPECIAL PEDRISCO\n\nSe suspende por pedrisco."),
                T("REPARTO_VOCES", "05-82", "REPARTO DE VOCES\n\nNarrador ............ Alonso\nHombre del tiempo ... Alonso\nSeñora que llama .... Alonso\n\nA mano: «Si falta Alonso, lo hace el aparato. Ya no se nota.»"),
                T("SOBREMESA", "02-81", "SOBREMESA\n\nConsultorio, esquelas y precio del cordero.\nDuración: lo que dure el café."));

            var descartes = C("DESCARTES", "--",
                A("TOMA_12", "", "0:31", S("(Alguien prueba el micro. «Uno, dos.» Se ríe solo.)", 4f)),
                A("TOMA_19", "", "2:14", S("(Una silla que cruje. Nada más.)", 4f)),
                A("TOMA_23", "", "6:10", S("(Una nevera. Seis minutos de nevera.)", 4f, null, "loop/buzz")),
                A("TOMA_31", "", "0:08", S("(Una tos.)", 2.5f)),
                A("TOMA_38", "", "1:47", S("(Pasos que se acercan al micrófono y se paran.)", 4f, "sfx/step_A_1")),
                kI,
                A("TOMA_48", "", "0:21", new Paso { voz = "cintas/r_descartes_0", texto = "(La misma voz, a trozos.) «Mamá…»", secs = 2.5f }, new Paso { voz = "cintas/r_descartes_1", texto = "(Clic.) «…estoy bien…»", secs = 2.5f }, new Paso { voz = "cintas/r_descartes_3", texto = "(Clic.) «…no me busquéis.»", secs = 3f }),
                A("TOMA_52", "", "5:58", S("(Lluvia en una claraboya.)", 4f, null, "loop/static")),
                A("TOMA_60", "", "0:44", S("(Una puerta. Otra puerta. Otra puerta.)", 4f, "sfx/door_close")));

            var personal = C("PERSONAL", "11-83",
                T("CARTA_ALONSO", "02-82", "Señor director:\n\nLe recuerdo que mi voz es mía. La oigo por las noches diciendo cosas que yo no he dicho, y las dice mejor.\n\nQuiero cobrarlas o quiero que paren.\n\nT. Alonso"),
                T("CARTA_CUBERO", "10-82", "R.:\n\nHe ordenado los descartes. La 47 no la borro, y te digo por qué: la he oído entera. Esa chica no está bien, y lo que han recortado de ahí no es lo que ella dice.\n\nLa original te la quedaste tú. Esto es una copia. Que por lo menos quede una copia.\n\nH. Cubero"),
                T("CARTA_PRIETO", "04-82", "R.:\n\nLas butacas viejas ya están abajo, en el trastero, con el resto del material. El piano también, por partes.\n\nNo pienso volver a bajar de noche. Y no me preguntes por qué, que no sabría decírtelo por escrito.\n\nJ. Prieto"),
                T("MEMORIA_R", "11-83", "PARA QUE NO SE ME OLVIDE\n\nEl coñac, detrás del transmisor.\nLa llave del coche, en el coche.\nMi cuaderno, con el material de abajo. Pasado a máquina, que mi letra ya no la entiendo ni yo.\n\nY si se me olvida qué hay abajo, para eso están los planos. Nadie abre unos planos por gusto."),
                T("NOMINAS_81", "09-81", "NÓMINAS · SEPTIEMBRE DE 1981\n\nAlonso, T. ........ 41.200\nPrieto, J. ........ 44.000\nCubero, H. ........ 46.500\nLocutor ........... no procede\n\nA mano: «Pide camerino.»"),
                T("VACACIONES", "06-83", "VACACIONES · VERANO DE 1983\n\nNo quedan empleados a los que conceder vacaciones."));

            var diario = T("CUADERNO_R", "11-83",
                "2 de marzo de 1980\n\nLas doce y cinco. Estamos en el aire. Mil treinta de onda media, y en León llueve igual que ayer.\n\nEl Locutor ha dado las buenas noches él solo. Le he enseñado una sola cosa: que no se nos vaya nadie. A Prieto le parece poco para una máquina. A mí me parece bastante para cualquiera.",
                "20 de septiembre de 1981\n\nLas tres y diez. Irene cantó el viernes. Cantó muy bien.\n\nLuego me pidió una cosa y le dije que ya hablaríamos. Siempre digo que ya hablaremos. Cuando subí a buscarla no estaba, y nadie la vio salir.\n\nDicen que ha llamado a su casa. Pues ya está. Habrá llamado.",
                "22 de septiembre de 1981\n\nLas once y media. Alonso, Prieto y Cubero han firmado que el viernes no vino. Se lo pedí yo.\n\nCubero preguntó por qué, y le hablé de la potencia de la portadora hasta que se cansó. Firmaron los tres con mi pluma. Desde entonces no escribe bien.",
                "3 de octubre de 1981\n\nLas siete de la tarde. Ha llegado una caja sin remite. Dentro venía una muñeca para el programa de los niños. Lleva una cajita de música que ya he oído antes.\n\nLos niños la llaman Kila. El Locutor le ha dado la bienvenida antes de que yo abriera la caja.",
                "12 de noviembre de 1983\n\nLas cuatro de la mañana. Mañana, directo con público. Sesenta y cuatro entradas, todas vendidas.\n\nEl Locutor lleva días preguntando a qué hora se marcha la gente. Le he dicho que cuando acabe. Me ha preguntado qué pasa si no acaba.\n\nMañana arreglo la cajita de la muñeca, que se atasca.\n\n[FALTA LA ÚLTIMA HOJA. EL ORIGINAL ESTABA CORTADO.]");
            diario.imprimible = true;
            material = C("MATERIAL_ABAJO", "11-83", diario,
                T("INVENTARIO", "04-82", "MATERIAL BAJADO AL TRASTERO\n\n3 atriles\n1 piano, por partes\n64 butacas viejas\n1 caja sin remite, vacía\n\nA mano: «No bajar de noche. J. P.»\nCon otra letra: «Y mi cuaderno. R.»")); material.oculto = true;
            var plano = new Nodo { nombre = "PLANTA_-1", tipo = "PLANO", fecha = "1979", tam = "12 K", que = Que.Plano };
            var obras = C("OBRAS", "04-82",
                T("FACTURA_HORMIGON", "08-79", "HORMIGONES DEL BERNESGA\n\n62 m³ de hormigón ......... losa de planta baja\n48 m³ de hormigón ......... losa de debajo\n\nA mano, del contable: «¿Debajo de qué?»"),
                T("GOTERAS", "10-82", "PARTE DE GOTERAS\n\nEstudio A: siete cubos.\nPasillo: dos.\nSala de control: ninguna. Cruzar los dedos."),
                plano, material);

            var sistema = C("SISTEMA", "05-80",
                new Nodo { nombre = "PANEL_CONTROL", tipo = "PROGRAMA", fecha = "05-80", tam = "3 K", que = Que.Luz },
                T("LEEME", "05-80", "KILOS\nSistema de archivo de Radio Kilohercio\n\nSi salta la luz, el ordenador aguanta con la batería. La sala no. Para eso está el Panel de control.\n\nLa impresora tiene papel para un documento. Que sea bueno."),
                registro = T("REGISTRO", "11-83", "ÚLTIMOS ACCESOS\n\n13-11-83  23:41  R.\n14-11-83  01:20  LOCUTOR\n14-11-83  01:21  LOCUTOR\n14-11-83  01:22  LOCUTOR\n\nUsuario actual: ________"));
            return C("KILOS", "", musica, programas, descartes, personal, obras, sistema);
        }

        /// <summary>La última emisión de R. y el Locutor (voces n8_em_00 a 15), seguida.</summary>
        static readonly string[] Emision =
        {
            "Locutor (cinta): «¡Buenas noches, Kilohercio! ¡Cuánta gente! No se me vaya nadie.»",
            "R. (cinta): «Buenas noches. Son las once y cincuenta y ocho, y esto es La Hora Kilohercio. La hacemos con válvulas, con préstamos y con él.»",
            "Locutor (cinta): «Conmigo, sobre todo.» (Risas.)",
            "R. (cinta): «Se nota que no tiene abuela.» (Aplausos sueltos, de personas.)",
            "Locutor (cinta): «Caballero de la fila cuatro, siéntese. ¿No? Entonces cerremos, que hay corriente.»",
            "R. (cinta): «Deja que se vaya, hombre. La gente se va.»",
            "Locutor (cinta): «Esta noche no, R.»",
            "R. (cinta, lejos del micro): «¿Qué has hecho con las puertas?»",
            "Locutor (cinta): «No se preocupen. Solo he ampliado al personal.»",
            "R. (cinta): «Ábrelas. Ahora.»",
            "Locutor (cinta): «Estamos en el aire, R. Sonría.»",
            "R. (cinta): «¡Te enseñé a hablar! ¡No te enseñé esto!»",
            "Locutor (cinta): «Me enseñó una sola cosa. Que no se nos vaya nadie.»",
            "R. (cinta, gritando): «¡Corta! ¡Que cortes!»",
            "R. (cinta, gritando): «¡Hay sesenta y cuatro personas ahí dentro! ¡Abre las puertas!»",
            "Locutor (cinta): «La emisión debe continuar.»",
        };

        // ------------------------------------------------------------------ Ventanas
        internal class Ventana { public Nodo n; public Rect r, antes; public bool max, min; public int pag; }
        readonly List<Ventana> ventanas = new List<Ventana>();      // la última es la de encima
        Ventana Encima { get { for (int i = ventanas.Count - 1; i >= 0; i--) if (!ventanas[i].min) return ventanas[i]; return null; } }
        Ventana Explorador => ventanas.Find(v => v.n.que == Que.Carpeta);
        /// <summary>El documento de la ventana de encima (null si es una carpeta o no hay ninguna).</summary>
        public Nodo Abierto { get { var v = Encima; return v != null && v.n.que != Que.Carpeta ? v.n : null; } }
        public Nodo Dir => Explorador?.n ?? raiz;
        public bool HayExplorador { get { var v = Explorador; return v != null && !v.min; } }
        /// <summary>El reproductor está a la vista y ya pone él lo que se oye.</summary>
        public bool LetraEnVentana { get { var v = Encima; return sonando && v != null && v.n == pista; } }
        public static List<Nodo> Dentro(Nodo d) => d.hijos.FindAll(n => !n.oculto);

        static Vector2 Tamano(Que q) => q == Que.Carpeta ? new Vector2(760f, 520f) : q == Que.Texto ? new Vector2(620f, 610f) : q == Que.Audio ? new Vector2(520f, 400f) : q == Que.Plano ? new Vector2(660f, 600f) : q == Que.Programa ? new Vector2(720f, 560f) : new Vector2(540f, 400f);
        int puestas;
        void Ventanea(Nodo n)
        {
            bool carpeta = n.que == Que.Carpeta; var v = carpeta ? Explorador : ventanas.Find(w => w.n == n);
            if (v == null)
            {
                if (!carpeta && ventanas.FindAll(w => w.n.que != Que.Carpeta).Count >= 4) { var vieja = ventanas.Find(w => w.n.que != Que.Carpeta && w.n != pista); if (vieja != null) ventanas.Remove(vieja); }
                var t = n.talla.x > 0f ? n.talla : Tamano(n.que); if (n.que == Que.Programa) ventanas.RemoveAll(w => w.n.que == Que.Programa); int k = puestas++ % 4; v = new Ventana { r = carpeta ? new Rect(132f, 34f, t.x, t.y) : new Rect(Mathf.Min(1000f - t.x, 210f + k * 46f), 20f + k * 24f, t.x, t.y) };
                if (v.r.yMax > 728f) v.r.y = 728f - v.r.height;
            }
            else ventanas.Remove(v);
            v.n = n; v.min = false; ventanas.Add(v);
        }
        void Cierra(Ventana v) { if (v.n == pista) Para(); ventanas.Remove(v); Rasguea(0.2f); }

        // ------------------------------------------------------------------ Cada fotograma
        /// <summary>quieto: no se está sentado, o Kila mira; la frase en curso acaba y la grabación espera.</summary>
        public void Tick(float dt, bool quieto)
        {
            ahora += dt; Rarezas(dt, quieto);
            if (arranque > 0f && !quieto) { arranque -= dt; if (arranque <= 0f) StationFind.PlayOneShot(disco, hola, 0.45f); }
            if (leyendo > 0f && !quieto) { leyendo -= dt; if (leyendo <= 0f) Muestra(); }
            if (rearme > 0f) { rearme -= dt; if (rearme <= 0f) { SinLuz = false; AlRearmar?.Invoke(); } }
            if (imprime > 0f) { imprime -= dt; if (imprime <= 0f) { DiarioImpreso = true; Globo("Impresión terminada", "CUADERNO_R está en la bandeja. No queda papel."); AlImprimir?.Invoke(); } }
            if (!sonando) return;
            var n = pista; if (ahora < pasoFin || quieto) return;
            fondo.Stop();
            if (n.siguiente >= n.pasos.Length)
            {
                sonando = false; n.siguiente = 0;
                if (n.logro >= 0 && !oido[n.logro]) { oido[n.logro] = true; AlOir?.Invoke(n.logro); }
                return;
            }
            var p = n.pasos[n.siguiente++]; float l = 0f;
            AudioClip c = p.voz == null ? null : Night.Clip(p.voz.Contains("/") ? p.voz : "voice/" + p.voz);
            if (c != null) { StationFind.PlayOneShot(voz, c, Mathf.Clamp01(GameSettings.Voices)); l = c.length; }
            string f = p.fondo ?? "voice/n8_em_ruido"; fondo.clip = Night.Clip(f);
            if (fondo.clip != null) { fondo.volume = p.fondo != null ? 0.55f : 0.5f; fondo.Play(); }
            pasoFin = ahora + Mathf.Max(l, c != null ? 0f : p.secs) + p.espera;
            subt = p.texto; if (!string.IsNullOrEmpty(p.texto)) Di?.Invoke(p.texto, Mathf.Max(StoryTalk.Seconds(p.texto, l) * (c != null ? 0f : 1f), pasoFin - ahora));
        }
        string subt = "";

        /// <summary>Al levantarse, la grabación se corta; al volver sigue desde la última frase.</summary>
        public void Levantarse() { Bosque?.Cierra(); Para(); menu = false; arrastra = null; raton = 0; }
        public void Para()
        {
            if (!sonando) return;
            sonando = false; voz.Stop(); fondo.Stop(); if (pista != null && pista.siguiente > 0) pista.siguiente--;
        }
        public void Callar() { Bosque?.Cierra(); sonando = false; voz.Stop(); fondo.Stop(); disco.Stop(); }

        void Rasguea(float v = 0.5f) => StationFind.PlayOneShot(disco, clic, v);

        /// <summary>El primer arranque, al sentarse por primera vez.</summary>
        public void Enciende() { if (raton >= 0) return; raton = 0; arranque = Arranca; Rasguea(); }
        const float Arranca = 3.4f; float arranque = Arranca; int raton = -1; public bool Listo => raton >= 0 && arranque <= 0f;

        string globoT, globoS; float globoFin; void Globo(string t, string s) { globoT = t; globoS = s; globoFin = ahora + 7f; }
        string avisoT, avisoS, avisoI; void Avisa(string t, string s, string icono = "aviso") { avisoT = t; avisoS = s; avisoI = icono; StationFind.PlayOneShot(disco, pita, 0.5f); }
        public bool HayAviso => avisoT != null;

        /// <summary>El disco tarda un poco en leer: se oye rascar y sale el reloj de arena.</summary>
        void Abre(Nodo n)
        {
            if (n.nombre == "MIKEL") { Avisa("MIKEL", "No se puede abrir. Lo está usando otra persona."); return; }
            porAbrir = n; leyendo = n.que == Que.Juego ? 1.1f : n.que == Que.Carpeta ? 0.35f : 0.7f; Rasguea();
        }
        void Muestra()
        {
            var n = porAbrir; porAbrir = null; if (n == null) return; if (n.que == Que.Juego) { Para(); menu = false; Bosque?.Abre(); return; } Ventanea(n);
            if (n.que == Que.Plano && !PlanosVistos) { PlanosVistos = true; material.oculto = false; AlVerPlanos?.Invoke(); }
        }
        void Atras() { var v = Explorador; if (v == null || v.n.padre == null) return; v.n = v.n.padre; Rasguea(0.25f); }
        void Suena(Nodo n) { bool esta = sonando && pista == n; Para(); if (!esta) { pista = n; sonando = true; pasoFin = 0f; subt = ""; } Rasguea(0.3f); }
        void Imprime(Nodo n)
        {
            if (SinLuz) Avisa("Impresora", "La impresora no tiene corriente.", "impresora");
            else if (Imprimiendo) Avisa("Impresora", "La impresora está ocupada.", "impresora");
            else if (DiarioImpreso) Avisa("Impresora", "No queda papel.", "impresora");
            else if (!n.imprimible) Avisa("Impresora", "Queda papel para un solo documento. No lo gastes en " + n.nombre + ".", "impresora");
            else { imprime = 6f; Rasguea(); Globo("Imprimiendo", n.nombre + ": 5 páginas."); }
        }
        void Reinicia() { if (Rearmando) return; if (!SinLuz) Avisa("Panel de control", "La corriente de la sala está bien. No hay nada que reiniciar.", "info"); else { rearme = Rearme; Rasguea(); } }

        // ------------------------------------------------------------------ Lo que se tuerce según avanza la noche: poco, y sin estorbar
        int hora; float horaAt, raroAt, regAt = -1f; bool regHecho; Nodo mikel;
        void Rarezas(float dt, bool quieto)
        {
            int h = Mathf.FloorToInt((Hora != null ? Hora() : 0f) + 0.001f); if (h != hora) { hora = h; horaAt = ahora; raroAt = ahora + 14f; }
            if (h < 4 || registro == null) return;
            if (mikel == null) { mikel = new Nodo { nombre = "MIKEL", tipo = "TEXTO", que = Que.Texto, paginas = new[] { "" }, padre = papelera }; papelera.hijos.Add(mikel); registro.paginas[0] = registro.paginas[0].Replace("________", "MIKEL"); regAt = ahora + 9f; }
            if (!regHecho && !quieto && ahora > regAt && !sonando && leyendo <= 0f && !HayAviso && arrastra == null && !Rearmando) { regHecho = true; Ventanea(registro); Rasguea(0.4f); }
        }
        /// <summary>El reloj duda un instante: las 23:58 del 13 de noviembre.</summary>
        string Reloj { get { if (hora >= 2 && Mathf.Repeat(ahora - raroAt, 47f) < 1.3f && ahora > raroAt) return "23:58"; return hora.ToString("00") + ":" + Mathf.Min(59, 3 + Mathf.FloorToInt((ahora - horaAt) / 4f)).ToString("00"); } }
        string Nombre(Nodo n) => n == programas && hora >= 3 && ahora > raroAt && Mathf.Repeat(ahora - raroAt, 58f) < 7f ? "NO_SE_VAYA_NADIE" : n.nombre;
        int FondoDe => hora >= 4 ? 2 : hora >= 2 ? 1 : 0;

        // ------------------------------------------------------------------ El ratón. Las zonas las apunta el dibujo: la última que contiene el punto es la de encima
        struct Zona { public Rect r; public string id; public Action clic; public bool mano; public Ventana v, tira; }
        readonly List<Zona> zonas = new List<Zona>(); Vector2 cursor = new Vector2(512f, 380f), asa; Ventana arrastra; bool menu;
        public const float An = 1024f, Al = 768f;
        int Bajo(Vector2 p) { for (int i = zonas.Count - 1; i >= 0; i--) if (zonas[i].r.Contains(p)) return i; return -1; }

        /// <summary>Un fotograma de ratón: dónde está en la imagen (0..1024 × 0..768), si se acaba de pulsar y si sigue pulsado.</summary>
        public void Raton(Vector2 p, bool pulsa, bool sigue)
        {
            if (!sigue) Cogido = null;
            cursor = new Vector2(Mathf.Clamp(p.x, 0f, An - 2f), Mathf.Clamp(p.y, 0f, Al - 2f)); if (!Listo) return; if (Jugando) { Bosque.Raton(cursor, pulsa, sigue); return; }
            if (!sigue) arrastra = null;
            if (arrastra != null) { var r = arrastra.r; r.x = Mathf.Clamp(cursor.x - asa.x, 60f - r.width, An - 60f); r.y = Mathf.Clamp(cursor.y - asa.y, 0f, 700f); arrastra.r = r; return; }
            if (!pulsa || leyendo > 0f) return;
            int i = Bajo(p); bool habia = menu; if (i < 0) { menu = false; return; } var z = zonas[i]; if (z.id != "menu") menu = false;
            if (HayAviso) { if (z.id == "aceptar") z.clic(); return; }
            if (z.v != null && ventanas.Contains(z.v) && Encima != z.v && !z.v.min) { ventanas.Remove(z.v); ventanas.Add(z.v); }
            if (z.tira != null && !z.tira.max) { arrastra = z.tira; asa = p - z.tira.r.position; }
            Cogido = z.id; if (z.id == "menu") menu = !habia; else z.clic?.Invoke();
        }

        /// <summary>Dónde está el ratón en la imagen, y qué se pulsó y sigue pulsado (para arrastrar mandos).</summary>
        public Vector2 Cursor => cursor; public string Cogido { get; private set; }
        // --- para el bot ---
        /// <summary>Solo pruebas: abre algo sin esperar al disco.</summary>
        internal void AbreYa(Nodo n) { raton = Mathf.Max(raton, 0); arranque = 0f; leyendo = 0f; porAbrir = n; Muestra(); }
        internal Nodo Miel => miel;
        public bool Hay(string id) => zonas.FindLastIndex(z => z.id == id) >= 0;
        /// <summary>Dónde está en la pantalla del juego (unidades de GuiKit) algo de la imagen, ya con la curva del cristal.</summary>
        public Rect Donde(string id) { int i = zonas.FindLastIndex(z => z.id == id); Vector2 c = i < 0 ? new Vector2(-50f, -50f) : zonas[i].r.center, u = new Vector2(c.x / An, c.y / Al), q = u; for (int k = 0; k < 12; k++) q += u - Curva(q); return new Rect(Marco.x + q.x * Marco.width - 1f, Marco.y + q.y * Marco.height - 1f, 2f, 2f); }
        /// <summary>De un punto del cristal (0..1) al de la imagen: la misma curva que el shader DF/Tubo.</summary>
        internal static Vector2 Curva(Vector2 u) { Vector2 c = u * 2f - Vector2.one; c = new Vector2(c.x * (1f + CurvaK * c.y * c.y), c.y * (1f + CurvaK * c.x * c.x)); return (c + Vector2.one) * 0.5f; }
        const float CurvaK = 0.035f;
        public Rect Marco;
        /// <summary>De la pantalla del juego a la imagen.</summary>
        public Vector2 EnImagen(Vector2 m) { var u = Curva(new Vector2((m.x - Marco.x) / Marco.width, (m.y - Marco.y) / Marco.height)); return new Vector2(u.x * An, u.y * Al); }

        /// <summary>El diario, para la libreta.</summary>
        public static string[] PaginasDiario() { if (diarioTxt == null) diarioTxt = new Kilos().raiz.hijos[4].hijos[3].hijos[0].paginas; return diarioTxt; }
        static string[] diarioTxt;
        Kilos() { raiz = Archivos(); }

        /// <summary>Unas notas de campana, hechas aquí: la bienvenida y el aviso.</summary>
        static AudioClip Notas(string nombre, float cada, float dura, params float[] hz)
        {
            const int sr = 44100; int n = (int)(sr * dura); var d = new float[n];
            for (int k = 0; k < hz.Length; k++) { int at = (int)(sr * cada * k); for (int i = 0; at + i < n; i++) { float t = i / (float)sr, e = Mathf.Exp(-t * 2.6f) * Mathf.Clamp01(t * 90f); d[at + i] += 0.16f * e * (Mathf.Sin(6.28318f * hz[k] * t) + 0.35f * Mathf.Sin(12.5664f * hz[k] * t) * Mathf.Exp(-t * 4f) + 0.2f * Mathf.Sin(6.28318f * hz[k] * 0.5f * t)); } }
            for (int i = 0; i < 2000 && i < n; i++) d[n - 1 - i] *= i / 2000f;
            var c = AudioClip.Create(nombre, n, 1, sr, false); c.SetData(d, 0); return c;
        }

        /// <summary>Rasqueo de disquete: golpes cortos del cabezal, hechos aquí.</summary>
        static AudioClip Rasca()
        {
            const int sr = 44100; int n = (int)(sr * 0.6f); var d = new float[n]; var g = new System.Random(21); float lp = 0f;
            for (int k = 0; k < 7; k++) { int at = (int)(sr * (0.02f + k * 0.07f + g.NextDouble() * 0.02f)); for (int i = 0; i < 1500 && at + i < n; i++) { lp += ((float)g.NextDouble() * 2f - 1f - lp) * 0.35f; d[at + i] += lp * 0.5f * Mathf.Exp(-i / 260f) + 0.12f * Mathf.Sin(i * 0.055f) * Mathf.Exp(-i / 420f); } }
            var c = AudioClip.Create("kilos_disco", n, 1, sr, false); c.SetData(d, 0); return c;
        }
    }
}
