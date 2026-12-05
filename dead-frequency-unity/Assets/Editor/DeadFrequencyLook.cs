using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

/// <summary>
/// Aspecto de la noche en HDRP: luces en unidades físicas (candelas / nits), sombras PCSS en el flexo y los fluorescentes,
/// GI horneada (lightmaps direccionales + light probes + sondas de reflejos HDRP) y volúmenes de postproceso
/// (DFHdrpSetup). SetupNight1 / SetupScene llaman a ConfigureProject/ConfigureScene/Bake.
/// Bake suelto: -executeMethod DeadFrequencyLook.BakeNight
/// </summary>
public static class DeadFrequencyLook
{
    const string StationPath = "Assets/Station/estacion.fbx";
    const string LightingAsset = "Assets/Scenes/NocheLighting.lighting";

    /// <summary>Luces del pasillo que el juego enciende/apaga (A/D): tiempo real (no se hornean).</summary>
    static bool IsHall(string n) => n.StartsWith("HallLight_") || n.StartsWith("HallFill_");

    /// <summary>Flexo de la oficina: luz principal con sombra en tiempo real.</summary>
    static bool IsDeskLamp(string n) => n == "lamp_spot";

    /// <summary>Fluorescentes (tubos): fríos, parpadean (DFFluorescent) y dan rayos en la niebla volumétrica.</summary>
    static bool IsFluorescent(Light l) =>
        l.name.ToLowerInvariant().Contains("fluo") || l.name.ToLowerInvariant().Contains("tube") || l.name.ToLowerInvariant().Contains("neon_office");

    /// <summary>Retoque de intensidad por luz sobre la normalización /40 de DeadFrequencyBuild (valores "Built-in").</summary>
    public static float IntensityScale(Light l)
    {
        if (IsDeskLamp(l.name)) return 0.45f;
        if (l.name == "lamp_bounce") return 0.6f;   // está dentro del brazo del flexo
        if (IsHall(l.name)) return 1f;
        if (l.type == LightType.Rectangle || l.type == LightType.Disc) return 1.5f;
        return 1.8f;
    }

    /// <summary>Ajuste fino sobre la conversión física (DFLight) por grupo de luces, para el aspecto de oficina de noche.</summary>
    static float PhysicalTrim(Light l)
    {
        if (IsDeskLamp(l.name)) return 1.25f;            // charco de luz cálida sobre la mesa
        if (l.name == "lamp_bounce") return 0.5f;
        if (IsHall(l.name)) return 1.0f;
        // Resto de la estación (paseo/cámaras): algo más que la conversión directa, para que las salas se lean.
        if (l.type == LightType.Rectangle || l.type == LightType.Disc) return 1.3f;
        return 1.35f;
    }

    const float LampBakeIntensity = 1.4f;

    static readonly string[] DecalPrefixes = { "grime_", "peel_", "stain_", "ceil_stain_", "drips_", "mold_", "floor_wear_",
        "ar_ceiling_stain", "ar_curtain_floor_dust",     // + decals del archivo v1
        "pw_scuff", "pw_grime", "pw_puddle", "pw_drips", "pw_mold", "pe_wear", "pe_confeti",   // + pasillos v1
        "ante_scuff", "ante_grime", "ante_drips", "ante_mold",                                // + antesalas v1
        "st_carpet_stain", "st_stage_wear", "st_back_mold", "st_ticket", "st_guion", "st_coat", "ct_stain", "ct_soot",
        "ct_registro_floor", "ct_nota_corta", "v_leaves", "v_mold", "v_stain", "v_cinta_gc", "v_cerrado", "v_newspaper",
        "gn_oil", "gn_soot", "gn_fuse_names", "gn_peligro", "gn_nota", "an_oil", "an_soot", "an_placa", "an_nota_fase",
        "as_pintada", "as_mold", "as_puddle" };                                               // + salas v1

    /// <summary>Decals de la oficina v1: objetos grime_/peel_/stain_/... o materiales decal_*.</summary>
    static bool IsDecal(string objName, string matsLower) =>
        DecalPrefixes.Any(p => objName.StartsWith(p)) || matsLower.Split(' ').Any(m => m.StartsWith("decal_"));

