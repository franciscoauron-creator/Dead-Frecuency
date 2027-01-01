// El «cuadrado translúcido» de las manchas y rótulos de la pared (30-12-2026, fran).
//   u.ps1 -Methods DFPared.Fotos    → Pruebas_probador/pared/: cada mancha y cuadro del paseo con la linterna de cara, antes y después
//   u.ps1 -Methods DFPared.Arreglar → lo aplica a los materiales
// HDRP deja por defecto el brillo especular fuera de la transparencia (_EnableBlendModePreserveSpecularLighting = 1, pensado para
// cristales): en una mancha pintada, la lámina entera refleja la linterna y se ve su rectángulo aunque el alfa sea 0.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFPared
{
    /// <summary>Láminas pintadas (manchas, letreros serigrafiados): todo lo transparente que no es cristal.</summary>
    public static bool EsLamina(string mat) => mat.StartsWith("decal_") || mat.EndsWith("_labels") || mat.EndsWith("_legends");

    public static void SinBrillo(Material m, bool quita = true)
    {
        m.SetFloat("_EnableBlendModePreserveSpecularLighting", quita ? 0f : 1f);
        HDShaderUtils.ResetMaterialKeywords(m);
    }

    /// <summary>Manchas proyectadas: cambiaban el brillo y el metal en toda su caja (el oro de los marcos se partía por la mitad).</summary>
    static void SoloColor(Material m, bool si = true)
    {
        m.SetFloat("_AffectMetal", si ? 0f : 1f); m.SetFloat("_AffectSmoothness", si ? 0f : 1f);
        HDShaderUtils.ResetMaterialKeywords(m);
    }
    static List<Material> Proyectadas() => AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials/DF/Grime" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m != null && m.HasProperty("_AffectSmoothness")).ToList();

    /// <summary>A qué suena cada suelo del paseo → Pruebas_probador/pared/suelos.txt</summary>
    public static void Suelos()
    {
        Directory.CreateDirectory("Pruebas_probador/pared"); EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity"); Physics.SyncTransforms();
        var n = new Dictionary<string, int>(); var ej = new Dictionary<string, Vector3>();
        for (float x = -20f; x < 14f; x += 0.4f) for (float z = -8f; z < 32f; z += 0.4f)
            if (Physics.Raycast(new Vector3(x, 1f, z), Vector3.down, out var h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && h.point.y < 0.35f)
            {
                var r = h.collider.GetComponent<Renderer>(); string m = r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "-";
                string k = $"{FirstPersonWalker.FloorKind(h.collider.name, m)}\t{m}\t{h.collider.name}\t{(r != null ? string.Join("+", r.sharedMaterials.Where(q => q != null).Select(q => q.name)) : "")}"; n[k] = n.TryGetValue(k, out int v) ? v + 1 : 1; ej[k] = h.point;
            }
        File.WriteAllLines("Pruebas_probador/pared/suelos.txt", n.OrderByDescending(k => k.Value).Select(k => $"{k.Value}\t{k.Key}\t{ej[k.Key]:F1}")); Debug.Log($"[DF] Suelos: {n.Count}");
    }

    static List<Material> Laminas() => AssetDatabase.FindAssets("t:Material", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
        .Select(AssetDatabase.LoadAssetAtPath<Material>).Where(m => m != null && EsLamina(m.name) && m.HasProperty("_SurfaceType") && m.GetFloat("_SurfaceType") > 0.5f).Distinct().ToList();

    public static void Arreglar()
    {
        var l = Laminas();
        foreach (var m in l) { SinBrillo(m); EditorUtility.SetDirty(m); }
        foreach (var m in Proyectadas()) { SoloColor(m); EditorUtility.SetDirty(m); }
        AssetDatabase.SaveAssets();
        Debug.Log($"[DF] Pared: {l.Count} materiales sin brillo fuera de la mancha: " + string.Join(", ", l.Select(m => m.name)));
    }

    public static void Fotos()
    {
        const int W = 960, H = 540; const string dir = "Pruebas_probador/pared/"; Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var go = new GameObject("FotoCam"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.farClipPlane = 60f; cam.fieldOfView = 60f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        DeadFrequency.DFRender.SetupPlayerCamera(cam);
        var lg = new GameObject("Linterna"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0.15f, -0.12f, 0.1f);
        var luz = DeadFrequency.DFLight.Add(lg, LightType.Spot, 4.5f); luz.spotAngle = 74f; luz.innerSpotAngle = 12f; luz.range = 20f; luz.color = new Color(1f, 0.93f, 0.8f); luz.intensity *= 0.45f;
        var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var inf = new List<string>(); var lam = Laminas(); var proy = Proyectadas(); var vistos = new Dictionary<string, int>();
        void Foto(string n)
        {
            for (int f = 0; f < 6; f++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); File.WriteAllBytes(dir + n + ".jpg", tex.EncodeToJPG(92));
        }
        var piezas = new List<(string clase, Vector3 c, Vector3 n, float tam)>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.sharedMaterial != null).OrderBy(r => r.name))
        {
            string m = r.sharedMaterial.name; Vector3 s = r.bounds.size;
            bool lamina = lam.Contains(r.sharedMaterial), cuadro = m.StartsWith("decal_foto") || m.StartsWith("decal_poster") || m.Contains("cristal_glass") || r.name.ToLower().Contains("frame") || r.name.ToLower().Contains("marco");
            if (!lamina && !cuadro) continue;
            inf.Add($"{r.name}\t{m}\t{r.bounds.center:F2}\t{s:F3}\t{(lamina ? "lámina" : "cuadro")}");
            if (Mathf.Min(s.x, s.z) > 0.12f || s.y < 0.15f) continue;   // solo lo que está pegado a una pared
            piezas.Add((m, r.bounds.center, s.x < s.z ? Vector3.right : Vector3.forward, Mathf.Max(s.y, Mathf.Max(s.x, s.z))));
        }
        foreach (var d in Object.FindObjectsByType<UnityEngine.Rendering.HighDefinition.DecalProjector>(FindObjectsInactive.Exclude))
            if (Mathf.Abs(d.transform.forward.y) < 0.3f) piezas.Add(("proy_" + d.material.name, d.transform.position + d.transform.forward * 0.12f, -d.transform.forward, Mathf.Max(d.size.x, d.size.y)));
        Physics.SyncTransforms();
        foreach (var p in piezas)
        {
            vistos.TryGetValue(p.clase, out int k); if (k >= 2) continue;
            float dist = Mathf.Clamp(p.tam * 1.1f, 0.9f, 2.4f); Vector3 ojo = Vector3.zero; bool ok = false;
            foreach (float sg in new[] { 1f, -1f })
            {
                Vector3 n = p.n * sg, lado = Vector3.Cross(Vector3.up, n);
                ojo = p.c + n * dist + lado * dist * 0.35f; ojo.y = Mathf.Clamp(p.c.y, 1f, 1.7f);
                if (!Physics.Linecast(ojo, p.c + n * 0.08f) && !Physics.CheckSphere(ojo, 0.12f)) { ok = true; break; }
            }
            if (!ok) continue;
            vistos[p.clase] = k + 1; string nom = $"{p.clase}_{k}";
            go.transform.SetPositionAndRotation(ojo, Quaternion.LookRotation(p.c - ojo));
            foreach (var m in lam) SinBrillo(m, false); foreach (var m in proy) SoloColor(m, false); Foto(nom + "_a");
            foreach (var m in lam) SinBrillo(m, true); foreach (var m in proy) SoloColor(m, true); Foto(nom + "_b");
        }
        File.WriteAllLines(dir + "piezas.txt", inf); RenderTexture.active = null;
        Debug.Log($"[DF] Pared: {vistos.Values.Sum()} vistas de {vistos.Count} clases, {inf.Count} piezas");
    }
}
