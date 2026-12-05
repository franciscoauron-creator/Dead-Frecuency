// Música de la pelea, generada al vuelo (sin archivos): 132 bpm, La menor, Am–F–C–E.
// Bajo de onda cuadrada, arpegio suave, caja de música con eco y percusión de ruido. 8 compases en bucle.
using UnityEngine;

namespace DeadFrequency
{
    public static class BattleMusic
    {
        const int Rate = 44100;
        const float Bpm = 132f;

        static float Hz(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        public static AudioClip Make()
        {
            float step = 60f / Bpm / 4f;                 // semicorchea
            int steps = 16 * 8;                          // 8 compases
            int n = Mathf.RoundToInt(steps * step * Rate);
            var data = new float[n];
            int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 52, 56, 59 } }; // Am F C E
            // Melodía de caja de música (grados sobre el acorde; -1 = silencio), dos frases.
            int[] melA = { 76, -1, 72, -1, 74, 76, -1, 79, 77, -1, 76, -1, 74, -1, 72, -1 };
            int[] melB = { 72, -1, 69, -1, 71, 72, -1, 76, 75, -1, 71, -1, 68, -1, 64, -1 };
            var rng = new System.Random(1983);

            for (int s = 0; s < steps; s++)
            {
                int bar = s / 16, inBar = s % 16;
                int[] ch = chords[bar % 4];
                int start = Mathf.RoundToInt(s * step * Rate);
                int len = Mathf.RoundToInt(step * Rate);

                // Bajo: corcheas, raíz y octava.
                if (inBar % 2 == 0) Tone(data, start, len * 2, Hz(ch[0] - 24 + (inBar % 4 == 2 ? 12 : 0)), 0.09f, 0, 6f);
                // Arpegio: cada semicorchea, notas del acorde.
                Tone(data, start, len, Hz(ch[inBar % 3] + 12), 0.035f, 1, 14f);
                // Caja de música (con eco).
                int[] mel = (bar / 2) % 2 == 0 ? melA : melB;
                int m = mel[inBar];
                if (m > 0 && bar % 2 == 0 || m > 0 && inBar < 8)
                {
                    Tone(data, start, len * 6, Hz(m), 0.075f, 2, 4f);
                    Tone(data, start + Mathf.RoundToInt(step * 3 * Rate), len * 6, Hz(m), 0.03f, 2, 4f);
                }
                // Bombo en los tiempos, charles en los contratiempos, golpe en 2 y 4.
                if (inBar % 4 == 0) Kick(data, start);
                if (inBar % 4 == 2) Noise(data, start, len / 2, 0.025f, rng);
                if (inBar == 4 || inBar == 12) Noise(data, start, len * 2, 0.05f, rng);
            }
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(data[i], -1f, 1f);
            var clip = AudioClip.Create("pelea_ultima_emision", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>wave 0 cuadrada · 1 triangular · 2 seno con armónico (caja de música). decay: caída exponencial por segundo.</summary>
        static void Tone(float[] d, int start, int len, float hz, float amp, int wave, float decay)
        {
            for (int i = 0; i < len && start + i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float ph = (t * hz) % 1f;
                float v = wave == 0 ? (ph < 0.5f ? 1f : -1f) * 0.6f
                        : wave == 1 ? 1f - 4f * Mathf.Abs(ph - 0.5f)
                        : Mathf.Sin(ph * Mathf.PI * 2f) + 0.3f * Mathf.Sin(ph * Mathf.PI * 6f);
                float env = Mathf.Exp(-t * decay) * Mathf.Clamp01(i / 60f);
                d[start + i] += v * amp * env;
            }
        }

        static void Kick(float[] d, int start)
        {
            int len = Rate / 6;
            for (int i = 0; i < len && start + i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 110f * Mathf.Exp(-t * 18f) + 40f;
                d[start + i] += Mathf.Sin(2f * Mathf.PI * f * t) * 0.22f * Mathf.Exp(-t * 14f);
            }
        }

        static void Noise(float[] d, int start, int len, float amp, System.Random rng)
        {
            for (int i = 0; i < len && start + i < d.Length; i++)
                d[start + i] += ((float)rng.NextDouble() * 2f - 1f) * amp * Mathf.Exp(-i / (float)Rate * 40f);
        }
    }
}
