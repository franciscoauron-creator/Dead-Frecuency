using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;

/// <summary>Materiales HDRP de los modelos CC0 de Poly Haven en Assets/Models/PolyHaven/&lt;id&gt;/ (FBX + textures/*_diff,
/// _nor_gl, _rough|_roughness, _metal|_metallic): a cada material del FBX le toca la textura cuyo prefijo más se le
/// parece, y se remapea en el FBX (en HDRP los del FBX salen blancos). Bajados con herramientas/polyhaven_bajar.py.</summary>
public static class DFPolyHaven
{
    public const string Root = "Assets/Models/PolyHaven";

    public static void Setup()
    {
        if (!Directory.Exists(Root)) return;
        var lit = Shader.Find("HDRP/Lit");
        foreach (var dir in Directory.GetDirectories(Root).Select(d => d.Replace('\\', '/')))
        {
            string fbx = Directory.GetFiles(dir, "*.fbx").Select(f => f.Replace('\\', '/')).FirstOrDefault();
            if (fbx == null) continue;
            string tex = dir + "/textures";
            var files = Directory.Exists(tex) ? Directory.GetFiles(tex).Select(f => f.Replace('\\', '/')).Where(f => !f.EndsWith(".meta")).ToArray() : new string[0];
            var diffs = files.Where(f => Path.GetFileNameWithoutExtension(f).Contains("_diff_")).ToArray();
            if (diffs.Length == 0) continue;
            var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var src in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Material>().ToList())
            {
                string diff = diffs.OrderByDescending(d => Common(Path.GetFileName(d).ToLowerInvariant(), src.name.ToLowerInvariant())).First();
                string prefix = Path.GetFileName(diff).Substring(0, Path.GetFileName(diff).IndexOf("_diff_"));
                string F(params string[] kinds) => files.FirstOrDefault(f => kinds.Any(k => Path.GetFileName(f).StartsWith(prefix + "_" + k + "_")));
                string nor = F("nor_gl"), rough = F("rough", "roughness"), metal = F("metal", "metallic"), ao = F("ao");
                string mask = tex + "/" + prefix + "_mask_df.png";
                if (!File.Exists(mask))
                {
                    DeadFrequencyMaterials.PackMask(mask, metal, ao, rough, false, 0f, 0.7f, false);
                    AssetDatabase.ImportAsset(mask);
                }
                DeadFrequencyMaterials.PrepTexture(diff, true, TextureWrapMode.Repeat, 2048);
                DeadFrequencyMaterials.PrepTexture(mask, false, TextureWrapMode.Repeat, 1024);
                if (nor != null)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(nor);
                    if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.maxTextureSize = 2048; ti.SaveAndReimport(); }
                }
                string matPath = dir + "/" + src.name.Replace(':', '_').Replace('/', '_') + "_hd.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
                m.shader = lit;
                m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diff));
                m.SetColor("_BaseColor", Color.white);
                m.SetTexture("_NormalMap", nor != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(nor) : null);
                m.SetFloat("_NormalScale", 1f);
                m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(mask));
                m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f);
                m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f);
                m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f);
                HDShaderUtils.ResetMaterialKeywords(m);
                EditorUtility.SetDirty(m);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), m);
            }
            imp.SaveAndReimport();
            Debug.Log("[DF] Poly Haven: " + fbx);
        }
        AssetDatabase.SaveAssets();
    }

    static int Common(string a, string b)
    {
        int n = 0;
        while (n < a.Length && n < b.Length && a[n] == b[n]) n++;
        return n;
    }
}
