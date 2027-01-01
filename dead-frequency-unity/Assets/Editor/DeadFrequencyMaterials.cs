using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Crea los materiales HDRP a partir de Assets/Station/materiales.json (exportado por Blender) y los asigna a los FBX
/// de la estación y de los animatrónicos. Formato completo en Docs/materiales_hdrp.md.
///  - kind "baked": losetas horneadas por eje → shader DeadFrequency/TriplanarHDRP (HDRP Lit + proyección triplanar).
///  - kind "pbr":   textura real en los tres ejes + normal + máscara (AO/suavidad) generadas → DeadFrequency/TriplanarHDRP.
///  - kind "uv":    modelos con UVs y texturas propias → HDRP/Lit con albedo, normal, máscara HDRP y emisión.
///  - Materiales Poly Haven incrustados en el FBX (con UVs) → HDRP/Lit con diff + nor_gl + ARM.
/// </summary>
public static class DeadFrequencyMaterials
{
    const string JsonPath = "Assets/Station/materiales.json";
    const string MatDir = "Assets/Materials/DF";
    const string TriplanarShader = "DeadFrequency/TriplanarHDRP";
    /// <summary>Carpeta base de las texturas de los materiales 'uv' cuando el json da rutas relativas.</summary>
    public const string UvTexRoot = "Assets/Textures/UV";
    static readonly string[] Models =
    {
        "Assets/Station/estacion.fbx", "Assets/Characters/locutor.fbx",
        "Assets/Characters/mascota.fbx", "Assets/Characters/coro.fbx",
    };

    [System.Serializable]
    class Item
    {
        // Comunes / 'baked' / 'pbr'
        public string name, kind, coord, tex, fileX, fileY, fileZ, diffuse, roughFile;
        public float[] color, tint, emit;
        public float sat = 1, val = 1, rough = 0.6f, rough_add, metal, scale = 1, tile = 2, blend = 0.25f, estr;
        // 'uv'
        public string texdir, albedo, normal, roughness, metallic, ao, emission, mask, height;
        public float[] tiling, offset;
        public string alpha;                       // "opaque" | "blend" | "clip"
        public float normal_strength = 1f, ao_strength = 1f, alpha_clip = -1f, rough_mul = 1f, opacity = 1f;
        public bool orm, double_sided, normal_dx, smoothness_map;
    }

    [System.Serializable]
    class Doc { public Item[] items; }

