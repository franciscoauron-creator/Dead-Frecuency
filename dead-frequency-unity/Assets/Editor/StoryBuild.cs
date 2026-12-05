// Monta las escenas de narrativa (Intro e Interlude). Menú "Dead Frequency/Montar escenas de narrativa" o
//   Unity -batchmode -quit -projectPath <proyecto> -executeMethod StoryBuild.Setup
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class StoryBuild
{
    const string IntroPath = "Assets/Scenes/Intro.unity";
    const string InterludePath = "Assets/Scenes/Interlude.unity";

    [MenuItem("Dead Frequency/Montar escenas de narrativa")]
    public static void Setup()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ConfigureImports();
        Directory.CreateDirectory("Assets/Scenes");

        CreateScene(IntroPath, "Intro", go => { go.AddComponent<StoryAudio>(); go.AddComponent<IntroDirector>(); });
        CreateScene(InterludePath, "Interlude", go => { go.AddComponent<StoryAudio>(); go.AddComponent<InterludeDirector>(); });

        AddToBuildSettings(IntroPath, InterludePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[StoryBuild] Escenas Intro e Interlude creadas y añadidas a Build Settings.");
        SetupBattle();
    }

    const string BattlePath = "Assets/Scenes/Pelea.unity";

    /// <summary>Escena de la pelea aparte «La última emisión» (BattleController, todo con OnGUI).</summary>
    [MenuItem("Dead Frequency/Montar pelea")]
    public static void SetupBattle()
    {
        Directory.CreateDirectory("Assets/Scenes");
        CreateScene(BattlePath, "Pelea", go => go.AddComponent<BattleController>());
        AddToBuildSettings(BattlePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[StoryBuild] Escena Pelea creada y añadida a Build Settings.");
    }

    static void CreateScene(string path, string name, System.Action<GameObject> addDirector)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Cámara que solo limpia a negro (todo se dibuja con OnGUI) + oyente de audio.
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.cullingMask = 0;
        cam.orthographic = true;
        camGo.AddComponent<AudioListener>();
        DFRender.SetupUiCamera(cam);   // HDRP: fondo negro sin cielo
        DFHdrpSetup.AddUiVolume();

        var go = new GameObject(name);
        addDirector(go);

        EditorSceneManager.SaveScene(scene, path);
    }

    static void AddToBuildSettings(params string[] paths)
    {
        var list = EditorBuildSettings.scenes.ToList();
        foreach (var p in paths)
        {
            int i = list.FindIndex(s => s.path == p);
            if (i >= 0) list[i] = new EditorBuildSettingsScene(p, true);
            else list.Add(new EditorBuildSettingsScene(p, true));
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    /// <summary>Imágenes fijas de la intro sin reescalar a potencia de 2 ni mipmaps.</summary>
    static void ConfigureImports()
    {
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Story/Intro" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
            bool changed = ti.npotScale != TextureImporterNPOTScale.None || ti.mipmapEnabled || ti.textureType != TextureImporterType.Default;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.wrapMode = TextureWrapMode.Clamp;
            if (changed) ti.SaveAndReimport();
        }
        // Historieta (pixel art 1280×720 a ×4): sin mipmaps, filtro de punto y sin compresión, para que el píxel quede nítido.
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Story/Comic" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
            bool changed = ti.npotScale != TextureImporterNPOTScale.None || ti.mipmapEnabled || ti.filterMode != FilterMode.Point
                           || ti.textureCompression != TextureImporterCompression.Uncompressed;
            if (!changed) continue;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
        // Voces: se cargan cuando se necesitan (no todas a la vez en memoria descomprimidas).
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Story/Voice" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(p) is AudioImporter ai)) continue;
            var s = ai.defaultSampleSettings;
            if (s.loadType == AudioClipLoadType.CompressedInMemory) continue;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            ai.defaultSampleSettings = s;
            ai.SaveAndReimport();
        }
    }
}
