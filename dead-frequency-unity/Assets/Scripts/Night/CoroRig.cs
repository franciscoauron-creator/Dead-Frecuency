using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    /// <summary>
    /// Huesos de muelle de la ropa del Coro v2 (capa, roquete, bajos, estolas, velos y rosario). Misma lógica que la demo
    /// de Blender (coro_v2.py --demo): la punta de cada hueso es una partícula con inercia que persigue la punta de
    /// reposo, con largo fijo, un ángulo máximo y una colisión simple contra el eje del cuerpo (la ropa solo se abre
    /// hacia fuera; estolas y roquete del frente tampoco se despegan hacia delante).
    /// Se simula a 60 Hz fijos con los coeficientes de Blender (24 fps) convertidos.
    /// </summary>
    public class CoroSpringBones : MonoBehaviour
    {
        class Spring
        {
            public Transform bone, tip;
            public Quaternion restLocal;
            public Vector3 restTip;            // punta en espacio local del hueso
            public float k, r, maxDeg, len;
            public bool hasAxis, chestAxis, clampOut;
            public Vector3 p, prev;
        }

        const float SimHz = 60f, BlenderHz = 24f;
        readonly List<Spring> springs = new List<Spring>();
        Transform chest, spine;
        float acc;
        bool fresh = true;

        // nombre (prefijo) → rigidez, amortiguación, ángulo máx. (valores por fotograma a 24 fps, como en Blender)
        static bool Params(string n, out float stiff, out float damp, out float maxDeg)
        {
            stiff = damp = maxDeg = 0f;
            if (n == "surp5" || n == "surp6") { stiff = 0.3f; damp = 0.2f; maxDeg = 4f; return true; }
            if (n.StartsWith("cape")) { stiff = 0.2f; damp = 0.2f; maxDeg = 10f; return true; }
            if (n.StartsWith("surp")) { stiff = 0.14f; damp = 0.15f; maxDeg = 12f; return true; }
            if (n.StartsWith("hem")) { stiff = 0.1f; damp = 0.12f; maxDeg = 14f; return true; }
            if (n.StartsWith("stole")) { stiff = 0.25f; damp = 0.2f; maxDeg = 6f; return true; }
            if (n.StartsWith("veil")) { stiff = 0.08f; damp = 0.1f; maxDeg = 30f; return true; }
            if (n.StartsWith("ros_")) { stiff = 0.06f; damp = 0.08f; maxDeg = 40f; return true; }
            return false;
        }

        void Awake()
        {
            chest = StationFind.FindDeep(transform, "chest");
            spine = StationFind.FindDeep(transform, "spine");
            float step = BlenderHz / SimHz;
            // Recorrido en preorden: los padres de una cadena (estola, rosario) se procesan antes que sus hijos.
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("_end") || !Params(t.name, out float stiff, out float damp, out float maxDeg)) continue;
                Transform tip = null;
                foreach (Transform c in t) if (c.name == t.name + "_end") tip = c;
                if (tip == null && t.childCount > 0) tip = t.GetChild(0);
                if (tip == null) continue;
                string n = t.name;
                springs.Add(new Spring
                {
                    bone = t, tip = tip, restLocal = t.localRotation, restTip = tip.localPosition,
                    k = stiff * step * step,                       // misma frecuencia del muelle a otro paso de tiempo
                    r = Mathf.Pow(1f - damp, step),                // misma pérdida de velocidad por segundo
                    maxDeg = maxDeg,
                    hasAxis = !n.StartsWith("veil") && !n.StartsWith("ros_"),
                    chestAxis = n.StartsWith("cape") || n.StartsWith("surp") || n.StartsWith("stole"),
                    clampOut = n.StartsWith("stole") || n == "surp5" || n == "surp6",
                });
            }
            Debug.Log("[Coro] huesos de muelle: " + springs.Count);
        }

        /// <summary>Vuelve a reposo (tras teletransportar u ocultar el modelo) para que no dé un latigazo.</summary>
        public void ResetSim() { fresh = true; }

        void LateUpdate()
        {
            if (springs.Count == 0) return;
            acc = Mathf.Min(acc + Time.deltaTime, 4f / SimHz);
            if (fresh) acc = 1f / SimHz;
            while (acc >= 1f / SimHz - 1e-5f)
            {
                acc -= 1f / SimHz;
                Step();
            }
        }

        void Step()
        {
            float g = 0.0004f * (BlenderHz / SimHz) * (BlenderHz / SimHz) * transform.lossyScale.y;
            Vector3 up = (chest != null && spine != null) ? (chest.position - spine.position).normalized : transform.up;
            foreach (var s in springs) s.bone.localRotation = s.restLocal;
            foreach (var s in springs)
            {
                Vector3 head = s.bone.position;
                Vector3 tail = s.bone.TransformPoint(s.restTip);
                Vector3 rest = tail - head;
                float L = rest.magnitude;
                if (L < 1e-5f) continue;
                if (fresh) { s.p = s.prev = tail; continue; }
                Vector3 vel = (s.p - s.prev) * s.r;
                s.prev = s.p;
                Vector3 p = s.p + vel + (tail - s.p) * s.k + Vector3.down * g;
                Vector3 d = p - head;
                float ang = Vector3.Angle(rest, d);
                if (ang > s.maxDeg) d = Vector3.Slerp(rest.normalized, d.normalized, s.maxDeg / ang);
                p = head + d.normalized * L;
                if (s.hasAxis)
                {
                    Transform ax = s.chestAxis ? chest : spine;
                    if (ax != null)
                    {
                        Vector3 o = ax.position;
                        Vector3 rp = Vector3.ProjectOnPlane(p - o, up), rt = Vector3.ProjectOnPlane(tail - o, up);
                        float min = rt.magnitude * 0.99f, max = rt.magnitude + 0.008f * transform.lossyScale.y;
                        if (rp.magnitude < min) p += rp.normalized * (min - rp.magnitude);
                        else if (s.clampOut && rp.magnitude > max) p -= rp.normalized * (rp.magnitude - max);
                        p = head + (p - head).normalized * L;
                    }
                }
                s.p = p;
                s.bone.rotation = Quaternion.FromToRotation(rest, p - head) * s.bone.rotation;
            }
            fresh = false;
        }

        /// <summary>Prepara una instancia del Coro v2 (en cualquier noche): materiales HDRP y muelles de la ropa.</summary>
        public static CoroSpringBones Setup(GameObject model)
        {
            Material lit = null;
            if (StationFind.Root != null)
                foreach (var sr in StationFind.Root.GetComponentsInChildren<Renderer>(true))
                    if (sr.sharedMaterial != null && sr.sharedMaterial.shader.name == "HDRP/Lit") { lit = sr.sharedMaterial; break; }
            ApplyMaterials(model, lit);
            var sb = model.GetComponent<CoroSpringBones>();
            return sb != null ? sb : model.AddComponent<CoroSpringBones>();
        }

        /// <summary>Materiales HDRP del Coro v2: copia de un material Lit de la estación con el color y el acabado de cada
        /// pieza (los que trae el FBX salen blancos en HDRP). Colores en lineal, como en Blender.</summary>
        public static void ApplyMaterials(GameObject go, Material litBase)
        {
            if (litBase == null) return;
            var look = new Dictionary<string, (Color c, float metal, float smooth, float emit)>
            {
                { "coro_sotana", (new Color(0.012f, 0.010f, 0.016f), 0f, 0.2f, 0f) },
                { "coro_roquete", (new Color(0.40f, 0.37f, 0.31f), 0f, 0.15f, 0f) },
                { "coro_encaje", (new Color(0.52f, 0.49f, 0.42f), 0f, 0.1f, 0f) },
                { "coro_carmesi", (new Color(0.075f, 0.004f, 0.01f), 0f, 0.35f, 0f) },
                { "coro_oro", (new Color(0.62f, 0.43f, 0.14f), 1f, 0.7f, 0f) },
                { "coro_oro_viejo", (new Color(0.34f, 0.23f, 0.08f), 1f, 0.55f, 0f) },
                { "coro_hierro", (new Color(0.07f, 0.065f, 0.06f), 1f, 0.55f, 0f) },
                { "coro_porcelana", (new Color(0.93f, 0.91f, 0.87f), 0f, 0.9f, 0f) },
                { "coro_vacio", (new Color(0.003f, 0.002f, 0.002f), 0f, 0.05f, 0f) },
                { "coro_tinta", (new Color(0.005f, 0.004f, 0.004f), 0f, 0.95f, 0f) },
                { "coro_velo", (new Color(0.004f, 0.0035f, 0.005f), 0f, 0.3f, 0f) },
                { "coro_cera", (new Color(0.72f, 0.64f, 0.48f), 0f, 0.5f, 0f) },
                { "coro_llama", (new Color(1f, 0.6f, 0.2f), 0f, 0.5f, 30f) },
                { "coro_libro", (new Color(0.11f, 0.012f, 0.018f), 0f, 0.45f, 0f) },
                { "coro_cuenta", (new Color(0.02f, 0.015f, 0.015f), 0f, 0.8f, 0f) },
            };
            var made = new Dictionary<string, Material>();
            foreach (var rr in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rr.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string key = mats[i].name.Replace(" (Instance)", "");
                    if (!look.TryGetValue(key, out var lk)) continue;
                    if (!made.TryGetValue(key, out var m))
                    {
                        m = new Material(litBase) { name = key + "_df" };
                        foreach (var tex in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap", "_EmissiveColorMap", "_DetailMap" })
                            if (m.HasProperty(tex)) m.SetTexture(tex, null);
                        m.SetColor("_BaseColor", lk.c.gamma);
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", lk.metal);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", lk.smooth);
                        if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", lk.emit > 0f ? lk.c * lk.emit : Color.black);
                        made[key] = m;
                    }
                    mats[i] = m;
                }
                rr.sharedMaterials = mats;
                if (rr is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;   // los huesos mueven la malla fuera de su caja
            }
        }
    }
}
