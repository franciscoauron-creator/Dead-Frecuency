// Añade la noche 5 en 3D (DirectoNight) a la escena del paseo ya montada, sin rehacerla ni volver a hornear la luz.
// Uso: u.ps1 -Methods DFDirectoBuild.Add   (DeadFrequencyBuild.SetupScene también lo llama al montar el paseo)
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFDirectoBuild
{
    [MenuItem("Dead Frequency/Añadir noche 5 (directo) al paseo")]
    public static void Add()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        Setup();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[DF] DirectoNight añadida a Paseo.unity");
    }

    /// <summary>Crea (o actualiza) el objeto DirectoNight en la escena abierta.</summary>
    public static void Setup()
    {
        var existing = Object.FindAnyObjectByType<DirectoNight>();
        var d = existing != null ? existing : new GameObject("DirectoNight").AddComponent<DirectoNight>();
        d.coroModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/coro_v2.fbx");
        d.locutorModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/locutor.fbx");
        d.mascotaModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/mascota.fbx");
        EditorUtility.SetDirty(d);
    }
}
