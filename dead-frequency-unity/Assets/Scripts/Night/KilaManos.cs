// Kila en la noche 8 (1-1-2027, fran: «Sale del techo y se agarra del tejado con las manos. Mira alrededor con la cabeza»; «el modelo se
// deforma mucho»; «que mejor se agarre por fuera, como si saliera del suelo pero del techo»).
// Es un muñeco de piezas: tronco, cabeza, y brazo y antebrazo de cada lado. Cada pieza gira entera; ninguna se estira (herramientas/kila_noche8.py,
// donde está medido el mismo movimiento fotograma a fotograma). Sustituye a la postura de KilaAnim mientras cuelga.
//  · Baja de golpe con los brazos recogidos, los abre, planta una palma en la cara de fuera del techo, luego la otra, y se iza un poco.
//  · Las palmas se quedan clavadas en su sitio aunque el cuerpo gire. Para meterse hace lo mismo al revés.
//  · La forma «suelto» del modelo solo está puesta con los brazos abiertos; recogida es idéntica a la Kila de siempre.
// Medidas en su espacio: x a su izquierda (+) o derecha, y hacia la cabeza, z hacia delante. «Alto» es a qué altura del cuerpo queda el techo.
using UnityEngine;

namespace DeadFrequency
{
    [DefaultExecutionOrder(32000)]
    class KilaManos : MonoBehaviour
    {
        class Brazo { public Transform a, b, m; public Quaternion ra, rb, rm; public float s, pone; public Vector3 S, E, H, palma; public bool toca; }
        Brazo[] br; Transform model, head; Vector3 mp, ms; Quaternion mr; Transform[] quietos; Quaternion[] rq; Quaternion rh; SkinnedMeshRenderer[] pieles; int[] suelto;
        /// <summary>Giro y cabeceo de la cabeza entera, en grados, sobre la garganta del cuello (que está inclinada).</summary>
        public Vector2 Cabeza;
        public System.Action<int> Golpe;
        /// <summary>Se lanza: las garras por delante.</summary>
        public bool Presa; float presaT;
        float t = -1f, tm = -1f, techo; internal bool Abierta { get; private set; }
        internal const float Radio = 0.49f, Escondida0 = 1.9f, Mete = 0.84f; static readonly Vector3 Garganta = new Vector3(0f, 1f, 0.38f).normalized;
        internal Vector3 Mano(int i) => br[i].m.position; internal Vector3 Palma(int i) => br[i].palma; internal Vector3 Hombro(int i) => br[i].a.position;
        public bool Agarrada => tm < 0f && t > br[1].pone + 0.16f && t > br[0].pone + 0.16f;

        public static KilaManos On(GameObject soporte) { var k = soporte.GetComponent<KilaManos>(); if (k == null) { k = soporte.AddComponent<KilaManos>(); k.Init(); } return k; }
        void Init()
        {
            Transform F(string n) => StationFind.FindDeep(transform, n); model = transform.GetChild(0); mp = model.localPosition; mr = model.localRotation; ms = model.localScale;
            quietos = new[] { F("root"), F("spine"), F("thigh.L"), F("thigh.R"), F("foot.L"), F("foot.R") }; rq = System.Array.ConvertAll(quietos, q => q.localRotation); head = F("head"); rh = head.localRotation; br = new Brazo[2];
            Vector3 L(Transform q) => transform.InverseTransformPoint(q.position);
            for (int i = 0; i < 2; i++) { string l = i == 0 ? ".L" : ".R"; var q = br[i] = new Brazo { a = F("brazo" + l), b = F("codo" + l), m = F("mano" + l) }; q.ra = q.a.localRotation; q.rb = q.b.localRotation; q.rm = q.m.localRotation; q.S = L(q.a); q.E = L(q.b); q.H = L(q.m); q.s = Mathf.Sign(q.S.x); }
            pieles = GetComponentsInChildren<SkinnedMeshRenderer>(true); suelto = System.Array.ConvertAll(pieles, p => { for (int i = 0; i < p.sharedMesh.blendShapeCount; i++) if (p.sharedMesh.GetBlendShapeName(i).EndsWith("suelto")) return i; return -1; });
            foreach (var p in pieles) { p.updateWhenOffscreen = true; p.quality = SkinQuality.Bone1; }
        }

