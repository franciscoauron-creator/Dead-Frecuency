// Prueba de punta a punta (31-12-2026): -dfcadena <carpeta>. Juega el camino de verdad, sin poner banderas a mano donde importa:
// noche 4 (fusible fundido, cuadro de detrás, sombra deshecha, 6 AM) → la partida → noche 8 (el Coro canta el 873) → los dos finales.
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
            sb.AppendLine("modo=cadena (noche 4 → noche 8 → finales)").AppendLine($"pruebas: {pass} PASS, {fail} FAIL").Append(report);
            sb.AppendLine($"errores/excepciones en el log: {errors.Count}");
            foreach (var e in errors) sb.AppendLine(e);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString());
            Application.Quit();
        }

        /// <summary>Clic en la marca de la noche 8: la vista sigue al ratón, así que se apunta dos veces antes de pulsar.</summary>
        IEnumerator Marca(CabinaNight n)
        {
            Input.VMouse(n.MarkRect().center); yield return null; yield return null;
            Input.VMouse(n.MarkRect().center); yield return null;
            Input.VButton(0, true); yield return null; yield return null; Input.VButton(0, false); yield return null;
        }

        IEnumerator Juega()
        {
            // ---- Noche 4: cazar la sombra con el ratón
            Flow.TestNight(4); Flow.StartNight();
            yield return Until(() => NightDirector.Instance != null && NightDirector.Instance.Started && CamPanel.Current != null && SombraCoro.Current != null && SombraCoro.Current.DebugLista, 180f);
            var s = SombraCoro.Current; var panel = CamPanel.Current;
            Check("noche 4 jugada desde el flujo, con la partida limpia y la sombra en su sitio", s != null && panel != null && !Flow.HasFlag("coro_sombra_media"));
            if (s == null || panel == null) yield break;
            var ai = FindAnyObjectByType<AISystem>(); var power = FindAnyObjectByType<PowerSystem>(); var office = FindAnyObjectByType<OfficeController>();
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            panel.RandomFalls = false; OfficeController.DebugMouseView = true;
            power.Trip(Fuse.LightsCams);
            yield return Until(() => s.ALaVista, 20f);
            office.DebugSetYaw(180f); Input.VMouse(new Vector3(Screen.width / 2f, Screen.height / 2f)); yield return new WaitForSeconds(0.6f);
            string id = CctvMap.Cameras[CctvMap.IndexOfRoom(s.Sala)].id;
            yield return Click(panel.DebugScreenPoint(id)); yield return new WaitForSeconds(0.25f);
            yield return Click(panel.DebugScreenPoint("palanca"));
            yield return Until(() => s.Deshecha, 6f);
            Check("sombra deshecha en la CAM " + id + " con dos clics en el cuadro", s.Deshecha);
            Check("hasta ganar la noche no se guarda", !Flow.HasFlag("coro_sombra_media"));

            // ---- Ganar la noche: el reloj de verdad, deprisa
            bool won = false, dead = false; System.Action w = () => won = true; System.Action<CharId> g = _ => dead = true;
            NightDirector.NightWon += w; NightDirector.GameOver += g;
            office.DebugSetYaw(0f); Input.VMouse(new Vector3(Screen.width / 2f, Screen.height / 2f)); Time.timeScale = 12f;
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 150f && !won && !dead; )
            {
                foreach (Fuse f in new[] { Fuse.Doors, Fuse.LightsCams, Fuse.Radio }) if (power.IsFuseBlown(f)) power.Reset(f);
                yield return null;
            }
            Time.timeScale = 1f; NightDirector.NightWon -= w; NightDirector.GameOver -= g;
            Check("la noche 4 llega a las 6 AM", won && !dead);
            Check("al ganarla queda coro_sombra_media en la partida", Flow.HasFlag("coro_sombra_media"));
            for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < 30f && Flow.CurrentNight == 4; )
            {   // el botón CONTINUAR, abajo en el centro
                yield return Click(new Vector3(Screen.width / 2f, 61f * GuiKit.Scale)); yield return new WaitForSecondsRealtime(0.5f);
            }
            Check("CONTINUAR sigue la historia (noche " + Flow.CurrentNight + ")", Flow.CurrentNight == 5);

            // ---- Noche 8 con esa misma partida
            OfficeController.DebugMouseView = false;
            Flow.Save.currentNight = Flow.Save.highestNight = 8; Flow.StartNight();
            CabinaNight n = null;
            yield return Until(() => { n = FindAnyObjectByType<CabinaNight>(); return n != null && FindAnyObjectByType<FirstPersonWalker>() != null && !LoadingScreen.Busy; }, 90f);
            var w8 = FindAnyObjectByType<FirstPersonWalker>();
            if (n != null && w8 != null)
            {   // el paseo hasta el Estudio A ya lo prueba el probador: aquí se empieza en la puerta de la cabina
                yield return new WaitForSeconds(0.5f);
                var cc = w8.GetComponent<CharacterController>();
                cc.enabled = false; w8.transform.position = new Vector3(-5.2f, 0.05f, 32.35f); cc.enabled = true;
                yield return Until(() => n.phase == CabinaNight.Phase.Static, 20f);
            }
            Check("se abre la noche 8 y Mikel llega a la cabina", n != null && n.phase == CabinaNight.Phase.Static); if (n == null) yield break;
            yield return new WaitForSeconds(0.8f);
            yield return Marca(n); yield return new WaitForSeconds(1.2f);
            Time.timeScale = 2f; bool canta = false; float real = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - real < 200f && n != null && n.phase == CabinaNight.Phase.Static)
            {
                canta |= n.singing;
                bool sale = n.stop < 2 && !n.walking;
                if (sale || n.CanAct && !n.Signalled && n.kilaT > 0.25f) { yield return Marca(n); if (sale) yield return new WaitForSeconds(0.6f); }
                yield return null;
            }
            Time.timeScale = 1f;
            Check("en la 8 el Coro canta el 873", canta && n != null && n.sangMedia);
            Check($"la 8 se gana y queda coro_media (parada {n?.stop}, fallos {n?.fails}, {n?.phase})", n != null && n.phase == CabinaNight.Phase.Won && Flow.HasFlag("coro_media"));

            // ---- Finales, por el mismo camino que al ganar la noche 10
            Flow.SetFlag("coro_baja"); Flow.SetFlag("coro_alta");
            if (!CodeNotebook.HasCodesInOrder(CodeNotebook.Text)) CodeNotebook.DebugType("612\n873\n1404\n");
            yield return Final("con los tres números oídos y apuntados: «El sótano»", "ending_good");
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
