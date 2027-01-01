// Prueba n8_sala (31-12-2026): -dfsala -dfshot <carpeta>. Con ratón y teclado virtuales y sin tocar la partida:
//  1) entrar y que se cierre, mirar los mandos, arreglar las cuatro peticiones, sobrecarga y rearme, Kila (quieto y moviéndose) y GAME OVER;
//  2) otra vez entera con SalaBot hasta las 6, con el 873 si se pasa -dfsombramedia, y el diario en la libreta.
// Por partes, para pasarlas a la vez (1-1-2027): -dfparte puestos | kila | kilos | bosque | locutor | coro | noche. Sin -dfparte, todas seguidas.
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
        float limpioAt; IEnumerator Shot(string s) { limpioAt = Time.unscaledTime + 0.5f; DFFpsLog.Shot(Path.Combine(dir, "n8_" + s + ".png")); yield return null; yield return null; }
        IEnumerator Until(System.Func<bool> ok, float max) { for (float t = 0f; t < max && !ok(); t += Time.deltaTime) yield return null; }
        IEnumerator Busca() { n = null; for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 90f && (n == null || n.walker == null || LoadingScreen.Busy); ) { n = FindAnyObjectByType<SalaControlNight>(); yield return null; } b = new SalaBot(n); yield return new WaitForSeconds(0.8f); }
        void Guarda(string fin = "EN CURSO") { var sb = new StringBuilder().AppendLine("modo=sala (noche 8, sala de control)").AppendLine($"pruebas: {pass} PASS, {fail} FAIL").AppendLine(fin).Append(rep).AppendLine($"errores/excepciones en el log: {errors.Count}"); foreach (var e in errors) sb.AppendLine(e); File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString()); }

        IEnumerator Dentro()
        {
            yield return b.Entra(); yield return Until(() => n.phase == SalaControlNight.Phase.Sala, 3f);
            yield return Until(() => n.loc == SalaControlNight.Loc.Ensaya, 30f);
        }

        static string Arg(string k) { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, k); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        bool fresca; static bool Toca(string p) { string q = Arg("-dfparte"); return q == null || q == p; }
        IEnumerator Run()
        {
            yield return Busca(); fresca = true;
            if (Toca("oscuras")) yield return AOscuras();
            if (Arg("-dfparte") == "anim") yield return Animacion();
            if (Toca("puerta")) yield return PruebaPuerta();
            if (Arg("-dfparte") == "letrero")
            {
                yield return Until(() => n.metaT > 2f, 20f); Check("el letrero sale al empezar", n.metaT > 2f && n.metaT < 4f); int w0 = Screen.width, h0 = Screen.height;
                foreach (var (w, h, s) in new[] { (1280, 720, "16x9"), (1280, 800, "16x10"), (1680, 720, "21x9"), (960, 720, "4x3") }) { Screen.SetResolution(w, h, false); yield return new WaitForSeconds(0.5f); n.metaT = 2f; yield return new WaitForSeconds(0.2f); yield return Shot("21_letrero_" + s); yield return null; n.metaT = 7f; yield return new WaitForSeconds(0.2f); yield return Shot("21_cuenta_" + s); }
                Screen.SetResolution(w0, h0, false); Check("fotos del letrero", true);
            }
            if (Arg("-dfparte") == "lejos") yield return CoroLejos();
            if (Toca("techo")) { yield return Otra(); yield return Dentro(); n.ensayaT = n.kilaEn = 1e9f; yield return b.Ve(SalaBot.Medio, 0.45f); n.Sobrecarga(); yield return Until(() => n.sinLuz, 2f); yield return new WaitForSeconds(1f); yield return Techo(); Check("fotos del techo", true); }
            if (Toca("puestos") || Toca("kila")) yield return Puestos(Toca("puestos"), Toca("kila"));
            if (Arg("-dfparte") == "kilos" || Arg("-dfparte") == null) yield return Sistema();
            if (Arg("-dfparte") == "bosque" || Arg("-dfparte") == null) yield return Bosque();
            if (Arg("-dfparte") == "locutor" || Arg("-dfparte") == "coro" || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfmuere") >= 0) yield return Muertes(Toca("locutor"), Toca("coro"));
            if (Toca("noche") && n != null) yield return Entera();
            Fin();
        }
        /// <summary>El Coro canta solo en la última fase y desde el archivo (fran, 1-1-2027). Mide lo que llega al oído y lo que se tarda en llegar al botón. Sola y con sonido.</summary>
        readonly float[] oidoI = new float[1024], oidoD = new float[1024];
        IEnumerator Oye(float dura, float[] sal)
        {
            var a = new List<float>(); var c = new List<float>();      // la mediana: un ruido suelto (una gota, un golpe) no cuenta
            for (float t = 0f; t < dura; t += Time.deltaTime) { AudioListener.GetOutputData(oidoI, 0); AudioListener.GetOutputData(oidoD, 1); float x = 0f, y = 0f; for (int i = 0; i < 1024; i++) { x += oidoI[i] * oidoI[i]; y += oidoD[i] * oidoD[i]; } a.Add(x / 1024f); c.Add(y / 1024f); yield return null; }
            a.Sort(); c.Sort();
            sal[0] = 10f * Mathf.Log10(a[a.Count / 2] + 1e-9f); sal[1] = 10f * Mathf.Log10(c[c.Count / 2] + 1e-9f);
        }
        IEnumerator CoroLejos()
        {
            yield return Otra(); yield return Dentro(); n.ensayaT = n.kilaEn = 1e9f; n.coroEspera = 1e9f; var voz = n.CoroVoz; var s = new float[2];
            Check($"canta en el archivo, lejos de la sala ({voz.transform.position}, a {Vector3.Distance(voz.transform.position, SalaBot.Medio):F0} m)", voz.transform.position.z < 16f && voz.spatialBlend > 0.99f);
            foreach (float p in new[] { 0.3f, 0.6f, 0.74f }) { n.coroP = p; yield return new WaitForSeconds(0.6f); Check($"mudo con coroP {p}", !voz.isPlaying); }
            foreach (var (q, sitio, mira) in new[] { ("panel", SalaBot.SitioCoro, new Vector3(2.86f, 1.75f, 35.82f)), ("ordenador", SalaBot.SitioPc + Vector3.back * 0.5f, new Vector3(-1.3f, 1.4f, 39f)), ("puerta", SalaBot.SitioPapel, new Vector3(-6f, 1.5f, 36.6f)) })
            {
                n.coroP = 0.5f; yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(sitio); for (int i = 0; i < 50; i++) { MiraA(mira); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f);
                yield return Oye(3f, s); float i0 = s[0], d0 = s[1]; n.coroP = 0.9f; yield return new WaitForSeconds(5f); yield return Oye(6f, s);
                Debug.Log($"[N8] LEJOS {q}: sin el Coro {i0:F1} / {d0:F1} dB, con él {s[0]:F1} / {s[1]:F1} dB (izquierda / derecha)"); Check($"se oye desde «{q}» ({Mathf.Max(s[0], s[1]):F0} dB, {Mathf.Max(s[0] - i0, s[1] - d0):F0} más que la sala)", DFTestMute.Mudo || Mathf.Max(s[0] - i0, s[1] - d0) > 4f && Mathf.Max(s[0], s[1]) < -20f);
            }
            n.cantando = true; yield return new WaitForSeconds(0.25f); Check("se calla mientras suena el canto del 873", !voz.isPlaying); n.cantando = false; yield return new WaitForSeconds(1f); Check("y no vuelve encima de su final", !voz.isPlaying);
            // desde el ordenador, sentado: lo peor
            n.coroP = 0.1f; yield return b.Modo(SalaControlNight.Modo.Ordenador); yield return new WaitForSeconds(1f); n.coroP = SalaControlNight.CoroCanta; n.coroEspera = 0f; float t0 = Time.time; yield return Until(() => voz.volume > 0.1f, 20f); float oido = Time.time - t0;
            yield return new WaitForSeconds(2f); yield return b.Echa(); float total = Time.time - t0; Debug.Log($"[N8] LEJOS tiempo: desde que empieza quedan {(1f - SalaControlNight.CoroCanta) * SalaControlNight.CoroTarda:F0} s; se entiende a los {oido:F1} s; con 2 s de dudar, sobrecargado a los {total:F1} s");
            Check($"desde el ordenador da tiempo de sobra ({total:F0} de 25 s)", n.sinLuz && n.coroP < 0.05f && total < 18f); yield return new WaitForSeconds(0.3f); Check("y al sobrecargar se corta", !voz.isPlaying);
        }
        /// <summary>KILOS por dentro: arranque, escritorio, ventanas que se arrastran, se guardan y se cierran, avisos y lo que se tuerce a las 4.</summary>
        IEnumerator Sistema()
        {
            yield return Otra(); yield return Dentro(); n.kilaEn = 1e9f; n.ensayaT = 1e9f; yield return b.Modo(SalaControlNight.Modo.Ordenador); var k = n.kilos;
            bool arrancando = !k.Listo; yield return new WaitForSeconds(0.5f); yield return Shot("30_kilos_arranque"); yield return Until(() => k.Listo, 6f); yield return new WaitForSeconds(0.3f); Check("KILOS arranca al sentarse y acaba en el escritorio", arrancando && k.Listo && k.Hay("menu")); yield return Shot("31_kilos_escritorio");
            yield return b.Pulsa("menu"); Check("Inicio abre el menú", k.Hay("menu:equipo") && k.Hay("menu:panel")); yield return Shot("32_kilos_menu"); yield return b.Pulsa("menu:equipo"); Check("y de ahí, el explorador", k.HayExplorador && k.Dir == k.raiz); yield return Shot("33_kilos_carpeta");
            Rect r0 = k.Donde("titulo"); Input.VMouse(SalaBot.Px(r0.center)); yield return null; yield return null; Input.VButton(0, true); yield return null; yield return null; for (int i = 1; i <= 12; i++) { Input.VMouse(SalaBot.Px(r0.center + new Vector2(5f, 3f) * i)); yield return null; } yield return null; Input.VButton(0, false); yield return null; yield return null;
            Vector2 mueve = k.Donde("titulo").center - r0.center; Check($"la ventana se arrastra con el ratón ({mueve.x:F0}, {mueve.y:F0} de 60, 36)", Mathf.Abs(mueve.x - 60f) < 9f && Mathf.Abs(mueve.y - 36f) < 9f);
            yield return b.Pulsa("minimizar"); Check("minimizar la guarda", !k.HayExplorador); yield return b.Pulsa("tarea:" + k.Dir.nombre); Check("y la barra la devuelve", k.HayExplorador);
            yield return b.Pulsa("maximizar"); Check("maximizar y volver", k.HayExplorador); yield return Shot("34_kilos_maximizada"); yield return b.Pulsa("maximizar");
            yield return b.Pulsa("fila:" + Kilos.Dentro(k.raiz)[0].nombre); Check("se entra en una carpeta", k.Dir.padre == k.raiz); yield return b.Pulsa("atras"); Check("Atrás", k.Dir == k.raiz);
            yield return b.Pulsa("menu"); yield return b.Pulsa("menu:panel"); Check("el panel de control se abre encima", k.Abierto != null && k.Abierto.nombre == "PANEL_CONTROL"); yield return Shot("35_kilos_panel"); yield return b.Pulsa("accion"); Check("con luz, avisa de que no hay nada que reiniciar", k.HayAviso); yield return Shot("36_kilos_aviso"); yield return b.Pulsa("aceptar"); Check("Aceptar lo quita", !k.HayAviso);
            yield return b.Pulsa("cerrar"); yield return b.Pulsa("cerrar"); Check("la equis cierra las dos ventanas", !k.HayExplorador && k.Abierto == null);
            k.Hora = () => 4.2f; yield return new WaitForSeconds(11f); yield return Shot("37_kilos_a_las_4"); Check("a las 4 se abre solo el registro, y se puede cerrar", k.Abierto != null); yield return b.Pulsa("cerrar"); Check("y queda como estaba", k.Abierto == null && k.Listo);
            yield return new WaitForSeconds(0.2f);
        }
        static IEnumerator Real(System.Func<bool> ok, float max) { for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < max && !ok(); ) yield return null; }
        static IEnumerator ClicYa() { Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return null; }
        /// <summary>«Kila y la miel» en el ordenador: la noche se para, se sale y se sigue, y al llevar el tarro a casa salen los números sin poder salir.</summary>
        IEnumerator Bosque()
        {
            yield return Otra(); yield return Dentro(); n.kilaEn = 1e9f; n.ensayaT = 1e9f; yield return b.Modo(SalaControlNight.Modo.Ordenador); var k = n.kilos; var m = k.Bosque; yield return Until(() => k.Listo, 6f); yield return new WaitForSeconds(0.3f);
            Check("el icono de Kila está en el escritorio", m != null && k.Hay("icono:KILA_Y_LA_MIEL")); if (m == null) yield break; yield return Shot("40_bosque_icono");
            yield return Abre(k, m); Check("se abre con un clic y la noche se para", k.Jugando && Time.timeScale == 0f && AudioListener.pause); yield return Shot("41_bosque_titulo"); float reloj = Time.time;
            yield return ClicYa(); Check("empieza con un clic", m.Juego.fase == KilaBosqueJuego.Fase.Juego); float x0 = m.Juego.kx; Input.VMouse(SalaBot.Px(new Vector2(k.Marco.xMax - 60f, k.Marco.center.y + 30f))); Input.VButton(0, true); yield return Real(() => false, 1.2f); Input.VButton(0, false); yield return null;
            Check($"se anda manteniendo el ratón ({m.Juego.kx - x0:F0} puntos)", m.Juego.kx - x0 > 40f); yield return Shot("42_bosque_anda"); x0 = m.Juego.kx; Input.VAxis("Horizontal", -1f); yield return Real(() => false, 0.6f); Input.VAxis("Horizontal", 0f); Check("y con las teclas, sin levantarse de la silla", m.Juego.kx < x0 - 20f && k.Jugando); Check("el reloj de la noche no ha corrido", Mathf.Abs(Time.time - reloj) < 0.05f);
            Input.VMouse(new Vector3(Screen.width / 2f, Screen.height - 4f)); yield return null; yield return ClicYa(); Check("con un clic arriba se sale y la noche sigue", !k.Jugando && Time.timeScale > 0f && (DFTestMute.Mudo || !AudioListener.pause)); yield return Until(() => n.modo == SalaControlNight.Modo.Libre, 3f); x0 = m.Juego.kx;
            yield return b.Modo(SalaControlNight.Modo.Ordenador); yield return Abre(k, m); Check("al volver se sigue donde se dejó", k.Jugando && m.Juego.fase == KilaBosqueJuego.Fase.Juego && Mathf.Abs(m.Juego.kx - x0) < 1f);
            m.DebugBot = true; yield return Real(() => m.Juego.Tiene, 90f); Check("el bot encuentra el tarro", m.Juego.Tiene); yield return Real(() => false, 1f); yield return Shot("43_bosque_tarro"); yield return Real(() => m.Encerrado, 120f); Check($"y vuelve a casa ({m.Juego.Jugado:F0} s, la cogen {m.Juego.Veces} veces)", m.Encerrado);
            yield return Real(() => m.Negro, 6f); yield return Real(() => false, 0.8f); yield return Shot("44_bosque_negro"); Input.VMouse(new Vector3(Screen.width / 2f, Screen.height - 4f)); yield return null; yield return ClicYa(); Input.VKey(KeyCode.T, true); yield return null; yield return null; Input.VKey(KeyCode.T, false); yield return null; Check("a oscuras no se puede salir ni abrir la libreta", k.Jugando && !CodeNotebook.IsOpen && n.modo == SalaControlNight.Modo.Ordenador);
            yield return Real(() => m.Juego.Visibles == m.Juego.niv.numero.Length, 8f); float t0 = Time.realtimeSinceStartup; yield return Real(() => false, 0.3f); yield return Shot("45_bosque_numero"); yield return Real(() => !k.Jugando, 8f); float ve = Time.realtimeSinceStartup - t0; Check($"el número se ve entero {ve:F1} s y todo vuelve", ve > 1.9f && ve < 3.4f && m.Conseguido && Time.timeScale > 0f && (DFTestMute.Mudo || !AudioListener.pause) && n.modo == SalaControlNight.Modo.Ordenador);
            Check("queda en la partida (coro_alta)", Flow.HasFlag("coro_alta")); m.DebugBot = false; yield return new WaitForSeconds(0.3f); yield return Shot("46_bosque_vuelve"); yield return Abre(k, m); Check("se puede volver a jugar", k.Jugando && m.Juego.fase == KilaBosqueJuego.Fase.Titulo); k.Levantarse();
        }
        IEnumerator Abre(Kilos k, KilaBosque m) { Input.VMouse(SalaBot.Px(k.Donde("icono:KILA_Y_LA_MIEL").center)); yield return null; yield return null; yield return ClicYa(); yield return Real(() => k.Jugando, 4f); yield return Real(() => false, 0.8f); }
        IEnumerator Puestos(bool puestos, bool kila)
        {
            fresca = false; yield return Shot("00_fuera"); yield return b.Entra(); yield return Until(() => n.phase == SalaControlNight.Phase.Sala, 3f);
            Check("un clic abre la puerta, Mikel entra andando y se cierra detrás", n.phase == SalaControlNight.Phase.Sala && n.bloqueada); if (n.phase != SalaControlNight.Phase.Sala) { yield return Shot("00_atascado"); yield break; }
            yield return b.Ve(SalaBot.MedioIzq); yield return Shot("01_dentro");
            yield return Until(() => n.loc == SalaControlNight.Loc.Ensaya, 30f); Check("se abre el telón y el Locutor saluda", n.telon >= 1f && n.locutor != null && n.focosOn == 3);
            n.kilaEn = 1e9f; n.ensayaT = 1e9f;
            if (puestos) {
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

            }
            if (!kila) yield break;
            if (!puestos) yield return b.Modo(SalaControlNight.Modo.Ordenador);
            // Kila, sentado al ordenador: mientras cuenta escondida se trabaja; asomada, quieto
            n.ensayaT = 1e9f; n.kilaEn = 0f; yield return Until(() => n.pollo == SalaControlNight.Pollo.Canta, 6f); float k0t = Time.time; yield return new WaitForSeconds(0.6f); Check("Kila cuenta escondida: no se la ve y la luz se apaga", !n.kila.activeSelf && DFBrightness.Blackout > 0.99f);
            n.ensayaT = 1f; yield return Until(() => n.pide >= 0, 4f); bool pidio = n.pide >= 0; for (int i = 0; i < 20; i++) { Input.VMouse(new Vector3(Screen.width * (0.3f + 0.02f * i), Screen.height * 0.5f)); yield return null; } Check("mientras cuenta, mover el ratón no pasa nada y el Locutor sigue pidiendo", pidio && n.pollo == SalaControlNight.Pollo.Canta); n.pideT = 0f;
            yield return Until(() => n.pollo == SalaControlNight.Pollo.Asoma, 20f); float cuenta = Time.time - k0t; Check($"tarda {cuenta:F1} s en contar hasta «pollito inglés»", cuenta > 4.9f && cuenta < 9.7f);
            float pt = n.pideT, cp = n.coroP; yield return Until(() => n.Estricta, 3f); yield return new WaitForSeconds(0.4f); Check("asomada: luz encendida, y el Locutor y el Coro parados", DFBrightness.Blackout < 0.01f && n.pideT == pt && n.coroP == cp);
            int rondas = 0; bool dentro = false; for (float t = 0f; t < 120f && n.pollo != SalaControlNight.Pollo.Fuera; t += Time.deltaTime) { bool a = n.pollo == SalaControlNight.Pollo.Asoma; if (a && !dentro) rondas++; dentro = a; n.pideT = Mathf.Min(n.pideT, 5f); yield return null; }
            Check($"quieto solo cuando se asoma, se va sola ({rondas} rondas)", rondas >= 2 && rondas <= 4 && n.phase == SalaControlNight.Phase.Sala); yield return b.Arregla(); n.ensayaT = 1e9f; n.coroP = 0.1f;
            // de pie, mirándola; andando mientras cuenta
            n.kilaEn = 1e9f; Input.VAxis("Vertical", -1f); yield return null; yield return null; Input.VAxis("Vertical", 0f); yield return Until(() => n.modo == SalaControlNight.Modo.Libre, 2f); n.kilaEn = 0f; yield return Until(() => n.pollo == SalaControlNight.Pollo.Canta, 6f);
            Vector3 antes = n.walker.transform.position; yield return b.Ve(SalaBot.MedioIzq + new Vector3(-0.1f, 0f, 1.0f), 0.5f, 6f); Check($"mientras cuenta se anda ({(n.walker.transform.position - antes).magnitude:F1} m)", n.pollo == SalaControlNight.Pollo.Canta && (n.walker.transform.position - antes).magnitude > 1.5f);
            for (int i = 0; i < 90 && !n.Quieta; i++) { MiraA(new Vector3(-1.6f, 2.75f, 36.65f)); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); if (n.pollo == SalaControlNight.Pollo.Canta) yield return Shot("10_kila_cuenta");
            yield return Until(() => n.Quieta, 20f); yield return Until(() => n.polloT > 0.43f, 2f); yield return Shot("11_kila_sale"); yield return Mirada();
            yield return Until(() => n.pollo == SalaControlNight.Pollo.Mete && n.polloT > 0.25f, 4f); yield return Shot("12_kila_se_mete"); yield return Until(() => n.Estricta, 25f); Check("quieto también de pie: no pasa nada", n.pollo == SalaControlNight.Pollo.Asoma);
            for (int i = 0; i < 8; i++) { Input.VAxis("Mouse X", 0.5f); yield return null; } Input.VAxis("Mouse X", 0f); Check("mover el ratón con ella asomada: se lanza", n.pollo == SalaControlNight.Pollo.Lanza); yield return new WaitForSeconds(0.4f); Check("antes de lanzarse se queda clavada en Mikel", n.pollo == SalaControlNight.Pollo.Lanza && n.polloT < SalaControlNight.Clava); yield return Shot("13_kila_te_ve"); yield return Until(() => n.polloT > 0.78f, 2f); yield return Shot("13_kila_salta"); yield return Until(() => n.polloT > 1.1f, 2f); yield return Shot("13_kila_encima");
            yield return Until(() => n.phase == SalaControlNight.Phase.Dead, 4f); Check("GAME OVER de Kila", n.phase == SalaControlNight.Phase.Dead && DeathScreen.Key(n.deathText) == "kila"); yield return new WaitForSeconds(3f); yield return Shot("14_muerte");
        }
        IEnumerator Muertes(bool conLocutor, bool conCoro)
        {
            if (conLocutor)
            {
                yield return Otra(); yield return Dentro(); n.kilaEn = 1e9f; n.ensayaT = 1e9f; yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(SalaBot.SitioMesa); n.Pide(0); n.pideT = 43f; yield return Until(() => n.loc == SalaControlNight.Loc.Baja, 8f); Check("el Locutor lo anuncia con la luz encendida", !n.sinLuz && n.fin1 == SalaControlNight.Fin1.No);
                for (float t = 0f; t < 8f && n.fin1 == SalaControlNight.Fin1.No; t += Time.deltaTime) { MiraA(new Vector3(0.06f, 1.6f, 23f)); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); yield return Final2("locutor", "15_locutor");
                yield return new WaitForSeconds(3f);
            }
            if (conCoro)
            {
                yield return Otra(); yield return Dentro(); n.kilaEn = 1e9f; n.ensayaT = 1e9f; yield return b.Ve(SalaBot.Medio, 0.45f); yield return b.Ve(SalaBot.SitioCoro); n.coroEspera = 0f; n.coroP = 0.99f;
                for (float t = 0f; t < 8f && n.fin1 == SalaControlNight.Fin1.No; t += Time.deltaTime) { MiraA(new Vector3(2.86f, 1.75f, 35.82f)); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); yield return Final2("coro", "16_coro"); yield return new WaitForSeconds(3f);
                // Kila, sentado al ordenador: la cámara se vuelve y se la ve venir
                yield return Otra(); yield return Dentro(); n.ensayaT = 1e9f; n.kilaEn = 1e9f; yield return b.Modo(SalaControlNight.Modo.Ordenador); yield return new WaitForSeconds(1f); n.kilaEn = 0f;
                yield return Until(() => n.Estricta, 25f); Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => n.pollo == SalaControlNight.Pollo.Lanza && n.polloT > 1.1f, 3f); Vector3 vp = n.cam.WorldToViewportPoint(n.Rostro); Check($"Kila también viene sentado al ordenador, y se la ve de frente (cara en {vp.x:F2}, {vp.y:F2})", n.pollo == SalaControlNight.Pollo.Lanza && vp.z > 0f && Mathf.Abs(vp.x - 0.5f) < 0.25f && Mathf.Abs(vp.y - 0.5f) < 0.25f); yield return Shot("17_kila_pc");
                yield return Until(() => n.phase == SalaControlNight.Phase.Dead, 4f); Check("y mata", DeathScreen.Key(n.deathText) == "kila"); yield return new WaitForSeconds(3f);
            }
        }
        /// <summary>La noche entera, sin tocar nada por dentro.</summary>
        IEnumerator Entera()
        {
            yield return Otra(); float t1 = Time.time; yield return b.Entra(); bool canta = false; int visitas = 0, apagones = 0, peticiones = 0; bool k0 = false, l0 = false; int p0 = -1; var ft = new List<float>(); StartCoroutine(Mide(ft)); Time.timeScale = 2f; var fotos = new HashSet<string>();
            while (n.phase == SalaControlNight.Phase.Walk || n.phase == SalaControlNight.Phase.Sala)
            {
                if (Time.time - t1 > 1500f) break; var paso = b.Paso();
                var pila = new Stack<IEnumerator>(); pila.Push(paso);
                while (pila.Count > 0 && n.phase == SalaControlNight.Phase.Sala)
                {
                    var c = pila.Peek(); if (!c.MoveNext()) { pila.Pop(); continue; } if (c.Current is IEnumerator hija) { pila.Push(hija); continue; }
                    canta |= n.cantando; bool kv = n.kilaEsta; if (kv && !k0) visitas++; k0 = kv; if (n.sinLuz && !l0) apagones++; l0 = n.sinLuz; if (n.pide >= 0 && p0 < 0) peticiones++; p0 = n.pide;
                    string doc = n.modo == SalaControlNight.Modo.Ordenador && n.asiento >= 1f ? (n.kilos.Abierto ?? n.kilos.Dir).nombre + (n.kilos.Sonando ? "_suena" : "") : null; if (doc != null && fotos.Add(doc)) { yield return new WaitForSeconds(0.25f); yield return Shot("20_pc_" + doc); }
                    yield return c.Current;
                }
                yield return null;
            }
            midiendo = false; Time.timeScale = 1f; Input.VReset();
            Check($"la noche entera se gana ({(Time.time - t1) / 60f:F1} min; Kila {visitas}, apagones {apagones}, peticiones {peticiones}; {n.phase} {n.deathText})", n.phase == SalaControlNight.Phase.Final || n.phase == SalaControlNight.Phase.Won);
            Check("encontradas las tres cosas y vistos los planos", n.TodoHecho && n.kilos.PlanosVistos); if (SalaControlNight.SombraCazada) Check("Prieto canta el 873", canta && n.sangMedia);
            if (ft.Count > 100) { ft.Sort(); float s = 0f; foreach (var x in ft) s += x; rep.AppendLine($"INFO  fps: media {1000f / (s / ft.Count):F0}, peor 1 % {1000f / ft[(int)(ft.Count * 0.99f)]:F0} (sin contar las fotos). Al ordenador: {Fps(enPc)}. En la sala: {Fps(enSala)}. Tirones de más de 30 ms: {tirones.Count}: {string.Join("; ", tirones.GetRange(0, Mathf.Min(25, tirones.Count)))}"); }
            Input.VKey(KeyCode.T, true); yield return null; yield return null; Input.VKey(KeyCode.T, false); yield return new WaitForSeconds(0.4f); Check("la T abre la libreta", CodeNotebook.IsOpen);
            Rect pg = new Rect(GuiKit.W / 2f - 230f, GuiKit.H / 2f - 260f, 460f, 520f); yield return b.Pulsa(new Rect(pg.x + 234f, pg.y + 16f, 168f, 28f)); yield return Shot("21_libreta_diario"); yield return b.Pulsa(new Rect(pg.xMax - 166f, pg.yMax - 48f, 146f, 30f)); yield return Shot("22_libreta_diario2");
            Input.VKey(KeyCode.T, true); yield return null; yield return null; Input.VKey(KeyCode.T, false); yield return null; Check("y se cierra", !CodeNotebook.IsOpen);
            yield return new WaitForSeconds(2f); yield return Shot("23_despedida"); yield return Until(() => n.phase == SalaControlNight.Phase.Won, 40f); yield return new WaitForSeconds(3f); yield return Shot("24_seis");
            Check("el Locutor se despide y son las 6", n.phase == SalaControlNight.Phase.Won); foreach (var f in new[] { "n8_cara_a", "n8_irene", "n8_diario", "n8_planos" }) Check("bandera " + f, Flow.HasFlag(f)); Check("sin jugar al bosque la noche se acaba igual", n.kilos.Bosque != null && !n.kilos.Bosque.Conseguido);
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => Flow.CurrentNight == 9, 20f); Check("sigue la historia (noche 9)", Flow.CurrentNight == 9);
        }
        /// <summary>Las muertes del Locutor y del Coro: oscuro total y casi en silencio, susto y pantalla de muerte, en ese orden.</summary>
        IEnumerator Final2(string quien, string foto)
        {
            Check(quien + ": al salir a por Mikel se va la luz de todo el edificio, también el ordenador", n.fin1 == SalaControlNight.Fin1.Linterna && n.sinLuz); float t0 = Time.time; yield return new WaitForSeconds(0.9f);
            int luces = 0; string cual = ""; foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.isActiveAndEnabled && l.intensity > 0f && !l.transform.IsChildOf(n.walker.transform)) { luces++; cual += " " + l.name; }
            Check($"{quien}: queda solo la linterna ({luces} luces más{cual})", luces == 0 && n.walker.Flashlight.isActiveAndEnabled && n.walker.Fallo == 1f); yield return Shot(foto + "_linterna");
            yield return Until(() => n.fin1 == SalaControlNight.Fin1.Negro, 8f); Check($"{quien}: la linterna falla y se apaga a los {Time.time - t0:F1} s", n.fin1 == SalaControlNight.Fin1.Negro && Time.time - t0 < 5.5f); t0 = Time.time; yield return new WaitForSeconds(0.5f); yield return new WaitForEndOfFrame();
            var tx = ScreenCapture.CaptureScreenshotAsTexture(); int claro = 0; foreach (var c in tx.GetPixels32()) claro = Mathf.Max(claro, c.r, Mathf.Max(c.g, c.b)); Destroy(tx); yield return new WaitForSeconds(2f);
            int suenan = 0; string cuales = ""; foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) if (a.isPlaying && !a.mute) { suenan++; cuales += " " + a.name; }
            Check($"{quien}: ni una luz (punto más claro {claro}/255) y solo se le oye a él ({cuales.Trim()})", claro <= 4 && suenan <= 2 && !cuales.Contains("SalaControlNight")); yield return Shot(foto + "_negro");
            yield return Until(() => n.fin1 == SalaControlNight.Fin1.Susto, 12f); float d = Time.time - t0; yield return new WaitForSeconds(0.12f); yield return Shot(foto + "_susto_0"); yield return new WaitForSeconds(0.35f); yield return Shot(foto + "_susto_1");
            Check($"{quien}: a los {d:F1} s a oscuras, el susto", d > 5.4f && d < 10f && n.fin1 == SalaControlNight.Fin1.Susto); Check($"{quien}: llega, se para y tarda {n.esperaMuerte:F1} s en matar", n.esperaMuerte >= 1f && n.esperaMuerte < 3.15f); yield return Until(() => n.phase == SalaControlNight.Phase.Dead, 4f); Check(quien + ": y la pantalla de muerte", n.phase == SalaControlNight.Phase.Dead && DeathScreen.Key(n.deathText) == quien);
        }
        /// <summary>Asomada mira a un lado, al otro y a Mikel: una foto de cada.</summary>
        IEnumerator Mirada()
        {
            bool izq = false, der = false, yo = false; int cambios = 0; float antes = 0f;
            for (int visita = 0; visita < 4 && !(izq && der && yo); visita++)
            {
                while (n.pollo == SalaControlNight.Pollo.Asoma)
                {
                    if (n.otea != antes) { antes = n.otea; cambios++; float o = n.otea; yield return new WaitForSeconds(0.34f); if (n.pollo != SalaControlNight.Pollo.Asoma) break;
                        if (o > 0f && !izq) { izq = true; yield return Shot("12_kila_mira_lado_a"); } else if (o < 0f && !der) { der = true; yield return Shot("12_kila_mira_lado_b"); } else if (o == 0f && !yo) { yo = true; yield return Shot("12_kila_te_mira"); } }
                    yield return null;
                }
                if (izq && der && yo) break; yield return Until(() => n.Quieta, 20f);
            }
            Check($"asomada mira a los dos lados y a Mikel ({cambios} miradas)", izq && der && yo);
        }
        // --- Lo que no puede pasar con Kila colgada, medido en cada fotograma: estirarse, meterse las manos en el cuerpo o en el techo, y que resbalen las palmas
        float mEstira, mCuerpo, mTecho, mPalma, mHueco, mPasa; int mN; int[] kArista; Vector3[][] kRef; int[] kPieza;
        void MideKila()
        {
            var r = n.kila.GetComponentInChildren<SkinnedMeshRenderer>(); var sm = r.sharedMesh; var m = new Mesh();
            if (kArista == null)
            {
                var hu = r.bones; kPieza = System.Array.ConvertAll(sm.boneWeights, w => { string h = hu[w.boneIndex0].name; return h.StartsWith("brazo") || h.StartsWith("codo") ? h.EndsWith("L") ? 1 : 2 : 0; }); var tr = sm.triangles; var l = new List<int>(); for (int k = 0; k < tr.Length; k += 3) { l.Add(tr[k]); l.Add(tr[k + 1]); } kArista = l.ToArray();
                kRef = new Vector3[2][]; kRef[0] = sm.vertices; kRef[1] = sm.vertices; var dv = new Vector3[sm.vertexCount]; if (sm.blendShapeCount > 0) { sm.GetBlendShapeFrameVertices(0, 0, dv, null, null); for (int k = 0; k < dv.Length; k++) kRef[1][k] += dv[k]; } mEstira = mPalma = mHueco = mPasa = 0f; mCuerpo = mTecho = 9f; mN = 0;
            }
            r.BakeMesh(m, true); var v = m.vertices; var re = kRef[n.manos.Abierta ? 1 : 0]; float esc = 0f; int ne = 0; for (int k = 0; k < 2000; k += 2) { float a0 = Vector3.Distance(re[kArista[k]], re[kArista[k + 1]]); if (a0 > 1e-3f) { esc += Vector3.Distance(v[kArista[k]], v[kArista[k + 1]]) / a0; ne++; } } esc /= ne;
            for (int k = 0; k < kArista.Length; k += 2) { float a0 = Vector3.Distance(re[kArista[k]], re[kArista[k + 1]]); if (a0 < 2e-3f / Mathf.Max(0.01f, esc) * 1f) continue; mEstira = Mathf.Max(mEstira, Mathf.Abs(Vector3.Distance(v[kArista[k]], v[kArista[k + 1]]) / (a0 * esc) - 1f)); }
            mN++; var q = new Vector3[v.Length]; for (int k = 0; k < v.Length; k++) q[k] = r.transform.TransformPoint(v[k]); Destroy(m);
            for (int k = 0; k < q.Length; k++) { Vector3 d = q[k] - SalaControlNight.Boca; float ra = StationFind.Flat(d).magnitude; if (kPieza[k] != 0) { if (ra > KilaManos.Radio + 0.01f && n.pollo != SalaControlNight.Pollo.Lanza) { if (n.manos.Abierta) mTecho = Mathf.Min(mTecho, -d.y); else if (Mathf.Abs(d.y) < 0.02f) mPasa = Mathf.Max(mPasa, ra); } } else if (Mathf.Abs(d.y) < 0.012f) mHueco = Mathf.Max(mHueco, ra); }
            if (!n.manos.Agarrada || n.pollo != SalaControlNight.Pollo.Asoma) return;
            for (int i = 0; i < 2; i++) { mPalma = Mathf.Max(mPalma, StationFind.Flat(n.manos.Mano(i) - n.manos.Palma(i)).magnitude); Vector3 h = n.manos.Hombro(i); int pi = n.manos.Mano(i) == n.manos.Mano(0) ? 1 : 2; for (int k = 0; k < q.Length; k += 9) { if (kPieza[k] != pi || Vector3.Distance(q[k], h) < 0.17f) continue; for (int c = 0; c < q.Length; c += 2) if (kPieza[c] == 0) { float d2 = (q[c] - q[k]).sqrMagnitude; if (d2 < mCuerpo * mCuerpo) mCuerpo = Mathf.Sqrt(d2); } } }
        }
        void Agarra(string id)
        {
            Check($"{id}: ninguna pieza se estira en {mN} fotogramas (lo más, {mEstira * 100f:F2} %)", mN > 30 && mEstira < 0.02f); Check($"{id}: las manos no tocan el cuerpo (lo más cerca, {mCuerpo * 100f:F1} cm)", mCuerpo > 0.02f && mCuerpo < 1f);
            Check($"{id}: ni se hunden en el techo (holgura {mTecho * 100f:F1} cm; al pasar recogidos llegan a {mPasa * 100f:F0} cm del centro)", mTecho > -0.006f); Check($"{id}: las palmas no resbalan ({mPalma * 100f:F1} cm) y el cuerpo cabe por el agujero ({mHueco * 100f:F0} cm de {KilaManos.Radio * 100f:F0})", mPalma < 0.012f && mHueco < KilaManos.Radio + 0.015f); kArista = null;
        }
        /// <summary>La animación, fotograma a fotograma, desde dos sitios; y una tercera en la que le ve.</summary>
        IEnumerator Animacion()
        {
            yield return Otra(); yield return Dentro(); n.ensayaT = 1e9f; n.kilaEn = 1e9f; SalaControlNight.soloVisita = true;
            (string id, Vector3 pie)[] q = { ("a", new Vector3(-1.5f, 0f, 34.95f)), ("b", new Vector3(-3.3f, 0f, 37.3f)), ("c", new Vector3(-0.6f, 0f, 38.0f)) };
            foreach (var (id, pie) in q)
            {
                yield return b.Ve(pie, 0.25f, 8f); n.kilaEn = 0f; for (float t = 0f; t < 25f && !(n.pollo == SalaControlNight.Pollo.Canta && n.polloT > n.cuentaDur - 1.2f); t += Time.deltaTime) { MiraA(new Vector3(-1.6f, 2.72f, 36.65f)); yield return null; }
                Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); string dF = Path.Combine(dir, "anim_" + id); Directory.CreateDirectory(dF); Time.captureFramerate = 30; bool medido = false;
                for (int i = 0; i < 330; i++)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(dF, $"f{i:000}.png")); yield return new WaitForEndOfFrame();   // después de colocar los huesos
                    if (n.kila != null && n.kila.activeSelf) { MideKila(); if (n.manos.Agarrada) medido = true; }
                    if (id == "c" && medido && n.Estricta && n.polloT > 2.2f) Input.VAxis("Mouse X", 0.6f);
                    if (n.pollo == SalaControlNight.Pollo.SeVa || n.pollo == SalaControlNight.Pollo.Mete && n.polloT > 0.7f || n.phase != SalaControlNight.Phase.Sala) { if (++cola > 12) break; }
                }
                cola = 0; Time.captureFramerate = 0; Input.VAxis("Mouse X", 0f); Check("animación " + id + " grabada", medido); Agarra(id); yield return Until(() => !n.kilaEsta || n.phase != SalaControlNight.Phase.Sala, 30f); n.kilaEn = 1e9f;
            }
            SalaControlNight.soloVisita = false;
        }
        int cola;
        /// <summary>Con la luz saltada, Kila sigue: no se va, cuenta y se asoma; y la luz se puede reiniciar entre medias.</summary>
        IEnumerator AOscuras()
        {
            yield return Otra(); yield return Dentro(); n.ensayaT = 1e9f; n.kilaEn = 1e9f; yield return b.Modo(SalaControlNight.Modo.Ordenador); yield return new WaitForSeconds(1f); n.kilaEn = 0f; yield return Until(() => n.pollo == SalaControlNight.Pollo.Canta, 6f); yield return new WaitForSeconds(0.5f);
            n.Sobrecarga(); yield return Until(() => n.sinLuz, 2f); yield return null; Check("salta la luz y Kila sigue contando", n.sinLuz && n.pollo == SalaControlNight.Pollo.Canta); yield return Until(() => n.Estricta, 20f); yield return new WaitForSeconds(0.5f); Check("y se asoma a oscuras", n.sinLuz && n.pollo == SalaControlNight.Pollo.Asoma && n.kila.activeSelf); yield return Shot("18_kila_sin_luz_sentado");
            yield return Until(() => !n.Quieta, 8f); float t0 = Time.time; for (int i = 0; i < 12 && n.sinLuz && !n.kilos.Rearmando; i++) { yield return b.Rearma(); if (n.Quieta) yield return b.Quieto(); } Check("se reinicia entre asomadas", n.kilos.Rearmando || !n.sinLuz); t0 = Time.time; yield return b.Quieto();
            if (n.modo != SalaControlNight.Modo.Libre) { Input.VAxis("Vertical", -1f); yield return null; yield return null; Input.VAxis("Vertical", 0f); yield return Until(() => n.modo == SalaControlNight.Modo.Libre, 2f); }
            Check("levantarse no corta el reinicio", n.kilos.Rearmando || !n.sinLuz); yield return Until(() => !n.sinLuz, 12f); Check($"la luz vuelve sola con Mikel de pie, a los {Time.time - t0:F1} s", !n.sinLuz);
            // de pie, a oscuras y con la linterna
            n.pollo = SalaControlNight.Pollo.Fuera; if (n.kila != null) n.kila.SetActive(false); n.kilaEn = 1e9f; yield return b.Ve(SalaBot.MedioIzq + new Vector3(-0.1f, 0f, 1.0f), 0.5f, 6f); n.Sobrecarga(); yield return Until(() => n.sinLuz, 2f); n.kilaEn = 0f; for (float t = 0f; t < 25f && !n.Estricta; t += Time.deltaTime) { if (!n.Quieta) MiraA(new Vector3(-1.6f, 2.75f, 36.65f)); else { Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); } yield return null; }
            yield return new WaitForSeconds(0.3f); Check("una visita puede empezar sin luz", n.sinLuz && n.pollo == SalaControlNight.Pollo.Asoma); yield return Shot("18_kila_sin_luz_de_pie");
        }
        /// <summary>Lo que cuelga del techo, mirado desde abajo con la linterna.</summary>
        /// <summary>La puerta espera: en el umbral no se cierra nunca; dentro, entre 1,5 y 2,5 s; si Mikel se cruza, se para; si se sale, se abre.</summary>
        IEnumerator PruebaPuerta()
        {
            yield return Otra(); yield return b.Ve(new Vector3(-5.6f, 0f, 32.2f), 0.35f, 40f); yield return b.Toca("puerta", new Vector3(-5.5f, 1.5f, 33.3f)); yield return new WaitForSeconds(1.3f);
            yield return b.Ve(new Vector3(-5.5f, 0.34f, 33.9f), 0.25f); yield return new WaitForSeconds(4f); Check("en el umbral no se cierra", !n.Cerrando && n.phase == SalaControlNight.Phase.Walk);
            yield return b.Ve(new Vector3(-5.5f, 0.34f, 35.1f), 0.3f); float t0 = Time.time; yield return Until(() => n.Cerrando, 5f); float e = Time.time - t0; Check($"dentro, espera {e:F1} s y se empieza a cerrar", n.Cerrando && e > 1.2f && e < 2.7f); yield return new WaitForSeconds(0.3f); yield return Shot("20_puerta_cerrandose");
            float ang = n.PuertaAng; for (float t = 0f; t < 1.2f; t += Time.deltaTime) { MiraA(new Vector3(-5.5f, 1.5f, 33f)); Input.VAxis("Vertical", 1f); yield return null; } Input.VAxis("Vertical", 0f); Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); float a1 = n.PuertaAng; yield return new WaitForSeconds(0.6f);
            Check($"si se cruza, no le empuja ni le encierra (hoja a {a1:F0}°, Mikel en z {n.walker.transform.position.z:F2})", n.phase == SalaControlNight.Phase.Sala ? n.walker.transform.position.z > 33.5f : Mathf.Abs(n.PuertaAng - a1) < 1f || !n.Cerrando);
            yield return b.Ve(new Vector3(-5.5f, 0.34f, 35.2f), 0.3f); yield return Until(() => n.phase == SalaControlNight.Phase.Sala, 7f); Check("y al apartarse se cierra y la noche arranca", n.phase == SalaControlNight.Phase.Sala && n.bloqueada && n.PuertaAng == 0f); yield return Until(() => n.focosOn >= 3, 12f); Check("se encienden los focos", n.focosOn >= 3);
        }
        IEnumerator Techo()
        {
            (string id, Vector3 pie, Vector3 mira)[] q = { ("mano_pared", new Vector3(-3.3f, 0f, 36.0f), new Vector3(-6f, 1.5f, 36.6f)), ("mano_mesa", new Vector3(-1.3f, 0f, 35.3f), new Vector3(-1.0f, 0.9f, 33.6f)), ("agujero", new Vector3(-1.3f, 0f, 35.3f), new Vector3(-1.6f, 3.7f, 36.75f)), ("agujero_debajo", new Vector3(-1.0f, 0f, 36.5f), new Vector3(-1.9f, 4f, 37.0f)), ("coro", new Vector3(1.3f, 0f, 36.9f), new Vector3(2.9f, 3.1f, 36.2f)), ("fondo", new Vector3(-1.2f, 0f, 37.2f), new Vector3(1.1f, 3.3f, 38.3f)) };
            foreach (var (id, pie, mira) in q) { yield return b.Ve(pie, 0.3f, 8f); for (int i = 0; i < 80; i++) { MiraA(mira); yield return null; } Input.VAxis("Mouse X", 0f); Input.VAxis("Mouse Y", 0f); yield return null; yield return Shot("19_techo_" + id); }
        }
        bool midiendo = true; IEnumerator Mide(List<float> l)
        {
            while (midiendo) { float ms = Time.unscaledDeltaTime * 1000f; if (Time.unscaledTime > limpioAt && Time.unscaledTime - limpioAt > 0f && n != null) { l.Add(ms); bool pc = n.modo == SalaControlNight.Modo.Ordenador; (pc ? enPc : enSala).Add(ms); if (ms > 30f) tirones.Add($"{ms:F0} ms {n.modo} {n.kilos?.Abierto?.nombre} {(n.kilaEsta ? "Kila" : "")}{(n.sinLuz ? " sin luz" : "")} {(Time.time):F0}s"); } yield return null; }
        }
        readonly List<float> enPc = new List<float>(), enSala = new List<float>(); readonly List<string> tirones = new List<string>();
        static string Fps(List<float> f) { if (f.Count < 50) return "sin datos"; f.Sort(); float s = 0f; foreach (var x in f) s += x; return $"media {1000f / (s / f.Count):F0}, peor 1 % {1000f / f[(int)(f.Count * 0.99f)]:F0}"; }
        IEnumerator Otra() { if (fresca) { fresca = false; yield break; } var v = n; if (v.phase == SalaControlNight.Phase.Sala) { UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name); yield return Until(() => v == null, 40f); yield return Busca(); yield break; } Input.VReset(); yield return null; Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => v == null, 40f); yield return Busca(); }
        void MiraA(Vector3 p) { Vector3 d = p - n.cam.transform.position; float yaw = Mathf.DeltaAngle(n.walker.transform.eulerAngles.y, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), pitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg, now = Mathf.DeltaAngle(0f, n.cam.transform.localEulerAngles.x); Input.VAxis("Mouse X", Mathf.Clamp(yaw * 0.09f, -2f, 2f)); Input.VAxis("Mouse Y", Mathf.Clamp((now - pitch) * 0.09f, -1.5f, 1.5f)); }
        void Fin() { Guarda("TERMINADA"); Application.Quit(); }
    }
}
