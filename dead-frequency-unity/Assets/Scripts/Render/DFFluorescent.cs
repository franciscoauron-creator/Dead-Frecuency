// Parpadeo de fluorescente viejo: zumbido continuo (variación leve) y, de vez en cuando, un par de cortes rápidos.
// Lo añade DeadFrequencyLook a las luces de tiempo real cuyo nombre indica tubo fluorescente.
using UnityEngine;

namespace DeadFrequency
{
    [RequireComponent(typeof(Light))]
    public class DFFluorescent : MonoBehaviour
    {
        [Range(0f, 0.5f)] public float hum = 0.06f;
        [Tooltip("Cortes por minuto (media).")] public float dropsPerMinute = 4f;
        Light l;
        float baseI, nextDrop, dropEnd, seed;

        void Start()
        {
            l = GetComponent<Light>();
            baseI = l.intensity;
            seed = Random.value * 100f;
            nextDrop = Time.time + Random.Range(2f, 60f / Mathf.Max(0.1f, dropsPerMinute));
        }

        void Update()
        {
            if (l == null || !l.enabled) return;
            float t = Time.time;
            float k = 1f - hum * Mathf.PerlinNoise(seed, t * 9f);
            if (t >= nextDrop)
            {
                dropEnd = t + Random.Range(0.08f, 0.35f);
                nextDrop = t + Random.Range(4f, 120f / Mathf.Max(0.1f, dropsPerMinute));
            }
            if (t < dropEnd) k *= Mathf.PerlinNoise(seed + 7f, t * 45f) > 0.45f ? 0.15f : 0.85f;
            l.intensity = baseI * k;
        }
    }
}