    public static void ConfigureProject()
    {
        DFHdrpSetup.ConfigurePipeline();
        AssetDatabase.SaveAssets();
    }

    /// <summary>UV de lightmap para la estación (las mallas de Blender no traen un segundo canal útil).</summary>
    public static void ConfigureStationImport()
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(StationPath);
        if (imp == null) return;
        if (imp.generateSecondaryUV && Mathf.Approximately(imp.secondaryUVPackMargin, 6f)) return;
        imp.generateSecondaryUV = true;
        imp.secondaryUVHardAngle = 80f;
        imp.secondaryUVAngleDistortion = 10f;
        imp.secondaryUVAreaDistortion = 20f;
        imp.secondaryUVPackMargin = 6f;
        var t = System.Diagnostics.Stopwatch.StartNew();
        imp.SaveAndReimport();
        Debug.Log($"[DF] UV2 de la estación generadas en {t.Elapsed.TotalSeconds:F0} s");
    }

    /// <summary>Luz de HDRP con la intensidad heredada (Built-in) convertida a unidades físicas.</summary>
    static HDAdditionalLightData Physical(Light l, float legacy)
    {
        var hd = DFLight.Ensure(l);
        l.enableSpotReflector = false;
        l.lightUnit = l.type == LightType.Rectangle || l.type == LightType.Disc ? LightUnit.Nits : LightUnit.Candela;
        l.intensity = DFLight.FromLegacy(l, legacy) * PhysicalTrim(l);
        l.useColorTemperature = false;
        return hd;
    }

    static void SoftShadows(Light l, HDAdditionalLightData hd, int res, float radius, bool contact)
    {
        l.shadows = LightShadows.Soft;
        l.shadowStrength = 1f;
        l.shapeRadius = radius;                    // radio de la fuente: penumbra de PCSS
        hd.SetShadowResolutionOverride(true);
        hd.SetShadowResolution(res);
        hd.SetShadowNearPlane(0.05f);
        hd.SetPCSSParams(24, 32, 0.01f, 1f);
        hd.useContactShadow.useOverride = true;
        hd.useContactShadow.@override = contact;
        hd.shadowUpdateMode = ShadowUpdateMode.EveryFrame;
    }

    /// <summary>Luces, estáticos, sondas, volúmenes y cámara de la escena abierta (con la estación ya instanciada).</summary>
    public static void ConfigureScene(GameObject station, Camera officeCam)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(station))
            PrefabUtility.UnpackPrefabInstance(station, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        // Paneles negros de relleno de la versión sin pasillos (corr_gap*): en la estación conectada tapan el hueco
        // de la antesala al pasillo (se veían como una placa gris y no dejaban pasar).
        foreach (var t in station.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("corr_gap")).ToList())
            Object.DestroyImmediate(t.gameObject);

        // ---- Luces (intensidad heredada ya normalizada por DeadFrequencyBuild → unidades físicas)
        int nRt = 0, nBaked = 0, nMixed = 0;
        foreach (var l in station.GetComponentsInChildren<Light>(true))
        {
            string n = l.name;
            float legacy = l.intensity;
            l.bounceIntensity = 1f;
            var hd = Physical(l, legacy);
            hd.volumetricDimmer = 0f;
            if ((l.type == LightType.Rectangle || l.type == LightType.Disc) && n != "ceiling_fluo")
            {
                // Paneles y tubos de área: horneados (rebote suave en toda la estación).
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.shadows = LightShadows.Soft;
                nBaked++;
                continue;
            }
            l.range = Mathf.Max(l.range, 6f);
            if (n == "ceiling_fluo")
            {
                // Fluorescente del techo de la oficina (v1): directa en tiempo real (parpadea, DFFluorescent; rayos en la
                // niebla) e indirecta horneada.
                l.lightmapBakeType = LightmapBakeType.Mixed;
                SoftShadows(l, hd, 1024, 0.1f, true);
                hd.volumetricDimmer = 2f;
                hd.affectsVolumetric = true;
                if (l.GetComponent<DFFluorescent>() == null) l.gameObject.AddComponent<DFFluorescent>();
                nMixed++;
                continue;
            }
            if (IsHall(n))
            {
                // Fluorescente del pasillo (A/D): frío, tiempo real, parpadea (OfficeController) y da rayos en la niebla.
                l.lightmapBakeType = LightmapBakeType.Realtime;
                bool main = n.StartsWith("HallLight_");
                if (main) SoftShadows(l, hd, 1024, 0.15f, true);
                else l.shadows = LightShadows.None;
                hd.volumetricDimmer = main ? 1.2f : 0.4f;
                hd.affectsVolumetric = true;
                nRt++;
            }
            else if (IsDeskLamp(n))
            {
                // Flexo: cálido, sombra suave de alta resolución + sombras de contacto; mixto (indirecta horneada).
                l.lightmapBakeType = LightmapBakeType.Mixed;
                SoftShadows(l, hd, 2048, 0.035f, true);
                hd.volumetricDimmer = 2.6f;
                hd.affectsVolumetric = true;
                nMixed++;
            }
            else if (n == "lamp_bounce")
            {
                // Rebote del flexo: está dentro del brazo; horneada quemaría el brazo (atenuación 1/d² a 0 cm).
                l.lightmapBakeType = LightmapBakeType.Realtime;
                l.shadows = LightShadows.None;
                nRt++;
            }
            else
            {
                // Resto de la estación: directa + indirecta horneadas con sombra suave (oclusión real entre salas).
                l.lightmapBakeType = LightmapBakeType.Baked;
                l.shadows = LightShadows.Soft;
                l.shapeRadius = 0.12f;
                nBaked++;
            }
        }
        Debug.Log($"[DF] Luces HDRP: {nRt} tiempo real, {nMixed} mixtas, {nBaked} horneadas (EV100 {DFLight.NightEV100})");

        // ---- Luz del flexo para el horneado: sustituye a la bombilla emisiva (que queda fuera del bake) justo
        // delante de la pantalla, para que caliente la sala y dé rincones oscuros como en Cycles.
        var spotL = station.GetComponentsInChildren<Light>(true).FirstOrDefault(l => IsDeskLamp(l.name));
        if (spotL != null)
        {
            var g = new GameObject("lamp_bake");
            g.transform.SetParent(spotL.transform.parent, false);
            g.transform.position = spotL.transform.position + spotL.transform.forward * 0.14f;
            var hd = g.AddHDLight(LightType.Point);
            var bl = g.GetComponent<Light>();
            bl.color = new Color(1f, 0.74f, 0.48f);
            bl.lightUnit = LightUnit.Candela;
            bl.intensity = DFLight.Candela(LampBakeIntensity);
            bl.range = 7f;
            bl.lightmapBakeType = LightmapBakeType.Baked;
            bl.shadows = LightShadows.Soft;
            bl.shapeRadius = 0.04f;
            bl.bounceIntensity = 1f;
        }

        // ---- Estáticos (las persianas se mueven; se iluminan con light probes)
        var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic;
        var moving = new HashSet<Transform>();
        foreach (var t in station.GetComponentsInChildren<Transform>(true))
            // Persianas y el cajón de la mesa (se desliza en la fase 2 del guion, con el walkie-talkie dentro).
            if (t.name.StartsWith("Shutter_") || t.name.StartsWith("Curtain_") || t.name == "Drawer_desk") foreach (var c in t.GetComponentsInChildren<Transform>(true)) moving.Add(c);
        int lm = 0, lp = 0, noShadow = 0, decals = 0;
        var bakedLights = station.GetComponentsInChildren<Light>(true).Where(l => l.lightmapBakeType != LightmapBakeType.Realtime)
            .Select(l => l.transform.position).ToArray();
        foreach (var r in station.GetComponentsInChildren<MeshRenderer>(true))
        {
            string mats = string.Join(" ", r.sharedMaterials.Where(m => m != null).Select(m => m.name.ToLowerInvariant()));
            // Volúmenes de niebla de Blender (cajas que envuelven la sala): en Unity solo tapan la luz al hornear.
            if (r.name.ToLowerInvariant().Contains("haze") || mats.Contains("haze"))
            {
                r.enabled = false;
                // Su colisión encerraba la oficina (no se podía salir en el paseo).
                foreach (var col in r.GetComponents<Collider>()) Object.DestroyImmediate(col);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                continue;
            }
            // Decals de la oficina v1 (mallas transparentes a 1–2 mm de la pared): sin colisión, sin sombra y fuera del
            // horneado (si no, tapan el lightmap de la pared que tienen detrás).
            if (IsDecal(r.name, mats))
            {
                foreach (var col in r.GetComponents<Collider>()) Object.DestroyImmediate(col);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                decals++;
                continue;
            }
            // El flexo: su bombilla emisiva (material del FBX) a 0 cm del brazo y de la mesa quemaba el lightmap.
            // Se queda fuera del horneado; su luz la da el foco en tiempo real.
            if (moving.Contains(r.transform) || r.name.StartsWith("desk_lamp"))
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                continue;
            }
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
            float size = r.bounds.size.magnitude;
            if (size < 0.35f)
            {
                // Objetos pequeños: aportan al rebote pero reciben de las sondas (lightmap más limpio).
                r.receiveGI = ReceiveGI.LightProbes;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                lp++;
            }
            else
            {
                r.receiveGI = ReceiveGI.Lightmaps;
                r.scaleInLightmap = size > 6f ? 0.6f : 1f;
                lm++;
            }
            r.shadowCastingMode = ShadowCastingMode.On;
            // Cristales, globos y las carcasas que envuelven una bombilla no deben tapar su propia luz.
            var bb = r.bounds; bb.Expand(0.1f);
            if (mats.Contains("glass") || mats.Contains("globe") || (!r.name.StartsWith("desk_lamp") && bakedLights.Any(p => bb.Contains(p) && r.bounds.size.magnitude < 2.5f)))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                noShadow++;
            }
        }
        Debug.Log($"[DF] Estáticos: {lm} con lightmap, {lp} con sondas, {moving.Count} móviles, {noShadow} sin sombra (lámparas/cristal), {decals} decals");

        // ---- Ambiente: en HDRP lo dan el cielo nocturno del volumen (degradado casi negro) y el horneado.
        RenderSettings.fog = false;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        DFHdrpSetup.AddNightVolumes();

        // ---- Fluorescentes de la estación: parpadeo en ejecución (solo los de tiempo real).
        foreach (var l in station.GetComponentsInChildren<Light>(true).Where(l => IsFluorescent(l) && l.lightmapBakeType != LightmapBakeType.Baked))
            if (l.GetComponent<DFFluorescent>() == null) l.gameObject.AddComponent<DFFluorescent>();

        // ---- Sondas de luz por toda la estación (para animatrónicos, persianas y objetos pequeños)
        Physics.SyncTransforms();
        var bounds = new Bounds(station.transform.position, Vector3.zero);
        foreach (var r in station.GetComponentsInChildren<MeshRenderer>(true)) bounds.Encapsulate(r.bounds);
        var pts = new List<Vector3>();
        const float step = 1.2f;
        for (float x = bounds.min.x + 0.3f; x <= bounds.max.x; x += step)
            for (float z = bounds.min.z + 0.3f; z <= bounds.max.z; z += step)
            {
                // Suelo bajo el punto y techo encima: dentro del edificio.
                foreach (float hgt in new[] { 0.35f, 1.25f, 2.2f })
                {
                    var p0 = new Vector3(x, 0f, z);
                    if (!Physics.Raycast(p0 + Vector3.up * 0.2f, Vector3.down, out var floor, 3f)) continue;
                    var p = new Vector3(x, floor.point.y + hgt, z);
                    if (!Physics.Raycast(p, Vector3.up, 6f)) continue;
                    if (Physics.CheckSphere(p, 0.12f)) continue;
                    pts.Add(p);
                }
            }
        // Más densidad alrededor de la oficina (puertas y escritorio).
        for (float x = -3f; x <= 3f; x += 0.75f)
            for (float z = -3f; z <= 2f; z += 0.75f)
                foreach (float y in new[] { 0.6f, 1.4f })
                {
                    var p = new Vector3(x, y, z);
                    if (!Physics.CheckSphere(p, 0.08f)) pts.Add(p);
                }
        var probesGo = new GameObject("LightProbes");
        var lpg = probesGo.AddComponent<LightProbeGroup>();
        lpg.probePositions = pts.ToArray();
        Debug.Log($"[DF] Light probes: {pts.Count}");

        // ---- Sondas de reflejos HDRP (horneadas, proyección de caja): oficina + una por cámara de seguridad.
        AddProbe("ReflejosOficina", new Vector3(0f, 1.4f, -0.6f), new Vector3(6.5f, 3.2f, 5.5f), 256, 10);
        foreach (var t in station.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("CCTV_")))
        {
            Vector3 p = t.position; p.y = Mathf.Max(1.4f, p.y - 1.2f);
            AddProbe("Reflejos_" + t.name, p, new Vector3(12f, 6f, 12f), 128, 0);
        }

        // ---- Cámara del jugador
        if (officeCam != null) DFRender.SetupPlayerCamera(officeCam);

        // ---- Ajustes del horneado
        var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingAsset);
        if (ls == null) { ls = new LightingSettings(); AssetDatabase.CreateAsset(ls, LightingAsset); }
        ls.bakedGI = true;
        ls.realtimeGI = false;
        ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
        ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
        ls.lightmapResolution = 10f;
        ls.lightmapPadding = 3;
        ls.lightmapMaxSize = 2048;
        ls.directionalityMode = LightmapsMode.CombinedDirectional;   // las normales de los materiales se notan con la GI horneada
        ls.directSampleCount = 48;
        ls.indirectSampleCount = 256;
        ls.environmentSampleCount = 64;
        ls.maxBounces = 3;
        ls.ao = true;
        ls.aoMaxDistance = 0.7f;
        ls.aoExponentIndirect = 1.2f;
        ls.aoExponentDirect = 0.35f;
        ls.filteringMode = LightingSettings.FilterMode.Auto;
        ls.lightmapCompression = LightmapCompression.HighQuality;
        ls.albedoBoost = 1f;
        ls.indirectScale = 1f;
        EditorUtility.SetDirty(ls);
        Lightmapping.lightingSettings = ls;
    }

    static void AddProbe(string name, Vector3 pos, Vector3 size, int res, float importance)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var rp = go.AddComponent<ReflectionProbe>();
        rp.mode = ReflectionProbeMode.Baked;
        rp.size = size;
        rp.boxProjection = true;
        rp.resolution = res;
        rp.hdr = true;
        rp.importance = (int)importance;
        var hp = go.GetComponent<HDAdditionalReflectionData>();
        if (hp == null) hp = go.AddComponent<HDAdditionalReflectionData>();
        hp.mode = ProbeSettings.Mode.Baked;
        hp.influenceVolume.shape = InfluenceShape.Box;
        hp.influenceVolume.boxSize = size;
        hp.influenceVolume.boxBlendDistancePositive = Vector3.one * 0.5f;
        hp.influenceVolume.boxBlendDistanceNegative = Vector3.one * 0.5f;
        hp.settingsRaw.proxySettings.useInfluenceVolumeAsProxyVolume = true;   // proyección de caja
    }

    /// <summary>Hornea la escena abierta (síncrono) y guarda.</summary>
    public static void Bake()
    {
        var t = System.Diagnostics.Stopwatch.StartNew();
        bool ok = Lightmapping.Bake();
        Debug.Log($"[DF] Horneado {(ok ? "OK" : "FALLÓ")} en {t.Elapsed.TotalSeconds:F0} s; lightmaps: {LightmapSettings.lightmaps.Length}");
        File.WriteAllText("bake_time.txt", $"{(ok ? "OK" : "FAIL")} {t.Elapsed.TotalSeconds:F0}s lightmaps={LightmapSettings.lightmaps.Length}");
    }

    /// <summary>Re-hornea la escena Noche ya montada.</summary>
    public static void BakeNight()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Noche.unity");
        Bake();
        EditorSceneManager.SaveScene(scene);
    }
}
