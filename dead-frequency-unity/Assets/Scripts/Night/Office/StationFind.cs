// Utilidades compartidas del módulo Office: buscar nodos del FBX "Estacion" por nombre, elegir ejes y audio.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public static class StationFind
    {
        static Transform root;

        /// <summary>Un material HDRP/Lit opaco y corriente de la estación, para copiarlo. Las paredes y suelos llevan desde el
        /// 29-12 el shader con desgaste: sin este filtro la copia podía salir de un cristal o de un recorte.</summary>
        public static Material LitBase()
        {
            if (Root == null) return null;
            foreach (var r in Root.GetComponentsInChildren<Renderer>(true))
            {
                var m = r.sharedMaterial;
                if (m != null && m.shader.name == "HDRP/Lit" && m.GetFloat("_SurfaceType") < 0.5f && m.GetFloat("_AlphaCutoffEnable") < 0.5f
                    && !m.IsKeywordEnabled("_EMISSIVE_COLOR_MAP") && m.GetTexture("_BaseColorMap") != null) return m;
            }
            return null;
        }

        /// <summary>Raíz de la estación (GameObject "Estacion"). Se puede asignar a mano; si no, se busca en la escena.</summary>
        public static Transform Root
        {
            get
            {
                if (root == null)
                {
                    Scene scene = SceneManager.GetActiveScene();
                    if (scene.IsValid())
                    {
                        foreach (GameObject go in scene.GetRootGameObjects())
                        {
                            Transform t = FindDeep(go.transform, "Estacion");
                            if (t == null) t = FindDeep(go.transform, "Estacion(Clone)");
                            if (t != null) { root = t; break; }
                        }
                    }
                }
                return root;
            }
            set { root = value; }
        }

        /// <summary>Busca un nodo por nombre exacto dentro de la estación (o en toda la escena si no está).</summary>
        public static Transform Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Transform r = Root;
            if (r != null)
            {
                Transform f = FindDeep(r, name);
                if (f != null) return f;
            }
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid()) return null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                Transform f = FindDeep(go.transform, name);
                if (f != null) return f;
            }
            return null;
        }

        /// <summary>Búsqueda en anchura: primero nombre exacto; después sin mayúsculas o con sufijo ".001" de Blender.</summary>
        public static Transform FindDeep(Transform start, string name)
        {
            if (start == null) return null;
            var queue = new Queue<Transform>();
            queue.Enqueue(start);
            Transform loose = null;
            string dotted = name + ".";
            while (queue.Count > 0)
            {
                Transform t = queue.Dequeue();
                string n = t.name;
                if (n == name) return t;
                if (loose == null && (string.Equals(n, name, System.StringComparison.OrdinalIgnoreCase) || n.StartsWith(dotted)))
                    loose = t;
                for (int i = 0; i < t.childCount; i++) queue.Enqueue(t.GetChild(i));
            }
            return loose;
        }

        /// <summary>Todos los nodos cuyo nombre empieza por el prefijo.</summary>
        public static List<Transform> FindPrefix(string prefix)
        {
            var result = new List<Transform>();
            var starts = new List<Transform>();
            if (Root != null) starts.Add(Root);
            else
            {
                Scene scene = SceneManager.GetActiveScene();
                if (scene.IsValid())
                    foreach (GameObject go in scene.GetRootGameObjects()) starts.Add(go.transform);
            }
            var queue = new Queue<Transform>();
            foreach (Transform s in starts) queue.Enqueue(s);
            while (queue.Count > 0)
            {
                Transform t = queue.Dequeue();
                if (t.name.StartsWith(prefix)) result.Add(t);
                for (int i = 0; i < t.childCount; i++) queue.Enqueue(t.GetChild(i));
            }
            return result;
        }

        /// <summary>
        /// El FBX puede dejar la "mirada" de una cámara de Blender en cualquiera de sus ejes locales (±Z, ±Y...).
        /// Devuelve el eje (en mundo) que mejor apunta hacia 'towards'.
        /// </summary>
        public static Vector3 BestAxis(Transform t, Vector3 towards, bool allAxes)
        {
            Vector3[] c = allAxes
                ? new[] { t.forward, -t.forward, t.up, -t.up, t.right, -t.right }
                : new[] { t.forward, -t.forward };
            Vector3 dir = towards.sqrMagnitude > 1e-8f ? towards.normalized : Vector3.forward;
            Vector3 best = c[0];
            float bestDot = float.NegativeInfinity;
            for (int i = 0; i < c.Length; i++)
            {
                float d = Vector3.Dot(c[i], dir);
                if (d > bestDot) { bestDot = d; best = c[i]; }
            }
            return best;
        }

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        /// <summary>Clip aleatorio "prefijo_N" (N en 0..count-1). Null si no existe.</summary>
        public static AudioClip RandomClip(string prefix, int count)
        {
            AudioClip c = Night.Clip(prefix + "_" + Random.Range(0, count));
            if (c == null) c = Night.Clip(prefix + "_0");
            return c;
        }

        public static AudioSource MakeSource(GameObject host, float pan, bool loop)
        {
            AudioSource s = host.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.panStereo = pan;
            return s;
        }

        public static void PlayOneShot(AudioSource src, AudioClip clip, float volume = 1f)
        {
            if (src != null && clip != null) src.PlayOneShot(clip, volume);
        }

        static Font font;
        public static Font UIFont
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }
    }
}