        static float Sua(float a) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a));
        /// <summary>A qué altura de su cuerpo queda el techo, según por dónde va. Su origen (los pies) está justo eso por encima del techo.</summary>
        public float Alto
        {
            get
            {
                if (t < 0f) return Escondida0; float c = 1f - Mathf.Clamp01(t / 0.26f), h = 0.5f + 1.4f * c * c + 0.105f * Sua((t - 0.38f) / 0.2f) + 0.03f * Sua((t - Mathf.Max(br[0].pone, br[1].pone)) / 0.25f);
                if (tm >= 0f) { h = Mathf.Lerp(h, 0.5f, Sua((tm - 0.08f) / 0.26f)); float u = Mathf.Clamp01((tm - 0.52f) / 0.3f); h += 1.4f * u * u; }
                return h;
            }
        }
        /// <summary>Empieza a salir. cara: hacia dónde mira el cuerpo; estorba: lo que cuelga junto al borde (x, z desde el centro).</summary>
        public void Sal(Vector3 centro, Quaternion cara, Vector2[] estorba)
        {
            t = 0f; tm = -1f; Presa = false; presaT = 0f; techo = centro.y; int k = Random.value < 0.5f ? 0 : 1; br[k].pone = Random.Range(0.5f, 0.62f); br[1 - k].pone = br[k].pone + Random.Range(0.3f, 0.62f);
            foreach (var q in br)
            {
                q.toca = false; float mejor = -1e9f;
                for (int i = -5; i <= 5; i++)
                {
                    float a = i * 4f; Vector3 p = Quaternion.Euler(0f, a, 0f) * (cara * new Vector3(0.6f * q.s, 0f, 0.06f)); float libre = 9f; foreach (var e in estorba) libre = Mathf.Min(libre, Vector2.Distance(new Vector2(p.x, p.z), e));
                    /* que llegue de sobra aunque el cuerpo gire: los brazos son cortos */ Vector3 ho = cara * new Vector3(q.S.x, 0f, q.S.z), w = p - ho; float lejos = Mathf.Sqrt(w.x * w.x + w.z * w.z + 0.165f * 0.165f); float nota = Mathf.Min(libre, 0.13f) * 10f - Mathf.Abs(i) * 0.02f - Mathf.Max(0f, lejos - 0.405f) * 20f; if (lejos > 0.4f) p = ho + w * (Mathf.Sqrt(0.4f * 0.4f - 0.165f * 0.165f) / Mathf.Sqrt(w.x * w.x + w.z * w.z)); if (nota > mejor) { mejor = nota; q.palma = centro + p; }
                }
            }
        }
        public void Vuelve() { if (t >= 0f && tm < 0f) tm = 0f; }
        public void Escondete() { t = tm = -1f; Presa = false; Cabeza = Vector2.zero; Pinta(false); }
        public void Pasa(float dt) { if (t >= 0f) t += dt; if (tm >= 0f) tm += dt; if (Presa) presaT = Mathf.MoveTowards(presaT, 1f, dt / 0.16f); }
        void Pinta(bool on) { Abierta = on; if (pieles != null) for (int i = 0; i < pieles.Length; i++) if (suelto[i] >= 0) pieles[i].SetBlendShapeWeight(suelto[i], on ? 100f : 0f); }

        void LateUpdate()
        {
            if (br == null) return; model.localPosition = mp; model.localRotation = mr; model.localScale = ms; for (int i = 0; i < quietos.Length; i++) quietos[i].localRotation = rq[i];
            head.localRotation = rh; Marcha.Turn(head, Cabeza.x, transform.right); Marcha.Turn(head, Cabeza.y, transform.TransformDirection(Garganta));
            float abre = t < 0f ? 0f : Sua((t - 0.24f) / 0.22f) * (tm < 0f ? 1f : 1f - Sua((tm - 0.3f) / 0.22f)); if (abre > 0f != Abierta) Pinta(abre > 0f);
            for (int i = 0; i < 2; i++)
            {
                var q = br[i]; q.a.localRotation = q.ra; q.b.localRotation = q.rb; q.m.localRotation = q.rm; if (abre <= 0f) continue;
                float planta = Sua((t - q.pone) / 0.13f) * (tm < 0f ? 1f : 1f - Sua((tm - (q.pone > br[1 - i].pone ? 0f : 0.1f)) / 0.16f)); if (planta >= 1f && !q.toca) { q.toca = true; Golpe?.Invoke(i); }
                Vector3 aire = new Vector3(0.56f * q.s, Alto + 0.24f, 0.16f), H = Vector3.Lerp(q.H, aire, abre);
                if (Presa) { H = Vector3.Lerp(H, Vector3.Lerp(transform.InverseTransformPoint(q.palma + Vector3.down * 0.082f), new Vector3(0.36f * q.s, 1f, 0.36f), presaT), 1f); }
                else H = Vector3.Lerp(H, transform.InverseTransformPoint(new Vector3(q.palma.x, techo - 0.082f, q.palma.z)), planta);
                Vector3 polo = Vector3.Lerp((q.E - q.S).normalized, new Vector3(0.45f * q.s, 1f, -0.15f).normalized, abre);
                // dos piezas: del hombro al codo y del codo a la mano
                float l1 = Vector3.Distance(q.S, q.E), l2 = Vector3.Distance(q.E, q.H); Vector3 v = H - q.S; float D = Mathf.Min(v.magnitude, (l1 + l2) * 0.995f); v.Normalize(); polo = Vector3.ProjectOnPlane(polo, v).normalized;
                float a = (l1 * l1 - l2 * l2 + D * D) / (2f * D); Vector3 E = q.S + v * a + polo * Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a)); H = q.S + v * D;
                Vector3 W(Vector3 d) => transform.TransformDirection(d);
                q.a.rotation = Quaternion.FromToRotation(W(q.E - q.S), W(E - q.S)) * q.a.rotation; q.b.rotation = Quaternion.FromToRotation(q.m.position - q.b.position, W(H - E)) * q.b.rotation;
            }
        }
    }
}
