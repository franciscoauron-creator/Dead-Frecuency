using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DeadFrequency;
using UnityEngine.Rendering;

/// <summary>
/// Monta el prototipo sin tocar el editor a mano. Se lanza por línea de comandos:
///   Unity -batchmode -quit -projectPath <proyecto> -executeMethod DeadFrequencyBuild.SetupScene
///   Unity -batchmode -quit -projectPath <proyecto> -executeMethod DeadFrequencyBuild.Capture
///   Unity -batchmode -quit -projectPath <proyecto> -executeMethod DeadFrequencyBuild.BuildWindows
/// </summary>
public static class DeadFrequencyBuild
{
    const string StationPath = "Assets/Station/estacion.fbx";
    const string ScenePath = "Assets/Scenes/Paseo.unity";

    [MenuItem("Dead Frequency/Montar escena del paseo")]
    public static void SetupScene()
    {
        // Importación: escala real, materiales del FBX extraídos y colisiones en todo.
        var imp = (ModelImporter)AssetImporter.GetAtPath(StationPath);
        if (imp == null) throw new FileNotFoundException(StationPath);
        if (!Mathf.Approximately(imp.globalScale, 1f) || !imp.useFileScale || !imp.addCollider || !imp.importLights || imp.importCameras
            || imp.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
        {
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.addCollider = true;
            imp.importLights = true;
            imp.importCameras = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.SaveAndReimport();
        }
        DeadFrequencyLook.ConfigureProject();
        DeadFrequencyLook.ConfigureStationImport();
        DeadFrequencyMaterials.Apply();

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StationPath);
        var station = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        station.name = "Estacion";

        // Mismas luces que la noche (normalización /40 + retoque por tipo).
        foreach (var l in station.GetComponentsInChildren<Light>(true))
        {
            l.intensity = Mathf.Clamp(l.intensity / 40f, 0.05f, 2.5f) * DeadFrequencyLook.IntensityScale(l);
            l.range = Mathf.Min(l.range, 9f);
            l.shadows = LightShadows.None;
        }

        // En el paseo las persianas de la oficina están subidas: se quitan (malla y colisión) para poder salir.
        foreach (var t in station.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Shutter_")).ToList())
            t.gameObject.SetActive(false);

        // Jugador en la oficina.
        var spawn = station.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Spawn_oficina");
        var player = new GameObject("Jugador");
        Vector3 sp = spawn != null ? spawn.position : Vector3.zero;
        player.AddComponent<CharacterController>();
        var eye = new GameObject("Eye");
        eye.transform.SetParent(player.transform, false);
        var cam = eye.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        eye.AddComponent<AudioListener>();
        eye.tag = "MainCamera";
        player.AddComponent<FirstPersonWalker>();
        // Noche 3: se queda dormido salvo con Flow en la noche 3 (o -dfarchivo).
        var arch = new GameObject("ArchivoNight").AddComponent<ArchivoNight>();
        arch.coroModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/coro_v2.fbx");
        arch.locutorModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/locutor.fbx");
        DFDirectoBuild.Setup();   // noche 5 en 3D (EN DIRECTO en el Estudio A)

        DFStationFixes.Apply(station, walk: true);
        DeadFrequencyLook.ConfigureScene(station, cam);
        DFLuces.Poner(station);   // menos lámparas encendidas con la misma iluminación (30-12-2026)
        DFButacas.Poner(station); // butacas nuevas del Estudio A (1-1-2027)
        OpenWalkDoors(station);

        // De pie en el suelo (el punto de salida caía sobre la silla/mesa: el jugador aparecía subido a 85 cm),
        // buscando alrededor un hueco libre para la cápsula.
        player.SetActive(false);
        Physics.SyncTransforms();
        Vector3 best = sp;
        bool found = false;
        for (float rad = 0f; rad <= 2.0f && !found; rad += 0.25f)
            for (int a = 0; a < (rad == 0f ? 1 : 12) && !found; a++)
            {
                var q = sp + Quaternion.Euler(0, a * 30f, 0) * Vector3.forward * rad;
                var hits = Physics.RaycastAll(q + Vector3.up * 2.4f, Vector3.down, 4f);
                if (hits.Length == 0) continue;
                float floorY = hits.Min(h => h.point.y);
                if (floorY > 0.3f) continue;
                var bottom = new Vector3(q.x, floorY + 0.3f, q.z);
                if (Physics.CheckCapsule(bottom, bottom + Vector3.up * 1.0f, 0.3f)) continue;
                best = new Vector3(q.x, floorY + 0.05f, q.z);
                found = true;
            }
        player.SetActive(true);
        player.transform.position = best;
        Debug.Log($"[DF] Jugador del paseo en {best} (libre={found})");

        EditorSceneManager.SaveScene(scene, ScenePath);
        if (!System.Environment.GetCommandLineArgs().Contains("-dfnobake")) DeadFrequencyLook.Bake();
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[DF] Escena del paseo montada: " + ScenePath);
    }

    /// <summary>Hojas de puerta que en el paseo se dejan abiertas (antesala ↔ pasillo). Prefijo de nombre → sentido de apertura.</summary>
    static readonly (string prefix, Vector3 swing)[] WalkDoors =
    {
        // ("pe_dd", Vector3.back) se quitó el 03-12-2026: en el mapa v3 esa puerta ya no existe (paso directo).
    };

    /// <summary>Puertas que en el paseo se quitan del todo (estorbaban en el paso).</summary>
    static readonly string[] WalkDoorsRemoved = { "end_door" };   // antesala oeste → pasillo oeste

    /// <summary>Gira cada puerta ~95° sobre su bisagra (el lado contrario al pomo). Las mallas vienen en coordenadas de
    /// mundo, así que se cuelgan de un pivote nuevo en la bisagra.</summary>
    static void OpenWalkDoors(GameObject station)
    {
        foreach (var t in station.GetComponentsInChildren<Transform>(true).Where(t => WalkDoorsRemoved.Contains(t.name)).ToList())
        {
            Debug.Log("[DF] Puerta quitada en el paseo: " + t.name);
            Object.DestroyImmediate(t.gameObject);
        }
        var all = station.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var (prefix, swing) in WalkDoors)
        {
            var leaf = all.Where(r => r.name == prefix || (r.name.StartsWith(prefix) && !r.name.Contains("jamb") && !r.name.Contains("frame"))).ToList();
            var main = leaf.FirstOrDefault(r => r.name == prefix);
            if (main == null) { Debug.LogWarning("[DF] Puerta no encontrada: " + prefix); continue; }
            var b = main.bounds;
            bool alongX = b.size.x >= b.size.z;
            var knob = leaf.FirstOrDefault(r => r.name.Contains("knob") || r.name.Contains("handle"));
            Vector3 axis = alongX ? Vector3.right : Vector3.forward;
            float side = knob != null ? Mathf.Sign(Vector3.Dot(knob.bounds.center - b.center, axis)) : 1f;
            Vector3 hinge = b.center - axis * side * (alongX ? b.extents.x : b.extents.z);
            hinge.y = b.min.y;
            var piv = new GameObject(prefix + "_bisagra").transform;
            piv.SetParent(main.transform.parent, true);
            piv.position = hinge;
            foreach (var r in leaf) r.transform.SetParent(piv, true);
            Vector3 latch = axis * side;
            float ang = Vector3.Dot(Quaternion.Euler(0, 95f, 0) * latch, swing) > 0 ? 95f : -95f;
            piv.rotation = Quaternion.Euler(0, ang, 0);
            Debug.Log($"[DF] Puerta {prefix} abierta {ang}° (bisagra {hinge:F2}, {leaf.Count} piezas)");
        }
    }

