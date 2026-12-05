// Sótano: bombillas que parpadean (y su esfera emisiva con ellas).
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class SotanoFlicker : MonoBehaviour
    {
        public float amount = 0.3f;
        public Renderer bulb;
        Light l; float baseI; float seed; float off;

        void Start()
        {
            l = GetComponent<Light>();
            if (l != null) baseI = l.intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (l == null) return;
            float t = Time.time + seed;
            float n = Mathf.PerlinNoise(t * 9f, seed);
            float k = 1f - amount * n;
            // de vez en cuando se apaga un instante
            if (off > 0f) { off -= Time.deltaTime; k = 0.03f; }
            else if (amount > 0.3f && Random.value < Time.deltaTime * amount * 0.6f) off = Random.Range(0.05f, 0.35f);
            l.intensity = baseI * k;
            if (bulb != null) bulb.enabled = k > 0.2f;
        }
    }
}
