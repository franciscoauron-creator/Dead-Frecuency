// Con un fusible al 70 % de desgaste o más, las luces de la oficina dan bajones irregulares con zumbido (pedido el
// 02-12-2026), más a menudo y más hondos cuanto más desgaste. Nunca dejan la oficina a oscuras (mínimo ×0,4).
// Solo toca las luces encendidas de la oficina al empezar la noche (las de los pasillos empiezan apagadas y no se tocan).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class FuseFlicker : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (FindAnyObjectByType<OfficeController>() == null || FindAnyObjectByType<FuseFlicker>() != null) return;
            new GameObject("FuseFlicker").AddComponent<FuseFlicker>();
        }

        /// <summary>Hay un fusible en zona roja (≥ 70 %) y las luces de la oficina están parpadeando.</summary>
        public static bool Active { get; private set; }
        /// <summary>0..1: cuánto pasa del 70 % el peor fusible (0 = 70 %, 1 = 100 %).</summary>
        public static float Severity { get; private set; }
        /// <summary>Factor de luz aplicado en este fotograma (1 = sin bajón).</summary>
        public static float Factor { get; private set; } = 1f;

        const float Radius = 5f;
        readonly List<Light> lights = new List<Light>();
        readonly List<float> baseI = new List<float>();
        readonly List<bool> selfReset = new List<bool>();   // DFFluorescent pone la intensidad cada fotograma
        OfficeController office;
        bool captured;
        float nextDip, dipEnd, dipDepth;
        AudioSource hum;

        void Capture()
        {
            captured = true;
            Vector3 eye = office.EyePosition;
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == null || !l.enabled || !l.gameObject.activeInHierarchy || l.type == LightType.Directional) continue;
                if (Vector3.Distance(l.transform.position, eye) > Radius) continue;
                if (l.GetComponentInParent<Camera>() != null) continue;
                lights.Add(l); baseI.Add(l.intensity); selfReset.Add(l.GetComponent<DFFluorescent>() != null);
            }
            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = Night.Clip("loop/buzz");
            hum.loop = true; hum.playOnAwake = false; hum.spatialBlend = 0f; hum.volume = 0f;
        }

        void LateUpdate()
        {
            if (office == null) office = Night.Office as OfficeController;
            if (office == null) return;
            if (!captured) Capture();

            PowerSystem p = Night.Power as PowerSystem;
            float worst = 0f;
            if (p != null && !p.IsOutage)
                for (int i = 0; i < 3; i++)
                {
                    Fuse f = (Fuse)i;
                    if (p.IsFuseBlown(f) || p.IsResetting(f)) continue;
                    worst = Mathf.Max(worst, p.Wear(f) / 100f);
                }
            Active = worst >= FuseArt.HotAt && !office.IsDisabled;
            Severity = Active ? Mathf.InverseLerp(FuseArt.HotAt, 1f, worst) : 0f;

            float t = Time.time, k = 1f;
            if (Active)
            {
                if (t >= nextDip)
                {
                    dipEnd = t + Random.Range(0.05f, 0.14f + 0.2f * Severity);
                    dipDepth = Random.Range(0.15f, 0.35f + 0.25f * Severity);
                    nextDip = t + Random.Range(0.3f, 1.6f) * Mathf.Lerp(2.2f, 0.6f, Severity);
                }
                if (t < dipEnd) k = 1f - dipDepth * (Mathf.PerlinNoise(t * 40f, 3.1f) > 0.35f ? 1f : 0.4f);
                k *= 1f - 0.05f * Severity * Mathf.PerlinNoise(t * 11f, 7.7f);
            }
            Factor = Mathf.Max(0.4f, k);

            for (int i = 0; i < lights.Count; i++)
            {
                Light l = lights[i];
                if (l == null) continue;
                if (selfReset[i]) { if (Factor < 1f) l.intensity *= Factor; }
                else l.intensity = baseI[i] * Factor;
            }

            if (hum != null && hum.clip != null)
            {
                float v = Active ? (0.05f + 0.12f * Severity + (t < dipEnd ? 0.18f : 0f)) : 0f;
                hum.volume = Mathf.MoveTowards(hum.volume, v, Time.deltaTime * 2f);
                if (hum.volume > 0.001f && !hum.isPlaying) hum.Play();
                else if (hum.volume <= 0.001f && hum.isPlaying) hum.Stop();
            }
        }

        void OnDestroy() { Active = false; Severity = 0f; Factor = 1f; }
    }
}
