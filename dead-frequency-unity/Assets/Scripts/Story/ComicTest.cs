// Prueba de la historieta (04-12-2026): -dfhistorieta <carpeta> recorre la intro y las noches 1..10, avanza solo y hace
// una captura de cada viñeta con el texto completo. Escribe estado.txt (PASS si la intro y al menos 9 noches tienen viñetas).
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class ComicTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfhistorieta");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<ComicTest>() != null) return;
            var go = new GameObject("ComicTest"); DontDestroyOnLoad(go);
            go.AddComponent<ComicTest>().dir = a[i + 1];
        }

        string dir;
        ComicPlayer player;

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            var log = new StringBuilder();
            int sections = 0, shots = 0;
            bool intro = false;
            var sec = new System.Collections.Generic.List<string> { "intro" };
            for (int n = 1; n <= 10; n++) sec.Add("noche" + n);
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (var s in sec)
            {
                int count = ComicPlayer.Section(s)?.Length ?? 0;
                log.AppendLine($"{s}: {count} viñetas");
                if (count == 0) continue;
                sections++;
                if (s == "intro") intro = true;
                bool done = false;
                player = new ComicPlayer(s, null, () => done = true);
                int k = 0;
                while (!done)
                {
                    // deja que se escriba, completa el texto, captura y pasa
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 0.9f) { player.Update(Time.unscaledDeltaTime, false); yield return null; }
                    player.Click();
                    t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 0.5f) { player.Update(Time.unscaledDeltaTime, false); yield return null; }
                    DeadFrequency.DFFpsLog.Shot(Path.Combine(dir, $"{s}_{++k}.png"));
                    shots++;
                    yield return null; yield return null;
                    player.Click();
                }
                player = null;
            }
            bool pass = intro && sections >= 10;
            log.Insert(0, (pass ? "PASS" : "FAIL") + $"  historieta: {sections} secciones, {shots} capturas\n");
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        void OnGUI()
        {
            GUI.depth = -100;   // antes del return: el orden se decide en Layout
            if (player == null || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            player.Draw();
        }
    }
}
