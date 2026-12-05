using System.Collections.Generic;
using System.IO;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Monta la escena del menú principal (Assets/Scenes/Menu.unity): cámara negra + MenuController.
///   Unity -batchmode -quit -projectPath &lt;proyecto&gt; -executeMethod MenuBuild.Setup
/// También ajusta la importación del arte/música del menú (Assets/Resources/Menu) y pone Menu
/// como primera escena de Build Settings (sin quitar las demás).
/// </summary>
public static class MenuBuild
{
    const string ScenePath = "Assets/Scenes/Menu.unity";
    const string ResDir = "Assets/Resources/Menu";

    [MenuItem("Dead Frequency/Montar escena del menú")]
    public static void Setup()
    {
        AssetDatabase.Refresh();
        ConfigureImporters();

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.cullingMask = 0; // todo el menú se dibuja con OnGUI
        cam.orthographic = true;
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<MenuController>();
        DFRender.SetupUiCamera(cam);   // HDRP: fondo negro sin cielo
        DFHdrpSetup.AddUiVolume();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddToBuildSettingsFirst(ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[MenuBuild] Escena del menú creada en " + ScenePath);
    }

    static void ConfigureImporters()
    {
        // Fondo 1280x720 sin reescalar a potencia de 2, sin mipmaps ni compresión (se ve a pantalla completa).
        var tex = AssetImporter.GetAtPath(ResDir + "/menu_bg.jpg") as TextureImporter;
        if (tex != null)
        {
            tex.textureType = TextureImporterType.Default;
            tex.npotScale = TextureImporterNPOTScale.None;
            tex.mipmapEnabled = false;
            tex.maxTextureSize = 2048;
            tex.textureCompression = TextureImporterCompression.Uncompressed;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.SaveAndReimport();
        }
        else Debug.LogWarning("[MenuBuild] Falta " + ResDir + "/menu_bg.jpg");

        // Música larga: comprimida en memoria (GetSpectrumData funciona igual).
        var mus = AssetImporter.GetAtPath(ResDir + "/menu_arpeggio.mp3") as AudioImporter;
        if (mus != null)
        {
            var s = mus.defaultSampleSettings;
            s.loadType = AudioClipLoadType.CompressedInMemory;
            mus.defaultSampleSettings = s;
            mus.SaveAndReimport();
        }
        else Debug.LogWarning("[MenuBuild] Falta " + ResDir + "/menu_arpeggio.mp3");
    }

    static void AddToBuildSettingsFirst(string path)
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(s => s.path == path);
        list.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
