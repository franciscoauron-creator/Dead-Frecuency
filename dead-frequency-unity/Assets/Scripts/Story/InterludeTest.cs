// Prueba de los interludios (29-12-2026): -dfinterludios <carpeta> recorre todos (NarrativeData.TestOrder) con el mismo reproductor
// que usa el juego, y captura cada página y cada documento. Escribe estado.txt:
// FAIL si una frase de una llamada no tiene voz o si un interludio no llega al final.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class InterludeTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfinterludios");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<InterludeTest>() != null) return;
            var go = new GameObject("InterludeTest"); DontDestroyOnLoad(go);
            go.AddComponent<StoryAudio>();
            go.AddComponent<InterludeTest>().dir = a[i + 1];
        }

        string dir;
        InterludePlayer player;
        readonly StringBuilder log = new StringBuilder();
        int fails, errors;

        void Check(string what, bool ok) { if (!ok) fails++; log.AppendLine((ok ? "PASS  " : "FAIL  ") + what); }

        IEnumerator Shot(string name)
        {
            yield return null;
            DFFpsLog.Shot(Path.Combine(dir, name + ".png"));
            yield return null; yield return null;
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            Application.logMessageReceived += (m, s, t) => { if (t == LogType.Exception || t == LogType.Error) { errors++; log.AppendLine("      " + m); } };
            yield return new WaitForSecondsRealtime(1.5f);
            var audio = GetComponent<StoryAudio>();
            foreach (var id in NarrativeData.TestOrder)
            {
                player = new InterludePlayer(NarrativeData.Get(id), null, "i_" + id, audio, true);
                player.Enter();
                int page = 0; string mudas = "";
                while (!player.Done && page < 40)
                {
                    var p = player.TestPage; string name = id + "_" + page.ToString("00");
                    mudas += player.TestMissingVoices();
                    player.TestShowAll(-1); yield return Shot(name);
                    if (p.kind == PageKind.Investigation)
                        for (int d = 0; d < p.items.Length; d++) { player.TestShowAll(d); yield return Shot(name + "_doc" + d); }
                    player.Advance(); page++;
                }
                Check(id + ": llega al final (" + page + " páginas)", player.Done && page > 0);
                Check(id + ": todas las frases tienen voz " + mudas, mudas == "");
                player.Exit(); player = null;
            }
            log.AppendLine("errores/excepciones: " + errors);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        void OnGUI()
        {
            GUI.depth = -100;   // también en Layout, si no el menú se pinta encima
            if (player == null || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            player.Draw();
        }
    }
}
