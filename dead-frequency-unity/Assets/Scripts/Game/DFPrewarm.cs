// Calentado de escena (05-12-2026, fran: «que siempre como mínimo esté en 40 fps»).
// Los tirones sueltos de 30-70 ms salen la PRIMERA vez que se ve algo (un material, una luz, una cámara): el driver
// prepara sus sombreadores en ese momento. Al cargar cada escena, mientras la tapa la pantalla de carga (o en los
// 2 primeros segundos que el medidor no cuenta), se renderiza la vista del jugador en 8 direcciones y cada cámara
// de vigilancia una vez, para que eso pase antes de jugar.
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class DFPrewarm : MonoBehaviour
    {
        public static int Renders { get; private set; }
        const bool Enabled = false;
        static DFPrewarm inst;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            // APAGADO (05-12-2026): en las pruebas el calentado daba él mismo un tirón de ~290 ms a los 2,7 s de cada noche
            // y no quitaba los tirones pequeños (antes: mínimo 38 ms; con él: 283-322 ms). Se deja el código por si sirve.
            if (Enabled == false) return;
            if (inst != null) return;
            var go = new GameObject("DFPrewarm"); DontDestroyOnLoad(go);
            inst = go.AddComponent<DFPrewarm>();
            SceneManager.sceneLoaded += (s, m) => { if (inst != null) inst.StartCoroutine(inst.Warm()); };
            inst.StartCoroutine(inst.Warm());
        }

        IEnumerator Warm()
        {
            // que arranquen los Start de la escena (cámaras de vigilancia, jugador)
            yield return null; yield return null; yield return null;
            // (la vista del jugador no se calienta con cam.Render: con DLSS da errores «data pool exhausted»)
            yield return null;
            DFFpsLog.SkipFrames(10);
            var cctv = FindAnyObjectByType<CctvController>();
            if (cctv != null) Renders += cctv.PrewarmAll();
        }
    }
}
