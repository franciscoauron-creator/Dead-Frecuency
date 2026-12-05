// Entorno de pruebas de El Oyente (04-12-2026): objetos que hacen ruido.
//  - Al pisar o rozar (latas, cubo, cristales): suenan una vez cada vez que el jugador entra en su radio y, si es una
//    lata o el cubo, se vuelcan.
//  - Con intervalo (radio vieja): suena sola cada X segundos, para atraer a El Oyente por los pasillos.
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class SotanoRuidoso : MonoBehaviour
    {
        public string what = "lata";
        public float noiseRadius = 10f;     // a cuántos metros se oye en campo abierto
        public float touchRadius = 0.55f;
        public float interval = 0f;         // > 0: suena solo cada tantos segundos
        public bool tips = true;            // se vuelca al tocarlo
        public static int Total;
        public int Count { get; private set; }

        Transform player; bool inside, tipped; float next; AudioSource src;

        void Start()
        {
            var w = FindAnyObjectByType<FirstPersonWalker>(); if (w != null) player = w.transform;
            src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 1f; src.minDistance = 1f; src.maxDistance = 18f; src.playOnAwake = false;
            next = Time.time + Mathf.Max(3f, interval);
        }

        void Update()
        {
            if (interval > 0f)
            {
                if (Time.time >= next) { next = Time.time + interval; Sound(SotanoSfx.Static, 0.8f); }
                return;
            }
            if (player == null) return;
            Vector3 d = player.position - transform.position; d.y = 0f;
            bool now = d.magnitude < touchRadius && Mathf.Abs(player.position.y - transform.position.y) < 1.2f;
            if (now && !inside)
            {
                Sound(what == "cristales" ? SotanoSfx.Glass : SotanoSfx.Stumble, tipped ? 0.5f : 1f);
                if (tips && !tipped)
                {
                    tipped = true;
                    Vector3 away = d.sqrMagnitude > 1e-4f ? -d.normalized : Vector3.forward;
                    transform.rotation = Quaternion.AngleAxis(82f, Vector3.Cross(Vector3.up, away)) * transform.rotation;
                    transform.position += away * 0.12f;
                }
            }
            inside = now;
        }

        void Sound(AudioClip c, float vol)
        {
            Count++; Total++;
            SotanoNoise.Emit(transform.position, noiseRadius * (tipped && interval <= 0f ? 0.7f : 1f), what);
            if (c != null && src != null) { src.pitch = Random.Range(0.9f, 1.15f); src.PlayOneShot(c, vol); }
        }

        /// <summary>Para la prueba: lo hace sonar como si lo pisara el jugador.</summary>
        public void DebugKick() { inside = false; Sound(SotanoSfx.Stumble, 1f); }
    }
}
