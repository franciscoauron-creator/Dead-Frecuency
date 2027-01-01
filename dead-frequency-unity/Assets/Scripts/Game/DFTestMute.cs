// Pruebas automáticas en silencio (03-12-2026, pedido de fran): si el ejecutable arranca con -dfmute o con cualquier
// modo de prueba (-dfshot, -dfmode…), el audio queda apagado desde el primer frame: AudioListener.volume = 0 y
// AudioListener.pause = true, y se vuelve a imponer en cada frame (el menú de pausa y los ajustes de volumen lo tocan).
// El juego normal (sin esos argumentos) no cambia. El proyecto no usa AudioMixer.
using UnityEngine;

namespace DeadFrequency
{
    public class DFTestMute : MonoBehaviour
    {
        static bool? _active;

        /// <summary>True si el ejecutable se lanzó en modo de prueba o con -dfmute.</summary>
        public static bool Active
        {
            get
            {
                if (_active == null)
                {
                    bool on = false;
                    foreach (var a in System.Environment.GetCommandLineArgs())
                    {
                        string s = a.ToLowerInvariant();
                        if (s == "-dfmute" || s == "-dfshot" || s.StartsWith("-dfmode")) { on = true; break; }
                    }
                    _active = on;
                }
                return _active.Value;
            }
        }

        /// <summary>-dfsonido: la única prueba abierta en el PC se oye (fran, 31-12-2026). En lo demás sigue siendo una prueba.</summary>
        public static bool Mudo => Active && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfsonido") < 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (!Active) return;
            Application.runInBackground = true;   // 29-12: sin esto, con varias pruebas a la vez solo avanzaba la que tenía el foco
            if (!Mudo) return;
            Apply();
            var go = new GameObject("DFTestMute");
            go.hideFlags = HideFlags.HideInHierarchy;
            DontDestroyOnLoad(go);
            go.AddComponent<DFTestMute>();
        }

        static void Apply()
        {
            AudioListener.volume = 0f;
            AudioListener.pause = true;
        }

        void Update() => Apply();
        void LateUpdate() => Apply();
    }
}
