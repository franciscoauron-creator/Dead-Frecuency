// Sótano: sonidos sintetizados al arrancar (propios, sin archivos de terceros).
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public static class SotanoSfx
    {
        const int SR = 44100;
        static AudioClip _step, _stumble, _static, _scream, _glass, _drip;
        static System.Random rng = new System.Random(1030);

        public static AudioClip Step => _step ??= Make("oyente_paso", 0.28f, (t, i) =>
            Noise() * Mathf.Exp(-t * 38f) * 0.5f + Mathf.Sin(2 * Mathf.PI * 62f * t) * Mathf.Exp(-t * 14f) * 0.9f
            + (t > 0.03f && t < 0.05f ? Noise() * 0.35f : 0f));   // golpe sordo + chasquido de hueso

        public static AudioClip Stumble => _stumble ??= Make("oyente_tropiezo", 0.9f, (t, i) =>
            Noise() * Mathf.Exp(-t * 4f) * 0.35f * (0.6f + 0.4f * Mathf.Sin(t * 90f))
            + Mathf.Sin(2 * Mathf.PI * 48f * t) * Mathf.Exp(-t * 6f) * 0.8f
            + (t > 0.18f && t < 0.2f || t > 0.33f && t < 0.345f ? Noise() * 0.6f : 0f));

        public static AudioClip Static => _static ??= Make("oyente_estatica", 4f, (t, i) =>
        {
            float n = Noise() * 0.25f;
            float sweep = Mathf.Sin(2 * Mathf.PI * (600f + 400f * Mathf.Sin(t * 0.9f)) * t) * 0.06f * Mathf.Max(0f, Mathf.Sin(t * 2.1f));
            float hum = Mathf.Sin(2 * Mathf.PI * 50f * t) * 0.08f;
            float edge = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((4f - t) / 0.05f);
            return (n * (0.6f + 0.4f * Mathf.PerlinNoise(t * 6f, 0f)) + sweep + hum) * edge;
        });

        public static AudioClip Scream => _scream ??= Make("oyente_grito", 1.6f, (t, i) =>
        {
            float f = 180f + 900f * t;
            float s = Mathf.Sign(Mathf.Sin(2 * Mathf.PI * f * t)) * 0.3f + Noise() * 0.5f;
            return Mathf.Clamp(s * 1.6f, -0.9f, 0.9f) * Mathf.Clamp01(t / 0.02f) * Mathf.Clamp01((1.6f - t) / 0.4f);
        });

        public static AudioClip Glass => _glass ??= Make("cristales", 0.35f, (t, i) =>
            Noise() * Mathf.Exp(-t * 18f) * (Mathf.Sin(2 * Mathf.PI * 3200f * t) > 0.3f ? 0.9f : 0.4f));

        public static AudioClip Drip => _drip ??= Make("gota", 0.25f, (t, i) =>
            Mathf.Sin(2 * Mathf.PI * (1400f - 2600f * t) * t) * Mathf.Exp(-t * 30f) * 0.5f);

        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        static AudioClip Make(string name, float len, System.Func<float, int, float> f)
        {
            int n = Mathf.CeilToInt(len * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = f(i / (float)SR, i);
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
