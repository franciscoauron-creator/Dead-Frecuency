// Prueba de la pantalla de muerte (05-12-2026): -dfmuerte <carpeta>
// Enseña la pantalla de cada personaje (y los textos más largos), con los botones de abajo de la oficina dibujados
// encima como referencia, hace una captura de cada una y comprueba que el texto, el retrato y los botones no se pisan
// y que nada se sale de la pantalla. Deja estado.txt con PASS/FAIL por caso.
using System.Collections;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    public class DeathScreenTest : MonoBehaviour
    {
        static readonly string[,] Cases =
        {
            { "locutor", "oficina" }, { "kila", "oficina" }, { "coro", "oficina" }, { "oyente", "sotano" },
            { "energia", "oficina" }, { "senal", "dead" },
            { "locutor", "noche9" }, { "kila", "pelea" }, { "coro", "noche3" }, { "kila", "noche6" }, { "kila", "noche8" },
        };

        string dir, who, ctx;
        float t = -1f;
        readonly StringBuilder log = new StringBuilder();
        int fails;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfmuerte");
            if (i < 0 || i + 1 >= a.Length) return;
            var go = new GameObject("PruebaMuerte");
            DontDestroyOnLoad(go);
            var tst = go.AddComponent<DeathScreenTest>();
            tst.dir = a[i + 1];
            System.IO.Directory.CreateDirectory(tst.dir);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            for (int c = 0; c < Cases.GetLength(0); c++)
            {
                who = Cases[c, 0]; ctx = Cases[c, 1]; t = 0f;
                while (t < 3.2f) yield return null;
                DFFpsLog.Shot(System.IO.Path.Combine(dir, $"muerte_{c:00}_{who}_{ctx}.png"));
                yield return null; yield return null;
                Check(c);
                yield return new WaitForSecondsRealtime(0.4f);
            }
            log.Insert(0, (fails == 0 ? "PASS" : "FAIL") + $"  pantalla de muerte: {Cases.GetLength(0)} casos, {fails} con fallos\n");
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "estado.txt"), log.ToString());
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        void Check(int c)
        {
            var text = DeathScreen.LastTextRect; var pic = DeathScreen.LastPortraitRect;
            var buttons = new Rect(GuiKit.W / 2f - 245f, GuiKit.Bottom - 84f, 490f, 46f);
            var screen = new Rect(GuiKit.Left, GuiKit.Top, GuiKit.Right - GuiKit.Left, GuiKit.Bottom - GuiKit.Top);
            string name = $"{who}/{ctx}";
            Ok(name + ": hay retrato", pic.width > 10f);
            // si Unity lo reescala a potencia de dos (nPOTScale), el retrato sale ensanchado o estirado
            string file = DeathScreen.Key(who) == "energia" || DeathScreen.Key(who) == "senal" ? "locutor" : DeathScreen.Key(who);
            var tex = Resources.Load<Texture2D>("Muerte/" + file);
            Ok(name + $": retrato con su tamaño real ({(tex != null ? tex.width + "x" + tex.height : "-")})",
               tex != null && !(Mathf.IsPowerOfTwo(tex.width) && Mathf.IsPowerOfTwo(tex.height)));
            Ok(name + ": el texto no pisa el retrato", !text.Overlaps(pic));
            Ok(name + ": el texto no pisa los botones", !text.Overlaps(buttons));
            Ok(name + ": el retrato no pisa los botones", !pic.Overlaps(buttons));
            Ok(name + ": el texto cabe en la pantalla", Inside(screen, text));
            Ok(name + ": el retrato cabe en la pantalla", Inside(screen, pic));
            log.Append($"      texto {R(text)}  retrato {R(pic)}\n");
        }

        static bool Inside(Rect outer, Rect r) => r.xMin >= outer.xMin && r.yMin >= outer.yMin && r.xMax <= outer.xMax && r.yMax <= outer.yMax;
        static string R(Rect r) => $"({r.xMin:F0},{r.yMin:F0})-({r.xMax:F0},{r.yMax:F0})";

        void Ok(string what, bool ok)
        {
            if (!ok) fails++;
            log.Append(ok ? "PASS  " : "FAIL  ").Append(what).Append('\n');
        }

        void Update() { if (t >= 0f) t += Time.unscaledDeltaTime; }

        void OnGUI()
        {
            if (t < 0f || Event.current.type != EventType.Repaint) return;
            GUI.depth = -1000;
            GuiKit.BeginVirtual();
            GuiKit.Fill(GuiKit.FullScreen, Color.black);
            DeathScreen.Draw(who, t, ctx);
            // los botones de la oficina tras el GAME OVER (NightGlue), para ver que nada los tapa
            float bx = GuiKit.W / 2f - 245f, by = GuiKit.Bottom - 84f;
            GuiKit.MinimalButton(new Rect(bx, by, 300f, 46f), "REINTENTAR LA NOCHE", 20, false);
            GuiKit.MinimalButton(new Rect(bx + 320f, by, 170f, 46f), "MENÚ", 20, false);
        }
    }
}
