// La sombra del Coro (31-12-2026): materiales y FBX de Resources/Props/SombraCoro (modelo: herramientas/sombra_coro.py).
// -executeMethod DFSombra.Setup          -> materiales y FBX
// -executeMethod DFSombra.SetupAndBuild  -> lo anterior y el ejecutable en la carpeta de -dfout
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;

public static class DFSombra
{
    const string Dir = "Assets/Resources/Props/SombraCoro/";

    [MenuItem("Dead Frequency/Sombra del Coro/Materiales")]
    public static void Setup()
    {
        AssetDatabase.Refresh();
        var imp = (ModelImporter)AssetImporter.GetAtPath(Dir + "sombra_coro.fbx");
        imp.importAnimation = false; imp.importBlendShapes = true; imp.isReadable = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        imp.SaveAndReimport();
        int cola = 0;
        foreach (var n in new[] { "sombra_fuera", "sombra_media", "sombra_dentro" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + n + ".mat");
            if (m == null) { m = new Material(Shader.Find("HDRP/Unlit")); AssetDatabase.CreateAsset(m, Dir + n + ".mat"); }
            // negra del todo, sin luz ni brillo, y transparente: de fuera adentro, cada capa tapa más
            m.SetFloat("_SurfaceType", 1f); m.SetFloat("_BlendMode", 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_TransparentZWrite", 0f);
            m.SetFloat("_DoubleSidedEnable", 0f); m.SetFloat("_TransparentSortPriority", cola++);
            m.SetColor("_UnlitColor", new Color(0f, 0f, 0f, 1f)); m.SetColor("_EmissiveColor", Color.black);
            HDShaderUtils.ResetMaterialKeywords(m); EditorUtility.SetDirty(m);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m);
        }
        AssetDatabase.SaveAssets(); imp.SaveAndReimport();
        var r = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "sombra_coro.fbx").GetComponentInChildren<SkinnedMeshRenderer>(true);
        Debug.Log("[DF] Sombra: " + r.sharedMesh.vertexCount + " vértices, " + r.sharedMesh.blendShapeCount + " formas, tamaño " + r.sharedMesh.bounds.size + ", materiales " + string.Join(", ", r.sharedMaterials.Select(x => x.name + " " + x.shader.name + " cola " + x.renderQueue)));
    }

    public static void SetupAndBuild()
    {
        Setup();
        var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfout");
        string dst = i >= 0 && i + 1 < a.Length ? a[i + 1] : "Build/WindowsSombra";
        var f = typeof(DeadFrequencyBuild).GetField("AllScenes", BindingFlags.NonPublic | BindingFlags.Static);
        var rep = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = ((string[])f.GetValue(null)).Where(File.Exists).ToArray(),
            locationPathName = dst + "/DeadFrequencyUnity.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.None,
        });
        Debug.Log("[DF] Build sombra: " + rep.summary.result + " → " + dst);
        if (Application.isBatchMode) EditorApplication.Exit(rep.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
