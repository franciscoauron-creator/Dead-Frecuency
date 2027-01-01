// Materiales del Operador (29-12-2026): el modelo que hizo fran con Meshy, preparado por herramientas/operador_meshy.py.
// -executeMethod DFOperador.Setup            -> materiales, texturas y FBX
// -executeMethod DFOperador.SetupAndBuild    -> lo anterior y el ejecutable en la carpeta de -dfout (o Build/WindowsOperador)
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;

public static class DFOperador
{
    const string Dir = "Assets/Resources/Props/Operador/";

    [MenuItem("Dead Frequency/Operador/Materiales")]
    public static void Setup()
    {
        AssetDatabase.Refresh();
        DeadFrequencyMaterials.PrepTexture(Dir + "operador_base.png", true, TextureWrapMode.Repeat, 2048);
        DeadFrequencyMaterials.PrepTexture(Dir + "operador_mask.png", false, TextureWrapMode.Repeat, 2048);
        var ti = (TextureImporter)AssetImporter.GetAtPath(Dir + "operador_normal.png");
        if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.maxTextureSize = 2048; ti.SaveAndReimport(); }

        var m = Mat("operador");
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "operador_base.png"));
        m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "operador_normal.png")); m.SetFloat("_NormalScale", 1f);
        m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "operador_mask.png"));
        foreach (var k in new[] { "_Metallic", "_Smoothness", "_AO" }) { m.SetFloat(k + "RemapMin", 0f); m.SetFloat(k + "RemapMax", 1f); }
        m.SetFloat("_DoubleSidedEnable", 1f);
        HDShaderUtils.ResetMaterialKeywords(m); EditorUtility.SetDirty(m);
        var p = Mat("operador_piloto");
        p.SetColor("_BaseColor", new Color(0.35f, 0.01f, 0.01f)); p.SetFloat("_Smoothness", 0.8f); p.SetFloat("_Metallic", 0f);
        p.SetColor("_EmissiveColor", new Color(1f, 0.03f, 0.015f) * 20f);
        HDShaderUtils.ResetMaterialKeywords(p); EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();

        var imp = (ModelImporter)AssetImporter.GetAtPath(Dir + "operador.fbx");
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.Generic; imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;   // con None la malla pierde los huesos
         imp.optimizeGameObjects = false; imp.isReadable = false;
        imp.SaveAndReimport();
        foreach (var s in AssetDatabase.LoadAllAssetsAtPath(Dir + "operador.fbx").OfType<Material>().Select(x => x.name).ToArray())
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), s), s.ToLowerInvariant().Contains("piloto") ? p : m);
        imp.SaveAndReimport();
        var g = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "operador.fbx"); var r = g.GetComponentInChildren<SkinnedMeshRenderer>(true);
        Debug.Log("[DF] Operador: " + r.sharedMesh.vertexCount + " vértices, " + r.bones.Length + " huesos, materiales " + string.Join(", ", r.sharedMaterials.Select(x => x.name)) + ", caja " + r.bounds);
    }

    static Material Mat(string n)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + n + ".mat");
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, Dir + n + ".mat"); }
        m.shader = Shader.Find("HDRP/Lit"); return m;
    }

    public static void SetupAndBuild()
    {
        Setup();
        var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfout");
        string dst = i >= 0 && i + 1 < a.Length ? a[i + 1] : "Build/WindowsOperador";
        var f = typeof(DeadFrequencyBuild).GetField("AllScenes", BindingFlags.NonPublic | BindingFlags.Static);
        var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = ((string[])f.GetValue(null)).Where(File.Exists).ToArray(),
            locationPathName = dst + "/DeadFrequencyUnity.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
        });
        Debug.Log("[DF] Build operador: " + rep.summary.result + " → " + dst);
        if (Application.isBatchMode) EditorApplication.Exit(rep.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
