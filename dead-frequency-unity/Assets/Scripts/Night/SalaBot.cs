// Juega la noche 8 (SalaControlNight) con ratón y teclado virtuales, como una persona: anda, mira, se sienta, busca en el ordenador,
// atiende al Locutor, se queda quieto con Kila y sobrecarga la cámara del Coro. Lo usan SalaControlTest, CadenaTest y el probador.
using System.Collections;
using UnityEngine;

namespace DeadFrequency
{
    public class SalaBot
    {
        readonly SalaControlNight n;
        public SalaBot(SalaControlNight n) { this.n = n; }
        internal bool Viva => n != null && (n.phase == SalaControlNight.Phase.Walk || n.phase == SalaControlNight.Phase.Sala);
        /// <summary>Kila se asoma: manos quietas. Mientras cuenta escondida, sigue a lo suyo.</summary>
        internal bool Kila => n.Quieta;
        public float NoLlega;      // segundos perdidos sin llegar a un sitio (para la prueba)

        static void Suelta() { Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); Input.VAxis("Vertical", 0f); Input.VAxis("Horizontal", 0f); }
        public IEnumerator Quieto() { Suelta(); Input.VButton(0, false); while (n != null && Viva && Kila) yield return null; }
        static IEnumerator Clic() { Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return null; }

        float Yaw(Vector3 p) { Vector3 d = p - n.cam.transform.position; return Mathf.DeltaAngle(n.walker.transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg); }
        void Mira(Vector3 p)
        {
            Vector3 d = p - n.cam.transform.position; float pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg, now = Mathf.DeltaAngle(0f, n.cam.transform.localEulerAngles.x);
            Input.VAxis("Mouse X", Mathf.Clamp(Yaw(p) * 0.09f, -2.2f, 2.2f)); Input.VAxis("Mouse Y", Mathf.Clamp((now - pitch) * 0.09f, -1.5f, 1.5f));
        }

        public IEnumerator Ve(Vector3 p, float cerca = 0.3f, float max = 14f)
        {
            for (float t = 0f; Viva && !Kila && n.modo == SalaControlNight.Modo.Libre; t += Time.deltaTime)
            {
                Vector3 d = StationFind.Flat(p - n.walker.transform.position); if (d.magnitude < cerca) break; if (t > max) { NoLlega += t; break; }
                Mira(new Vector3(p.x, n.cam.transform.position.y - 0.2f, p.z)); Input.VAxis("Vertical", Mathf.Abs(Yaw(p)) < 30f ? 1f : 0f); yield return null;
            }
            Suelta(); yield return null;
        }

        /// <summary>Apunta a una cosa y hace clic en ella.</summary>
        public IEnumerator Toca(string id, Vector3 p)
        {
            for (float t = 0f; Viva && !Kila && t < 5f && (n.mirando == null || n.mirando.id != id); t += Time.deltaTime) { Mira(p); yield return null; }
            Suelta(); if (Viva && !Kila && n.mirando != null && n.mirando.id == id) { yield return Clic(); yield return new WaitForSeconds(0.15f); }
        }

        public static Vector3 SitioPc = new Vector3(-1.32f, 0.34f, 38.0f), SitioMesa = new Vector3(1.0f, 0.34f, 35.0f), SitioCoro = new Vector3(2.1f, 0.34f, 36.45f), SitioPapel = new Vector3(-5.2f, 0.34f, 37.9f), Medio = new Vector3(0.4f, 0.34f, 36.6f), MedioIzq = new Vector3(-3.6f, 0.34f, 36.6f);
        IEnumerator Hasta(Vector3 p)
        {   // por el centro de la sala, para no engancharse en las sillas
            Vector3 yo = n.walker.transform.position; Vector3 m = p.x < -3f || yo.x < -3f ? MedioIzq : Medio;
            if (StationFind.Flat(p - yo).magnitude > 1.8f) yield return Ve(m, 0.45f);
            yield return Ve(p, 0.25f);
        }

        public IEnumerator Entra()
        {
            yield return Ve(new Vector3(-5.6f, 0f, 32.2f), 0.35f, 40f); yield return Toca("puerta", new Vector3(-5.5f, 1.5f, 33.3f)); yield return new WaitForSeconds(1.2f);
            yield return Ve(new Vector3(-5.6f, 0.34f, 35.1f), 0.3f); for (float t = 0f; t < 8f && n.phase == SalaControlNight.Phase.Walk; t += Time.deltaTime) yield return null;   // la puerta tarda en cerrarse
        }

