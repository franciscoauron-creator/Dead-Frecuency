// La Kila de la noche 8 (1-1-2027, fran: «se agarra del tejado con las manos»): la misma de siempre con sus propios brazos despegados de la
// barriga (herramientas/kila_noche8.py). Usa su mismo material; los otros dos son para lo que tapaban los brazos. mascota.fbx no se toca.
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;

public static partial class DFSalas
{
    public static void InstalarKila8()
    {
        const string fbx = "Assets/Resources/Props/Kila8/kila8.fbx", dir = "Assets/Characters/Meshy/kila8/"; AssetDatabase.Refresh();
        var suyo = AssetDatabase.LoadAssetAtPath<Material>("Assets/Characters/Meshy/mascota/mascota_meshy.mat");
        DeadFrequencyMaterials.PrepTexture(dir + "kila_piel.png", true, TextureWrapMode.Repeat, 1024);
        var ti = (TextureImporter)AssetImporter.GetAtPath(dir + "kila_piel_n.png"); if (ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        Material Hecho(string n, Color c, Texture2D t, Texture2D nor, float liso)
        {
            string p = dir + n + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(suyo); AssetDatabase.CreateAsset(m, p); } else m.CopyPropertiesFromMaterial(suyo);
            m.SetTexture("_BaseColorMap", t); m.SetColor("_BaseColor", c); m.SetTexture("_NormalMap", nor); m.SetTexture("_MaskMap", null); m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", liso); HDShaderUtils.ResetMaterialKeywords(m); EditorUtility.SetDirty(m); return m;
        }
        var piel = Hecho("kila_piel", Color.white, AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "kila_piel.png"), AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "kila_piel_n.png"), 0.28f); var madera = Hecho("kila_madera", new Color(0.3f, 0.2f, 0.16f), null, null, 0.35f);
        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx); imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.Generic; imp.importBlendShapes = true; imp.importBlendShapeNormals = ModelImporterNormals.None; imp.importNormals = ModelImporterNormals.Import; imp.isReadable = true;
        foreach (var src in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().ToArray()) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), src.name == "kila_piel" ? piel : src.name == "kila_madera" ? madera : suyo);
        imp.SaveAndReimport(); AssetDatabase.SaveAssets();
        foreach (var p in new[] { "Assets/Characters/mascota.fbx", fbx }) { var g = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p)); var b = new Bounds(); bool pr = true; foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (pr) b = r.bounds; else b.Encapsulate(r.bounds); pr = false; } var s = g.GetComponentInChildren<SkinnedMeshRenderer>(); Debug.Log($"[DF] Kila8 {p}: {b.min} {b.max}, materiales {string.Join(",", s.sharedMaterials.Select(m => m != null ? m.name : "nulo"))}, formas {s.sharedMesh.blendShapeCount}, huesos {s.bones.Length}"); Object.DestroyImmediate(g); }
    }
}
