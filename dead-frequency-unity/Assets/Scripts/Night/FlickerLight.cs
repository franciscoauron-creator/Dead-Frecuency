// Bombilla que parpadea a veces (pedido de fran, 02-12-2026): casi siempre encendida y, cada 8-25 s al azar, una ráfaga
// de 1 a 4 apagones breves (0,05-0,3 s) con un clic eléctrico suave. Reutilizable: FlickerLight.Attach(bombilla, luz).
// En el archivo se monta en la bombilla del centro (ar_bulb_main) en todas las escenas donde está la estación: la noche 3
// (paseo y vistas fijas) y las demás noches, donde el archivo se ve por su cámara (las cámaras renderizan en vivo).
// Su luz horneada (arch_bulb) no puede apagarse en ejecución, así que se añade una luz en tiempo real en la bombilla que
// es la que parpadea junto con el brillo del cristal; lo horneado queda como luz de fondo.
// Independiente del parpadeo de los fusibles (FuseFlicker): no toca las mismas luces.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class FlickerLight : MonoBehaviour
    {
        public static readonly List<FlickerLight> All = new List<FlickerLight>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Archive();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Archive();

        static void Archive()
        {
            Transform bulb = StationFind.Find("ar_bulb_main");
            if (bulb == null || bulb.GetComponent<FlickerLight>() != null) return;
            Attach(bulb.gameObject, 0.9f);
        }

        /// <summary>Pone el parpadeo en esa bombilla con una luz puntual en tiempo real (intensidad heredada del Built-in).</summary>
        public static FlickerLight Attach(GameObject bulb, float legacyIntensity)
        {
            var go = new GameObject("bombilla_parpadeo");
            go.transform.SetParent(bulb.transform, false);
            var r = bulb.GetComponent<Renderer>();
            go.transform.position = r != null ? r.bounds.center + Vector3.down * 0.03f : bulb.transform.position;
            Light l = DFLight.Add(go, LightType.Point, legacyIntensity);
            l.color = new Color(1f, 0.72f, 0.45f);
            l.range = 5f;
            l.shadows = LightShadows.None;   // las sombras ya vienen horneadas de la bombilla original
            var f = bulb.AddComponent<FlickerLight>();
            f.lamp = l;
            f.bulb = r;
            return f;
        }

        /// <summary>Parpadeo de vez en cuando en una luz ya creada (sin bombilla visible).</summary>
        public static FlickerLight AttachLight(GameObject go, Light l)
        {
            var f = go.AddComponent<FlickerLight>();
            f.lamp = l;
            return f;
        }

        public Light lamp;
        public Renderer bulb;
        float baseI;
        Material mat;
        Color baseEm;
        bool hasEm;
        AudioSource src;
        static int tic;
        /// <summary>Los seis chasquidos del tubo, por turnos (sfx/fluorescente_tic_0..5).</summary>
        internal static AudioClip Tic() => Night.Clip("sfx/fluorescente_tic_" + tic++ % 6);

        // Ráfagas: siguiente ráfaga, apagones que quedan y cuándo cambia el estado.
        float nextBurst, switchAt;
        int blinksLeft;
        bool off;

        /// <summary>Intensidad mínima y máxima vistas desde que empezó (para las pruebas).</summary>
        public float MinSeen { get; private set; } = float.MaxValue;
        public float MaxSeen { get; private set; }
        public float BaseIntensity => baseI;
        public int Bursts { get; private set; }

        void Start()
        {
            All.Add(this);
            baseI = lamp != null ? lamp.intensity : 0f;
            if (bulb != null)
            {
                mat = bulb.material;   // copia propia: las demás bombillas comparten el material
                hasEm = mat.HasProperty("_EmissiveColor");
                if (hasEm) baseEm = mat.GetColor("_EmissiveColor");
            }
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 1f; src.minDistance = 1f; src.maxDistance = 9f; src.volume = 0.18f;
            nextBurst = Time.time + Random.Range(8f, 25f);
        }

        void OnDestroy() { All.Remove(this); if (mat != null) Destroy(mat); }

        /// <summary>Solo pruebas: empieza una ráfaga ya.</summary>
        public void DebugBurst() { nextBurst = Time.time; dyingAt = Time.time; }

        // Modo «se va a fundir» (04-12, noche 3, fran): la única luz de la sala, más fuerte, y cada pocos segundos un fallo
        // periódico: zumbido con parpadeo rápido que se va apagando, un momento a oscuras y vuelve con un fogonazo.
        bool dying; float dyingPeriod = 9f, dyingAt;
        public bool Dying => dying;
        public void MakeDying(float intensityMul, float range)
        {
            if (lamp == null) return;
            if (baseI <= 0f) baseI = lamp.intensity;
            baseI *= intensityMul; lamp.range = range;
            dying = true; dyingAt = Time.time + 3f;
        }

        float DyingK(float t)
        {
            float u = t - dyingAt;
            if (u < 0f) return 1f - 0.05f * Mathf.PerlinNoise(t * 6f, 2.1f);
            if (u < 1.4f)
            {   // zumbido: parpadeo rápido y cada vez más débil
                if (!off && Random.value < 0.25f) StationFind.PlayOneShot(src, Tic(), Random.Range(0.3f, 0.7f));
                float on = Mathf.PerlinNoise(t * 28f, 4.7f) > 0.45f ? 1f : 0.08f;
                off = on < 0.5f;
                return on * Mathf.Lerp(1f, 0.35f, u / 1.4f);
            }
            if (u < 1.4f + 0.6f) { off = true; return 0.03f; }   // a oscuras
            if (u < 1.4f + 0.6f + 0.15f) { off = false; return 1.35f; }   // fogonazo al volver
            off = false; Bursts++;
            dyingAt = t + dyingPeriod * Random.Range(0.85f, 1.15f);
            StationFind.PlayOneShot(src, Tic(), 1f);
            return 1f;
        }

        void Update()
        {
            float t = Time.time;
            if (dying)
            {
                float kd = DyingK(t);
                lamp.intensity = baseI * kd;
                MinSeen = Mathf.Min(MinSeen, lamp.intensity);
                MaxSeen = Mathf.Max(MaxSeen, lamp.intensity);
                if (hasEm) mat.SetColor("_EmissiveColor", baseEm * Mathf.Max(0.03f, kd));
                return;
            }
            if (!off && blinksLeft == 0 && t >= nextBurst)
            {
                blinksLeft = Random.Range(1, 5);
                Bursts++;
                switchAt = t;
            }
            if (blinksLeft > 0 && t >= switchAt)
            {
                off = !off;
                if (off) { switchAt = t + Random.Range(0.05f, 0.3f); StationFind.PlayOneShot(src, Tic(), Random.Range(0.5f, 1f)); }
                else
                {
                    blinksLeft--;
                    switchAt = t + Random.Range(0.04f, 0.15f);
                    if (blinksLeft == 0) nextBurst = t + Random.Range(8f, 25f);
                }
            }
            float k = off ? 0.04f : 1f - 0.04f * Mathf.PerlinNoise(t * 7f, 1.3f);
            if (lamp != null)
            {
                lamp.intensity = baseI * k;
                MinSeen = Mathf.Min(MinSeen, lamp.intensity);
                MaxSeen = Mathf.Max(MaxSeen, lamp.intensity);
            }
            if (hasEm) mat.SetColor("_EmissiveColor", baseEm * (off ? 0.03f : 1f));
        }
    }
}
