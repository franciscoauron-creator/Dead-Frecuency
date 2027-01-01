// El objetivo actual, arriba a la izquierda, cuando se anda por la emisora fuera de una noche (30-12-2026, fran).
// Quien sabe a dónde hay que ir lo pinta desde su OnGUI: LlegadaOficina (tras la intro) y las noches en 3D mientras se va andando
// hasta el sitio. En el paseo libre del menú de pausa lo pinta este componente, que se crea solo al cargar la escena.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class Objetivo : MonoBehaviour
    {
        const string PaseoLibre = "Explora la emisora";
        static string last; static float since;

        /// <summary>Lo último que se ha pintado (pruebas).</summary>
        public static string Texto { get; private set; }
        public static int Fotograma { get; private set; } = -1;

        /// <summary>Se llama en cada OnGUI (Repaint), con GuiKit.BeginVirtual ya hecho.</summary>
        public static void Pintar(string texto, float alpha = 1f)
        {
            if (PauseMenu.Paused || alpha <= 0f) return;
            if (texto != last || Time.unscaledTime - since > 1e5f || Time.frameCount - Fotograma > 30) { last = texto; since = Time.unscaledTime; }
            Texto = texto; Fotograma = Time.frameCount;
            float a = alpha * Mathf.Clamp01((Time.unscaledTime - since) / 0.8f), x = GuiKit.Left + 24f, y = GuiKit.Top + 30f;
            GuiKit.Text("OBJETIVO", x, y, 12, new Color(0.72f, 0.62f, 0.36f, a), 0, true);
            GuiKit.Text(texto, x, y + 25f, 20, new Color(0.93f, 0.92f, 0.86f, a));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded += Loaded; Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }

        static void Loaded(Scene s, LoadSceneMode m)
        {
            if (s.name == Flow.WalkScene && FindAnyObjectByType<Objetivo>() == null) new GameObject("Objetivo").AddComponent<Objetivo>();
        }

        FirstPersonWalker walker; bool libre;

        System.Collections.IEnumerator Start()
        {
            yield return null; yield return null;   // las noches en 3D se crean al cargar la escena
            walker = FindAnyObjectByType<FirstPersonWalker>();
            libre = walker != null && FindAnyObjectByType<LlegadaOficina>() == null && FindAnyObjectByType<ArchivoNight>() == null && FindAnyObjectByType<ControlNight>() == null
                    && FindAnyObjectByType<SalaControlNight>() == null && FindAnyObjectByType<AntenaNight>() == null && FindAnyObjectByType<DirectoNight>() == null;
        }

        void OnGUI()
        {
            if (!libre || walker == null || !walker.isActiveAndEnabled || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            Pintar(PaseoLibre);
        }
    }
}