        internal IEnumerator Modo(SalaControlNight.Modo m)
        {
            if (Kila || n.modo == m && n.asiento >= 1f) yield break;
            if (n.modo != SalaControlNight.Modo.Libre) { Input.VAxis("Vertical", -1f); yield return null; yield return null; Suelta(); for (float t = 0f; t < 2f && n.modo != SalaControlNight.Modo.Libre; t += Time.deltaTime) yield return null; }
            if (m == SalaControlNight.Modo.Libre || Kila) yield break;
            if (m == SalaControlNight.Modo.Ordenador) { yield return Hasta(SitioPc); yield return Toca("ordenador", new Vector3(-1.3f, 1.4f, 39f)); }
            else { yield return Hasta(SitioMesa); yield return Toca("mesa", new Vector3(1.2f, 1.28f, 33.95f)); }
            for (float t = 0f; t < 1.5f && n.asiento < 1f; t += Time.deltaTime) yield return null;
        }

        // ---- el ordenador
        internal static Vector3 Px(Vector2 g) => new Vector3(GuiKit.Offset.x + g.x * GuiKit.Scale, Screen.height - (GuiKit.Offset.y + g.y * GuiKit.Scale));
        public IEnumerator Pulsa(Rect r) { if (Kila) yield break; Input.VMouse(Px(r.center)); yield return null; yield return null; if (Kila) yield break; yield return Clic(); yield return new WaitForSeconds(0.95f); }
        /// <summary>Un paso hacia ese documento (nombres desde la raíz). Devuelve por Llegado si ya está abierto.</summary>
        bool Abierto(string[] ruta) => n.kilos.Abierto != null && n.kilos.Abierto.nombre == ruta[ruta.Length - 1];
        IEnumerator Abre(params string[] ruta)
        {
            var k = n.kilos; for (float t = 0f; t < 6f && !k.Listo && !Kila && n.modo == SalaControlNight.Modo.Ordenador; t += Time.deltaTime) yield return null;
            for (int i = 0; i < 24 && Viva && !Kila && !Abierto(ruta) && n.modo == SalaControlNight.Modo.Ordenador; i++)
            {
                if (k.HayAviso) { yield return Pulsa("aceptar"); continue; }
                if (ruta[ruta.Length - 1] == "PANEL_CONTROL") { yield return Menu("menu:panel"); continue; }
                if (k.Abierto != null) { yield return Pulsa(k.Abierto.nombre == "PLANTA_-1" && System.Array.IndexOf(ruta, "MATERIAL_ABAJO") >= 0 ? "trastero" : "cerrar"); continue; }
                if (!k.HayExplorador) { yield return Menu("menu:equipo"); continue; }
                int nivel = System.Array.IndexOf(ruta, k.Dir.nombre); if (nivel < 0) { if (k.Dir.padre == null) yield return Menu("menu:equipo"); else yield return Pulsa("atras"); continue; }
                yield return Pulsa(k.Hay("fila:" + ruta[nivel + 1]) ? "fila:" + ruta[nivel + 1] : "atras");
            }
        }
        IEnumerator Menu(string que) { if (!n.kilos.Hay(que)) yield return Pulsa("menu"); yield return Pulsa(que); }
        /// <summary>Lleva el ratón a algo de la imagen de KILOS y hace clic.</summary>
        public IEnumerator Pulsa(string id) { for (float t = 0f; t < 1f && !Kila && !n.kilos.Hay(id); t += Time.deltaTime) yield return null; if (!Kila && n.kilos.Hay(id) && n.modo == SalaControlNight.Modo.Ordenador) yield return Pulsa(n.kilos.Donde(id)); }

