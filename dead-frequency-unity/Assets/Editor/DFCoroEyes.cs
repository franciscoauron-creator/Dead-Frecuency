// Mide las tres máscaras del Coro (coro_v2.fbx) y escribe Scripts/Night/CoroEyesData.cs: por cabeza, dónde van los dos
// ojos blancos y hacia dónde mira la máscara, en coordenadas locales de su hueso (head0..2). Así los ojos quedan sobre la
// cara y la siguen al girar (antes se suponía la cara y quedaban en el borde de la máscara).
// Uso: u.ps1 -Methods DFCoroEyes.Measure   (solo editor: la malla no es legible en el juego)
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using DeadFrequency;
using UnityEditor;
using UnityEngine;

public static class DFCoroEyes
{
    // Proporciones de una máscara: los ojos a un 40 % desde arriba y separados un 44 % del ancho.
    const float EyeFromTop = 0.40f, EyeSpread = 0.22f, EyeOut = 0.004f;

    public static void Measure()
    {
        const string Fbx = "Assets/Characters/coro_v2.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        bool wasReadable = imp.isReadable;
        if (!wasReadable) { imp.isReadable = true; imp.SaveAndReimport(); }   // solo para medir; luego se deja como estaba
        try { MeasureLoaded(Fbx); }
        finally { if (!wasReadable) { imp.isReadable = false; imp.SaveAndReimport(); } }
    }

