// Prueba n8_cabina (31-12-2026): -dfcabina -dfshot <carpeta>. Juega la noche 8 con un ratón virtual, sin atajos y sin tocar la partida:
//  1) temblor mínimo (no cuenta), mover el ratón con Kila girada, quedarse parado y pulsar: tres acercamientos y GAME OVER;
//  2) el clic repite la noche y la gana respetando la regla, con las dos banderas puestas, y sigue la historia (noche 9).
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
            Time.timeScale = 2f;
            bool music = false, voice = false, half = false; int looks = 0; bool was = false; float hour = 0f, closest = 99f;
            for (float t = 0f; t < 260f && n.stop < 14 && n.phase == CabinaNight.Phase.Static; t += Time.deltaTime)
            {
                if (n.kilaDo == CabinaNight.Juego.Cuenta) { if (n.musicCount) music = true; else voice = true; if (n.musicCount && n.stop < 8) half = true; }
                if (n.Strict && !was) looks++; was = n.Strict;
                hour = n.Hour; closest = Mathf.Min(closest, n.KilaDist);
                if (n.CanAct && !n.Signalled && n.kilaT > 0.25f)
                {
                    int k = n.stop; yield return ClickMark();
                    if (n.stop == 9 || k == 9) { Shot("7_mitad"); yield return null; yield return null; }
                }
                yield return null;
            }
            yield return Until(() => !n.walking, 3f);
            Check($"llega a las puertas respetando la regla (Kila miró {looks} veces, {n.fails} fallos)", n.stop == 14 && n.fails == 0 && looks >= 3);
            Check("primero cuenta en voz alta y desde la mitad solo suena la cajita", voice && music && !half);
            Check($"la hora avanza con el recorrido ({n.Hour:F1})", Mathf.Approximately(n.Hour, 5f));
            Time.timeScale = 1f; yield return new WaitForSeconds(0.6f);
            Shot("8_puertas"); yield return null; yield return null;
            Time.timeScale = 2f;
            Check("nadie más ataca: el Coro no ha salido todavía", n.coro == null);
            yield return Until(() => n.sideA && n.tapeCue == 6, 60f);
            Check("se oye la cara A entera", n.sideA);
            yield return Until(() => n.coro != null, 60f);
            Check("Kila se ha ido andando", n.kila != null && !n.kila.activeSelf);
            Time.timeScale = 1f;
            Check("el Coro sale de detrás de la pared", n.coro != null && Physics.Linecast(n.cam.transform.position, n.KilaPos * 0f + Marcha.On(n.coro).Now + Vector3.up * 1.2f, ~0, QueryTriggerInteraction.Ignore));
            yield return Until(() => n.sangMedia, 20f);
            yield return new WaitForSeconds(1f);
            Check("Prieto canta 873, a la vista", n.sangMedia && Seen(Marcha.On(n.coro).Now + Vector3.up * 1.3f));
            Shot("9_coro"); yield return null; yield return null;
            Time.timeScale = 2f;
            yield return Until(() => n.phase == CabinaNight.Phase.Won, 60f);
            Time.timeScale = 1f;
            Check("6 AM", n.phase == CabinaNight.Phase.Won && Mathf.Approximately(n.Hour, 6f));
            Check("banderas n8_cara_a y coro_media puestas", Flow.HasFlag("n8_cara_a") && Flow.HasFlag("coro_media"));
            yield return new WaitForSeconds(2.8f);
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false);
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 20f && SceneManager.GetActiveScene().name == Flow.WalkScene; ) yield return null;
            Check("un clic sigue la historia: escena " + SceneManager.GetActiveScene().name + ", noche " + Flow.CurrentNight, Flow.CurrentNight == 9 && SceneManager.GetActiveScene().name != Flow.WalkScene);
            yield return new WaitForSecondsRealtime(1f);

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
