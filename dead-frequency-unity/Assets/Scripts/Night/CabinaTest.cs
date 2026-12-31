// Prueba n8_cabina (31-12-2026): -dfcabina -dfshot <carpeta>. Juega la noche 8 con un ratón virtual, sin atajos y sin tocar la partida:
//  1) temblor mínimo (no cuenta), mover el ratón con Kila girada, quedarse parado y pulsar: tres acercamientos y GAME OVER;
//  2) el clic repite la noche y la gana tras dos fallos (sin fallos la gana el probador), con las dos banderas puestas, y sigue la historia (noche 9).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class CabinaTest : MonoBehaviour
    {
        static CabinaTest inst;
        string dir; int pass, fail;
        readonly StringBuilder report = new StringBuilder();
        readonly List<string> errors = new List<string>();
        CabinaNight n;

        internal static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfshot");
            if (inst != null || i < 0 || i + 1 >= a.Length || System.Array.IndexOf(a, "-dfcabina") < 0) return;
            Input.ForceVirtual = true;   // ratón virtual y partida sin guardar (Flow.Write)
            Flow.TestNight(8);
            inst = new GameObject("CabinaTest").AddComponent<CabinaTest>();
            DontDestroyOnLoad(inst.gameObject);
            inst.dir = a[i + 1];
            Application.logMessageReceived += inst.OnLog;
            inst.StartCoroutine(inst.Run());
        }

        void OnLog(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) errors.Add(t + ": " + m + "\n" + s); }
        void Check(string what, bool ok) { if (ok) pass++; else fail++; report.AppendLine((ok ? "PASS  " : "FAIL  ") + what); }
        void Shot(string name) => DFFpsLog.Shot(Path.Combine(dir, "n8_" + name + ".png"));
        Vector3 Home => new Vector3(Screen.width * 0.5f, Screen.height * 0.45f);

        IEnumerator Until(System.Func<bool> ok, float max) { for (float t = 0f; t < max && !ok(); t += Time.deltaTime) yield return null; }
        IEnumerator Find()
        {
            n = null;
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 60f && (n == null || n.phase != CabinaNight.Phase.Static || LoadingScreen.Busy); ) { n = FindAnyObjectByType<CabinaNight>(); yield return null; }
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>Clic de verdad en la marca: el puntero va hasta ella y pulsa.</summary>
        IEnumerator ClickMark()
        {
            Input.VMouse(n.MarkRect().center); yield return null; yield return null;
            Input.VMouse(n.MarkRect().center); yield return null;
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return null;
        }

        float Facing() => Vector3.Dot(n.kila.transform.forward, StationFind.Flat(n.cam.transform.position - n.KilaPos).normalized);
        bool Seen(Vector3 p) { Vector3 v = n.cam.WorldToViewportPoint(p); return v.z > 0f && v.x > 0.05f && v.x < 0.95f && v.y > 0.05f && v.y < 0.95f; }
        bool Clear(Vector3 p) => !Physics.Linecast(n.cam.transform.position, p, out var h, ~0, QueryTriggerInteraction.Ignore);

        IEnumerator Start0()
        {
            yield return Find();
            yield return ClickMark();
            Check("un clic en la pletina pone la cinta", n.tapeOn);
            yield return new WaitForSeconds(1.2f);
            int c0 = n.stop; yield return ClickMark(); yield return Until(() => !n.walking, 6f);
            Check("clic en la puerta de la cabina: Mikel sale", n.stop == c0 + 1);
            yield return new WaitForSeconds(1f);
            yield return ClickMark(); yield return Until(() => n.stop == 2 && !n.walking, 8f);
            Check("clic en la marca: baja al pasillo de las butacas", n.stop == 2);
        }

        bool Voces()
        {
            bool ok = true;
            for (int i = 0; i <= 16; i++) if (Resources.Load<AudioClip>("Audio/voice/n8_em_" + i.ToString("00")) == null) ok = false;
            foreach (var s in new[] { "golpe", "aplausos", "aplausos_iguales", "ruido" }) if (Resources.Load<AudioClip>("Audio/voice/n8_em_" + s) == null) ok = false;
            return ok;
        }

        // La emisión: que el aviso de Kila no quede tapado (volumen en el silencio, ningún grito a la vez) y que el 873 vaya antes de la discusión
        float hushMax, hushT, countMax; bool shoutOver, songLate; int spoken, shown; bool talking, sawKila;
        void Emision()
        {
            if (n.phase != CabinaNight.Phase.Static || n.stop < 2 || n.stop >= 14) { hushT = 0f; return; }
            // en cada cuenta hablada se tiene que leer a Kila, y la emisión estar muy baja
            bool talk = n.kilaDo == CabinaNight.Juego.Cuenta && !n.musicCount;
            if (talk && !talking) { spoken++; sawKila = false; }
            if (talk && !sawKila && Time.time < n.kilaSubUntil) { sawKila = true; shown++; }
            if (talk && n.kilaT > 0.3f) countMax = Mathf.Max(countMax, n.emSrc.volume);
            talking = talk;
            hushT = n.SignalQuiet ? hushT + Time.deltaTime : 0f;
            if (hushT > 0.2f) hushMax = Mathf.Max(hushMax, n.emSrc.volume);
            if (n.SignalQuiet && n.gritando) shoutOver = true;
            if (n.singing && n.emitido.Contains("n8_em_09")) songLate = true;
        }

        /// <summary>El orden de lo que ha sonado: frases crecientes, las imprescindibles, y el final completo.</summary>
        bool EmisionOk(out string what)
        {
            var e = n.emitido; what = string.Join(" ", e).Replace("n8_em_", "");
            int g = e.IndexOf("n8_em_golpe"); if (g < 0) return false;
            for (int i = 1; i < g; i++) if (string.CompareOrdinal(e[i - 1], e[i]) >= 0) return false;
            foreach (var s in new[] { "00", "01", "04", "07", "08", "09", "11", "13", "14", "15" }) if (!e.Contains("n8_em_" + s)) return false;
            return string.Join(",", e.GetRange(g, e.Count - g)) == "n8_em_golpe,aplausos,n8_cinta_5,n8_em_16,n8_respiracion";
        }

        /// <summary>El Coro en cuerpo entero, si alguien lo ha puesto en la sala.</summary>
        bool CoroSeen() => ArchivoNight.CoroPrefab != null && GameObject.Find(ArchivoNight.CoroPrefab.name + "_soporte") != null;

        IEnumerator Run()
        {
            yield return Find();
            Check("empieza en la cabina, a las 12 y sin cinta", n.stop == 0 && !n.tapeOn && Mathf.FloorToInt(n.Hour) == 0);
            Shot("1_cabina"); yield return null; yield return null;
            yield return Start0();
            yield return new WaitForSeconds(0.9f);
            Vector3 chest = n.KilaPos + Vector3.up * 0.8f;
            Check("Kila está al fondo, a la vista y de espaldas", n.kilaDo == CabinaNight.Juego.Cuenta && Facing() < -0.8f && Seen(chest) && Clear(chest));
            Shot("2_de_espaldas"); yield return null; yield return null;
            yield return Until(() => n.CanAct && !n.Signalled, 15f); Input.VMouse(n.MarkRect().center); yield return new WaitForSeconds(0.6f); Shot("2b_marca"); yield return null; yield return null;
            // El mismo sitio, con todo encendido
            Check("mientras cuenta de espaldas, la sala está a oscuras", !n.luces);
            yield return Until(() => n.luces, 15f);
            float on = Time.time, hitch = 0f; for (int i = 0; i < 6; i++) { yield return null; hitch = Mathf.Max(hitch, Time.unscaledDeltaTime); }
            Check("al girarse se encienden todas las luces", n.luces && n.kilaDo == CabinaNight.Juego.Gira);
            yield return Until(() => n.Strict, 5f);
            Check($"desde que se encienden hay 1 s para parar ({Time.time - on:F2} s)", Time.time - on >= 0.95f);
            Check($"encenderlas no da un tirón ({hitch * 1000f:F0} ms)", hitch < 0.06f);
            yield return new WaitForSeconds(0.3f); Shot("2c_encendida"); yield return null; yield return null;
            yield return Until(() => !n.luces, 6f);
            Check("al volver a contar se apagan, sin fallos", !n.luces && n.kilaDo == CabinaNight.Juego.Vuelve && n.fails == 0);

            // Un paso mientras cuenta
            int s0 = n.stop; yield return Until(() => n.CanAct && n.kilaDo == CabinaNight.Juego.Cuenta && !n.Signalled, 15f);
            yield return ClickMark();
            Check("un clic mientras cuenta: Mikel da un paso", n.walking);
            yield return Until(() => !n.walking, 3f);
            Check("el paso lo acerca a las puertas", n.stop == s0 + 1);

            // Temblor
            yield return Until(() => n.Strict, 12f);
            for (int i = 0; i < 25 && n.Strict; i++) { Input.VMouse(n.MarkRect().center * 0f + (Vector2)Input.mousePosition + new Vector2(i % 2 == 0 ? 2f : -2f, 0f)); yield return null; }
            Check("un temblor de 2 píxeles no cuenta", n.fails == 0);
            Check("girada, mira a Mikel", n.kilaDo != CabinaNight.Juego.Mira || Facing() > 0.9f);
            Shot("3_girada"); yield return null; yield return null;

            // Clic a destiempo y ratón que se mueve
            yield return Until(() => !n.Strict, 6f); yield return Until(() => n.Strict, 14f);
            float d0 = n.KilaDist; Marcha.MaxJump = 0f; Vector3 last = n.KilaPos; float jump = 0f; int st = n.stop;
            yield return new WaitForSeconds(0.15f);
            Input.VMouse(Home + Vector3.right * Screen.height * 0.1f); yield return null; yield return null;
            Check("mover el ratón con ella girada: te ve", n.fails == 1 && n.kilaDo == CabinaNight.Juego.Viene);
            for (float t = 0f; t < 9f && n.kilaDo == CabinaNight.Juego.Viene; t += Time.deltaTime) { jump = Mathf.Max(jump, Vector3.Distance(last, n.KilaPos)); last = n.KilaPos; yield return null; }
            Check($"viene andando y se queda más cerca ({d0:F1} → {n.KilaDist:F1} m, salto mayor {jump * 100f:F0} cm)", n.KilaDist < d0 - 1f && jump < 0.15f && n.stop == st);
            Shot("4_mas_cerca"); yield return null; yield return null;

            // Quedarse parado
            Time.timeScale = 3f; d0 = n.KilaDist;
            yield return Until(() => n.fails == 2, 90f);
            Time.timeScale = 1f;
            Check("si Mikel no avanza en mucho rato, también se acerca", n.fails == 2);
            yield return Until(() => n.kilaDo != CabinaNight.Juego.Viene, 9f);
            Check($"y queda a menos distancia ({n.KilaDist:F1} m)", n.KilaDist < d0 - 0.5f && n.phase == CabinaNight.Phase.Static);

            // Pulsar con ella girada: la tercera
            yield return Until(() => n.Strict, 16f);
            Shot("5_encima"); yield return null; yield return null;
            Input.VButton(0, true); yield return null; yield return null; yield return null; Input.VButton(0, false);
            Check("pulsar con ella girada: tercer fallo", n.fails == 3 && n.lethal);
            yield return Until(() => n.phase == CabinaNight.Phase.Dead, 9f);
            Check("te alcanza: GAME OVER de Kila", n.phase == CabinaNight.Phase.Dead && DeathScreen.Key(n.deathText) == "kila");
            yield return new WaitForSeconds(2.9f);
            Shot("6_muerte"); yield return null; yield return null; yield return null;

            // Otra vez, ahora respetando la regla
            var old = n;
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false);
            yield return Until(() => old == null, 30f);
            yield return Start0();
            // Como le pasará a una persona: dos fallos al principio y a ganar con Kila a dos metros, dando todos los pasos que quepan
            for (int f = 1; f <= 2; f++)
            {
                yield return Until(() => n.Strict, 20f); yield return new WaitForSeconds(0.15f);
                Input.VMouse(Home + Vector3.right * Screen.height * (f == 1 ? 0.12f : -0.12f)); yield return null; yield return null;
                yield return Until(() => n.kilaDo != CabinaNight.Juego.Viene, 9f);
            }
            Check($"con dos fallos sigue viva la noche, con Kila a {n.KilaDist:F1} m", n.fails == 2 && n.phase == CabinaNight.Phase.Static);
            bool ahead = true, near = false; int burst = 0, most = 0; Marcha.MaxJump = 0f;
            Time.timeScale = 2f;
            bool lightOk = true; int swaps = 0; bool lit = n.luces; bool coro = false, sang = false, noted = false; bool music = false, voice = false, half = false; int looks = 0; bool was = false; float hour = 0f, closest = 99f;
            for (float t = 0f; t < 260f && n.stop < 14 && n.phase == CabinaNight.Phase.Static; t += Time.deltaTime)
            {
                if (n.kilaDo == CabinaNight.Juego.Cuenta) { if (n.musicCount) music = true; else voice = true; if (n.musicCount && n.stop < 8) half = true; }
                if (n.Strict && !was) looks++; was = n.Strict;
                coro |= CoroSeen(); sang |= n.singing; Emision();
                bool sees = n.kilaDo == CabinaNight.Juego.Gira || n.kilaDo == CabinaNight.Juego.Mira; if (n.luces != lit) { lit = n.luces; if (lit) swaps++; }
                if (n.kilaDo == CabinaNight.Juego.Cuenta && n.kilaT > 0.1f && n.luces || sees && n.kilaT > 0.1f && !n.luces) lightOk = false;
                if (n.KilaPos.z > n.cam.transform.position.z - 0.5f) ahead = false;
                if (n.kilaDo != CabinaNight.Juego.Cuenta) burst = 0;
                if (!near && n.stop >= 10 && burst >= 2) { near = true; Shot("7b_cerca"); }
                hour = n.Hour; closest = Mathf.Min(closest, n.KilaDist);
                if (!noted && n.stop >= 9 && n.CanAct && !n.Signalled && n.kilaT > 0.25f)
                {
                    noted = true; int at = n.stop, before = n.fails;
                    Input.VKey(KeyCode.T, true); yield return null; yield return null; Input.VKey(KeyCode.T, false); yield return null;
                    Check("la T abre la libreta", CodeNotebook.IsOpen);
                    yield return new WaitForSeconds(20f);
                    Check("con la libreta abierta, la cuenta de Kila espera", CodeNotebook.IsOpen && n.kilaDo == CabinaNight.Juego.Cuenta && n.stop == at && n.fails == before);
                    Input.VButton(1, true); yield return null; yield return null; Input.VButton(1, false); yield return null;
                    Check("se cierra con el ratón y la noche sigue", !CodeNotebook.IsOpen && n.phase == CabinaNight.Phase.Static);
                }
                if (n.CanAct && !n.Signalled && n.kilaT > 0.25f)
                {
                    int k = n.stop; yield return ClickMark(); if (n.walking) most = Mathf.Max(most, ++burst);
                    if (n.stop == 9 || k == 9) { Shot("7_mitad"); yield return null; yield return null; }
                }
                yield return null;
            }
            yield return Until(() => !n.walking, 3f);
            Check($"llega a las puertas con dos fallos, respetando ya la regla (Kila miró {looks} veces)", n.stop == 14 && n.fails == 2 && looks >= 2);
            Check($"Kila siempre va por delante, sin tocarse (lo más cerca, {closest:F1} m; hasta {most} pasos en una cuenta; salto mayor {Marcha.MaxJump * 100f:F0} cm)", ahead && closest > 1.1f && most >= 2 && Marcha.MaxJump < 0.15f);
            Check($"las luces siguen a Kila toda la noche: un encendido por giro ({swaps} de {looks})", lightOk && swaps == looks);
            Check("primero cuenta en voz alta y desde la mitad solo suena la cajita", voice && music && !half);
            Check($"la hora avanza con el recorrido ({n.Hour:F1})", Mathf.Approximately(n.Hour, 5f));
            Time.timeScale = 1f; yield return new WaitForSeconds(0.6f);
            Shot("8_puertas"); yield return null; yield return null;
            Time.timeScale = 2f;
            yield return Until(() => n.sideA, 90f);
            Check("se oye la emisión hasta el golpe y los aplausos", n.sideA);
            float leave = -1f; bool shotGo = false;
            for (float t = 0f; t < 60f && n.phase != CabinaNight.Phase.Won; t += Time.deltaTime) { if (n.kilaDo == CabinaNight.Juego.SeVa) { if (leave < 0f) leave = t; if (!shotGo && t - leave > 1.6f) { shotGo = true; Shot("8b_kila_se_va"); } } coro |= CoroSeen(); sang |= n.singing; yield return null; }
            Time.timeScale = 1f;
            bool order = EmisionOk(out string heard);
            Check($"la emisión, en orden y con el final completo ({heard})", order);
            Check($"en el silencio de Kila la emisión casi calla (volumen {hushMax:F2}) y no hay gritos", hushMax <= 0.3f && !shoutOver);
            Check($"mientras Kila cuenta en voz alta se la lee ({shown} de {spoken}) y la emisión está muy baja ({countMax:F2})", spoken > 0 && shown >= spoken - 1 && countMax <= 0.4f);
            Check("están todas las voces de la emisión", Voces());
            Check("Kila se ha ido andando", n.kila != null && !n.kila.activeSelf);
            Check("sin la sombra cazada: el Coro no se ve ni canta", !coro && !sang && !n.sangMedia);
            Check("6 AM", n.phase == CabinaNight.Phase.Won && Mathf.Approximately(n.Hour, 6f));
            Check("queda n8_cara_a y no coro_media", Flow.HasFlag("n8_cara_a") && !Flow.HasFlag("coro_media"));
            yield return new WaitForSeconds(2.8f);
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false);
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 20f && SceneManager.GetActiveScene().name == Flow.WalkScene; ) yield return null;
            Check("un clic sigue la historia: escena " + SceneManager.GetActiveScene().name + ", noche " + Flow.CurrentNight, Flow.CurrentNight == 9 && SceneManager.GetActiveScene().name != Flow.WalkScene);
            yield return new WaitForSecondsRealtime(1f);

            // Con la sombra de la noche 4 cazada, Prieto canta de fondo; esta vez, una noche sin fallos
            Flow.TestNight(8); Flow.SetFlag("coro_sombra_media"); SceneManager.LoadScene(Flow.WalkScene);
            yield return new WaitForSecondsRealtime(2f);
            yield return Start0();
            Time.timeScale = 2f; float sungAt = -1f, boxAt = -1f; coro = false; int during = 0;
            for (float t = 0f; t < 260f && n.phase == CabinaNight.Phase.Static; t += Time.deltaTime)
            {
                coro |= CoroSeen(); Emision(); if (n.singing && n.walking) during++;
                if (n.sangMedia && sungAt < 0f) sungAt = n.kilaT;
                if (sungAt >= 0f && boxAt < 0f && n.Signalled) boxAt = n.kilaT;
                if (n.CanAct && !n.Signalled && n.kilaT > 0.25f) yield return ClickMark();
                yield return null;
            }
            Time.timeScale = 1f;
            Check($"con la sombra cazada: canta 873 de fondo y la cajita se para después ({sungAt:F1} s → {boxAt:F1} s)", n.sangMedia && sungAt > 5f && boxAt > sungAt + 1.5f && during == 0);
            Check($"con la sombra cazada: gana con {n.fails} fallos, sin ver al Coro, y queda coro_media", n.phase == CabinaNight.Phase.Won && n.fails == 0 && !coro && Flow.HasFlag("coro_media"));

            order = EmisionOk(out heard);
            Check($"con el 873: canta antes de la discusión y la emisión acaba entera ({heard})", order && !songLate && hushMax <= 0.3f && !shoutOver);

            var sb = new StringBuilder();
            sb.AppendLine("modo=cabina (noche 8, escondite inglés)");
            sb.AppendLine($"pruebas: {pass} PASS, {fail} FAIL");
            sb.Append(report);
            sb.AppendLine($"errores/excepciones en el log: {errors.Count}");
            foreach (var e in errors) sb.AppendLine(e);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString());
            Application.Quit();
        }
    }
}
