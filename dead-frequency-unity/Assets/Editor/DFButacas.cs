// Butacas nuevas del Estudio A (1-1-2027, fran: «mejora las butacas… son para todas las noches»). Modelos y texturas: herramientas/butacas.py.
//   u.ps1 -Methods DFButacas.Aplicar → las pone en Noche.unity y Paseo.unity, en el sitio de las de antes, y guarda.
// Las viejas (st2_seats) dejan de dibujarse, pero conservan su colisión: nadie cambia de camino. No hace falta volver a hornear la luz.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DFButacas
{
    const string Dir = "Assets/Station/Butacas/";
    static readonly string[] Tipos = { "sana", "rajada", "levantada", "rota", "remate" };
    static readonly float[] Salta = { 0.20f, 0.055f, 0.002f };      // alto en pantalla al que cambia cada detalle (a unos 3 y 11 m con la vista del jugador)

    public static void Aplicar()
    {
        foreach (string s in new[] { "Assets/Scenes/Noche.unity", "Assets/Scenes/Paseo.unity" })
        {
            var sc = EditorSceneManager.OpenScene(s); var v = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).FirstOrDefault(f => f.name == "st2_seats");
            if (v == null) { Debug.LogError("[DF] Butacas: no está st2_seats en " + s); continue; }
            Poner(v.transform.root.gameObject); EditorSceneManager.SaveScene(sc);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>Cambia las butacas de la estación. Se puede repetir.</summary>
    public static void Poner(GameObject station)
    {
        var viejas = station.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "st2_seats"); if (viejas == null) { Debug.LogError("[DF] Butacas: la estación no tiene st2_seats"); return; }
        var ya = station.transform.Find("Butacas"); if (ya != null) Object.DestroyImmediate(ya.gameObject);
        var pre = Tipos.ToDictionary(t => t, Prefab); var root = new GameObject("Butacas").transform; root.SetParent(station.transform, true); root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Bounds b = viejas.bounds; float sx = Mathf.Abs(b.min.x + 4.825f) < 0.03f ? 1f : Mathf.Abs(b.min.x + 4.705f) < 0.03f ? -1f : 0f;
        Bounds c = Caja(pre["sana"]); float cx = c.min.x < -0.29f ? 1f : -1f; bool mira = c.max.z > 0.305f;      // la trasera (-y de Blender) ha de quedar en +z
        if (sx == 0f || !mira) { Debug.LogError($"[DF] Butacas: medidas que no cuadran (viejas {b.min:F3} {b.max:F3}, nueva {c.min:F3} {c.max:F3})"); Object.DestroyImmediate(root.gameObject); return; }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); int n = 0, rem = 0;
        foreach (string l in File.ReadAllLines(Dir + "sitios.txt"))
        {
            if (l.Length == 0 || l[0] == '#') continue; var q = l.Split(' '); float x = sx * float.Parse(q[0], CultureInfo.InvariantCulture), z = -float.Parse(q[1], CultureInfo.InvariantCulture); var at = new Vector3(x, b.min.y, z); n++;
            Una(pre[q[2]], root, at, $"butaca_{n}_{q[2]}"); if (q[sx == cx ? 4 : 3] == "1") { Una(pre["remate"], root, at, $"butaca_{n}_remate"); rem++; }
            // número, mirando hacia el escenario (-z): visto de frente, +x queda a la izquierda
            int k = v.Count, i = n - 1; float u0 = (i % 10) / 10f, v1 = 1f - (i / 10) / 8f; Vector3 m = at + new Vector3(0f, 0.8699f, 0.2862f);
            foreach (var (dx, dy, du, dv) in new[] { (0.0155f, -0.0097f, 1f, 0f), (-0.0155f, -0.0097f, 0f, 0f), (-0.0155f, 0.0097f, 0f, 1f), (0.0155f, 0.0097f, 1f, 1f) }) { v.Add(m + new Vector3(dx, dy, 0f)); uv.Add(new Vector2(u0 + du / 10f, v1 - (1f - dv) / 8f)); }
            tr.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        }
        var me = AssetDatabase.LoadAssetAtPath<Mesh>(Dir + "numeros.asset"); bool nuevo = me == null; if (nuevo) me = new Mesh(); me.Clear(); me.SetVertices(v); me.SetUVs(0, uv); me.SetTriangles(tr, 0); me.RecalculateNormals(); me.RecalculateTangents(); me.RecalculateBounds(); if (nuevo) AssetDatabase.CreateAsset(me, Dir + "numeros.asset"); else EditorUtility.SetDirty(me);
        var g = new GameObject("butacas_numeros"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = me; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Material("numeros", "numeros.png", null, null); r.shadowCastingMode = ShadowCastingMode.Off;
        viejas.enabled = false;
        // los abrigos eran láminas planas pegadas al respaldo recto de las de antes: en estos, curvos, lo atravesaban y parecían tablas
        int ab = 0; foreach (var a in station.GetComponentsInChildren<MeshRenderer>(true)) if (a.name.StartsWith("st2_coat")) { a.enabled = false; ab++; }
        Debug.Log($"[DF] Butacas: {ab} abrigos escondidos");
        Debug.Log($"[DF] Butacas: {n} puestas y {rem} remates; viejas {b.min:F2}..{b.max:F2}, nuevas {Total(root).min:F2}..{Total(root).max:F2}; normal del número {me.normals[0]}");
    }
    static Bounds Total(Transform t) { var r = t.GetComponentsInChildren<Renderer>(); var b = r[0].bounds; foreach (var q in r) b.Encapsulate(q.bounds); return b; }
    static Bounds Caja(GameObject p) { var o = Object.Instantiate(p, Vector3.zero, Quaternion.identity); var b = o.GetComponentInChildren<Renderer>().bounds; Object.DestroyImmediate(o); return b; }
    static void Una(GameObject p, Transform root, Vector3 at, string n) { var o = (GameObject)PrefabUtility.InstantiatePrefab(p, root); o.name = n; o.transform.position = at; }

    static GameObject Prefab(string t)
    {
        string fbx = $"{Dir}butaca_{t}.fbx"; var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        if (imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.importTangents != ModelImporterTangents.CalculateMikk) { imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.importNormals = ModelImporterNormals.Import; imp.importTangents = ModelImporterTangents.CalculateMikk; imp.SaveAndReimport(); }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var g = new GameObject("butaca_" + t); var lod = new LOD[3];
        for (int i = 0; i < 3; i++)
        {
            var f = src.GetComponentsInChildren<MeshFilter>(true).First(q => q.sharedMesh.name.EndsWith("_L" + i) || q.name.EndsWith("_L" + i)); var o = new GameObject("L" + i); o.transform.SetParent(g.transform, false);
            o.transform.localRotation = f.transform.rotation; o.transform.localScale = f.transform.lossyScale; o.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh; var r = o.AddComponent<MeshRenderer>(); string n = $"butaca_{t}_L{i}";
            r.sharedMaterial = Material(n, n + "_base.png", n + "_normal.png", n + "_mask.png"); r.lightProbeUsage = LightProbeUsage.BlendProbes; r.shadowCastingMode = ShadowCastingMode.On; lod[i] = new LOD(Salta[i], new Renderer[] { r });
        }
        var lg = g.AddComponent<LODGroup>(); lg.fadeMode = LODFadeMode.CrossFade; lg.animateCrossFading = true; lg.SetLODs(lod); lg.localReferencePoint = new Vector3(0f, 0.44f, 0f); lg.size = 0.89f;     // el mismo centro en todas: el remate cambia a la vez que su butaca
        var p = PrefabUtility.SaveAsPrefabAsset(g, $"{Dir}butaca_{t}.prefab"); Object.DestroyImmediate(g); return p;
    }

    static Texture2D Tex(string f, TextureImporterType tipo, bool srgb)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(Dir + f);
        if (imp.textureType != tipo || imp.sRGBTexture != srgb || imp.textureCompression != TextureImporterCompression.CompressedHQ) { imp.textureType = tipo; imp.sRGBTexture = srgb; imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.maxTextureSize = 2048; imp.anisoLevel = 4; imp.streamingMipmaps = false; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + f);
    }
    static Material Material(string n, string b, string nor, string mas)
    {
        string p = $"{Dir}{n}.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, p); }
        m.enableInstancing = true; m.SetTexture("_BaseColorMap", Tex(b, TextureImporterType.Default, true)); m.SetColor("_BaseColor", Color.white);
        if (nor != null) { m.SetTexture("_NormalMap", Tex(nor, TextureImporterType.NormalMap, false)); m.SetFloat("_NormalScale", 1f); }
        if (mas != null) { m.SetTexture("_MaskMap", Tex(mas, TextureImporterType.Default, false)); m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f); m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f); m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f); }
        else { m.SetFloat("_Smoothness", 0.3f); m.SetFloat("_Metallic", 0f); m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", 0.4f); }
        UnityEngine.Rendering.HighDefinition.HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); return m;
    }
}
