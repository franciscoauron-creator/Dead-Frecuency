// Prueba n8_sala (31-12-2026): -dfsala -dfshot <carpeta>. Con ratón y teclado virtuales y sin tocar la partida:
//  1) entrar y que se cierre, mirar los mandos, arreglar las cuatro peticiones, sobrecarga y rearme, Kila (quieto y moviéndose) y GAME OVER;
//  2) otra vez entera con SalaBot hasta las 6, con el 873 si se pasa -dfsombramedia, y el diario en la libreta.
// Con -dfmuere se comprueba además que el Locutor y el Coro llegan andando y matan.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class SalaControlTest : MonoBehaviour
    {
        static SalaControlTest inst; string dir; int pass, fail; readonly StringBuilder rep = new StringBuilder(); readonly List<string> errors = new List<string>(); SalaControlNight n; SalaBot b;
        internal static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfshot"); if (inst != null || i < 0 || i + 1 >= a.Length || System.Array.IndexOf(a, "-dfsala") < 0) return;
            Input.ForceVirtual = true; Flow.TestNight(8); inst = new GameObject("SalaControlTest").AddComponent<SalaControlTest>(); DontDestroyOnLoad(inst.gameObject); inst.dir = a[i + 1]; Application.logMessageReceived += inst.OnLog; inst.StartCoroutine(inst.Run());
        }
        void OnLog(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) errors.Add(t + ": " + m + "\n" + s); }
        void Check(string q, bool ok) { if (ok) pass++; else fail++; rep.AppendLine((ok ? "PASS  " : "FAIL  ") + q); Guarda(); }
        IEnumerator Shot(string s) { DFFpsLog.Shot(Path.Combine(dir, "n8_" + s + ".png")); yield return null; yield return null; }
        IEnumerator Until(System.Func<bool> ok, float max) { for (float t = 0f; t < max && !ok(); t += Time.deltaTime) yield return null; }
        IEnumerator Busca() { n = null; for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 90f && (n == null || n.walker == null || LoadingScreen.Busy); ) { n = FindAnyObjectByType<SalaControlNight>(); yield return null; } b = new SalaBot(n); yield return new WaitForSeconds(0.8f); }
        void Guarda(string fin = "EN CURSO") { var sb = new StringBuilder().AppendLine("modo=sala (noche 8, sala de control)").AppendLine($"pruebas: {pass} PASS, {fail} FAIL").AppendLine(fin).Append(rep).AppendLine($"errores/excepciones en el log: {errors.Count}"); foreach (var e in errors) sb.AppendLine(e); File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString()); }

        IEnumerator Dentro()
        {
            yield return b.Entra(); yield return Until(() => n.phase == SalaControlNight.Phase.Sala, 3f);
            yield return Until(() => n.loc == SalaControlNight.Loc.Ensaya, 30f);
        }

        IEnumerator Run()
        {
            yield return Busca(); yield return Shot("00_fuera"); yield return b.Entra(); yield return Until(() => n.phase == SalaControlNight.Phase.Sala, 3f);
            Check("un clic abre la puerta, Mikel entra andando y se cierra detrás", n.phase == SalaControlNight.Phase.Sala && n.bloqueada); if (n.phase != SalaControlNight.Phase.Sala) { yield return Shot("00_atascado"); Fin(); yield break; }
            yield return b.Ve(SalaBot.MedioIzq); yield return Shot("01_dentro");
            yield return Until(() => n.loc == SalaControlNight.Loc.Ensaya, 30f); Check("se abre el telón y el Locutor saluda", n.telon >= 1f && n.locutor != null && n.focosOn == 3);
            n.kilaEn = 1e9f; n.ensayaT = 1e9f;
            foreach (var (s, p, m) in new[] { ("02_mesa_de_pie", SalaBot.SitioMesa, new Vector3(1.2f, 1.28f, 33.95f)), ("03_panel_coro", SalaBot.SitioCoro, new Vector3(2.9f, 1.75f, 35.95f)), ("04_ordenador_de_pie", SalaBot.SitioPc + Vector3.back * 0.5f, new Vector3(-1.3f, 1.4f, 39f)) })
            { yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(p); for (int i = 0; i < 60; i++) { Input.VAxis("Vertical", 0f); MiraA(m); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); yield return Shot(s); }
            Check($"se llega andando a la mesa, al panel y al ordenador (perdidos {b.NoLlega:F0} s)", b.NoLlega < 1f);

            // cada puesto se ve entero en cualquier pantalla (fran, 1-1-2027: «el panel no se ve entero cuando entras en él»)
            foreach (var (m, s) in new[] { (SalaControlNight.Modo.Mesa, "mesa de regidor"), (SalaControlNight.Modo.Coro, "panel del Coro"), (SalaControlNight.Modo.Ordenador, "ordenador") })
                foreach (var (asp, t) in new[] { (16f / 9f, "16:9"), (16f / 10f, "16:10"), (21f / 9f, "21:9"), (4f / 3f, "4:3") }) { float bd = n.Borde(m, asp); float al = n.Alto(m, asp); Check($"{s} entera en {t} (llega al {bd * 100f:F0} % del borde; por arriba, al {al * 100f:F0} %, y la franja de salir empieza en el 92 %)", bd < 0.97f && al < 0.92f); }
            foreach (var (s, sitio, id, mira) in new[] { ("mesa", SalaBot.SitioMesa, "mesa", new Vector3(1.2f, 1.28f, 33.95f)), ("coro", SalaBot.SitioCoro, "coro", new Vector3(2.86f, 1.75f, 35.82f)), ("ordenador", SalaBot.SitioPc, "ordenador", new Vector3(-1.3f, 1.4f, 39f)) })
            {
                yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(sitio, 0.25f); yield return b.Toca(id, mira); Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.3f)); yield return Until(() => n.asiento >= 1f, 3f); yield return new WaitForSeconds(0.6f); Check("se entra en " + s, n.asiento >= 1f); yield return Shot("04_puesto_" + s);
                Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.9f)); yield return null; yield return null; bool fueraFranja = n.EnSalida; Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.96f)); yield return new WaitForSeconds(0.4f); Vector3 pie = n.walker.transform.position;
                Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => n.modo == SalaControlNight.Modo.Libre, 2f); yield return new WaitForSeconds(0.3f);
                Check("un clic arriba de la pantalla levanta de " + s + " y no toca nada más", !fueraFranja && n.modo == SalaControlNight.Modo.Libre && !n.sinLuz && (n.walker.transform.position - pie).magnitude < 0.05f);
            }

            // las cuatro peticiones
            for (int q = 0; q < 4; q++)
            {
                n.Pide(q); yield return new WaitForSeconds(1.4f); if (q == 0) { Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.9f)); }
                float t0 = Time.time; for (float t = 0f; t < 40f && n.pide == q; t += Time.deltaTime) { yield return b.Arregla(); if (n.modo == SalaControlNight.Modo.Mesa && n.pide == q) yield return Shot("05_peticion_" + q + "_sigue"); }
                Check($"petición {q}: se arregla en la mesa ({Time.time - t0:F0} s)", n.pide < 0); yield return Shot("05_peticion_" + q + "_bien"); n.ensayaT = 1e9f;
            }
            Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.95f)); yield return new WaitForSeconds(1.6f); yield return Shot("06_escenario_de_cerca");
            for (int q = 0; q < 3; q++) { n.Pide(q); yield return new WaitForSeconds(1.5f); yield return Shot("06_fallo_" + q); yield return b.Arregla(); Input.VMouse(new Vector3(Screen.width * 0.5f, Screen.height * 0.95f)); yield return new WaitForSeconds(0.6f); n.ensayaT = 1e9f; }

            // el Coro
            n.coroP = 0.5f; yield return b.Quieto(); yield return null; Input.VAxis("Vertical", -1f); yield return null; yield return null; Input.VAxis("Vertical", 0f); yield return Until(() => n.modo == SalaControlNight.Modo.Libre, 2f);
            yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(SalaBot.SitioCoro); foreach (float p in new[] { 0.05f, 0.45f, 0.7f, 0.97f }) { for (int i = 0; i < 70; i++) { n.coroP = p; MiraA(new Vector3(2.86f, 1.75f, 35.82f)); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); yield return Shot("07_coro_" + (int)(p * 100)); }
            n.coroP = 0.7f; yield return b.Echa(); yield return Shot("07_coro_sentado"); yield return new WaitForSeconds(0.5f); Check("sobrecarga: salta la luz y el Coro vuelve detrás", n.sinLuz && n.coroP == 0f); yield return Shot("08_apagon");
            yield return b.Rearma(); yield return Shot("09_rearme"); Check("se rearma en el ordenador", !n.sinLuz);

            // Kila: primero quieto
            n.kilaEn = 0f; yield return Until(() => b.Kila, 5f); Input.VAxis("Vertical", 0f); yield return Until(() => n.pollo == SalaControlNight.Pollo.Canta, 8f); Check($"Kila sale del hueco y se cuelga del techo boca abajo (pies a {n.kila.transform.position.y:F2} m, cara a {n.Rostro.y:F2} m)", n.kila.transform.up.y < -0.99f && Mathf.Abs(n.kila.transform.position.y - 3.33f) < 0.03f && n.Rostro.y < 2.4f);
            yield return Until(() => n.pollo == SalaControlNight.Pollo.Fuera, 60f); Check("si no se mueve nada, sube y se va", n.phase == SalaControlNight.Phase.Sala && n.fallos == 0);
            // luego de pie, mirándola, y moviéndose
            n.kilaEn = 1e9f; yield return b.Quieto(); Input.VAxis("Vertical", -1f); yield return null; yield return null; Input.VAxis("Vertical", 0f); yield return Until(() => n.modo == SalaControlNight.Modo.Libre, 2f); yield return b.Ve(SalaBot.MedioIzq + new Vector3(-0.4f, 0f, 1.2f), 0.5f);
            for (int i = 0; i < 60; i++) { MiraA(new Vector3(-1.6f, 1.6f, 36.65f)); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f);
            n.kilaEn = 0f; yield return Until(() => n.pollo == SalaControlNight.Pollo.Baja && n.polloT > 1.25f, 8f); yield return Shot("10_kila_asoma"); yield return Until(() => n.polloT > 2.5f, 3f); yield return Shot("10_kila_sale"); yield return Until(() => n.polloT > 3.5f, 3f); yield return Shot("10_kila_techo"); yield return Until(() => n.pollo == SalaControlNight.Pollo.Canta && n.polloT > 2f, 8f); yield return Shot("11_kila_canta");
            yield return Until(() => n.pollo == SalaControlNight.Pollo.Mira && n.polloT > 0.5f, 8f); yield return Shot("12_kila_mira"); Check("quieto también de pie: ningún fallo", n.fallos == 0); yield return Until(() => n.pollo == SalaControlNight.Pollo.Sube && n.polloT > 0.7f, 40f); yield return Shot("12_kila_se_va"); yield return Until(() => n.pollo == SalaControlNight.Pollo.Fuera, 8f); n.kilaEn = 0f; yield return Until(() => n.pollo == SalaControlNight.Pollo.Canta, 12f);
            yield return Until(() => n.Estricta && n.pollo == SalaControlNight.Pollo.Canta, 8f); for (int i = 0; i < 6; i++) { Input.VAxis("Mouse X", 0.5f); yield return null; } Input.VAxis("Mouse X", 0f); yield return null; Check("mover el ratón mientras canta: te ve", n.fallos == 1);
            yield return Until(() => n.pollo != SalaControlNight.Pollo.Viene, 8f); yield return Shot("13_kila_cerca"); yield return Until(() => n.Estricta, 5f); Input.VAxis("Vertical", 1f); yield return null; yield return null; yield return null; Input.VAxis("Vertical", 0f); yield return Until(() => n.pollo == SalaControlNight.Pollo.Cae && n.polloT > 0.5f, 8f); yield return Shot("13_kila_encima"); yield return Until(() => n.polloT > 0.88f, 1f); yield return Shot("13_kila_cae");
            yield return Until(() => n.phase == SalaControlNight.Phase.Dead, 8f); Check("moverse otra vez: GAME OVER de Kila", n.phase == SalaControlNight.Phase.Dead && DeathScreen.Key(n.deathText) == "kila"); yield return new WaitForSeconds(3f); yield return Shot("14_muerte");

            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfmuere") >= 0)
            {
                yield return Otra(); yield return Dentro(); n.kilaEn = 1e9f; n.Pide(0); n.pideT = 44f; yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(SalaBot.SitioMesa); yield return Until(() => n.loc == SalaControlNight.Loc.Baja, 8f); float s0 = Time.time; float salto = 0f; Vector3 u = Marcha.On(n.locutor).Now; int f = 0;
                while (n.phase == SalaControlNight.Phase.Sala && n.fin1 == SalaControlNight.Fin1.No && Time.time - s0 < 70f) { Vector3 v = Marcha.On(n.locutor).Now; salto = Mathf.Max(salto, Vector3.Distance(u, v)); u = v; MiraA(v + Vector3.up * 1.4f); if (Time.time - s0 > f * 3.2f) { yield return Shot("15_locutor_sube_" + f); f++; } yield return null; }
                Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); Check($"sin arreglarlo, el Locutor baja y sube andando (tarda {Time.time - s0:F0} s, salto mayor {salto * 100f:F0} cm)", salto < 0.2f);
                yield return Final2("locutor", "15_locutor");
                yield return new WaitForSeconds(3f); yield return Otra(); yield return Dentro(); n.kilaEn = 1e9f; n.ensayaT = 1e9f; yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(SalaBot.SitioCoro); n.coroP = 0.99f; s0 = Time.time; f = 0;
                while (n.phase == SalaControlNight.Phase.Sala && n.fin1 == SalaControlNight.Fin1.No && Time.time - s0 < 70f) { MiraA(new Vector3(2.86f, 1.75f, 35.82f)); if (Time.time - s0 > f * 2.6f) { yield return Shot("16_coro_viene_" + f); f++; } yield return null; }
                Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); Check($"sin sobrecargar, el Coro sale de su sala (tarda {Time.time - s0:F0} s)", Time.time - s0 < 25f);
                yield return Final2("coro", "16_coro"); yield return new WaitForSeconds(3f);
                // Kila, sentado al ordenador: la cámara se vuelve y se la ve caer
                yield return Otra(); yield return Dentro(); n.ensayaT = 1e9f; n.kilaEn = 1e9f; yield return b.Modo(SalaControlNight.Modo.Ordenador); yield return new WaitForSeconds(1f); n.kilaEn = 0f;
                for (int i = 0; i < 2; i++) { yield return Until(() => n.Estricta && n.pollo == SalaControlNight.Pollo.Canta, 14f); Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => n.pollo != SalaControlNight.Pollo.Canta, 3f); }
                yield return Until(() => n.pollo == SalaControlNight.Pollo.Cae && n.polloT > 0.5f, 9f); yield return Shot("17_kila_pc"); yield return Until(() => n.polloT > 0.9f, 1f); yield return Shot("17_kila_pc_cae");
                yield return Until(() => n.phase == SalaControlNight.Phase.Dead, 4f); Check("Kila también mata sentado al ordenador, y se la ve", DeathScreen.Key(n.deathText) == "kila"); yield return new WaitForSeconds(3f);
            }

            // la noche entera, sin tocar nada por dentro
            yield return Otra(); float t1 = Time.time; yield return b.Entra(); bool canta = false; int visitas = 0, apagones = 0, peticiones = 0; bool k0 = false, l0 = false; int p0 = -1; var ft = new List<float>(); StartCoroutine(Mide(ft)); Time.timeScale = 2f; var fotos = new HashSet<string>();
            while (n.phase == SalaControlNight.Phase.Walk || n.phase == SalaControlNight.Phase.Sala)
            {
                if (Time.time - t1 > 1500f) break; var paso = b.Paso();
                var pila = new Stack<IEnumerator>(); pila.Push(paso);
                while (pila.Count > 0 && n.phase == SalaControlNight.Phase.Sala)
                {
                    var c = pila.Peek(); if (!c.MoveNext()) { pila.Pop(); continue; } if (c.Current is IEnumerator hija) { pila.Push(hija); continue; }
                    canta |= n.cantando; if (b.Kila && !k0) visitas++; k0 = b.Kila; if (n.sinLuz && !l0) apagones++; l0 = n.sinLuz; if (n.pide >= 0 && p0 < 0) peticiones++; p0 = n.pide;
                    string doc = n.modo == SalaControlNight.Modo.Ordenador && n.asiento >= 1f ? (n.kilos.Abierto ?? n.kilos.Dir).nombre + (n.kilos.Sonando ? "_suena" : "") : null; if (doc != null && fotos.Add(doc)) { yield return new WaitForSeconds(0.25f); yield return Shot("20_pc_" + doc); }
                    yield return c.Current;
                }
                yield return null;
            }
            midiendo = false; Time.timeScale = 1f; Input.VReset();
            Check($"la noche entera se gana ({(Time.time - t1) / 60f:F1} min; Kila {visitas}, apagones {apagones}, peticiones {peticiones}; {n.phase} {n.deathText})", n.phase == SalaControlNight.Phase.Final || n.phase == SalaControlNight.Phase.Won);
            Check("encontradas las tres cosas y vistos los planos", n.TodoHecho && n.kilos.PlanosVistos); if (SalaControlNight.SombraCazada) Check("Prieto canta el 873", canta && n.sangMedia);
            if (ft.Count > 100) { ft.Sort(); float s = 0f; foreach (var x in ft) s += x; rep.AppendLine($"INFO  fps: media {1000f / (s / ft.Count):F0}, peor 1 % {1000f / ft[(int)(ft.Count * 0.99f)]:F0} (con las fotos incluidas)"); }
            Input.VKey(KeyCode.T, true); yield return null; yield return null; Input.VKey(KeyCode.T, false); yield return new WaitForSeconds(0.4f); Check("la T abre la libreta", CodeNotebook.IsOpen);
            Rect pg = new Rect(GuiKit.W / 2f - 230f, GuiKit.H / 2f - 260f, 460f, 520f); yield return b.Pulsa(new Rect(pg.x + 234f, pg.y + 16f, 168f, 28f)); yield return Shot("21_libreta_diario"); yield return b.Pulsa(new Rect(pg.xMax - 166f, pg.yMax - 48f, 146f, 30f)); yield return Shot("22_libreta_diario2");
            Input.VKey(KeyCode.T, true); yield return null; yield return null; Input.VKey(KeyCode.T, false); yield return null; Check("y se cierra", !CodeNotebook.IsOpen);
            yield return new WaitForSeconds(2f); yield return Shot("23_despedida"); yield return Until(() => n.phase == SalaControlNight.Phase.Won, 40f); yield return new WaitForSeconds(3f); yield return Shot("24_seis");
            Check("el Locutor se despide y son las 6", n.phase == SalaControlNight.Phase.Won); foreach (var f in new[] { "n8_cara_a", "n8_irene", "n8_diario", "n8_planos" }) Check("bandera " + f, Flow.HasFlag(f)); Check("coro_media solo si ha cantado", Flow.HasFlag("coro_media") == n.sangMedia);
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => Flow.CurrentNight == 9, 20f); Check("sigue la historia (noche 9)", Flow.CurrentNight == 9);
            Fin();
        }
        /// <summary>Las muertes del Locutor y del Coro: oscuro total y casi en silencio, susto y pantalla de muerte, en ese orden.</summary>
        IEnumerator Final2(string quien, string foto)
        {
            Check(quien + ": se queda todo a oscuras", n.fin1 == SalaControlNight.Fin1.Negro); float t0 = Time.time; yield return new WaitForSeconds(0.5f); yield return new WaitForEndOfFrame();
            var tx = ScreenCapture.CaptureScreenshotAsTexture(); int claro = 0; foreach (var c in tx.GetPixels32()) claro = Mathf.Max(claro, c.r, Mathf.Max(c.g, c.b)); Destroy(tx);
            int suenan = 0; string cuales = ""; foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (a.isPlaying && !a.mute) { suenan++; cuales += " " + a.name; }
            Check($"{quien}: ni una luz (punto más claro {claro}/255) y solo se le oye a él ({cuales.Trim()})", claro <= 4 && suenan <= 2); yield return Shot(foto + "_negro");
            yield return Until(() => n.fin1 == SalaControlNight.Fin1.Susto, 6f); float d = Time.time - t0; yield return new WaitForSeconds(0.12f); yield return Shot(foto + "_susto_0"); yield return new WaitForSeconds(0.35f); yield return Shot(foto + "_susto_1");
            Check($"{quien}: a los {d:F1} s, el susto", d > 1.9f && d < 4.6f && n.fin1 == SalaControlNight.Fin1.Susto); yield return Until(() => n.phase == SalaControlNight.Phase.Dead, 4f); Check(quien + ": y la pantalla de muerte", n.phase == SalaControlNight.Phase.Dead && DeathScreen.Key(n.deathText) == quien);
        }
        bool midiendo = true; IEnumerator Mide(List<float> l) { while (midiendo) { l.Add(Time.unscaledDeltaTime * 1000f); yield return null; } }
        IEnumerator Otra() { var v = n; Input.VReset(); yield return null; Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => v == null, 40f); yield return Busca(); }
        void MiraA(Vector3 p) { Vector3 d = p - n.cam.transform.position; float yaw = Mathf.DeltaAngle(n.walker.transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg, now = Mathf.DeltaAngle(0f, n.cam.transform.localEulerAngles.x); Input.VAxis("Mouse X", Mathf.Clamp(yaw * 0.09f, -2f, 2f)); Input.VAxis("Mouse Y", Mathf.Clamp((now - pitch) * 0.09f, -1.5f, 1.5f)); }
        void Fin() { Guarda("TERMINADA"); Application.Quit(); }
    }
}
