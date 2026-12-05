using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Configuración de HDRP por código (sin abrir el editor):
///  - HDRP Asset (Assets/Settings/HDRP/DF_HDRP.asset) con SSAO, SSR, sombras de contacto, niebla volumétrica y sombras de alta calidad.
///  - Global Settings + Default Volume Profile de HDRP (los crea HDRP si faltan; aquí se ajustan).
///  - Perfiles de volumen del juego (Assets/Resources/Render): DF_Noche (oficina y paseo) y DF_CCTV (cámaras de seguridad).
///  - Ajustes que pide el HDRP Wizard (espacio lineal, lightmaps de alta calidad, Distance Shadowmask, SRP Batcher...).
///   Unity -batchmode -quit -projectPath &lt;proyecto&gt; -executeMethod DFHdrpSetup.Run
/// </summary>
public static class DFHdrpSetup
{
    public const string SettingsDir = "Assets/Settings/HDRP";
    public const string HdrpAssetPath = SettingsDir + "/DF_HDRP.asset";
    public const string ProfileDir = "Assets/Resources/Render";
    public const string NightProfilePath = ProfileDir + "/DF_Noche.asset";
    public const string CctvProfilePath = ProfileDir + "/DF_CCTV.asset";
    public const string UiProfilePath = ProfileDir + "/DF_UI.asset";

    [MenuItem("Dead Frequency/HDRP/Configurar HDRP")]
    public static void Run()
    {
        ConfigurePipeline();
        ReportWizard();
    }