    static void MeasureLoaded(string fbx)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        var go = (GameObject)Object.Instantiate(prefab);
        var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
        var baked = new Mesh();
        smr.BakeMesh(baked, true);
        Vector3[] verts = baked.vertices;
        var mm = smr.sharedMesh;
        Debug.Log($"[DF] Coro malla legible={mm.isReadable} verts={mm.vertexCount} bindposes={mm.bindposeCount} pesos={mm.GetAllBoneWeights().Length} bakeVerts={verts.Length} " +
                  $"importer readable={((ModelImporter)AssetImporter.GetAtPath(fbx)).isReadable}");
        var sb = new StringBuilder();
        sb.AppendLine("// Generado por Editor/DFCoroEyes.cs (no editar a mano): ojos, frente y centro de cada máscara del Coro en el espacio");
        sb.AppendLine("// del modelo coro_v2 (su raíz): la malla está pegada a root, las máscaras no se mueven con los huesos head0..2.");
        sb.AppendLine("using UnityEngine;\n\nnamespace DeadFrequency\n{\n    public static class CoroEyesData\n    {");
        var eyes = new List<string>(); var fronts = new List<string>(); var centers = new List<string>();
        // Textura de color: los ojos de cada máscara son las manchas oscuras pintadas en ella.
        Vector2[] uvs = smr.sharedMesh.uv;
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes("Assets/Characters/Meshy/coro/base_color.png"));
        float Lum(int v) { Color col = tex.GetPixelBilinear(uvs[v].x, uvs[v].y); return col.r * 0.3f + col.g * 0.59f + col.b * 0.11f; }
        for (int h = 0; h < 3; h++)
        {
            Transform head = StationFind.FindDeep(go.transform, "head" + h);
            // La malla está pegada entera a «root» (las cabezas no se deforman): la máscara son los vértices cerca del
            // centro de su hueso de cabeza en reposo. Todo se guarda en el espacio del modelo (no del hueso).
            Transform end = StationFind.FindDeep(head, head.name + "_end");
            Vector3 hc = end != null ? Vector3.Lerp(head.position, end.position, 0.45f) : head.position + head.up * 0.1f;
            var pts = new List<Vector3>(); var idx = new List<int>();
            for (int v = 0; v < verts.Length; v++)
            {
                Vector3 w = smr.transform.TransformPoint(verts[v]);
                if ((w - hc).sqrMagnitude < 0.12f * 0.12f) { pts.Add(go.transform.InverseTransformPoint(w)); idx.Add(v); }
            }
            // Ejes de la máscara: el de más varianza es el alto, el segundo el ancho, el que queda es la normal.
            Vector3 c = pts.Aggregate(Vector3.zero, (a, p) => a + p) / pts.Count;
            // Frente: del centro hacia el centro de su 15 % de puntos más adelantados (las de los lados miran algo hacia fuera).
            var ahead = pts.OrderByDescending(p => p.z).Take(Mathf.Max(10, pts.Count * 15 / 100)).ToList();
            Vector3 n = (ahead.Aggregate(Vector3.zero, (a, p) => a + p) / ahead.Count - c).normalized;
            Vector3 up = (Vector3.up - Vector3.Dot(Vector3.up, n) * n).normalized;
            Vector3 right = Vector3.Cross(up, n).normalized;
            // Solo la mitad delantera de la máscara y sin el aro de alambre de alrededor.
            var keep = Enumerable.Range(0, pts.Count).Where(i => Vector3.Dot(pts[i] - c, n) > -0.02f && ((pts[i] - c) - Vector3.Dot(pts[i] - c, n) * n).magnitude < 0.105f).ToList();
            idx = keep.Select(i => idx[i]).ToList();
            pts = keep.Select(i => pts[i]).ToList();
            float umax = pts.Max(p => Vector3.Dot(p - c, up)), umin = pts.Min(p => Vector3.Dot(p - c, up));
            float rmax = pts.Max(p => Vector3.Dot(p - c, right)), rmin = pts.Min(p => Vector3.Dot(p - c, right));
            float H = umax - umin, W = rmax - rmin;
            // La cara es lo blanco (el pelo negro la enmarca): su contorno sale de los puntos claros. Los ojos son las
            // manchas oscuras dentro de ella, de la mitad de arriba (las lágrimas y la boca quedan más abajo).
            var bright = Enumerable.Range(0, pts.Count).Where(i => Lum(idx[i]) > 0.5f).ToList();
            float Pct(IEnumerable<float> xs, float q) { var o = xs.OrderBy(x => x).ToList(); return o[Mathf.Clamp((int)(q * o.Count), 0, o.Count - 1)]; }
            float fu0 = Pct(bright.Select(i => Vector3.Dot(pts[i] - c, up)), 0.05f), fu1 = Pct(bright.Select(i => Vector3.Dot(pts[i] - c, up)), 0.95f);
            float fr0 = Pct(bright.Select(i => Vector3.Dot(pts[i] - c, right)), 0.05f), fr1 = Pct(bright.Select(i => Vector3.Dot(pts[i] - c, right)), 0.95f);
            float rmid = (fr0 + fr1) / 2f, fH = fu1 - fu0, fW = fr1 - fr0;
            var dark = Enumerable.Range(0, pts.Count).Where(i =>
            {
                float u = Vector3.Dot(pts[i] - c, up), r = Vector3.Dot(pts[i] - c, right);
                return Lum(idx[i]) < 0.3f && u > fu0 + 0.45f * fH && u < fu1 - 0.08f * fH && r > fr0 + 0.1f * fW && r < fr1 - 0.1f * fW;
            }).ToList();
            umax = fu1; H = fH; W = fW;
            Debug.Log($"[DF] Coro head{h}: cara {fH:F3} x {fW:F3} m ({bright.Count} claros), {dark.Count} oscuros en la cara");
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 e = c + up * (umax - EyeFromTop * H) + right * (s * EyeSpread * W + rmid);
                var side = dark.Where(i => (Vector3.Dot(pts[i] - c, right) - rmid) * s > 0.008f).ToList();
                if (side.Count >= 3)
                {
                    float top = side.Max(i => Vector3.Dot(pts[i] - c, up));
                    var blob = side.Where(i => Vector3.Dot(pts[i] - c, up) > top - 0.03f).ToList();   // el ojo: lo más alto de la mancha
                    e = blob.Aggregate(Vector3.zero, (a, i) => a + pts[i]) / blob.Count;
                }
                // Sobre la superficie: lo más adelantado de la máscara cerca de ese punto.
                float front = pts.Where(p => (p - c - Vector3.Dot(p - c, n) * n - (e - c - Vector3.Dot(e - c, n) * n)).magnitude < 0.02f)
                                 .Select(p => Vector3.Dot(p - c, n)).DefaultIfEmpty(pts.Max(p => Vector3.Dot(p - c, n))).Max();
                e = e - Vector3.Dot(e - c, n) * n + n * (front + EyeOut);
                eyes.Add(V(e));
            }
            fronts.Add(V(n));
            centers.Add(V(c));
            Debug.Log($"[DF] Coro head{h}: {pts.Count} vértices, máscara {H:F3} x {W:F3} m, frente {n}");
        }
        sb.AppendLine("        /// <summary>Ojo izquierdo y derecho de cada cabeza (espacio del modelo).</summary>");
        sb.AppendLine("        public static readonly Vector3[][] Eyes =\n        {");
        for (int h = 0; h < 3; h++) sb.AppendLine("            new[] { " + eyes[h * 2] + ", " + eyes[h * 2 + 1] + " },");
        sb.AppendLine("        };\n        /// <summary>Hacia dónde mira cada máscara (local al hueso).</summary>");
        sb.AppendLine("        public static readonly Vector3[] Front = { " + string.Join(", ", fronts) + " };");
        sb.AppendLine("        /// <summary>Centro de cada máscara (espacio del modelo).</summary>");
        sb.AppendLine("        public static readonly Vector3[] Center = { " + string.Join(", ", centers) + " };");
        sb.AppendLine("    }\n}");
        File.WriteAllText("Assets/Scripts/Night/CoroEyesData.cs", sb.ToString());
        Object.DestroyImmediate(go);
        AssetDatabase.Refresh();
    }

    /// <summary>Qué vértices se desplazan más de 1 cm al girar 60° ese hueso (luego se deja como estaba).</summary>
    static bool[] Moved(SkinnedMeshRenderer smr, Transform bone, Vector3[] rest)
    {
        var res = new bool[rest.Length];
        if (bone == null) return res;
        Quaternion keep = bone.localRotation;
        bone.localRotation = keep * Quaternion.Euler(60f, 0f, 0f);
        var m = new Mesh();
        smr.BakeMesh(m, true);
        var moved = m.vertices;
        bone.localRotation = keep;
        for (int i = 0; i < rest.Length; i++) res[i] = (moved[i] - rest[i]).sqrMagnitude > 0.0001f;
        return res;
    }

    /// <summary>Revisión: las tres máscaras de frente con los ojos de CoroEyesData marcados (rojo) → Capturas/rev/coro_ojos_*.png.</summary>
    public static void Preview()
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
        DFMeshyChars.Setup();
        var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/coro_v2.fbx"));
        var red = new Material(Shader.Find("HDRP/Unlit")); red.SetColor("_UnlitColor", Color.red);
        for (int h = 0; h < 3; h++)
            for (int i = 0; i < 2; i++)
            {
                var e = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                e.transform.localScale = Vector3.one * 0.018f;
                e.transform.position = go.transform.TransformPoint(CoroEyesData.Eyes[h][i]);
                e.GetComponent<Renderer>().sharedMaterial = red;
            }
        var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 24f; cam.nearClipPlane = 0.05f;
        var hd = camGo.AddComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>();
        hd.clearColorMode = UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = new Color(0.25f, 0.25f, 0.3f); hd.volumeLayerMask = 0;
        var key = DFLight.Add(new GameObject("k"), LightType.Directional, 2.5f); key.transform.rotation = Quaternion.Euler(20f, 180f, 0f);
        var rt = new RenderTexture(900, 700, 24); cam.targetTexture = rt;
        var tex = new Texture2D(900, 700, TextureFormat.RGB24, false);
        Directory.CreateDirectory("Capturas/rev");
        Vector3 mid = go.transform.TransformPoint(new Vector3(0f, 1.88f, 0f));
        foreach (var (name, dir) in new[] { ("frente", Vector3.forward), ("izq", new Vector3(0.5f, 0f, 1f).normalized), ("der", new Vector3(-0.5f, 0f, 1f).normalized) })
        {
            camGo.transform.position = mid + go.transform.TransformDirection(dir) * 1.25f;
            camGo.transform.LookAt(mid);
            for (int r = 0; r < 4; r++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 900, 700), 0, 0); tex.Apply();
            File.WriteAllBytes("Capturas/rev/coro_ojos_" + name + ".png", tex.EncodeToPNG());
        }
        RenderTexture.active = null;
    }

    // Ojos pintados en Capturas/rev/coro_ojos_frente.png (Preview, 900x700, píxeles desde arriba a la izquierda),
    // localizados a ojo el 28-11-2026: dos por máscara.
    static readonly Vector2[] PaintedEyes =
    {
        new Vector2(100, 300), new Vector2(192, 345),   // máscara de la izquierda (vista de frente)
        new Vector2(386, 182), new Vector2(486, 180),   // la del centro
        new Vector2(748, 365), new Vector2(846, 358),   // la de la derecha
    };

    /// <summary>Lanza un rayo por cada ojo pintado (con la misma cámara que Preview) contra la malla y guarda dónde cae,
    /// en el espacio del modelo, en CoroEyesData (ojos, frente = normal de la cara y centro para la linterna).</summary>
    public static void Calibrate()
    {
        const string Fbx = "Assets/Characters/coro_v2.fbx";
        var imp = (ModelImporter)AssetImporter.GetAtPath(Fbx);
        bool wasReadable = imp.isReadable;
        if (!wasReadable) { imp.isReadable = true; imp.SaveAndReimport(); }
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Fbx));
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>();
            var baked = new Mesh(); smr.BakeMesh(baked, true);
            var colGo = new GameObject("col"); colGo.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
            colGo.AddComponent<MeshCollider>().sharedMesh = baked;
            Physics.SyncTransforms();
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 24f; cam.nearClipPlane = 0.05f;
            cam.targetTexture = new RenderTexture(900, 700, 24);
            Vector3 mid = go.transform.TransformPoint(new Vector3(0f, 1.88f, 0f));
            camGo.transform.position = mid + go.transform.TransformDirection(Vector3.forward) * 1.25f;
            camGo.transform.LookAt(mid);
            var hits = new List<(Vector3 p, Vector3 n)>();
            foreach (var px in PaintedEyes)
            {
                Ray ray = cam.ScreenPointToRay(new Vector3(px.x, 700f - px.y, 0f));
                if (!Physics.Raycast(ray, out RaycastHit hit, 5f)) { Debug.LogError("[DF] Coro: el rayo del ojo " + px + " no toca la malla"); return; }
                hits.Add((go.transform.InverseTransformPoint(hit.point + hit.normal * EyeOut), go.transform.InverseTransformDirection(hit.normal)));
            }
            // Cada pareja de ojos, a la cabeza cuyo hueso le queda más cerca.
            var eyes = new Vector3[3][]; var front = new Vector3[3]; var center = new Vector3[3];
            for (int k = 0; k < 3; k++)
            {
                var a1 = hits[k * 2]; var a2 = hits[k * 2 + 1];
                Vector3 m = (a1.p + a2.p) / 2f;
                int best = 0; float bd = float.MaxValue;
                for (int h = 0; h < 3; h++)
                {
                    float d = (go.transform.InverseTransformPoint(StationFind.FindDeep(go.transform, "head" + h).position) - m).sqrMagnitude;
                    if (d < bd) { bd = d; best = h; }
                }
                Vector3 n = (a1.n + a2.n).normalized;
                eyes[best] = new[] { a1.p, a2.p };
                front[best] = n;
                center[best] = m - n * 0.03f - Vector3.up * 0.03f;   // un poco por detrás y por debajo de los ojos: el centro de la cara
                Debug.Log($"[DF] Coro: máscara {k} → head{best}, ojos {a1.p} {a2.p}");
            }
            if (eyes.Any(e => e == null)) { Debug.LogError("[DF] Coro: dos parejas de ojos han caído en la misma cabeza"); return; }
            var sb = new StringBuilder();
            sb.AppendLine("// Generado por Editor/DFCoroEyes.cs (Calibrate; no editar a mano): ojos, frente y centro de cada máscara del Coro en el");
            sb.AppendLine("// espacio del modelo coro_v2. La malla está pegada a «root»: las máscaras no se mueven con los huesos head0..2.");
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine();
            sb.AppendLine("namespace DeadFrequency");
            sb.AppendLine("{");
            sb.AppendLine("    public static class CoroEyesData");
            sb.AppendLine("    {");
            sb.AppendLine("        /// <summary>Los dos ojos pintados de cada cabeza (espacio del modelo).</summary>");
            sb.AppendLine("        public static readonly Vector3[][] Eyes =");
            sb.AppendLine("        {");
            for (int h = 0; h < 3; h++) sb.AppendLine("            new[] { " + V(eyes[h][0]) + ", " + V(eyes[h][1]) + " },");
            sb.AppendLine("        };");
            sb.AppendLine("        /// <summary>Hacia dónde mira cada máscara (espacio del modelo).</summary>");
            sb.AppendLine("        public static readonly Vector3[] Front = { " + string.Join(", ", front.Select(V)) + " };");
            sb.AppendLine("        /// <summary>Centro de cada cara (espacio del modelo): a qué cabeza apunta la linterna.</summary>");
            sb.AppendLine("        public static readonly Vector3[] Center = { " + string.Join(", ", center.Select(V)) + " };");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            File.WriteAllText("Assets/Scripts/Night/CoroEyesData.cs", sb.ToString());
        }
        finally { if (!wasReadable) { imp.isReadable = false; imp.SaveAndReimport(); } }
        AssetDatabase.Refresh();
    }

    static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "new Vector3({0:F5}f, {1:F5}f, {2:F5}f)", v.x, v.y, v.z);

    /// <summary>Eje de máxima varianza (iteración de potencias), ortogonal a «not» si se da.</summary>
    static Vector3 Principal(List<Vector3> pts, Vector3 c, Vector3? not)
    {
        Vector3 v = new Vector3(0.3f, 0.9f, 0.2f).normalized;
        for (int it = 0; it < 60; it++)
        {
            Vector3 acc = Vector3.zero;
            foreach (var p in pts) { Vector3 d = p - c; if (not.HasValue) d -= Vector3.Dot(d, not.Value) * not.Value; acc += d * Vector3.Dot(d, v); }
            if (not.HasValue) acc -= Vector3.Dot(acc, not.Value) * not.Value;
            v = acc.normalized;
        }
        return v;
    }
}
