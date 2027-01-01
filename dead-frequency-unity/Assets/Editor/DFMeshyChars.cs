using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEditor.Rendering.HighDefinition;

/// <summary>Materiales HDRP de los animatrónicos hechos con Meshy (herramientas/rig_meshy.py): color, normales y
/// máscara (metal + suavidad) a partir de sus texturas en Assets/Characters/Meshy/&lt;nombre&gt;/, y remapeo en el FBX
/// para que sus materiales (que en HDRP salen blancos) usen estos.</summary>
public static class DFMeshyChars
{
    static readonly (string fbx, string dir)[] Chars =
    {
        ("Assets/Characters/coro_v2.fbx", "Assets/Characters/Meshy/coro"),
        ("Assets/Characters/locutor.fbx", "Assets/Characters/Meshy/locutor"),
        ("Assets/Characters/mascota.fbx", "Assets/Characters/Meshy/mascota"),
        ("Assets/Resources/Props/mikel_brazos.fbx", "Assets/Characters/Meshy/mikel"),   // brazos en primera persona (mikel_brazos.py)
        ("Assets/Resources/Props/mikel_piernas.fbx", "Assets/Characters/Meshy/mikel"),  // cuerpo al mirar abajo (mikel_cuerpo.py)
    };

    public static void Setup()
    {
        var lit = Shader.Find("HDRP/Lit");
        foreach (var (fbx, dir) in Chars)
        {
            if (!File.Exists(fbx) || !File.Exists(dir + "/base_color.png")) continue;
            string baseP = dir + "/base_color.png", norP = dir + "/normal.png", maskP = dir + "/mask.png";
            if (!File.Exists(maskP))
            {
                DeadFrequencyMaterials.PackMask(maskP, dir + "/metallic.png", null, dir + "/roughness.png", false, 0f, 0.6f, false);
                AssetDatabase.ImportAsset(maskP);
            }
            DeadFrequencyMaterials.PrepTexture(baseP, true, TextureWrapMode.Repeat, 2048);
            DeadFrequencyMaterials.PrepTexture(maskP, false, TextureWrapMode.Repeat, 1024);
            var ti = (TextureImporter)AssetImporter.GetAtPath(norP);
            if (ti != null && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.maxTextureSize = 2048;
                ti.SaveAndReimport();
            }
            string matPath = dir + "/" + Path.GetFileNameWithoutExtension(fbx) + "_meshy.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
            m.shader = lit;
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseP));
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(norP));
            m.SetFloat("_NormalScale", 1f);
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskP));
            m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f);
            m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f);
            m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f);
            m.SetFloat("_DoubleSidedEnable", 1f);   // capas finas (velos, encaje, chaqueta rota)
            HDShaderUtils.ResetMaterialKeywords(m);
            EditorUtility.SetDirty(m);

            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var src in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>())
                if (src.name != "coro_espalda") imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), m);
            imp.SaveAndReimport();
            Debug.Log("[DF] Meshy: " + fbx + " → " + matPath);
        }
        AssetDatabase.SaveAssets();
    }
}