    /// <summary>Crea o actualiza todo lo del pipeline. Idempotente: se llama desde ConfigureProject en cada montaje.</summary>
    public static HDRenderPipelineAsset ConfigurePipeline()
    {
        Directory.CreateDirectory(SettingsDir);
        Directory.CreateDirectory(ProfileDir);
        if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;

        // ---- HDRP Asset
        var asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(HdrpAssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(asset, HdrpAssetPath);
        }
        var s = asset.currentPlatformRenderPipelineSettings;
        s.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly;
        s.supportShadowMask = true;
        s.supportSSR = true;
        s.supportSSRTransparent = false;
        s.supportSSAO = true;
        s.supportSSGI = false;
        s.supportVolumetrics = true;
        s.supportVolumetricClouds = false;
        s.supportSubsurfaceScattering = true;
        s.supportDecals = true;
        s.supportMotionVectors = true;
        s.supportRayTracing = false;
        s.supportWater = false;
        s.supportDistortion = false;
        s.supportCustomPass = true;
        s.lightProbeSystem = RenderPipelineSettings.LightProbeSystem.LegacyLightProbes;
        s.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R16G16B16A16;
        s.supportDitheringCrossFade = true;
        // Sombras: atlas grande, filtrado alto (PCSS) para el flexo y los fluorescentes.
        var sh = s.hdShadowInitParams;
        // Medio en vez de Alto (PCSS): el filtrado Alto costaba ~1 ms de GPU; el usuario pide 200 fps.
        sh.punctualShadowFilteringQuality = HDShadowFilteringQuality.Medium;
        sh.directionalShadowFilteringQuality = HDShadowFilteringQuality.Medium;
        sh.areaShadowFilteringQuality = HDAreaShadowFilteringQuality.High;
        sh.punctualLightShadowAtlas.shadowAtlasResolution = 4096;   // 4 luces con sombra en tiempo real: sobra (64 MB)
        sh.punctualLightShadowAtlas.shadowAtlasDepthBits = DepthBits.Depth32;
        sh.areaLightShadowAtlas.shadowAtlasResolution = 1024;      // las de área van horneadas
        sh.maxShadowRequests = 64;
        // Atlas de sombras en caché (DFGraphics.CacheStaticShadows): lo estático se dibuja una vez.
        sh.cachedPunctualLightShadowAtlas = 8192;
        sh.cachedAreaLightShadowAtlas = 1024;
        sh.maxPunctualShadowMapResolution = 4096;
        sh.supportContactShadows = true;
        sh.supportScreenSpaceShadows = false;
        s.hdShadowInitParams = sh;
        // Escalado DLSS (RTX) en modo rendimiento; sin NVIDIA, STP al 58 %. Objetivo del usuario: 200 fps.
        var dr = s.dynamicResolutionSettings;
        dr.enabled = true;
        dr.dynResType = DynamicResolutionType.Hardware;
        dr.advancedUpscalersByPriority = new List<AdvancedUpscalers> { AdvancedUpscalers.DLSS, AdvancedUpscalers.STP };
        dr.advancedUpscalerNames = new List<string> { "DLSS", "STP" };
        dr.DLSSUseOptimalSettings = true;
        dr.DLSSPerfQualitySetting = 0;   // UnityEngine.NVIDIA.DLSSQuality.MaximumPerformance
        dr.DLSSInjectionPoint = DynamicResolutionHandler.UpsamplerScheduleType.BeforePost;
        dr.forceResolution = false;   // el % lo da DFGraphics (ajuste del jugador)
        dr.forcedPercentage = 100f;
        dr.minPercentage = 33f; dr.maxPercentage = 100f;
        s.dynamicResolutionSettings = dr;
        asset.currentPlatformRenderPipelineSettings = s;
        // SRP Batcher (lo pide el Wizard; campo interno, activo por defecto).
        typeof(HDRenderPipelineAsset).GetField("enableSRPBatcher", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(asset, true);
        // CPU (objetivo 200 fps): la tarjeta dibuja los objetos estáticos por instancias (GPU Resident Drawer, necesita
        // conservar las variantes BRG) y el envío de comandos se reparte en hilos (Graphics Jobs, DX12).
        asset.gpuResidentDrawerMode = GPUResidentDrawerMode.InstancedDrawing;
        var gs = new SerializedObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset"));
        var brg = gs.FindProperty("m_BrgStripping");
        if (brg != null) { brg.intValue = 2; gs.ApplyModifiedPropertiesWithoutUndo(); }   // 2 = conservar todas
        PlayerSettings.graphicsJobs = true;
        PlayerSettings.graphicsJobMode = GraphicsJobMode.Split;
        EditorUtility.SetDirty(asset);

        // ---- Pipeline activo en Graphics y en todos los niveles de calidad
        GraphicsSettings.defaultRenderPipeline = asset;
        int cur = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowmaskMode = ShadowmaskMode.DistanceShadowmask;
            QualitySettings.antiAliasing = 0;   // HDRP usa TAA/SMAA por cámara
        }
        QualitySettings.SetQualityLevel(cur, false);

        // ---- Lightmaps en alta calidad (HDR): lo pide el Wizard y evita bandas en zonas oscuras.
        foreach (var bt in new[] { BuildTarget.StandaloneWindows64, BuildTarget.StandaloneWindows, BuildTarget.StandaloneLinux64, BuildTarget.StandaloneOSX,
                                   BuildTarget.Android, BuildTarget.iOS, BuildTarget.Switch, BuildTarget.Switch2, BuildTarget.WSAPlayer })
            SetLightmapEncodingHigh(bt);

        // ---- Global Settings + Default Volume Profile (HDRP los crea al asegurarse; método interno).
        EnsureGlobalSettings();
        ConfigureDefaultVolumeProfile();

        // ---- Perfiles del juego
        BuildNightProfile();
        BuildCctvProfile();
        BuildUiProfile();
        EnsureCctvLayer();

        AssetDatabase.SaveAssets();
        Debug.Log("[DF-HDRP] Pipeline configurado: " + HdrpAssetPath);
        return asset;
    }

