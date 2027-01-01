// KILOS en las noches 6 y 7 (1-1-2027, fran: «quiero que esos ordenadores tengan el mismo sistema operativo que la noche 8 y cada uno tendrá
// ese minijuego con Kila»). Aquí están sus archivos y lo que hace falta para verlo desde una vista fija, sin sentarse como en la 8.
// Lo que se hace en cada uno sigue en su noche: los bloques de la cinta, en ControlNight; los expedientes, en TransmisorPC. Cada documento
// de esos es un «programa»: un nodo que se pinta él solo dentro de su ventana.
using UnityEngine;

namespace DeadFrequency
{
    public partial class Kilos
    {
        /// <summary>La carpeta que tiene acceso directo en el escritorio (noches 6 y 7).</summary>
        public Nodo Acceso { get; private set; }
        internal static Nodo Programa(string n, string tipo, string f, string tam, string icono, object dato) => new Nodo { nombre = n, tipo = tipo, fecha = f, tam = tam, que = Que.Programa, icono = icono, dato = dato };
        /// <summary>El programa que está abierto (solo puede haber uno), aunque tenga otra ventana encima.</summary>
        public Nodo EnMarcha { get { var v = ventanas.Find(w => w.n.que == Que.Programa); return v?.n; } }
        /// <summary>Busca por nombres desde la raíz; «PAPELERA» es la del escritorio.</summary>
        public Nodo Busca(string ruta)
        {
            Nodo n = raiz; foreach (var p in ruta.Split('/')) { n = n == raiz && p == "PAPELERA" ? papelera : n.hijos?.Find(x => x.nombre == p); if (n == null) return null; } return n;
        }
        public void Avisar(string titulo, string texto) => Globo(titulo, texto);
        internal void Rasca2(float v = 0.3f) => Rasguea(v);

        // ------------------------------------------------------------------ Noche 6: la sala de control y la cinta del 13 de noviembre
        Nodo Archivos6()
        {
            var cinta = C("CINTA_13-11-83", "13-11-83"); for (int i = 0; i < 4; i++) cinta.Con(Mas(cinta, Programa("BLOQUE_" + (i + 1), "Bloque de cinta", "13-11-83", new[] { "1 K", "2 K", "3 K", "2 K" }[i], "sonido", i))); Acceso = cinta;
            return C("KILOS", "", cinta,
                C("PARTES", "11-83",
                    T("PARTE_12-11", "12-11-83", "PARTE DE EMISIÓN · SÁBADO\n\nTodo en hora.\nEl Locutor ha pedido repasar las puertas del auditorio. Dice que una cierra mal.\n\nA mano: «Cierran todas bien. Las he mirado yo. R.»"),
                    T("PARTE_13-11", "13-11-83", "PARTE DE EMISIÓN · DOMINGO\n\nEntrada en directo: 23:58.\nFin: ________\n\nFirma: ________")),
                C("SISTEMA", "05-80",
                    T("LEEME", "05-80", "KILOS\nSistema de archivo de Radio Kilohercio\n\nLas cintas viejas salen torcidas. Cada bloque tiene su mando de TRACKING: cuando la onda se pone cuadrada, se deja quieto y se lee.\n\nMover el mando hace ruido en los altavoces. De noche, lo justo.")));
        }
        static Nodo[] Mas(Nodo c, Nodo n) { var l = c.hijos; l.Add(n); return l.ToArray(); }

        // ------------------------------------------------------------------ Noche 7: el ordenador del transmisor. Los documentos los rellena TransmisorPC
        Nodo Archivos7()
        {
            Nodo D(string n, int i, string f, string ic = "texto") => Programa(n, "Documento", f, "4 K", ic, i);
            var em = Acceso = C("EMISIONES", "", C("1983", "11-83", D("ESCALETA_13-11.DOC", 0, "13-11-83"), D("ESCALETA_FINAL.DOC", 1, "13-11-83"), T("AUDIENCIA.TXT", "13-11-83", "Programa del 13/11/1983.\nEntradas vendidas: 64.\nSala llena. Público de todas las edades.")), C("1991", "06-91", D("CIERRE.DOC", 5, "06-91")));
            return C("KILOS", "", em,
                C("PERSONAL", "", C("R", "", D("PLANO_ESTUDIO_A.IMG", 2, "1979", "plano"), T("RECORDATORIO.TXT", "", "Clave del plano: TPUBOP\n(cada letra, una hacia atrás en el abecedario)")), T("MIKEL.TXT", "", "Vigilante nocturno. Turno de 00:00 a 06:00.\nNo tocar el transmisor sin instrucciones.\nNo bajar al... [ilegible]")),
                C("MANTENIMIENTO", "", D("INFORME_OBRAS_1979.DOC", 3, "1979"), C("TRANSMISOR", "11-83", D("REGISTRO_FASES.LOG", 4, "13-11-83"), T("CLAVE.TXT", "", "Clave del registro: día y mes del último directo.\nFormato DDMM."))));
        }

        static Nodo Papelera(int noche) => noche == 7
            ? C("PAPELERA", "", T("NOTA.TXT", "", "No la olvides otra vez:\n\nS O S U A L P A"), T("NOTA_2.TXT", "", "Contraseña de la escaleta final: DIRECTO"))
            : C("PAPELERA", "", T("AVISO_PUERTAS", "13-11-83", "AVISO PARA CONSERJERÍA\n\nEsta noche las puertas del auditorio se cierran desde dentro del programa. No hace falta que suba nadie.\n\nSin firmar."));

        // ------------------------------------------------------------------ Mirarlo desde una vista fija (noches 6 y 7)
        /// <summary>El hueco de la pantalla en esas vistas: deja sitio a las pestañas de arriba y al walkie.</summary>
        public static Rect Hueco { get { float y = GuiKit.Top + 68f, h = GuiKit.Bottom - 12f - y; return new Rect(GuiKit.Left + 78f, y, h * 4f / 3f, h); } }
        /// <summary>El ratón, cada fotograma mientras se mira. Jugando al bosque ocupa la pantalla entera y se sale con un clic en la franja de arriba.</summary>
        public void VistaFija(bool clic, bool baja)
        {
            Enciende(); Rect todo = GuiKit.FullScreen; float h = todo.height * 0.97f, w = h * 4f / 3f; Marco = Jugando ? new Rect(todo.center.x - w / 2f, todo.center.y - h / 2f, w, h) : Hueco;
            if (Jugando && clic && !Bosque.Encerrado && Input.mousePosition.y > Screen.height * (1f - SalaControlNight.Franja)) { Bosque.Cierra(); return; }
            bool dentro = Marco.Contains(GuiKit.Mouse); Raton(EnImagen(GuiKit.Mouse), clic && dentro, baja); UnityEngine.Cursor.visible = !dentro;
        }
        /// <summary>La pantalla, desde OnGUI. Devuelve true si se está jugando: entonces no hay que pintar nada más.</summary>
        public bool PintaFija()
        {
            Marco = Jugando ? Marco : Hueco; Dibuja(true); GuiKit.BeginVirtual(); if (Jugando) GuiKit.Fill(GuiKit.FullScreen, Color.black); else { var m = Hueco; GuiKit.Fill(new Rect(m.x - 12f, m.y - 10f, m.width + 24f, m.height + 20f), GuiKit.Hex("#23211d")); } Muestrate(); return Jugando;
        }
        /// <summary>Se deja de mirar.</summary>
        public void Aparta() { Levantarse(); UnityEngine.Cursor.visible = true; }
    }
}
