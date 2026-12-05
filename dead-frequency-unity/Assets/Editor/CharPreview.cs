using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Capturas de revisión de los animatrónicos importados (frente, 3/4 y cara), sin abrir el editor.
/// Unity -batchmode -quit -projectPath ... -executeMethod CharPreview.Capture</summary>
public static class CharPreview
{
    [MenuItem("Dead Frequency/Capturas de animatrónicos")]
    public static void Capture()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory("Capturas/Personajes");
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.25f, 0.24f, 0.26f);
        var key = UnityEngine.Rendering.HighDefinition.GameObjectExtension.AddHDLight(new GameObject("Key"), LightType.Directional).GetComponent<Light>();
        key.intensity = DeadFrequency.DFLight.Candela(1.1f) / 1.8f;   // HDRP: lux key.transform.rotation = Quaternion.Euler(35, 150, 0);
        var fill = UnityEngine.Rendering.HighDefinition.GameObjectExtension.AddHDLight(new GameObject("Fill"), LightType.Directional).GetComponent<Light>();
        fill.intensity = DeadFrequency.DFLight.Candela(0.4f) / 1.8f; fill.transform.rotation = Quaternion.Euler(20, -140, 0);
        var cam = new GameObject("Cam").AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
        cam.fieldOfView = 30; cam.nearClipPlane = 0.02f;
        DeadFrequency.DFRender.SetupUiCamera(cam);
        cam.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalCameraData>().backgroundColorHDR = new Color(0.12f, 0.12f, 0.14f);
        var rt = new RenderTexture(900, 1200, 24); cam.targetTexture = rt;
        var tex = new Texture2D(900, 1200, TextureFormat.RGB24, false);
        foreach (var c in new[] { "locutor", "mascota", "coro" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Characters/{c}.fbx");
            if (prefab == null) continue;
            var go = (GameObject)Object.Instantiate(prefab);
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            Debug.Log($"[DF] {c}: bounds centro {b.center} tamaño {b.size}");
            float h = b.size.y;
            var shots = new (string n, Vector3 dir, float dist, float yk)[]
            {
                ("frente", new Vector3(0, 0, 1), h * 2.1f, 0.5f),
                ("tres_cuartos", new Vector3(0.7f, 0, 0.7f), h * 2.1f, 0.5f),
                ("espalda", new Vector3(0, 0, -1), h * 2.1f, 0.5f),
                ("cara", new Vector3(0, 0, 1), h * 0.75f, 0.85f),
            };
            foreach (var s in shots)
            {
                var target = new Vector3(b.center.x, b.min.y + h * s.yk, b.center.z);
                // Probamos las dos orientaciones posibles (+Z y -Z) para saber hacia dónde mira el modelo.
                foreach (var sign in new[] { 1, -1 })
                {
                    cam.transform.position = target + s.dir.normalized * s.dist * sign;
                    cam.transform.LookAt(target);
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, 900, 1200), 0, 0); tex.Apply();
                    File.WriteAllBytes($"Capturas/Personajes/{c}_{s.n}{(sign > 0 ? "_pz" : "_nz")}.png", tex.EncodeToPNG());
                }
            }
            Object.DestroyImmediate(go);
        }
        RenderTexture.active = null;
        Debug.Log("[DF] Capturas de personajes listas");
    }
}