    static void SetLightmapEncodingHigh(BuildTarget target)
    {
        try
        {
            var ps = typeof(PlayerSettings);
            var set = ps.GetMethod("SetLightmapEncodingQualityForPlatform", BindingFlags.Static | BindingFlags.NonPublic);
            var qType = ps.Assembly.GetType("UnityEditor.LightmapEncodingQuality");
            if (set == null || qType == null) { Debug.LogWarning("[DF-HDRP] No encuentro SetLightmapEncodingQualityForPlatform"); return; }
            set.Invoke(null, new object[] { target, Enum.ToObject(qType, 2) });   // 2 = High
        }
        catch (Exception e) { Debug.LogWarning("[DF-HDRP] Codificación de lightmaps: " + e.Message); }
    }

    static void EnsureGlobalSettings()
    {
        var t = typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.HighDefinition.HDRenderPipelineGlobalSettings");
        var ensure = t?.GetMethod("Ensure", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (ensure == null) { Debug.LogWarning("[DF-HDRP] No encuentro HDRenderPipelineGlobalSettings.Ensure"); return; }
        var gs = ensure.Invoke(null, new object[] { true }) as UnityEngine.Object;
        // Inicializa el Default Volume Profile y los perfiles de difusión si aún no existen.
        var init = t.GetMethod("InitializeDefaultVolumeProfile", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (gs != null && init != null) { init.Invoke(gs, null); EditorUtility.SetDirty(gs); }
        Debug.Log("[DF-HDRP] Global Settings: " + (gs != null ? AssetDatabase.GetAssetPath(gs) : "(no creado)"));
    }

    /// <summary>Default Volume Profile: base neutra para cualquier cámara sin volumen propio (menú, intro). Sin cielo azul.</summary>
    static void ConfigureDefaultVolumeProfile()
    {
        if (!GraphicsSettings.TryGetRenderPipelineSettings<HDRPDefaultVolumeProfileSettings>(out var dv) || dv.volumeProfile == null)
        {
            Debug.LogWarning("[DF-HDRP] Sin Default Volume Profile");
            return;
        }
        var p = dv.volumeProfile;
        var exp = Get<Exposure>(p);
        exp.mode.Override(ExposureMode.Fixed);
        exp.fixedExposure.Override(DFLight.NightEV100);
        var ve = Get<VisualEnvironment>(p);
        ve.skyType.Override((int)SkyType.Gradient);
        ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        GradientNight(Get<GradientSky>(p));
        var tm = Get<Tonemapping>(p);
        tm.mode.Override(TonemappingMode.ACES);
        EditorUtility.SetDirty(p);
        Debug.Log("[DF-HDRP] Default Volume Profile: " + AssetDatabase.GetAssetPath(p));
    }

    /// <summary>Cielo/ambiente de la noche: degradado casi negro y frío (sustituye al ambiente plano del Built-in).</summary>
    static void GradientNight(GradientSky g)
    {
        // Nits a la exposición de la noche: ≈ el ambiente 0,035 que había en Built-in.
        float k = DFLight.EmissionNits(1f);
        g.top.Override(new Color(0.030f, 0.032f, 0.045f) * k);
        g.middle.Override(new Color(0.030f, 0.030f, 0.038f) * k);
        g.bottom.Override(new Color(0.018f, 0.017f, 0.020f) * k);
        g.gradientDiffusion.Override(1.5f);
    }

    public static T Get<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (!p.TryGet<T>(out var c)) c = p.Add<T>(false);
        c.active = true;
        return c;
    }

    static VolumeProfile LoadOrCreateProfile(string path)
    {
        var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (p == null)
        {
            p = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(p, path);
        }
        return p;
    }

    static void SaveProfile(VolumeProfile p)
    {
        // Los componentes deben ser sub-assets del perfil para que se guarden con él.
        foreach (var c in p.components)
            if (c != null && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(c)))
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, p);
            }
        EditorUtility.SetDirty(p);
    }

    /// <summary>Oficina y paseo de noche: ACES, bloom, viñeta, grano, gradación fría/cálida, SSAO, SSR, sombras de contacto
    /// y niebla volumétrica ligera (los rayos del flexo y de los fluorescentes).</summary>
    public static VolumeProfile BuildNightProfile()
    {
        var p = LoadOrCreateProfile(NightProfilePath);

        var exp = Get<Exposure>(p);
        exp.mode.Override(ExposureMode.Fixed);           // exposición fija: la oscuridad es parte del juego
        exp.fixedExposure.Override(DFLight.NightEV100);
        exp.compensation.Override(0f);                   // el brillo del jugador va en post-exposure (DFBrightness)

        var tm = Get<Tonemapping>(p);
        tm.mode.Override(TonemappingMode.ACES);

        var bloom = Get<Bloom>(p);
        bloom.threshold.Override(0.9f);
        bloom.intensity.Override(0.22f);
        bloom.scatter.Override(0.68f);
        bloom.quality.Override(2);

        var vig = Get<Vignette>(p);
        vig.mode.Override(VignetteMode.Procedural);
        vig.color.Override(Color.black);
        vig.intensity.Override(0.36f);
        vig.smoothness.Override(0.42f);
        vig.roundness.Override(0.9f);

        var fg = Get<FilmGrain>(p);
        fg.type.Override(FilmGrainLookup.Medium3);
        fg.intensity.Override(0.22f);
        fg.response.Override(0.75f);

        var ca = Get<ColorAdjustments>(p);
        ca.contrast.Override(8f);
        ca.saturation.Override(-12f);                    // cálido pero menos saturado (v1.0)
        // postExposure NO se toca aquí: lo pone el volumen de brillo del jugador.

        var st = Get<SplitToning>(p);
        st.shadows.Override(new Color(0.40f, 0.48f, 0.60f));      // sombras frías
        st.highlights.Override(new Color(0.57f, 0.53f, 0.47f));   // altas luces cálidas (flexo), tinte moderado
        st.balance.Override(-10f);

        var ssao = Get<ScreenSpaceAmbientOcclusion>(p);
        ssao.quality.Override(2);
        ssao.intensity.Override(1.1f);
        ssao.radius.Override(1.1f);
        ssao.directLightingStrength.Override(0.25f);

        var ssr = Get<ScreenSpaceReflection>(p);
        ssr.enabled.Override(true);
        ssr.quality.Override(1);

        var cs = Get<ContactShadows>(p);
        cs.enable.Override(true);
        cs.length.Override(0.12f);
        cs.opacity.Override(0.9f);
        cs.maxDistance.Override(15f);
        cs.quality.Override(2);

        var ms = Get<MicroShadowing>(p);
        ms.enable.Override(true);
        ms.opacity.Override(0.8f);

        var shadows = Get<HDShadowSettings>(p);
        shadows.maxShadowDistance.Override(35f);

        var fog = Get<Fog>(p);
        fog.enabled.Override(true);
        fog.colorMode.Override(FogColorMode.ConstantColor);
        fog.color.Override(new Color(0.004f, 0.004f, 0.006f));
        fog.meanFreePath.Override(22f);                  // niebla ligera (antes: exp² 0,03)
        fog.baseHeight.Override(-3f);
        fog.maximumHeight.Override(8f);
        fog.maxFogDistance.Override(60f);
        fog.enableVolumetricFog.Override(true);
        fog.albedo.Override(new Color(0.82f, 0.82f, 0.85f));
        fog.anisotropy.Override(0.55f);                  // dispersión hacia delante: conos de luz visibles
        fog.globalLightProbeDimmer.Override(0.25f);
        fog.depthExtent.Override(28f);
        fog.quality.Override(2);
        fog.denoisingMode.Override(FogDenoisingMode.Both);

        var ve = Get<VisualEnvironment>(p);
        ve.skyType.Override((int)SkyType.Gradient);
        ve.skyAmbientMode.Override(SkyAmbientMode.Dynamic);
        GradientNight(Get<GradientSky>(p));

        SaveProfile(p);
        return p;
    }

    /// <summary>Cámaras de seguridad: vídeo viejo, contraste alto, desaturado, sin viñeta ni grano (el ruido lo pinta CctvController).</summary>
    public static VolumeProfile BuildCctvProfile()
    {
        var p = LoadOrCreateProfile(CctvProfilePath);
        var exp = Get<Exposure>(p);
        exp.mode.Override(ExposureMode.Fixed);
        exp.fixedExposure.Override(DFLight.NightEV100 - 0.35f);   // un poco más clara (antes exposición 0,7 + luz de relleno)
        Get<Tonemapping>(p).mode.Override(TonemappingMode.ACES);
        var ca = Get<ColorAdjustments>(p);
        ca.contrast.Override(38f);
        ca.saturation.Override(-55f);
        var vig = Get<Vignette>(p);
        vig.intensity.Override(0f);
        var fg = Get<FilmGrain>(p);
        fg.intensity.Override(0f);
        var st = Get<SplitToning>(p);
        st.shadows.Override(new Color(0.5f, 0.5f, 0.5f));
        st.highlights.Override(new Color(0.5f, 0.5f, 0.5f));
        st.balance.Override(0f);
        var bloom = Get<Bloom>(p);
        bloom.intensity.Override(0.3f);
        bloom.threshold.Override(0.8f);
        var chr = Get<ChromaticAberration>(p);
        chr.intensity.Override(0.18f);
        SaveProfile(p);
        return p;
    }

    /// <summary>Escenas de solo interfaz (menú, intro, interludio): sin postproceso caro.</summary>
    public static VolumeProfile BuildUiProfile()
    {
        var p = LoadOrCreateProfile(UiProfilePath);
        var exp = Get<Exposure>(p);
        exp.mode.Override(ExposureMode.Fixed);
        exp.fixedExposure.Override(DFLight.NightEV100);
        Get<Tonemapping>(p).mode.Override(TonemappingMode.None);
        Get<Fog>(p).enabled.Override(false);
        var ve = Get<VisualEnvironment>(p);
        ve.skyType.Override(0);
        SaveProfile(p);
        return p;
    }

    /// <summary>Capa propia para el volumen de la CCTV (solo la ve la cámara de seguridad).</summary>
    static void EnsureCctvLayer()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        var el = layers.GetArrayElementAtIndex(DFRender.CctvVolumeLayer);
        if (el.stringValue != DFRender.CctvVolumeLayerName)
        {
            el.stringValue = DFRender.CctvVolumeLayerName;
            tm.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ------------------------------------------------------------------ Escenas

    /// <summary>Volumen global de la noche + volumen de la CCTV (en su capa) + cielo de iluminación estática para el horneado.</summary>
    public static void AddNightVolumes()
    {
        var night = AssetDatabase.LoadAssetAtPath<VolumeProfile>(NightProfilePath) ?? BuildNightProfile();
        var cctv = AssetDatabase.LoadAssetAtPath<VolumeProfile>(CctvProfilePath) ?? BuildCctvProfile();

        var go = new GameObject("DF_Volumen_Noche");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10;
        v.sharedProfile = night;
        // Iluminación de entorno del horneado (lightmaps y sondas) = el mismo cielo nocturno.
        var sls = go.AddComponent<StaticLightingSky>();
        sls.profile = night;
        sls.staticLightingSkyUniqueID = (int)SkyType.Gradient;

        var cgo = new GameObject("DF_Volumen_CCTV");
        cgo.layer = DFRender.CctvVolumeLayer;
        var cv = cgo.AddComponent<Volume>();
        cv.isGlobal = true;
        cv.priority = 20;
        cv.sharedProfile = cctv;
    }

    /// <summary>Volumen para las escenas de solo interfaz.</summary>
    public static void AddUiVolume()
    {
        var ui = AssetDatabase.LoadAssetAtPath<VolumeProfile>(UiProfilePath) ?? BuildUiProfile();
        var go = new GameObject("DF_Volumen_UI");
        var v = go.AddComponent<Volume>();
        v.isGlobal = true;
        v.priority = 10;
        v.sharedProfile = ui;
    }

    // ------------------------------------------------------------------ Diagnóstico

    /// <summary>Comprueba las entradas del HDRP Wizard que aplican a este proyecto (sin DXR) y las escribe en el log.</summary>
    [MenuItem("Dead Frequency/HDRP/Informe del Wizard")]
    public static void ReportWizard()
    {
        var sb = new StringBuilder();
        try
        {
            var wt = typeof(HDRenderPipelineAsset).Assembly.GetType("UnityEditor.Rendering.HighDefinition.HDWizard")
                  ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Rendering.HighDefinition.HDWizard")).FirstOrDefault(x => x != null);
            if (wt == null) { Debug.LogWarning("[DF-HDRP] No encuentro HDWizard"); return; }
            var w = ScriptableObject.CreateInstance(wt);
            foreach (var m in wt.GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)
                         .Where(m => m.Name.StartsWith("Is") && m.Name.EndsWith("Correct") && m.ReturnType == typeof(bool) && m.GetParameters().Length == 0)
                         .Where(m => !m.Name.Contains("DXR") && !m.Name.Contains("VR") && !m.Name.Contains("XR")))
            {
                string r;
                try { r = (bool)m.Invoke(m.IsStatic ? null : w, null) ? "OK" : "AVISO"; }
                catch (Exception e) { r = "error: " + (e.InnerException?.Message ?? e.Message); }
                sb.AppendLine($"  {m.Name}: {r}");
            }
            UnityEngine.Object.DestroyImmediate(w);
        }
        catch (Exception e) { sb.AppendLine("  (fallo) " + e.Message); }
        Debug.Log("[DF-HDRP] Wizard:\n" + sb);
        File.WriteAllText("Logs/hdrp_wizard.txt", sb.ToString());
    }

    /// <summary>Inventario de luces + capturas de la oficina (DFDiag) en Capturas/HDRP_diag, sin compilar el juego.</summary>
    public static void Diag()
    {
        DumpLights();
        System.Environment.SetEnvironmentVariable("DF_DIAG_OUT", "Capturas/HDRP_diag");
        DFDiag.CaptureOffice();
    }

    /// <summary>Lista las luces de la escena de la noche (nombre, tipo, intensidad, unidades) para revisar el ajuste.</summary>
    public static void DumpLights()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Noche.unity");
        var sb = new StringBuilder();
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(l => l.name))
            sb.AppendLine($"{l.name}\t{l.type}\t{l.lightmapBakeType}\tI={l.intensity:F3}\t{l.lightUnit}\tr={l.range:F1}\tang={l.spotAngle:F0}\tcol={l.color}\tpos={l.transform.position:F2}\tsh={l.shadows}\tsize={l.areaSize}\thd={(l.GetComponent<HDAdditionalLightData>() != null)}");
        // Materiales con shader que HDRP no puede pintar (salen en rosa).
        sb.AppendLine("---- Shaders no HDRP:");
        foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var m in r.sharedMaterials)
                if (m == null) sb.AppendLine($"{r.name}\t(material nulo)");
                else if (!(m.shader.name.StartsWith("HDRP/") || m.shader.name.StartsWith("DeadFrequency/") || m.shader.name.StartsWith("Shader Graphs/")) || !m.shader.isSupported)
                    sb.AppendLine($"{r.name}\t{m.name}\t{m.shader.name}\t{AssetDatabase.GetAssetPath(m)}");
        File.WriteAllText("Logs/hdrp_luces.txt", sb.ToString());
        Debug.Log("[DF-HDRP] Luces en Logs/hdrp_luces.txt");
    }
}
