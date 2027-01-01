// Prueba de punta a punta (31-12-2026): -dfcadena <carpeta>. Juega el camino de verdad, sin poner banderas a mano donde importa:
// noche 8 (con el minijuego de Kila en el ordenador, que deja el 1404) → los finales, según los números que se tengan.
// (Hasta el 1-1-2027 empezaba en la noche 4, cazando la sombra del Coro: retirada, ver SombraCoro.Activa.)
// No es AutoShot a propósito: con AutoShot las noches no apuntan nada en la partida. El ratón es virtual, así que tampoco se guarda en disco.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class CadenaTest : MonoBehaviour
    {
        string dir; int pass, fail;
        readonly StringBuilder report = new StringBuilder(); readonly List<string> errors = new List<string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfcadena");
            if (i < 0 || i + 1 >= a.Length) return;
            Input.ForceVirtual = true;
            var t = new GameObject("CadenaTest").AddComponent<CadenaTest>();
            DontDestroyOnLoad(t.gameObject);
            t.dir = a[i + 1]; Directory.CreateDirectory(t.dir);
            Application.logMessageReceived += t.OnLog;
            t.StartCoroutine(t.Run());
        }

        void OnLog(string m, string s, LogType t) { if (t == LogType.Exception || t == LogType.Error || t == LogType.Assert) errors.Add(t + ": " + m + "\n" + s); }
        void Check(string what, bool ok) { if (ok) pass++; else fail++; report.AppendLine((ok ? "PASS  " : "FAIL  ") + what); Debug.Log("[CADENA] " + (ok ? "PASS  " : "FAIL  ") + what); }
        IEnumerator Until(System.Func<bool> ok, float real) { for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < real && !ok(); ) yield return null; }
        IEnumerator Click(Vector3 p)
        {
            Input.VMouse(p); yield return null; yield return null;
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return null;
        }

        IEnumerator Run()
        {
            yield return Juega();
            var sb = new StringBuilder();
            sb.AppendLine("modo=cadena (noche 8 → finales)").AppendLine($"pruebas: {pass} PASS, {fail} FAIL").Append(report);
            sb.AppendLine($"errores/excepciones en el log: {errors.Count}");
            foreach (var e in errors) sb.AppendLine(e);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString());
            Application.Quit();
        }

        IEnumerator Juega()
        {
            // ---- Noche 8, desde el flujo y con la partida limpia
            Flow.TestNight(8); Flow.Save.currentNight = Flow.Save.highestNight = 8; Flow.StartNight();
            SalaControlNight n = null;
            yield return Until(() => { n = FindAnyObjectByType<SalaControlNight>(); return n != null && n.walker != null && !LoadingScreen.Busy; }, 90f);
            Check("se abre la noche 8", n != null && n.walker != null); if (n == null) yield break;
            yield return new WaitForSeconds(0.5f);
            var cc = n.walker.GetComponent<CharacterController>();   // el paseo hasta el Estudio A ya lo prueba el probador
            cc.enabled = false; n.walker.transform.SetPositionAndRotation(new Vector3(-5.6f, 0.05f, 31.4f), Quaternion.identity); cc.enabled = true;
            var bot = new SalaBot(n); yield return bot.Entra(); float t8 = Time.time; var k = n.kilos; var m = k.Bosque; bool jugado = false;
            while (n.phase == SalaControlNight.Phase.Sala && Time.time - t8 < 1500f)
            {
                if (!jugado && n.modo == SalaControlNight.Modo.Ordenador && n.asiento >= 1f && !bot.Kila && k.Listo && !k.HayAviso && !k.Sonando && !n.sinLuz && n.pide < 0 && n.coroP < 0.72f)
                {   // el minijuego, en mitad de la noche (el bot ya ha abierto alguna ventana: se cierran para ver el icono)
                    if (k.Abierto != null || k.HayExplorador) { yield return bot.Pulsa("cerrar"); continue; } if (!k.Hay("icono:KILA_Y_LA_MIEL")) { yield return null; continue; }
                    Input.VMouse(SalaBot.Px(k.Donde("icono:KILA_Y_LA_MIEL").center)); yield return null; yield return null; Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return Until(() => k.Jugando || bot.Kila, 4f); if (!k.Jugando) continue;
                    m.DebugBot = true; yield return Until(() => !k.Jugando, 240f); m.DebugBot = false; jugado = m.Conseguido; Check("el minijuego se acaba y deja el número en la partida", jugado && Flow.HasFlag("coro_alta")); continue;
                }
                yield return bot.Paso(); yield return null;
            }
            if (!jugado) Check("el minijuego se juega en mitad de la noche", false);
            yield return Until(() => n.phase == SalaControlNight.Phase.Won, 40f);
            Check($"la 8 se gana ({n.phase} {n.deathText})", n.phase == SalaControlNight.Phase.Won);

            // ---- Finales, por el mismo camino que al ganar la noche 10
            Flow.SetFlag("coro_baja"); Flow.SetFlag("coro_media");
            if (!CodeNotebook.HasCodesInOrder(CodeNotebook.Text)) CodeNotebook.DebugType("612\n873\n1404\n");
            yield return Final("con los tres números oídos y apuntados: «El sótano»", "ending_good");
            // con los papeles falsos de la noche 7: los planos de la 8 lo arreglan; sin haberlos visto, no
            Flow.SetFlag("n7_sin_sotano"); Flow.Save.flags.Remove("n7_doc1_real"); Check("en la 8 se han visto los planos", Flow.HasFlag("n8_planos"));
            yield return Final("con el informe falso de la 7 y los planos de la 8: «El sótano»", "ending_good");
            Flow.Save.flags.Remove("n8_planos"); yield return Final("con el informe falso y sin ver los planos: «El fémur»", "ending_bad");
            Flow.SetFlag("n8_planos"); Flow.Save.flags.Remove("n7_sin_sotano");
            foreach (var f in new[] { "coro_baja", "coro_media", "coro_alta" })
            {
                Flow.Save.flags.Remove(f);
                yield return Final("sin " + f + ": «El fémur»", "ending_bad");
                Flow.SetFlag(f);
            }
        }

        IEnumerator Final(string what, string id)
        {
            Flow.Save.currentNight = Flow.Save.highestNight = 10; Flow.Save.completed = false;
            Flow.NightWon();
            string sale = Flow.PendingInterlude; yield return null; yield return null;
            yield return Until(() => SceneManager.GetActiveScene().name == Flow.InterludeScene && FindAnyObjectByType<InterludeDirector>() != null, 20f);
            Check(what + " (" + sale + ")", sale == id && SceneManager.GetActiveScene().name == Flow.InterludeScene);
            yield return new WaitForSecondsRealtime(1.5f);
        }
    }
}
