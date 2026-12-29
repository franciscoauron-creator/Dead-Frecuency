// Créditos del juego (04-12-2026): pantalla que sube sola, desde el menú (CRÉDITOS) y al terminar la partida.
// Recoge las atribuciones obligatorias (CC BY 3.0) y agradece los recursos CC0. Fuente: D:\Juego de cloud\licencias_assets.md.
// Sin nombres reales: el autor figura como «el autor del juego».
using UnityEngine;

namespace DeadFrequency
{
    public static class GameCredits
    {
        // Formato: "# " título grande · "## " sección · "" hueco · resto, línea normal.
        public static readonly string[] Lines =
        {
            "# DEAD FREQUENCY",
            "Estación Kilohercio · 1030 kHz",
            "",
            "## Idea, historia, diseño y dirección",
            "El autor del juego",
            "",
            "## Programación, arte 3D, pixel art y sonido",
            "Creados para este proyecto",
            "Motor: Unity · Modelado y render: Blender",
            "",
            "## Música",
            "«Menu Arpeggio» · «Colores Plasmados»",
            "del autor del juego",
            "",
            "## Voces",
            "Piper, voz «sharvard» (CC BY 3.0), modificada,",
            "corpus Sharvard de Aubanel, García Lecumberri y Cooke",
            "creativecommons.org/licenses/by/3.0",
            "Voces del menú y algunas antiguas: ElevenLabs",
            "",
            "## Animatrónicos",
            "Generados con Meshy y riggeados para el juego",
            "",
            "## Modelos de terceros (CC BY 3.0)",
            "«Walkie talkie», «Cassete Tape» y «Cassette»",
            "de Poly by Google, vía Poly Pizza (poly.pizza)",
            "creativecommons.org/licenses/by/3.0",
            "",
            "## Sonidos de terceros (CC BY 3.0)",
            "«Footsteps on different surfaces» (OpenGameArt, congusbongus)",
            "a partir de sonidos de swuing y ceberation (freesound.org), modificados",
            "creativecommons.org/licenses/by/3.0",
            "",
            "## Agradecimientos (dominio público, CC0)",
            "Poly Haven (polyhaven.com) · ambientCG (ambientcg.com)",
            "Kenney (kenney.nl) · OpenGameArt: blacklodgegames,",
            "Brian MacIntosh y qubodup",
            "",
            "",
            "Gracias por escuchar.",
            "",
            "La emisión debe continuar.",
        };
    }

    /// <summary>Prueba: -dfcreditos <carpeta> abre el menú con los créditos, hace capturas y sale. También -dfhistorieta <carpeta> <sección>.</summary>
    public class CreditsTest : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var a = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(a, "-dfcreditos");
            if (i < 0 || i + 1 >= a.Length || FindAnyObjectByType<CreditsTest>() != null) return;
            var go = new GameObject("CreditsTest"); DontDestroyOnLoad(go);
            go.AddComponent<CreditsTest>().dir = a[i + 1];
            MenuController.ShowCreditsOnOpen = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene(Flow.MenuScene);
        }

        string dir;

        System.Collections.IEnumerator Start()
        {
            System.IO.Directory.CreateDirectory(dir);
            float[] at = { 3f, 14f, 30f, 48f };
            float t0 = Time.realtimeSinceStartup;
            for (int k = 0; k < at.Length; k++)
            {
                while (Time.realtimeSinceStartup - t0 < at[k]) yield return null;
                DeadFrequency.DFFpsLog.Shot(System.IO.Path.Combine(dir, "creditos_" + k + ".png"));
                yield return null; yield return null;
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "estado.txt"), "PASS  créditos capturados\n");
            yield return new WaitForSecondsRealtime(1f);
            Application.Quit();
        }
    }

    /// <summary>Rollo de créditos a pantalla completa (dibujar dentro de GuiKit.BeginVirtual). Clic: acelera; al final, clic para salir.</summary>
    public class CreditsRoll
    {
        float _y, _t;
        public bool Done { get; private set; }
        const float Speed = 38f, Start = 760f;

        public CreditsRoll() { _y = Start; }

        float Height
        {
            get
            {
                float h = 0f;
                foreach (var l in GameCredits.Lines) h += LineH(l);
                return h;
            }
        }

        static float LineH(string l) => l.StartsWith("# ") ? 70f : l.StartsWith("## ") ? 40f : l.Length == 0 ? 22f : 30f;

        public void Update(float dt, bool click, bool hold)
        {
            _t += dt;
            float end = 360f - Height;   // el último renglón queda a media pantalla
            bool atEnd = _y <= end;
            if (!atEnd) _y -= Speed * dt * (hold ? 5f : 1f);
            else _y = end;
            if (atEnd && click && _t > 1f) Done = true;
            if (Input.GetKeyDown(KeyCode.Escape)) Done = true;
        }

        public void Draw()
        {
            Rect fs = GuiKit.FullScreen;
            GuiKit.Fill(fs, new Color(0f, 0f, 0.02f, 0.94f));
            float y = _y;
            var ink = GuiKit.Ink;
            var red = GuiKit.Hex("#c0392b");
            var dim = new Color(ink.r, ink.g, ink.b, 0.62f);
            foreach (var l in GameCredits.Lines)
            {
                float h = LineH(l);
                y += h;
                if (y < -40f || y > 780f || l.Length == 0) continue;
                float a = Mathf.Clamp01(Mathf.Min(y - 40f, 700f - y) / 80f);
                if (l.StartsWith("# ")) GuiKit.Text(l.Substring(2), 640f, y, 46, red, 1, true, true, a);
                else if (l.StartsWith("## ")) GuiKit.Text(l.Substring(3).ToUpperInvariant(), 640f, y, 15, dim, 1, true, true, a);
                else GuiKit.Text(l, 640f, y, 20, ink, 1, false, true, a);
            }
            float endY = 360f - Height;
            string hint = _y <= endY ? "Clic para volver" : "Mantén el clic para acelerar";
            GuiKit.Text(hint, 640f, fs.yMax - 22f, 13, dim, 1, false, true, 0.8f);
        }
    }
}
