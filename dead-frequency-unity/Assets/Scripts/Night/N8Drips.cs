// Goteras del Estudio A en la noche 8 (04-12-2026): en cada vacío N8_Gotera_i del mapa cae una gota cada pocos segundos
// hasta el suelo (charco n8_charco_i) y suena un «plic» en 3D. El sonido se sintetiza aquí (no hay clip de goteo en el
// proyecto). Sin textos ni interacción: solo ambiente.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class N8Drips : MonoBehaviour
    {
        class Drip { public Transform from; public float floorY; public GameObject drop; public AudioSource src; public float next, t; public bool falling; }

        readonly List<Drip> drips = new List<Drip>();
        static AudioClip plip;
        public int Count => drips.Count;
        public int Falls { get; private set; }
        /// <summary>Punto de vista fijo (el ojo de la cabina): las gotas a menos de 1,2 m no se dibujan, porque pegadas a la
        /// cámara salen como un borrón blanco enorme. Siguen sonando.</summary>
        public Vector3? Eye;
        const float EyeClear = 1.2f;

        public static N8Drips Ensure(GameObject host)
        {
            var d = host.GetComponent<N8Drips>();
            return d != null ? d : host.AddComponent<N8Drips>();
        }

        void Start()
        {
            if (plip == null) plip = MakePlip();
            Material mat = null;
            for (int i = 0; i < 32; i++)
            {
                Transform t = StationFind.Find("N8_Gotera_" + i);
                if (t == null) { if (i > 8) break; continue; }
                float fy = t.position.y - 3f;
                if (Physics.Raycast(t.position + Vector3.down * 0.1f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) fy = hit.point.y;
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(drop.GetComponent<Collider>());
                drop.name = "N8_gota_cayendo_" + i;
                drop.transform.localScale = new Vector3(0.012f, 0.02f, 0.012f);
                var r = drop.GetComponent<Renderer>();
                if (mat == null)
                {
                    var src = StationFind.Find("n8_gota" + i);
                    var sr = src != null ? src.GetComponent<Renderer>() : null;
                    mat = sr != null ? sr.sharedMaterial : r.sharedMaterial;
                }
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                drop.SetActive(false);
                var a = new GameObject("N8_gotera_sonido_" + i).AddComponent<AudioSource>();
                a.transform.position = new Vector3(t.position.x, fy + 0.05f, t.position.z);
                a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 0.8f; a.maxDistance = 14f; a.rolloffMode = AudioRolloffMode.Linear;
                drips.Add(new Drip { from = t, floorY = fy, drop = drop, src = a, next = Time.time + Random.Range(0.5f, 4f) });
            }
            Debug.Log("[N8] goteras: " + drips.Count);
        }

        /// <summary>Oculta la gota colgada del mapa (n8_gota_i) si está pegada al ojo.</summary>
        public void HideNear(Vector3 eye)
        {
            Eye = eye;
            for (int i = 0; i < 32; i++)
            {
                Transform g = StationFind.Find("n8_gota" + i);
                if (g == null) continue;
                float d = Vector3.Distance(g.position, eye);
                if (StationFind.Flat(g.position - eye).magnitude < EyeClear) { foreach (var r in g.GetComponentsInChildren<Renderer>()) r.enabled = false; Debug.Log("[N8] gota " + i + " oculta (a " + d.ToString("0.00") + " m del ojo)"); }
            }
        }

        void Update()
        {
            if (PauseMenu.Paused) return;
            foreach (var d in drips)
            {
                if (!d.falling)
                {
                    if (Time.time < d.next) continue;
                    d.falling = true; d.t = 0f;
                    d.drop.SetActive(!(Eye.HasValue && StationFind.Flat(d.from.position - Eye.Value).magnitude < EyeClear));
                }
                d.t += Time.deltaTime;
                float y = d.from.position.y - 0.03f - 0.5f * 9.81f * d.t * d.t;
                if (y <= d.floorY)
                {
                    d.falling = false; d.drop.SetActive(false); Falls++;
                    d.src.pitch = Random.Range(0.85f, 1.2f);
                    d.src.PlayOneShot(plip, Random.Range(0.35f, 0.6f));
                    d.next = Time.time + Random.Range(1.8f, 5.5f);
                    continue;
                }
                d.drop.transform.position = new Vector3(d.from.position.x, y, d.from.position.z);
            }
        }

        /// <summary>«Plic» de gota: un seno corto que sube de tono y se apaga rápido, con un poco de ruido al principio.</summary>
        static AudioClip MakePlip()
        {
            const int rate = 44100; int n = rate / 6;
            var data = new float[n];
            var rnd = new System.Random(8);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float f = 900f + 1900f * Mathf.Clamp01(t / 0.03f);
                ph += 2 * Mathf.PI * f / rate;
                float env = Mathf.Exp(-t * 38f);
                float noise = i < rate / 200 ? (float)(rnd.NextDouble() * 2 - 1) * 0.3f : 0f;
                data[i] = (Mathf.Sin((float)ph) * 0.8f + noise) * env;
            }
            var c = AudioClip.Create("n8_plic", n, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        void OnDestroy()
        {
            foreach (var d in drips) { if (d.drop != null) Destroy(d.drop); if (d.src != null) Destroy(d.src.gameObject); }
        }
    }
}