    /// <summary>Capturas desde varios puntos del paseo (Spawn_*) para revisar sin abrir el editor.</summary>
    [MenuItem("Dead Frequency/Capturas de revisión")]
    public static void Capture()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var spawns = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Spawn_")).ToList();
        Directory.CreateDirectory("Capturas");
        var go = new GameObject("CaptureCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 75f;
        cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        DFRender.SetupPlayerCamera(cam);
        cam.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().antialiasing =
            UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        var lightGo = new GameObject("CaptureFlash");
        lightGo.transform.SetParent(go.transform, false);
        var fl = DFLight.Add(lightGo, LightType.Spot, 2.5f);   // intensidad heredada → candelas
        fl.spotAngle = 60f;
        fl.range = 14f;
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var s in spawns)
        {
            for (int k = 0; k < 4; k++)
            {
                go.transform.position = s.position + Vector3.up * 1.6f;
                go.transform.rotation = Quaternion.Euler(5f, k * 90f, 0);
                for (int r = 0; r < 4; r++) cam.Render();   // historia de niebla volumétrica
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes($"Capturas/{s.name}_{k}.png", tex.EncodeToPNG());
            }
        }
        RenderTexture.active = null;
        Object.DestroyImmediate(go);
        Debug.Log($"[DF] {spawns.Count * 4} capturas en Capturas/");
    }

    const string NightScenePath = "Assets/Scenes/Noche.unity";

    /// <summary>Orden del juego completo: el menú arranca; la noche lee su número de Flow.</summary>
    static readonly string[] AllScenes =
    {
        "Assets/Scenes/Menu.unity", "Assets/Scenes/Intro.unity", "Assets/Scenes/Interlude.unity", NightScenePath, ScenePath,
        "Assets/Scenes/Sotano.unity",   // TEMPORAL: «PRUEBA: SÓTANO» (04-12-2026)
        "Assets/Scenes/SotanoPrueba.unity",   // TEMPORAL: «PRUEBA: OYENTE», entorno de pruebas de El Oyente (04-12-2026)
    };

    /// <summary>Monta todas las escenas (noche + paseo, menú, intro e interludios) y fija el orden del build.</summary>
    [MenuItem("Dead Frequency/Montar juego completo")]
    public static void SetupAll()
    {
        DFMeshyChars.Setup();   // animatrónicos de Meshy: materiales HDRP con sus texturas
        DFPolyHaven.Setup();    // modelos CC0 de Poly Haven (sala del generador): materiales HDRP
        SetupNight1();
        SetupScene();   // el paseo se rehace siempre con la estación y la luz actuales
        MenuBuild.Setup();
        StoryBuild.Setup();
        EditorBuildSettings.scenes = AllScenes.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        Debug.Log("[DF] Juego completo montado: " + string.Join(", ", AllScenes.Where(File.Exists)));
    }

    [MenuItem("Dead Frequency/Montar noche 1")]
    public static void SetupNight1()
    {
        if (!File.Exists(ScenePath)) SetupScene();   // también deja importada la estación
        DeadFrequencyLook.ConfigureProject();        // espacio lineal + sombras en calidad
        DeadFrequencyLook.ConfigureStationImport();  // UV2 para lightmaps
        DeadFrequencyMaterials.Apply();              // texturas triplanares (antes de instanciar)
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var station = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StationPath));
        station.name = "Estacion";
        foreach (var l in station.GetComponentsInChildren<Light>(true))
        {
            l.intensity = Mathf.Clamp(l.intensity / 40f, 0.05f, 2.5f) * DeadFrequencyLook.IntensityScale(l);
            l.range = Mathf.Min(l.range, 9f);
            l.shadows = LightShadows.None;
        }

        foreach (var c in new[] { "locutor", "mascota", "coro", "coro_v2" })
        {
            var p = $"Assets/Characters/{c}.fbx";
            var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            if (mi != null)
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.SaveAndReimport();
            }
        }

        var night = new GameObject("Noche");
        night.AddComponent<DeadFrequency.NightClock>();
        night.AddComponent<DeadFrequency.PowerSystem>();
        night.AddComponent<DeadFrequency.AISystem>();
        night.AddComponent<DeadFrequency.NightDirector>().nightNumber = 1;

        var officeGo = new GameObject("Oficina");
        var camGo = new GameObject("OfficeView");
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.03f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        camGo.AddComponent<AudioListener>();
        camGo.tag = "MainCamera";
        var office = officeGo.AddComponent<DeadFrequency.OfficeController>();
        office.viewCamera = cam;
        office.stationRoot = station.transform;
        var presenter = officeGo.GetComponent<DeadFrequency.AnimatronicPresenter>();
        if (presenter == null) presenter = officeGo.AddComponent<DeadFrequency.AnimatronicPresenter>();
        presenter.locutorModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/locutor.fbx");
        presenter.mascotaModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/mascota.fbx");
        presenter.coroModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/coro_v2.fbx");

        var ui = new GameObject("Interfaz");
        ui.AddComponent<DeadFrequency.AmbienceController>();
        ui.AddComponent<DeadFrequency.RadioController>();
        ui.AddComponent<DeadFrequency.HudController>();
        ui.AddComponent<DeadFrequency.TutorialTape>();
        new GameObject("Union").AddComponent<DeadFrequency.NightGlue>();

        DFStationFixes.Apply(station, walk: false);
        DeadFrequencyLook.ConfigureScene(station, cam);
        DFButacas.Poner(station);
        EditorSceneManager.SaveScene(scene, NightScenePath);
        if (!System.Environment.GetCommandLineArgs().Contains("-dfnobake")) DeadFrequencyLook.Bake();
        EditorSceneManager.SaveScene(scene, NightScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(NightScenePath, true), new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("[DF] Noche 1 montada: " + NightScenePath);
    }

    [MenuItem("Dead Frequency/Build Windows")]
    public static void BuildWindows()
    {
        PlayerSettings.enableFrameTimingStats = true;   // desglose CPU/GPU en -dfmode perf
        PlayerSettings.bundleVersion = DeadFrequency.MenuController.GameVersion;   // la versión del ejecutable = la del menú (1.2)
        var opts = new BuildPlayerOptions
        {
            scenes = AllScenes.Where(File.Exists).ToArray(),
            // -dfbuildout <carpeta>: compila en otra carpeta (para no pisar el exe mientras fran juega con el de Build/Windows)
            locationPathName = BuildOut() + "/DeadFrequencyUnity.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[DF] Build: " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB → " + opts.locationPathName);
    }

    static string BuildOut()
    {
        var a = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(a, "-dfbuildout");
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : "Build/Windows";
    }
}