    [MenuItem("Dead Frequency/Aplicar texturas")]
    public static void Apply()
    {
        if (!File.Exists(JsonPath)) { Debug.LogWarning("[DF] Falta " + JsonPath); return; }
        var doc = JsonUtility.FromJson<Doc>(File.ReadAllText(JsonPath));
        var shader = Shader.Find(TriplanarShader);
        var lit = Shader.Find("HDRP/Lit");
        if (shader == null || lit == null) { Debug.LogError("[DF] No encuentro " + TriplanarShader + " o HDRP/Lit"); return; }
        Directory.CreateDirectory(MatDir);

        // ---- Importación de texturas (y mapas generados: normal desde altura, máscara HDRP)
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var it in doc.items)
                if (it.kind == "baked")
                    foreach (var f in new[] { it.fileX, it.fileY, it.fileZ })
                        if (!string.IsNullOrEmpty(f)) PrepTexture("Assets/Textures/Baked/" + f, true, TextureWrapMode.Mirror);
        }
        finally { AssetDatabase.StopAssetEditing(); }
        var pbrMaps = new Dictionary<string, PbrMaps>();
        foreach (var it in doc.items)
            if (it.kind == "pbr" && !string.IsNullOrEmpty(it.tex) && !pbrMaps.ContainsKey(it.tex))
                pbrMaps[it.tex] = PreparePbr(it);

        var mats = new Dictionary<string, Material>();
        int nBaked = 0, nPbr = 0, nUv = 0;
        foreach (var it in doc.items)
        {
            string safe = Safe(it.name);
            string path = $"{MatDir}/{safe}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (it.kind == "uv")
            {
                m = UvMaterial(it, path, m, lit);
                if (m != null) { mats[it.name] = m; nUv++; }
                continue;
            }
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetFloat("_DFObjectSpace", it.coord == "world" ? 0f : 1f);
            m.SetFloat("_DFMetal", it.metal);
            m.SetFloat("_DFSharp", it.kind == "pbr" ? Mathf.Lerp(8f, 2f, Mathf.Clamp01(it.blend * 2f)) : 4f);
            if (it.kind == "pbr")
            {
                var d = Tex($"Assets/Textures/PBR/{it.tex}/{it.diffuse}");
                m.SetTexture("_TexX", d); m.SetTexture("_TexY", d); m.SetTexture("_TexZ", d);
                m.SetFloat("_DFScale", it.scale);
                m.SetColor("_DFTint", Col(it.tint));
                m.SetFloat("_DFSat", it.sat);
                m.SetFloat("_DFVal", it.val);
                pbrMaps.TryGetValue(it.tex ?? "", out var pm);
                m.SetTexture("_DFNormal", pm.normal);
                m.SetFloat("_DFUseNormal", pm.normal != null ? 1f : 0f);
                m.SetFloat("_DFNormalStrength", pm.normalStrength);
                m.SetTexture("_DFMask", pm.mask);
                m.SetFloat("_DFUseMask", pm.mask != null ? 1f : 0f);
                m.SetFloat("_DFAOStrength", 1f);
                m.SetFloat("_DFRoughAdd", it.rough_add);
                m.SetFloat("_DFRough", 0.7f);
                nPbr++;
            }
            else
            {
                bool hasTiles = !string.IsNullOrEmpty(it.fileX);
                m.SetTexture("_TexX", hasTiles ? Tex("Assets/Textures/Baked/" + it.fileX) : null);
                m.SetTexture("_TexY", hasTiles ? Tex("Assets/Textures/Baked/" + it.fileY) : null);
                m.SetTexture("_TexZ", hasTiles ? Tex("Assets/Textures/Baked/" + it.fileZ) : null);
                m.SetFloat("_DFScale", 1f / Mathf.Max(0.01f, it.tile));
                m.SetColor("_DFTint", hasTiles ? Color.white : Col(it.color));
                m.SetFloat("_DFSat", 1f);
                m.SetFloat("_DFVal", 1f);
                m.SetFloat("_DFUseNormal", 0f);
                m.SetFloat("_DFUseMask", 0f);
                m.SetFloat("_DFRough", it.rough);
                m.SetFloat("_DFRoughAdd", 0f);
                nBaked++;
            }
            SetEmission(m, it.emit, it.estr);
            EditorUtility.SetDirty(m);
            mats[it.name] = m;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[DF] Materiales HDRP: {nBaked} horneados, {nPbr} PBR triplanares, {nUv} con UVs");

        int remapped = 0;
        foreach (var model in Models)
        {
            var imp = AssetImporter.GetAtPath(model) as ModelImporter;
            if (imp == null) continue;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            // Modelos Poly Haven (con UVs e imágenes incrustadas en el FBX): sin extraer las imágenes Unity deja
            // sus materiales sin textura. Se extraen una vez y se buscan por nombre en todo el proyecto.
            string texDir = "Assets/Textures/FBX/" + Path.GetFileNameWithoutExtension(model);
            if (!Directory.Exists(texDir))
            {
                Directory.CreateDirectory(texDir);
                if (imp.ExtractTextures(texDir)) AssetDatabase.Refresh();
                imp = (ModelImporter)AssetImporter.GetAtPath(model);
            }
            imp.materialSearch = ModelImporterMaterialSearch.Everywhere;
            imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            foreach (var kv in mats)
            {
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
                remapped++;
            }
            imp.SaveAndReimport();
        }
        Debug.Log($"[DF] Texturas aplicadas: {mats.Count} materiales, {remapped} reasignaciones");
        int ph = 0;
        foreach (var model in Models)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            if (go == null) continue;
            int ok = 0;
            var miss = new HashSet<string>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var sm in r.sharedMaterials)
                {
                    if (sm == null) continue;
                    if (sm.shader == shader || mats.ContainsValue(sm)) ok++;
                    else if (sm.shader != lit || sm.GetTexture("_BaseColorMap") == null || AssetDatabase.GetAssetPath(sm).StartsWith(MatDir + "/PH")) miss.Add(sm.name);
                }
            // Materiales de los modelos Poly Haven (tienen UVs): HDRP/Lit con sus imágenes extraídas del FBX.
            var imp = (ModelImporter)AssetImporter.GetAtPath(model);
            int made = 0;
            var noTex = new List<string>();
            foreach (var name in miss)
            {
                var m = PolyHavenMaterial(name, "Assets/Textures/FBX/" + Path.GetFileNameWithoutExtension(model), lit);
                if (m == null) { noTex.Add(name); continue; }
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), m);
                made++;
            }
            if (made > 0) imp.SaveAndReimport();
            ph += made;
            Debug.Log($"[DF] {model}: {ok} ranuras del json, {made} materiales Poly Haven HDRP, sin textura: {noTex.Count} [{string.Join(", ", noTex)}]");
        }
        Debug.Log($"[DF] Materiales Poly Haven con imagen: {ph}");
        DFAge.Apply();   // 29-12: desgaste de paredes, suelos, techos y muebles
    }

    // ------------------------------------------------------------------ Emisión

    /// <summary>Emisión de HDRP en nits. Los colores de Blender son lineales; la fuerza se comprime como antes para no quemar.</summary>
    static void SetEmission(Material m, float[] emit, float estr, Texture emissionMap = null)
    {
        bool on = (emit != null && emit.Length >= 3 && estr > 0f) || emissionMap != null;
        if (on)
        {
            float k = Mathf.Min(estr > 0f ? estr : 1f, 8f) * 0.5f;
            var e = emit != null && emit.Length >= 3 ? new Color(emit[0], emit[1], emit[2]) : Color.white;
            // [HDR] _EmissiveColor: HDRP lo envía tal cual (lineal).
            m.SetColor("_EmissiveColor", e * k * DFLight.EmissionNits(1f));
            m.SetColor("_EmissiveColorLDR", new Color(Mathf.LinearToGammaSpace(e.r), Mathf.LinearToGammaSpace(e.g), Mathf.LinearToGammaSpace(e.b)));
            m.SetFloat("_EmissiveIntensity", k * DFLight.EmissionNits(1f));
            m.SetFloat("_EmissiveExposureWeight", 1f);
            if (emissionMap != null) { m.SetTexture("_EmissiveColorMap", emissionMap); m.EnableKeyword("_EMISSIVE_COLOR_MAP"); }
            // Lámparas, neones y pilotos también iluminan al hornear.
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
        }
        else
        {
            m.SetColor("_EmissiveColor", Color.black);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }

    // ------------------------------------------------------------------ PBR triplanar

    struct PbrMaps { public Texture2D normal, mask; public float normalStrength; }

    /// <summary>Normal (nor_gl.jpg o, si no hay, la altura Displacement.jpg convertida) y máscara HDRP generada
    /// (R metal = 1, G = AO de cavidades a partir de la altura, A = 1 − rugosidad).</summary>
    static PbrMaps PreparePbr(Item it)
    {
        string dir = $"Assets/Textures/PBR/{it.tex}";
        if (!string.IsNullOrEmpty(it.diffuse)) PrepTexture($"{dir}/{it.diffuse}", true, TextureWrapMode.Repeat);
        string nor = $"{dir}/nor_gl.jpg", disp = $"{dir}/Displacement.jpg", rough = string.IsNullOrEmpty(it.roughFile) ? null : $"{dir}/{it.roughFile}";
        string normalPath = null;
        if (File.Exists(nor)) { PrepNormal(nor, false, 0f); normalPath = nor; }
        else if (File.Exists(disp)) { PrepNormal(disp, true, 0.06f); normalPath = disp; }
        string mask = $"{dir}/DF_Mask.png";
        if (!File.Exists(mask) || NewerThan(new[] { rough, disp }, mask))
            PackMask(mask, null, File.Exists(disp) ? disp : null, rough, false, 1f, 0.6f, cavityFromHeight: true);
        AssetDatabase.ImportAsset(mask);
        PrepTexture(mask, false, TextureWrapMode.Repeat);
        return new PbrMaps { normal = Tex(normalPath), mask = Tex(mask), normalStrength = File.Exists(nor) ? 1f : 0.8f };
    }

    static bool NewerThan(IEnumerable<string> srcs, string dst)
    {
        var t = File.GetLastWriteTimeUtc(dst);
        return srcs.Where(s => s != null && File.Exists(s)).Any(s => File.GetLastWriteTimeUtc(s) > t);
    }
    // ------------------------------------------------------------------ Materiales 'uv'

    static string UvPath(Item it, string file)
    {
        if (string.IsNullOrEmpty(file)) return null;
        file = file.Replace('\\', '/');
        if (file.StartsWith("Assets/")) return file;
        // Blender (build_art.py) escribe rutas relativas a Assets/: "Textures/UV/<clave>/<fichero>".
        if (File.Exists("Assets/" + file) || file.StartsWith("Textures/")) return "Assets/" + file;
        string baseDir = string.IsNullOrEmpty(it.texdir) ? UvTexRoot : (it.texdir.StartsWith("Assets/") ? it.texdir : UvTexRoot + "/" + it.texdir);
        return (baseDir.TrimEnd('/') + "/" + file).Replace("//", "/");
    }

    /// <summary>HDRP/Lit para modelos con UVs: albedo, normal, máscara (metal/AO/suavidad), emisión y repetición.</summary>
    static Material UvMaterial(Item it, string path, Material m, Shader lit)
    {
        string alb = UvPath(it, it.albedo), nor = UvPath(it, it.normal), rou = UvPath(it, it.roughness), met = UvPath(it, it.metallic),
               aoP = UvPath(it, it.ao), emi = UvPath(it, it.emission), msk = UvPath(it, it.mask);
        foreach (var p in new[] { alb, nor, rou, met, aoP, emi, msk })
            if (p != null && !File.Exists(p)) Debug.LogWarning($"[DF] Material uv '{it.name}': falta {p}");
        // Personajes "hero" (Locutor v2, 4K): se importan a 4096; el resto, a 2048.
        int maxTex = (alb ?? nor ?? "").Contains("/locutor_v2/") ? 4096 : 2048;
        if (alb != null && File.Exists(alb)) PrepTexture(alb, true, TextureWrapMode.Repeat, maxTex);
        if (emi != null && File.Exists(emi)) PrepTexture(emi, true, TextureWrapMode.Repeat, maxTex);
        if (nor != null && File.Exists(nor)) PrepNormal(nor, false, 0f, it.normal_dx, maxTex);

        // Máscara HDRP: la que venga hecha o empaquetada aquí desde metal/AO/rugosidad.
        string maskPath = null;
        if (msk != null && File.Exists(msk)) { maskPath = msk; PrepTexture(msk, false, TextureWrapMode.Repeat, maxTex); }
        else if (new[] { rou, met, aoP }.Any(p => p != null && File.Exists(p)))
        {
            maskPath = $"{MatDir}/UV/{Safe(it.name)}_mask.png";
            Directory.CreateDirectory(Path.GetDirectoryName(maskPath));
            if (!File.Exists(maskPath) || NewerThan(new[] { rou, met, aoP }, maskPath))
            {
                if (it.orm && rou != null && File.Exists(rou)) PackMaskFromArm(maskPath, rou);   // ORM: R = AO, G = rugosidad, B = metal
                else PackMask(maskPath, File.Exists(met ?? "") ? met : null, File.Exists(aoP ?? "") ? aoP : null, File.Exists(rou ?? "") ? rou : null,
                              it.smoothness_map, it.metal, it.rough, cavityFromHeight: false);
            }
            AssetDatabase.ImportAsset(maskPath);
            PrepTexture(maskPath, false, TextureWrapMode.Repeat, 2048);
        }

        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        var albT = Tex(alb);
        m.SetTexture("_BaseColorMap", albT);
        // tint: multiplica al albedo; sin albedo es el color base (lineal de Blender).
        var baseCol = it.tint != null && it.tint.Length >= 3 ? Col(it.tint) : (albT == null && it.color != null && it.color.Length >= 3 ? Col(it.color) : Color.white);
        baseCol.a = Mathf.Clamp01(it.opacity);
        m.SetColor("_BaseColor", baseCol);
        var norT = Tex(nor);
        m.SetTexture("_NormalMap", norT);
        m.SetFloat("_NormalScale", it.normal_strength);
        m.SetFloat("_NormalMapSpace", 0f);
        var mskT = Tex(maskPath);
        m.SetTexture("_MaskMap", mskT);
        if (mskT != null)
        {
            // Con máscara: los valores de metal/suavidad salen de la textura (remap 0..1); AO con su fuerza.
            m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f);
            // rough_mul: rugosidad × k  ⇒  suavidad = lerp(1 − k, 1, s).
            m.SetFloat("_SmoothnessRemapMin", Mathf.Clamp01(1f - it.rough_mul)); m.SetFloat("_SmoothnessRemapMax", 1f);
            m.SetFloat("_AORemapMin", 1f - Mathf.Clamp01(it.ao_strength)); m.SetFloat("_AORemapMax", 1f);
        }
        else
        {
            m.SetFloat("_Metallic", it.metal);
            m.SetFloat("_Smoothness", 1f - Mathf.Clamp01(it.rough * it.rough_mul));
        }
        Vector2 tiling = Vector2.one, off = Vector2.zero;
        if (it.tiling != null && it.tiling.Length >= 2) tiling = new Vector2(it.tiling[0], it.tiling[1]);
        else if (it.tiling != null && it.tiling.Length == 1) tiling = new Vector2(it.tiling[0], it.tiling[0]);
        if (it.offset != null && it.offset.Length >= 2) off = new Vector2(it.offset[0], it.offset[1]);
        m.SetTextureScale("_BaseColorMap", tiling);
        m.SetTextureOffset("_BaseColorMap", off);
        // Transparencia: "blend" → superficie transparente de HDRP; "clip" (o alpha_clip) → recorte.
        bool blend = it.alpha == "blend";
        float clip = it.alpha_clip >= 0f ? it.alpha_clip : it.alpha == "clip" ? 0.5f : -1f;
        m.SetFloat("_SurfaceType", blend ? 1f : 0f);
        m.SetFloat("_BlendMode", 0f);
        m.SetFloat("_EnableFogOnTransparent", 1f);
        if (blend && DFPared.EsLamina(it.name)) m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0f);   // sin rectángulo de brillo (DFPared)
        if (clip >= 0f) { m.SetFloat("_AlphaCutoffEnable", 1f); m.SetFloat("_AlphaCutoff", clip); }
        else m.SetFloat("_AlphaCutoffEnable", 0f);
        // Cristales y cinta policial son láminas sin grosor: a dos caras o desde detrás no se ven.
        m.SetFloat("_DoubleSidedEnable", it.double_sided || it.name == "of_cristal_glass" || it.name == "decal_cinta_gc" ? 1f : 0f);
        var emiT = Tex(emi);
        SetEmission(m, it.emit, it.estr, emiT);
        if (it.name.StartsWith("tv_screen"))
        {
            // Pantalla de la tele de la mesa: CctvController le pone la RenderTexture de las cámaras como mapa emisivo.
            // Aquí se deja ya con mapa emisivo (textura provisional) para que la variante _EMISSIVE_COLOR_MAP entre en la build.
            string ph = $"{MatDir}/UV/tv_screen_placeholder.png";
            if (!File.Exists(ph))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ph));
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                t.SetPixels32(Enumerable.Repeat(new Color32(8, 10, 9, 255), 16).ToArray());
                File.WriteAllBytes(ph, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(ph);
            }
            m.SetTexture("_EmissiveColorMap", Tex(ph));
            m.EnableKeyword("_EMISSIVE_COLOR_MAP");
            m.SetColor("_EmissiveColor", Color.white * DFLight.EmissionNits(0.9f));
            m.SetColor("_BaseColor", new Color(0.02f, 0.02f, 0.02f));
            m.SetFloat("_Smoothness", 0.85f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        HDShaderUtils.ResetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------------ Poly Haven

    /// <summary>Busca "nombre_diff_1k.jpg" (o "nombre*diff*") entre las imágenes extraídas y crea un HDRP/Lit con
    /// difuso, normal (nor_gl), máscara desde el ARM de Blender (AO/rugosidad/metal) y emisión si la hay.</summary>
    static Material PolyHavenMaterial(string name, string texDir, Shader lit)
    {
        // "boombox_001", "wall_clock_glass.002" → nombre del modelo de Poly Haven (copias de Blender).
        string baseName = System.Text.RegularExpressions.Regex.Replace(name, @"([._]\d{3})+$", "");
        if (baseName == "Bar Chair") baseName = "bar_chair_round_01";
        // PHExtra: imágenes que el FBX no incrusta (Blender las conecta a través de nodos intermedios);
        // se copian a mano desde blender/assets/<modelo>/textures (ARM: Assets/Textures/PHExtra/ARM).
        var files = new[] { texDir, "Assets/Textures/PHExtra", "Assets/Textures/PHExtra/ARM" }.Where(Directory.Exists).SelectMany(Directory.GetFiles)
            .Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/')).ToArray();
        var cmp = System.StringComparison.OrdinalIgnoreCase;
        string Find(string kind)
        {
            string exact = files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals($"{baseName}_{kind}_1k", cmp))
                        ?? files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals($"{baseName}_{kind}_2k", cmp))
                        ?? files.FirstOrDefault(f => Path.GetFileNameWithoutExtension(f).Equals($"{baseName}_{kind}", cmp));
            if (exact != null) return exact;
            // p. ej. cassette_player_tape -> cassette_player_tape_orangeblue_diff_1k (pero no la imagen del cristal).
            return files.FirstOrDefault(f =>
            {
                var n = Path.GetFileNameWithoutExtension(f);
                if (!n.StartsWith(baseName + "_", cmp) || !n.Contains("_" + kind)) return false;
                return !n.Substring(baseName.Length + 1).StartsWith("glass", cmp);
            });
        }
        string diff = Find("diff");
        if (diff == null) return null;
        string nor = Find("nor_gl");
        if (nor != null) PrepNormal(nor, false, 0f);
        string arm = Find("arm"), roughOnly = Find("roughness"), emis = Find("emissive") ?? Find("emission");
        Directory.CreateDirectory(MatDir + "/PH");
        string path = $"{MatDir}/PH/{Safe(name)}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(diff));
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_NormalMap", nor != null ? AssetDatabase.LoadAssetAtPath<Texture2D>(nor) : null);
        m.SetFloat("_NormalScale", 1f);
        bool glass = name.ToLowerInvariant().Contains("glass");
        string maskPath = null;
        if (arm != null || roughOnly != null)
        {
            maskPath = $"{MatDir}/PH/{Safe(name)}_mask.png";
            if (!File.Exists(maskPath) || NewerThan(new[] { arm, roughOnly }, maskPath))
            {
                if (arm != null) PackMaskFromArm(maskPath, arm);
                else PackMask(maskPath, null, null, roughOnly, false, 0f, 0.75f, cavityFromHeight: false);
            }
            AssetDatabase.ImportAsset(maskPath);
            PrepTexture(maskPath, false, TextureWrapMode.Repeat);
        }
        var mskT = Tex(maskPath);
        m.SetTexture("_MaskMap", mskT);
        if (mskT != null)
        {
            m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f);
            m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", glass ? 1f : 0.95f);
            m.SetFloat("_AORemapMin", 0f); m.SetFloat("_AORemapMax", 1f);
        }
        else
        {
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", glass ? 0.9f : 0.25f);
        }
        if (emis != null)
        {
            PrepTexture(emis, true, TextureWrapMode.Repeat);
            SetEmission(m, new[] { 1f, 0.9f, 0.75f }, 1.2f, Tex(emis));
        }
        else SetEmission(m, null, 0f);
        HDShaderUtils.ResetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssets();
        return m;
    }

    // ------------------------------------------------------------------ Texturas

    internal static void PrepTexture(string path, bool srgb, TextureWrapMode wrap, int maxSize = 1024)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        bool dirty = ti.sRGBTexture != srgb || ti.wrapMode != wrap || !ti.mipmapEnabled || ti.anisoLevel != 8 || ti.maxTextureSize != maxSize
                     || ti.textureType != TextureImporterType.Default;
        if (!dirty) return;
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = srgb;
        ti.wrapMode = wrap;
        ti.mipmapEnabled = true;
        ti.anisoLevel = 8;
        ti.maxTextureSize = maxSize;
        ti.SaveAndReimport();
    }

    /// <summary>Normal map; con fromHeight la imagen es una altura en gris que Unity convierte (bump).</summary>
    static void PrepNormal(string path, bool fromHeight, float bumpiness, bool flipGreen = false, int maxSize = 1024)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        bool dirty = ti.textureType != TextureImporterType.NormalMap || ti.convertToNormalmap != fromHeight || ti.maxTextureSize != maxSize
                     || (fromHeight && !Mathf.Approximately(ti.heightmapScale, bumpiness)) || ti.flipGreenChannel != flipGreen;
        if (!dirty) return;
        ti.textureType = TextureImporterType.NormalMap;
        ti.convertToNormalmap = fromHeight;
        if (fromHeight) { ti.heightmapScale = bumpiness; ti.normalmapFilter = TextureImporterNormalFilter.Sobel; }
        ti.flipGreenChannel = flipGreen;   // DirectX (−Y) → OpenGL (+Y), que es lo que espera Unity
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.mipmapEnabled = true;
        ti.anisoLevel = 8;
        ti.maxTextureSize = maxSize;
        ti.SaveAndReimport();
    }

    /// <summary>Lee una imagen del disco (png/jpg) a su tamaño, sin pasar por el importador.</summary>
    static Texture2D Load(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        if (!t.LoadImage(File.ReadAllBytes(path))) { Object.DestroyImmediate(t); return null; }
        return t;
    }

    /// <summary>Muestra un canal (0..1) de la imagen en las coordenadas normalizadas (bilineal).</summary>
    static float[] Channel(Texture2D t, int w, int h, int ch)
    {
        var res = new float[w * h];
        if (t == null) return null;
        var px = t.GetPixels32();
        int tw = t.width, th = t.height;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                // Caja: promedio del bloque de origen (reduce de 4K a 1K sin aliasing).
                int x0 = x * tw / w, x1 = Mathf.Max(x0 + 1, (x + 1) * tw / w);
                int y0 = y * th / h, y1 = Mathf.Max(y0 + 1, (y + 1) * th / h);
                int sum = 0, n = 0;
                for (int yy = y0; yy < y1; yy += Mathf.Max(1, (y1 - y0) / 2))
                    for (int xx = x0; xx < x1; xx += Mathf.Max(1, (x1 - x0) / 2))
                    {
                        var c = px[yy * tw + xx];
                        sum += ch == 0 ? c.r : ch == 1 ? c.g : ch == 2 ? c.b : c.a;
                        n++;
                    }
                res[y * w + x] = sum / (255f * n);
            }
        return res;
    }

    /// <summary>Desenfoque de caja separable (ventana recortada en los bordes).</summary>
    static float[] BoxBlur(float[] src, int w, int h, int r)
    {
        var tmp = new float[src.Length];
        var dst = new float[src.Length];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float acc = 0; int n = 0;
                for (int k = Mathf.Max(0, x - r); k <= Mathf.Min(w - 1, x + r); k++) { acc += src[y * w + k]; n++; }
                tmp[y * w + x] = acc / n;
            }
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                float acc = 0; int n = 0;
                for (int k = Mathf.Max(0, y - r); k <= Mathf.Min(h - 1, y + r); k++) { acc += tmp[k * w + x]; n++; }
                dst[y * w + x] = acc / n;
            }
        return dst;
    }
    static int Mod(int a, int n) => ((a % n) + n) % n;

    /// <summary>Empaqueta una máscara de HDRP (R metal, G AO, B máscara de detalle = 0, A suavidad) en PNG lineal.
    /// Sin mapa de metal usa metalConst; sin rugosidad, roughConst. cavityFromHeight: el "ao" es una altura y se
    /// convierte en oclusión de cavidades.</summary>
    internal static void PackMask(string outPath, string metal, string ao, string rough, bool roughIsSmooth, float metalConst, float roughConst, bool cavityFromHeight)
    {
        var tm = Load(metal); var ta = Load(ao); var tr = Load(rough);
        int w = 0, h = 0;
        foreach (var t in new[] { tm, ta, tr }) if (t != null) { w = Mathf.Max(w, t.width); h = Mathf.Max(h, t.height); }
        if (w == 0) { w = h = 4; }
        // Máscaras a 1K como mucho (las texturas PBR se importan a 1K).
        while (w > 1024 || h > 1024) { w /= 2; h /= 2; }
        var M = Channel(tm, w, h, 0); var A = Channel(ta, w, h, 0); var R = Channel(tr, w, h, 0);
        if (A != null && cavityFromHeight)
        {
            var blur = BoxBlur(A, w, h, Mathf.Max(2, w / 96));
            float lo = A.Min(), hi = Mathf.Max(lo + 1e-3f, A.Max());
            for (int i = 0; i < A.Length; i++)
            {
                float hgt = (A[i] - lo) / (hi - lo);
                float cav = Mathf.Clamp01(1f - Mathf.Max(0f, blur[i] - A[i]) * 6f);
                A[i] = Mathf.Lerp(0.55f, 1f, cav) * Mathf.Lerp(0.8f, 1f, hgt);
            }
        }
        var outT = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            float mt = M != null ? M[i] : metalConst;
            float a = A != null ? A[i] : 1f;
            float rg = R != null ? (roughIsSmooth ? 1f - R[i] : R[i]) : roughConst;
            px[i] = new Color32((byte)(Mathf.Clamp01(mt) * 255), (byte)(Mathf.Clamp01(a) * 255), 0, (byte)(Mathf.Clamp01(1f - rg) * 255));
        }
        outT.SetPixels32(px);
        File.WriteAllBytes(outPath, outT.EncodeToPNG());
        foreach (var t in new[] { tm, ta, tr, outT }) if (t != null) Object.DestroyImmediate(t);
    }

    /// <summary>ARM de Poly Haven/Blender (R = AO, G = rugosidad, B = metal) → máscara de HDRP.</summary>
    static void PackMaskFromArm(string outPath, string arm)
    {
        var t = Load(arm);
        if (t == null) return;
        int w = t.width, h = t.height;
        while (w > 1024 || h > 1024) { w /= 2; h /= 2; }
        var A = Channel(t, w, h, 0); var R = Channel(t, w, h, 1); var M = Channel(t, w, h, 2);
        var o = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
        var px = new Color32[w * h];
        for (int i = 0; i < px.Length; i++)
            px[i] = new Color32((byte)(M[i] * 255), (byte)(A[i] * 255), 0, (byte)((1f - R[i]) * 255));
        o.SetPixels32(px);
        File.WriteAllBytes(outPath, o.EncodeToPNG());
        Object.DestroyImmediate(t); Object.DestroyImmediate(o);
    }

    static Texture2D Tex(string path) => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);

    /// <summary>Color lineal de Blender a color de material (Unity los guarda en gamma y los pasa a lineal al shader).</summary>
    static Color Col(float[] c) => c != null && c.Length >= 3 ? new Color(c[0], c[1], c[2]).gamma : Color.white;

    static string Safe(string n)
    {
        var s = new System.Text.StringBuilder();
        foreach (var ch in n) s.Append(char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' ? ch : '_');
        return s.ToString();
    }
}
