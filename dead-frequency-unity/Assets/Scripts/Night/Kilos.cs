// KILOS 2.1 (31-12-2026, noche 8 nueva de fran): el sistema del ordenador viejo de la sala de control del Estudio A.
// Fósforo verde, solo ratón: carpetas, documentos, un plano y grabaciones. Lo usa SalaControlNight, que decide cuándo se está sentado.
// Hay tres cosas que buscar: la emisión de la matanza (guardada en MUSICA como si fueran aplausos), la cinta entera de Irene (una toma
// sin nombre de DESCARTES) y el diario de R. (en la carpeta del material de abajo, a la que solo se llega por el plano del sótano).
// Nada se señala en pantalla: se deduce por fechas, duraciones y lo que cuentan los papeles.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class Kilos
    {
        public enum Que { Carpeta, Texto, Audio, Plano, Luz }
        /// <summary>Una frase (o un sonido) de una grabación. secs manda si no hay voz.</summary>
        public class Paso { public string voz, texto; public float secs, espera, vol = 1f; public string fondo; }

        public class Nodo
        {
            public string nombre, tipo = "", fecha = "", tam = ""; public Que que; public List<Nodo> hijos; public Nodo padre;
            public string[] paginas; public bool imprimible, oculto; public Paso[] pasos; public int logro = -1; public int siguiente;
            public Nodo Con(params Nodo[] ns) { hijos = new List<Nodo>(ns); foreach (var n in ns) n.padre = this; return this; }
        }

        public const int Matanza = 0, Irene = 1, Diario = 2;
        public readonly Nodo raiz;
        Nodo dir, abierto, material;
        public Nodo Dir => dir; public Nodo Abierto => abierto;
        public bool PlanosVistos { get; private set; }
        public bool SinLuz;                         // la sala está a oscuras: el ordenador va con la batería
        public bool Rearmando => rearme > 0f;
        public bool Imprimiendo => imprime > 0f;
        public bool Sonando => sonando;
        public bool DiarioImpreso { get; private set; }
        readonly bool[] oido = new bool[2];
        public bool Oido(int k) => oido[k];

        /// <summary>Se ha oído entera una grabación que se buscaba (Matanza o Irene).</summary>
        public Action<int> AlOir; public Action AlImprimir, AlVerPlanos, AlRearmar, AlSalir;
        public Action<string, float> Di;

        readonly AudioSource voz, fondo, disco;
        float ahora, leyendo, rearme, imprime, pasoFin; Nodo porAbrir; bool sonando; int pag; string aviso; float avisoFin;
        AudioClip clic;

        public Kilos(GameObject host)
        {
            voz = StationFind.MakeSource(host, 0f, false); fondo = StationFind.MakeSource(host, 0f, true); disco = StationFind.MakeSource(host, 0f, false);
            foreach (var s in new[] { voz, fondo, disco }) { s.spatialBlend = 0.75f; s.minDistance = 1.6f; s.maxDistance = 14f; }
            clic = Rasca(); raiz = Archivos(); dir = raiz;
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

            var programas = C("PROGRAMAS", "11-83",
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
                new Nodo { nombre = "REARME_LUZ", tipo = "PROGRAMA", fecha = "05-80", tam = "3 K", que = Que.Luz },
                T("LEEME", "05-80", "KILOS 2.1\nSistema de archivo de Radio Kilohercio\n\nSi salta la luz, el ordenador aguanta con la batería. La sala no. Para eso está REARME_LUZ.\n\nLa impresora tiene papel para un documento. Que sea bueno."),
                T("REGISTRO", "11-83", "ÚLTIMOS ACCESOS\n\n13-11-83  23:41  R.\n14-11-83  01:20  LOCUTOR\n14-11-83  01:21  LOCUTOR\n14-11-83  01:22  LOCUTOR\n\nUsuario actual: ________"));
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

        // ------------------------------------------------------------------ Cada fotograma
        /// <summary>quieto: Kila está en la sala; la frase en curso acaba y la grabación espera.</summary>
        public void Tick(float dt, bool quieto)
        {
            ahora += dt;
            if (leyendo > 0f && !quieto) { leyendo -= dt; if (leyendo <= 0f) Muestra(); }
            if (rearme > 0f) { rearme -= dt; if (rearme <= 0f) { SinLuz = false; Aviso("CORRIENTE RESTABLECIDA"); AlRearmar?.Invoke(); } }
            if (imprime > 0f) { imprime -= dt; if (imprime <= 0f) { DiarioImpreso = true; Aviso("IMPRESO. RECOJA EL PAPEL."); AlImprimir?.Invoke(); } }
            if (!sonando) return;
            var n = abierto; if (ahora < pasoFin || quieto) return;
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
        public void Levantarse() { Para(); }
        public void Para()
        {
            if (!sonando) return;
            sonando = false; voz.Stop(); fondo.Stop(); if (abierto != null && abierto.siguiente > 0) abierto.siguiente--;
        }
        public void Callar() { sonando = false; voz.Stop(); fondo.Stop(); disco.Stop(); }

        void Aviso(string s) { aviso = s; avisoFin = ahora + 3.5f; }
        void Rasguea(float v = 0.5f) => StationFind.PlayOneShot(disco, clic, v);

        /// <summary>El disco tarda un poco en leer: se oye rascar.</summary>
        void Abre(Nodo n) { Para(); porAbrir = n; leyendo = n.que == Que.Carpeta ? 0.35f : 0.7f; Rasguea(); }
        void Muestra()
        {
            var n = porAbrir; porAbrir = null; if (n == null) return;
            if (n.que == Que.Carpeta) { dir = n; abierto = null; return; }
            abierto = n; pag = 0; subt = "";
            if (n.que == Que.Plano && !PlanosVistos) { PlanosVistos = true; material.oculto = false; AlVerPlanos?.Invoke(); }
        }
        void Atras() { Para(); if (abierto != null) { abierto = null; Rasguea(0.25f); } else if (dir.padre != null) { dir = dir.padre; Rasguea(0.25f); } }

        // ------------------------------------------------------------------ Dónde va cada cosa (r = la pantalla, en unidades de GuiKit)
        public Rect Marco;
        float U => Marco.height / 600f;
        Rect R(float x, float y, float w, float h) => new Rect(Marco.x + x * U, Marco.y + y * U, w * U, h * U);
        float Ancho => Marco.width / U;
        public List<Nodo> Lista() => dir.hijos.FindAll(n => !n.oculto);
        public Rect Fila(int i) => R(24f, 124f + i * 36f, Ancho - 48f, 34f);
        public Rect BotonAtras => R(24f, 548f, 150f, 34f);
        public Rect BotonSalir => R(Ancho - 174f, 548f, 150f, 34f);
        public Rect BotonMas => R(Ancho / 2f + 8f, 548f, 170f, 34f);
        public Rect BotonMenos => R(Ancho / 2f - 178f, 548f, 170f, 34f);
        public Rect BotonAccion => R(Ancho / 2f - 130f, 488f, 260f, 42f);
        public Rect ZonaTrastero => Sala(4f, 10f, 1f, 10f);
        // el sótano de verdad (DFSotanoBuild): x −3..20, z −4..18
        Rect Sala(float x0, float x1, float z0, float z1) { const float k = 19.5f; return R(150f + (x0 + 3f) * k, 508f - (z1 + 4f) * k, (x1 - x0) * k, (z1 - z0) * k); }

        public void Clic(Vector2 m)
        {
            if (leyendo > 0f) return;
            if (BotonSalir.Contains(m)) { AlSalir?.Invoke(); return; }
            if (Rearmando) return;
            if (BotonAtras.Contains(m) && (abierto != null || dir.padre != null)) { Atras(); return; }
            if (abierto == null) { var l = Lista(); for (int i = 0; i < l.Count; i++) if (Fila(i).Contains(m)) { Abre(l[i]); return; } return; }
            switch (abierto.que)
            {
                case Que.Audio:
                    if (!BotonAccion.Contains(m)) return;
                    if (sonando) Para(); else { sonando = true; pasoFin = 0f; }
                    Rasguea(0.3f); break;
                case Que.Texto:
                    if (BotonMas.Contains(m) && pag < abierto.paginas.Length - 1) { pag++; Rasguea(0.2f); }
                    else if (BotonMenos.Contains(m) && pag > 0) { pag--; Rasguea(0.2f); }
                    else if (abierto.imprimible && BotonAccion.Contains(m) && !Imprimiendo && !DiarioImpreso)
                    {
                        if (SinLuz) { Aviso("LA IMPRESORA NO TIENE CORRIENTE"); return; }
                        imprime = 6f; Rasguea();
                    }
                    break;
                case Que.Plano: if (ZonaTrastero.Contains(m)) Abre(material); break;
                case Que.Luz:
                    if (!BotonAccion.Contains(m)) return;
                    if (!SinLuz) Aviso("LA CORRIENTE ESTÁ BIEN"); else { rearme = 4f; Rasguea(); }
                    break;
            }
        }

        /// <summary>El diario, para la libreta.</summary>
        public static string[] PaginasDiario() { if (diarioTxt == null) diarioTxt = new Kilos().raiz.hijos[4].hijos[3].hijos[0].paginas; return diarioTxt; }
        static string[] diarioTxt;
        Kilos() { raiz = Archivos(); }

        // ------------------------------------------------------------------ Dibujo
        static readonly Color V = new Color(0.50f, 1f, 0.58f), Tenue = new Color(0.27f, 0.62f, 0.34f), Fondo = new Color(0.012f, 0.045f, 0.02f), Mal = new Color(1f, 0.62f, 0.3f);
        static Font mono; static readonly Dictionary<int, GUIStyle> estilos = new Dictionary<int, GUIStyle>();
        void Tx(string s, float x, float y, float w, float h, int tam, Color c, TextAnchor a = TextAnchor.UpperLeft, bool parte = false)
        {
            if (mono == null) mono = Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Lucida Console", "Courier New" }, 20);
            int px = Mathf.Max(8, Mathf.RoundToInt(tam * U)), k = px * 100 + (int)a * 2 + (parte ? 1 : 0);
            if (!estilos.TryGetValue(k, out var st)) estilos[k] = st = new GUIStyle { font = mono, fontSize = px, alignment = a, wordWrap = parte, clipping = TextClipping.Overflow };
            st.normal.textColor = c; GUI.Label(R(x, y, w, h), s, st);
        }
        void Boton(Rect r, string s, bool vale = true)
        {
            bool h = vale && r.Contains(GuiKit.Mouse); GuiKit.Fill(r, h ? V : new Color(V.r, V.g, V.b, 0.10f)); GuiKit.Stroke(r, vale ? V : Tenue, 1f);
            var o = new Rect((r.x - Marco.x) / U, (r.y - Marco.y) / U, r.width / U, r.height / U); Tx(s, o.x, o.y, o.width, o.height, 18, h ? Fondo : vale ? V : Tenue, TextAnchor.MiddleCenter);
        }

        public void Pinta()
        {
            float w = Ancho; GuiKit.Fill(Marco, Fondo);
            GuiKit.Fill(R(0f, 0f, w, 40f), new Color(V.r, V.g, V.b, 0.85f)); Tx("KILOS 2.1", 24f, 0f, 300f, 40f, 22, Fondo, TextAnchor.MiddleLeft); Tx(SinLuz ? "BATERÍA" : "RED ELÉCTRICA", w - 324f, 0f, 300f, 40f, 18, Fondo, TextAnchor.MiddleRight);
            if (SinLuz && Mathf.Repeat(ahora, 1f) < 0.6f) Tx("SIN CORRIENTE EN LA SALA", 0f, 0f, w, 40f, 18, new Color(0.45f, 0.1f, 0f), TextAnchor.MiddleCenter);
            string ruta = ""; for (var n = abierto ?? dir; n != null; n = n.padre) ruta = n.nombre + (ruta == "" ? "" : "\\" + ruta);
            Tx(ruta + (Mathf.Repeat(ahora, 1f) < 0.5f ? "_" : ""), 24f, 52f, w - 48f, 26f, 18, V);
            GuiKit.Fill(R(24f, 82f, w - 48f, 1.5f), Tenue);
            if (leyendo > 0f) Tx("LEYENDO DISCO" + new string('.', 1 + Mathf.FloorToInt(ahora * 6f) % 3), 0f, 280f, w, 40f, 24, V, TextAnchor.MiddleCenter);
            else if (abierto == null) PintaLista(w);
            else if (abierto.que == Que.Texto) PintaTexto(w);
            else if (abierto.que == Que.Audio) PintaAudio(w);
            else if (abierto.que == Que.Plano) PintaPlano(w);
            else PintaLuz(w);
            if (abierto != null || dir.padre != null) Boton(BotonAtras, "< VOLVER");
            Boton(BotonSalir, "LEVANTARSE");
            if (Imprimiendo || ahora < avisoFin) { string s = Imprimiendo ? "IMPRIMIENDO" + new string('.', 1 + Mathf.FloorToInt(ahora * 3f) % 3) : aviso; GuiKit.Fill(R(w / 2f - 230f, 440f, 460f, 38f), V); Tx(s, w / 2f - 230f, 440f, 460f, 38f, 19, Fondo, TextAnchor.MiddleCenter); }
            // líneas del tubo y una franja que baja
            for (float y = 0f; y < 600f; y += 4f) GuiKit.Fill(R(0f, y, w, 1.4f), new Color(0f, 0f, 0f, 0.22f));
            GuiKit.Fill(R(0f, Mathf.Repeat(ahora * 70f, 700f) - 60f < 0f ? 0f : Mathf.Min(560f, Mathf.Repeat(ahora * 70f, 700f) - 60f), w, 40f), new Color(V.r, V.g, V.b, 0.025f));
        }

        void PintaLista(float w)
        {
            Tx("NOMBRE", 34f, 92f, 300f, 24f, 15, Tenue); Tx("TIPO", w * 0.47f, 92f, 200f, 24f, 15, Tenue); Tx("FECHA", w * 0.66f, 92f, 200f, 24f, 15, Tenue); Tx("TAMAÑO", w - 234f, 92f, 200f, 24f, 15, Tenue, TextAnchor.UpperRight);
            var l = Lista();
            for (int i = 0; i < l.Count; i++)
            {
                var n = l[i]; bool h = Fila(i).Contains(GuiKit.Mouse); if (h) GuiKit.Fill(Fila(i), V); Color c = h ? Fondo : V, d = h ? Fondo : Tenue; float y = 124f + i * 36f;
                Tx((n.que == Que.Carpeta ? "[" + n.nombre + "]" : n.nombre), 34f, y, 340f, 34f, 20, c, TextAnchor.MiddleLeft); Tx(n.tipo, w * 0.47f, y, 200f, 34f, 17, d, TextAnchor.MiddleLeft); Tx(n.fecha == "" ? "--" : n.fecha, w * 0.66f, y, 200f, 34f, 17, d, TextAnchor.MiddleLeft);
                Tx(n.que == Que.Carpeta ? n.hijos.FindAll(q => !q.oculto).Count + " ARCH." : n.tam, w - 234f, y, 200f, 34f, 17, d, TextAnchor.MiddleRight);
            }
        }

        void PintaTexto(float w)
        {
            var n = abierto; Tx(n.paginas[pag], 40f, 100f, w - 80f, 380f, 20, V, TextAnchor.UpperLeft, true);
            if (n.paginas.Length > 1) { Boton(BotonMenos, "< ANTERIOR", pag > 0); Boton(BotonMas, "SIGUIENTE >", pag < n.paginas.Length - 1); Tx((pag + 1) + "/" + n.paginas.Length, w - 140f, 92f, 100f, 24f, 16, Tenue, TextAnchor.UpperRight); }
            if (n.imprimible) Boton(BotonAccion, DiarioImpreso ? "YA IMPRESO" : "IMPRIMIR", !DiarioImpreso && !Imprimiendo);
        }

        void PintaAudio(float w)
        {
            var n = abierto; Tx(n.nombre, 0f, 110f, w, 40f, 28, V, TextAnchor.MiddleCenter); Tx("DURACIÓN " + n.tam, 0f, 150f, w, 26f, 17, Tenue, TextAnchor.MiddleCenter);
            for (int i = 0; i < 48; i++)
            {
                float a = sonando ? 6f + 62f * Mathf.PerlinNoise(i * 0.37f, ahora * 5f) * (voz.isPlaying ? 1f : 0.3f) : 3f; float x = 60f + i * (w - 120f) / 48f;
                GuiKit.Fill(R(x, 250f - a / 2f, (w - 120f) / 48f - 3f, a), sonando ? V : Tenue);
            }
            GuiKit.Stroke(R(60f, 312f, w - 120f, 12f), Tenue, 1f); GuiKit.Fill(R(62f, 314f, (w - 124f) * n.siguiente / Mathf.Max(1f, n.pasos.Length), 8f), V);
            Tx(sonando ? subt : "", 60f, 340f, w - 120f, 90f, 19, V, TextAnchor.UpperCenter, true); Boton(BotonAccion, sonando ? "PARAR" : n.siguiente > 0 ? "SEGUIR" : "REPRODUCIR");
        }

        void PintaPlano(float w)
        {
            Tx("RADIO KILOHERCIO · PLANTA -1 · 1979", 40f, 90f, w - 80f, 24f, 17, Tenue);
            void Una(string s, float x0, float x1, float z0, float z1, int t = 14) { var r = Sala(x0, x1, z0, z1); bool h = s == "TRASTERO" && r.Contains(GuiKit.Mouse); GuiKit.Fill(r, h ? new Color(V.r, V.g, V.b, 0.35f) : new Color(V.r, V.g, V.b, 0.06f)); GuiKit.Stroke(r, V, 2f); Tx(s, (r.x - Marco.x) / U, (r.y - Marco.y) / U, r.width / U, r.height / U, t, V, TextAnchor.MiddleCenter, true); }
            Una("PASILLO", 3f, 12f, -1f, 1f, 13); Una("CONDUCTO", 15.2f, 16.8f, 4f, 12f, 10); Una("PASO", 6f, 12.5f, 14f, 16f, 12); Una("", 6f, 8f, 10f, 14f);
            Una("CALDERAS", 12f, 20f, -4f, 4f, 16); Una("LAVADERO", 12.5f, 19.5f, 12f, 18f, 16); Una("TRASTERO", 4f, 10f, 1f, 10f, 16); Una("", -3f, 3f, -3f, 3f);
            var e = Sala(-3f, 3f, -3f, 3f); float ex = (e.x - Marco.x) / U, ey = (e.y - Marco.y) / U; for (int i = 0; i < 7; i++) GuiKit.Fill(R(ex + 10f + i * 14f, ey + 6f, 1.5f, 24f), V); Tx("BAJADA DESDE\nLA TRAMPILLA\nDEL ESTUDIO A", ex, ey + 32f, 117f, 80f, 13, V, TextAnchor.MiddleCenter);
            Tx("A lápiz: «Aquí abajo\nno llega la señal.\nLlega otra cosa.»", 40f, 128f, 260f, 90f, 16, Tenue);
        }

        void PintaLuz(float w)
        {
            Tx("REARME DE LA LUZ", 0f, 130f, w, 40f, 26, V, TextAnchor.MiddleCenter);
            Tx(SinLuz ? "ESTADO: DIFERENCIAL SALTADO" : "ESTADO: NORMAL", 0f, 200f, w, 30f, 20, SinLuz ? Mal : V, TextAnchor.MiddleCenter);
            GuiKit.Stroke(R(120f, 280f, w - 240f, 34f), V, 2f); if (Rearmando) GuiKit.Fill(R(124f, 284f, (w - 248f) * (1f - rearme / 4f), 26f), V);
            Boton(BotonAccion, Rearmando ? "REARMANDO..." : "REARMAR", !Rearmando);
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
