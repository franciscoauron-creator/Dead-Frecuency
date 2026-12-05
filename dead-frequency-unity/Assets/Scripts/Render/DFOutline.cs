// Contorno de lo que se puede clicar (pedido el 02-12-2026): fino y tenue siempre (se intuye en la oscuridad) y más
// grueso y brillante con el ratón encima. Color hueso/ámbar apagado.
// Cada pieza lleva dos hijos con su misma malla: una máscara (marca la pieza en el stencil) y la carcasa hinchada que pinta
// solo lo que sobresale (shaders en Resources/Render/DFOutline*.shader). Las piezas planas (notas, calendario) se hinchan
// solo en su plano. Quien registra las piezas decide cuándo se ven (Handle.Set) y debe esconderlas en sustos y con el monitor subido.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadFrequency
{
    public static class DFOutline
    {
        static readonly Color Idle = new Color(0.86f, 0.72f, 0.50f, 0.32f);
        static readonly Color Hover = new Color(1.25f, 1.02f, 0.70f, 0.95f);
        const float IdleWidth = 0.0016f, HoverWidth = 0.0036f;   // metros por metro de distancia a la cámara
        const int MaskQueue = 2980, ShellQueue = 3000;

        public sealed class Handle
        {
            internal readonly List<Material> shells = new List<Material>();
            internal readonly List<GameObject> objects = new List<GameObject>();
            bool visible = true, hover;

            /// <summary>Piezas con contorno (0 si no se pudo montar en ninguna).</summary>
            public int Parts => shells.Count;
            public bool Visible => visible;
            public bool Hovered => hover;

            public void Set(bool visible, bool hover)
            {
                if (visible != this.visible)
                    foreach (var g in objects) if (g != null) g.SetActive(visible);
                if (hover != this.hover)
                    foreach (var m in shells) if (m != null) Style(m, hover);
                this.visible = visible; this.hover = hover;
            }
        }

        static Shader maskShader, shellShader;
        static bool warned;

        /// <summary>Monta el contorno en esas piezas. Solo mallas con MeshFilter (no SkinnedMeshRenderer).</summary>
        public static Handle Add(IEnumerable<Renderer> renderers)
        {
            var h = new Handle();
            if (maskShader == null) maskShader = Resources.Load<Shader>("Render/DFOutlineMask");
            if (shellShader == null) shellShader = Resources.Load<Shader>("Render/DFOutline");
            if (maskShader == null || shellShader == null || !maskShader.isSupported || !shellShader.isSupported)
            {
                if (!warned) Debug.LogWarning("[DF] DFOutline: faltan los shaders del contorno");
                warned = true;
                return h;
            }
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Mesh mesh = mf.sharedMesh;
                Bounds b = mesh.bounds;
                Vector3 s = r.transform.lossyScale;
                Vector3 size = new Vector3(Mathf.Abs(b.size.x * s.x), Mathf.Abs(b.size.y * s.y), Mathf.Abs(b.size.z * s.z));
                int k = 0;
                for (int i = 1; i < 3; i++) if (size[i] < size[k]) k = i;
                float big = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
                bool flat = size[k] < 0.006f || size[k] < big * 0.04f;
                Vector3 axis = Vector3.zero; axis[k] = 1f;

                var mask = new Material(maskShader) { name = "DFOutlineMask_" + r.name, renderQueue = MaskQueue };
                var shell = new Material(shellShader) { name = "DFOutline_" + r.name, renderQueue = ShellQueue };
                shell.SetVector("_CenterOS", b.center);
                shell.SetFloat("_Flat", flat ? 1f : 0f);
                shell.SetVector("_FlatAxisOS", axis);
                Style(shell, false);
                h.objects.Add(Child(r, mesh, mask, "_contorno_mascara"));
                h.objects.Add(Child(r, mesh, shell, "_contorno"));
                h.shells.Add(shell);
            }
            return h;
        }

        static GameObject Child(Renderer r, Mesh mesh, Material m, string suffix)
        {
            var go = new GameObject(r.name + suffix);
            go.layer = r.gameObject.layer;
            go.transform.SetParent(r.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var mats = new Material[Mathf.Max(1, mesh.subMeshCount)];
            for (int i = 0; i < mats.Length; i++) mats[i] = m;
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            mr.allowOcclusionWhenDynamic = false;
            return go;
        }

        static void Style(Material m, bool hover)
        {
            m.SetColor("_Color", hover ? Hover : Idle);
            m.SetFloat("_Width", hover ? HoverWidth : IdleWidth);
        }
    }
}
