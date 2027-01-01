// Desgaste de la emisora y del sótano (29-12-2026, fran: «que todo el mapa reciba un toque antiguo, sin mantenimiento»).
// Pone suciedad, chorretones, desconchones y óxido en los materiales de paredes, suelos, techos y muebles que NO se mueven.
// Los que eran HDRP/Lit pasan a DeadFrequency/TriplanarHDRP con _DFUv = 1 (el mismo Lit, con sus UV, más el desgaste).
// Personajes, cristales, pantallas, rótulos y lo que se coge con la mano se quedan como estaban.
// Lo llaman DeadFrequencyMaterials.Apply y DFSotanoBuild; también a mano: Dead Frequency ▸ Desgaste ▸ Aplicar.
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEditor.Rendering.HighDefinition;
using DeadFrequency;

public static class DFAge
{
    const string MatDir = "Assets/Materials/DF";
    const string TexPath = "Assets/Textures/Desgaste/desgaste.png";
    enum K { Pintura = 0, Metal = 1, Suelo = 2, Tela = 3, Azulejo = 4 }

    /// <summary>Nombre del material (sin copias .001) → tipo y fuerza. La primera regla que encaja manda.</summary>
    static readonly (string rx, K kind, float age)[] Rules =
    {
        (@"^(pw_suelo|of_terrazo|ar_linoleo|sl_suelo_hormigon|sl_baldosa|r_tile)$", K.Suelo, 1f),
        (@"^(pe_parquet|sl_tarima)$", K.Tela, 0.9f),
        (@"^(pe_moqueta|sl_moqueta_gris|sl_terciopelo.*|pe_terciopelo_verde|sl_tela|sl_acustico|gr_espuma|ar_terciopelo|ar_fieltro_cabina|of_skai)$", K.Tela, 0.8f),
        (@"^(pw_azulejo|pw_azulejo_verde)$", K.Azulejo, 1f),
        (@"^(pw_pared|pe_papel_rayas|sl_pared_oscura|sl_techo|of_forjado|of_placa_techo|sl_hormigon|of_pared_beige|of_franja_peligro|r_ceiling|r_wall_dark)$", K.Pintura, 1f),
        (@"^(pe_madera|of_madera_moldura|of_tablero|of_zocalo_verde|door_casing|of_corcho)$", K.Tela, 0.9f),
        (@"^(of_metal_mesa|of_metal_marco|of_tuberia|of_radiador|of_perfil_techo|of_hierro|sl_oxido|sl_metal_oscuro|sl_rejilla|pw_rojo_bie|of_acero)$", K.Metal, 0.9f),
        (@"^(metal_office_desk|steel_frame_shelves_01|drawer_cabinet|metal_trash_can|power_box_01|medical_box|korean_public_payphone_01|side_table_tall_01)$", K.Metal, 0.7f),
        (@"^(cardboard_box_01|wooden_crate_01|coffee_table_round_01|wooden_stool_01|WoodenChair_01|Armchair_01|sofa_02|GreenChair_01|mid_century_lounge_chair|modern_arm_chair_01_(legs|pillow)|ar_carton.*|ar_caja_color\d|standing_chalkboard_01_frame|plastic_crate_01)$", K.Tela, 0.7f),
        (@"^Sotano_(Hormigon)$", K.Pintura, 1f),
        (@"^Sotano_(Suelo)$", K.Suelo, 1f),
        (@"^Sotano_(Azulejo)$", K.Azulejo, 1f),
        (@"^Sotano_(Oxido)$", K.Metal, 0.8f),
    };

    [MenuItem("Dead Frequency/Desgaste/Aplicar")]
    public static void Apply() => ApplyIn(MatDir);

    public static void ApplyIn(params string[] dirs)
    {
        DeadFrequencyMaterials.PrepTexture(TexPath, false, TextureWrapMode.Repeat, 1024);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        var tri = Shader.Find("DeadFrequency/TriplanarHDRP");
        if (tex == null || tri == null) { Debug.LogError("[DF] Desgaste: falta la textura o el shader"); return; }
        int uv = 0, tp = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", dirs))
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
            if (m == null) continue;
            string name = Regex.Replace(m.name, @"([._]\d{3})+$", "");
            var r = Rules.FirstOrDefault(x => Regex.IsMatch(m.name, x.rx) || Regex.IsMatch(name, x.rx));
            if (r.rx == null) continue;
            if (m.shader.name == "HDRP/Lit")
            {
                if (m.GetFloat("_SurfaceType") > 0.5f || m.GetFloat("_AlphaCutoffEnable") > 0.5f) continue;   // cristales y recortes, no
                HDShaderUtils.ResetMaterialKeywords(m);
                var kw = m.shaderKeywords; int q = m.renderQueue;
                m.shader = tri; m.shaderKeywords = kw; m.renderQueue = q;
                m.SetFloat("_DFUv", 1f); uv++;
            }
            else if (m.shader == tri) { if (m.GetFloat("_DFUv") < 0.5f) tp++; else uv++; }
            else continue;
            m.SetTexture("_DFAgeTex", tex);
            m.SetFloat("_DFAge", r.age);
            m.SetFloat("_DFAgeKind", (float)r.kind);
            m.SetFloat("_DFAgeFloor", 0f);
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[DF] Desgaste: {uv} materiales con UV y {tp} triplanares");
    }

    /// <summary>Fotos con luz de obra para juzgar el desgaste sin compilar: -dfageout carpeta. No guarda la escena.</summary>
    public static void Shots()
    {
        Apply();
        var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfageout");
        string dir = i >= 0 ? a[i + 1] : "Pruebas_probador/desgaste"; Directory.CreateDirectory(dir);
        Shoot("Assets/Scenes/Paseo.unity", dir + "/p_", new[] { "Spawn_oficina", "Spawn_archivo", "Spawn_control", "Spawn_vestibulo", "Spawn_aseos", "Spawn_estudio", "Spawn_generador", "Spawn_antesala" });
    }

    static void Shoot(string scene, string prefix, string[] spots)
    {
        if (!File.Exists(scene)) scene = AssetDatabase.FindAssets("t:Scene").Select(AssetDatabase.GUIDToAssetPath).First(p => p.Contains("Paseo") || p.Contains("Estacion"));
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scene);
        var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Spawn_")).ToList();
        Debug.Log("[DF] puntos: " + string.Join(" ", all.Select(t => t.name)));
        var go = new GameObject("FotoCam"); var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 78f; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        DFRender.SetupPlayerCamera(cam);
        var lg = new GameObject("Obra"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0.4f, 0.5f, -0.2f);
        var l = DFLight.Add(lg, LightType.Point, 1.6f); l.range = 16f;
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        int n = 0;
        foreach (var s in all.Where(t => spots.Any(p => t.name.StartsWith(p))))
            for (int k = 0; k < 2; k++)
            {
                go.transform.SetPositionAndRotation(s.position + Vector3.up * 1.6f, Quaternion.Euler(6f, 40f + k * 150f, 0));
                for (int f = 0; f < 6; f++) cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                File.WriteAllBytes($"{prefix}{s.name.Replace("Spawn_", "")}_{k}.jpg", tex.EncodeToJPG(88)); n++;
            }
        RenderTexture.active = null;
        Debug.Log($"[DF] Desgaste: {n} fotos");
    }
}
