// Prueba de los interludios (29-12-2026): -dfinterludios <carpeta> recorre todos (NarrativeData.TestOrder) con el mismo reproductor
// que usa el juego, viñetas incluidas, y captura cada página, cada documento y cada fotograma de las viñetas. Escribe estado.txt:
// FAIL si a una viñeta le falta un dibujo o una voz, si una frase de una llamada no tiene voz o si una sección no sale.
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
            var seen = new HashSet<string>();
            foreach (var id in NarrativeData.TestOrder)
            {
                player = new InterludePlayer(NarrativeData.Get(id), null, "i_" + id, audio, true);
                player.Enter();
                int page = 0; string mudas = "";
                while (!player.Done && page < 40)
                {
                    var p = player.TestPage; string name = id + "_" + page.ToString("00");
                    var comic = player.TestComic;
                    if (comic != null)
                    {
                        seen.Add(p.title);
                        yield return Comic(comic, p.title);
                    }
                    else
                    {
                        mudas += player.TestMissingVoices();
                        player.TestShowAll(-1); yield return Shot(name);
                        if (p.kind == PageKind.Investigation)
                            for (int d = 0; d < p.items.Length; d++) { player.TestShowAll(d); yield return Shot(name + "_doc" + d); }
                    }
                    player.Advance(); page++;
                }
                Check(id + ": llega al final (" + page + " páginas)", player.Done && page > 0);
                Check(id + ": todas las frases tienen voz " + mudas, mudas == "");
                player.Exit(); player = null;
            }
            for (int n = 1; n <= 10; n++)
                if (ComicPlayer.Section("noche" + n)?.Length > 0) Check("las viñetas de la noche " + n + " salen en su interludio", seen.Contains("noche" + n));
            log.AppendLine("errores/excepciones: " + errors);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }

        IEnumerator Comic(ComicPlayer c, string section)
        {
            var panels = ComicPlayer.Section(section);
            for (int i = 0; i < panels.Length; i++)
            {
                var v = panels[i]; string falta = "";
                var imgs = new List<string> { v.img }; if (v.cuadros != null) imgs.AddRange(v.cuadros);
                foreach (var x in imgs) if (Resources.Load<Texture2D>("Story/Comic/" + x) == null) falta += x + " ";
                if (!string.IsNullOrEmpty(v.voz) && Resources.Load<AudioClip>("Story/Comic/Voz/" + v.voz) == null) falta += "voz " + v.voz + " ";
                if (v.sonidos != null) foreach (var x in v.sonidos) if (!string.IsNullOrEmpty(x) && Resources.Load<AudioClip>(x) == null) falta += "sonido " + x + " ";
                Check(v.img + ": dibujos, voz y sonidos " + falta, falta == "");
                // la animación a su ritmo, capturando al entrar cada fotograma distinto
                float t = 0f, fin = v.tiempos != null && v.tiempos.Length > 0 ? v.tiempos[v.tiempos.Length - 1] + 0.3f : 0.8f;
                int k = 0; string prev = null; var done = new HashSet<string>();
                while (t < fin)
                {
                    c.Update(0.05f, false); t += 0.05f;
                    string now = c.TestFrame;
                    if (now != prev && t > 0.55f && done.Add(now)) { prev = now; yield return Shot(section + "_" + (i + 1) + "_" + (k++)); }
                }
                c.Update(8f, false);
                yield return Shot(section + "_" + (i + 1) + "_fin");
                Check(v.img + ": se mueve (" + done.Count + " fotogramas)", v.cuadros == null || done.Count > 1);
                c.Click();
            }
            Check(section + ": un clic por viñeta y termina", c.Done);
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
