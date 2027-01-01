// El fluorescente encendido del pasillo de azulejos (pasillo este, de la oficina al archivo), un poco más fuerte (1-1-2027, fran: «que la luz de
// este pasillo ilumine un poco más»). La luz de la estación está horneada; esto suma una en tiempo real en el mismo tubo, solo en el paseo.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    static class PasilloLuz
    {
        internal const float Candelas = 200f, Alcance = 9f;   // vistas en el juego 15, 40, 100 y 250: hasta 100 casi no se nota

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded += (s, m) => Pon(s); Pon(SceneManager.GetActiveScene()); }

        static void Pon(Scene s)
        {
            if (s.name != Flow.WalkScene) return;
            var tubo = StationFind.Find("pw_fluo2_light"); if (tubo == null || tubo.Find("PasilloLuz") != null) return;
            var go = new GameObject("PasilloLuz"); go.transform.SetParent(tubo, false); go.transform.SetPositionAndRotation(tubo.position + Vector3.down * 0.06f, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            var l = DFLight.Add(go, LightType.Spot, 1f); l.intensity = Candelas; l.spotAngle = 160f; l.innerSpotAngle = 110f; l.range = Alcance; l.color = new Color(0.85f, 0.93f, 1f); l.shadows = LightShadows.Soft;
        }
    }
}
