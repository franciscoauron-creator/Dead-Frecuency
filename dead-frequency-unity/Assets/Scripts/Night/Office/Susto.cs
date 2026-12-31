// Golpe sonoro de los sustos (31-12-2026, fran: «que suenen mucho más fuerte»): suena a tope en su propia fuente y, mientras
// dura el golpe, todo lo demás se calla para que nada le quite sitio. Respeta el volumen general y la pausa.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class Susto : MonoBehaviour
    {
        /// <summary>Segundos que se calla el resto (lo fuerte del golpe; la cola ya suena con el juego de vuelta).</summary>
        const float Silencio = 1.8f;
        /// <summary>Los usos que no son un susto (Kila chilla o te descubre) bajan esto para sonar como antes de subir el archivo.</summary>
        public const float Bajo = 0.37f;

        readonly List<AudioSource> callados = new List<AudioSource>();
        float t;

        public static void Sonar(AudioClip clip, float vol = 1f)
        {
            if (clip == null) return;
            var go = new GameObject("Susto");
            var yo = go.AddComponent<Susto>();
            foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (!s.mute) { s.mute = true; yo.callados.Add(s); }
            AudioSource src = StationFind.MakeSource(go, 0f, false);
            src.priority = 0;
            src.PlayOneShot(clip, vol);
            Destroy(go, clip.length + 0.2f);
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= Silencio) Devolver();
        }

        void OnDestroy() { Devolver(); }

        void Devolver()
        {
            foreach (AudioSource s in callados) if (s != null) s.mute = false;
            callados.Clear();
        }
    }
}