        // ---- la mesa
        public IEnumerator Arregla()
        {
            yield return Modo(SalaControlNight.Modo.Mesa); int q = n.pide; if (q < 0 || Kila || n.modo != SalaControlNight.Modo.Mesa) yield break;
            var d = n.Mandos[q]; Vector3 en = n.cam.WorldToScreenPoint(d.pieza.position + d.pieza.up * 0.03f); Input.VMouse(en); yield return new WaitForSeconds(0.4f);
            if (Kila) yield break; en = n.cam.WorldToScreenPoint(d.pieza.position + d.pieza.up * 0.03f); Input.VMouse(en); yield return null; yield return null; if (Kila) yield break; Input.VButton(0, true); yield return null; yield return null;
            for (float t = 0f; t < 12f && Viva && !Kila && n.pide == q; t += Time.deltaTime)
            {
                float e = d.meta - d.val; if (q == 0) en.x += Mathf.Clamp(e * 0.5f, -0.012f, 0.012f) * Screen.height; else if (q == 1) en.y += Mathf.Clamp(e * 0.4f, -0.010f, 0.010f) * Screen.height;
                if (q == 3) Input.VButton(0, d.val < 0.72f); Input.VMouse(en); yield return null;
            }
            Input.VButton(0, false); yield return null; yield return null;
        }

        public IEnumerator Rearma() { yield return Modo(SalaControlNight.Modo.Ordenador); if (Kila || n.modo != SalaControlNight.Modo.Ordenador) yield break; yield return Abre("PANEL_CONTROL"); if (!Kila && Abierto(new[] { "PANEL_CONTROL" }) && n.sinLuz && !n.kilos.Rearmando) yield return Pulsa("accion"); for (float t = 0f; t < Kilos.Rearme + 2f && n.sinLuz && Viva && !Kila; t += Time.deltaTime) yield return null; }
        public IEnumerator Echa() { yield return Modo(SalaControlNight.Modo.Libre); yield return Hasta(SitioCoro); yield return Toca("coro", new Vector3(2.86f, 1.75f, 35.82f)); for (float t = 0f; t < 1.2f && n.asiento < 1f; t += Time.deltaTime) yield return null; if (n.modo == SalaControlNight.Modo.Coro && !Kila) yield return ClicEn(new Vector3(3.07f, 1.64f, 36.52f)); yield return new WaitForSeconds(0.6f); }
        IEnumerator ClicEn(Vector3 p) { if (Kila) yield break; Input.VMouse(n.cam.WorldToScreenPoint(p)); yield return null; yield return null; if (!Kila) yield return Clic(); }

        /// <summary>Lo siguiente que haría una persona. objetivos = false: solo sobrevivir.</summary>
        public IEnumerator Paso()
        {
            if (Kila) { yield return Quieto(); yield break; }
            if (n.loc == SalaControlNight.Loc.Nada) { yield return new WaitForSeconds(0.3f); yield break; }
            if (n.sinLuz) { yield return Rearma(); yield break; }
            if (n.pide >= 0) { yield return Arregla(); yield break; }
            if (n.coroP > 0.72f) { yield return Echa(); yield break; }
            var k = n.kilos;
            if (n.TodoHecho) { yield return Modo(SalaControlNight.Modo.Libre); yield return new WaitForSeconds(0.2f); yield break; }
            if (k.DiarioImpreso && !n.diario) { yield return Modo(SalaControlNight.Modo.Libre); yield return Hasta(SitioPapel); yield return Toca("papel", new Vector3(-5.35f, 1.35f, 39.05f)); yield break; }
            yield return Modo(SalaControlNight.Modo.Ordenador); if (n.modo != SalaControlNight.Modo.Ordenador || Kila) yield break;
            if (!n.oidoMatanza || !n.oidaIrene)
            {
                yield return Abre(!n.oidoMatanza ? new[] { "KILOS", "MUSICA", "APLAUSOS_83" } : new[] { "KILOS", "DESCARTES", "TOMA_47" });
                if (!Kila && k.Abierto != null && k.Abierto.que == Kilos.Que.Audio && !k.Sonando) yield return Pulsa("accion");
                for (float t = 0f; t < 200f && Viva && !Kila && k.Sonando && n.pide < 0 && !n.sinLuz && n.coroP < 0.85f; t += Time.deltaTime) yield return null;
                yield break;
            }
            if (!k.PlanosVistos) { yield return Abre("KILOS", "OBRAS", "PLANTA_-1"); yield return new WaitForSeconds(1f); }
            yield return Abre("KILOS", "OBRAS", "MATERIAL_ABAJO", "CUADERNO_R"); if (!Kila && !k.DiarioImpreso && !k.Imprimiendo && Abierto(new[] { "CUADERNO_R" })) yield return Pulsa("imprimir");
            for (float t = 0f; t < 8f && k.Imprimiendo; t += Time.deltaTime) yield return null;
        }
    }
}
