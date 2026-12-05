// Mapa de la estación para el usuario: plano general visto desde arriba (sin techos) y una vista aérea de cada sala.
// Salida: Capturas/mapa/plano.png, sala_<nombre>.png y salas.txt (posición de cada sala en píxeles del plano).
// Uso: u.ps1 -Methods DFMapShots.Run
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static class DFMapShots
{
    const int PlanW = 3000;

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var player = GameObject.Find("Jugador");
        if (player != null) player.SetActive(false);
        Directory.CreateDirectory("Capturas/mapa");

        var station = GameObject.Find("Estacion");
        var rs = (station != null ? station.GetComponentsInChildren<Renderer>() : Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)).Where(r => r.enabled).ToList();
        // Fuera techos, lámparas colgadas y todo lo que quede por encima de 2,6 m: se ve el interior.
        foreach (var r in rs) if (r.bounds.min.y > 2.4f || r.name.ToLowerInvariant().Contains("ceil") || r.name.ToLowerInvariant().Contains("techo")) r.enabled = false;
        var floor = rs.Where(r => r.enabled && r.bounds.size.y < 4f).ToList();
        Bounds all = floor[0].bounds;
        foreach (var r in floor) all.Encapsulate(r.bounds);

        // Luz cenital fuerte para que se lea todo (la escena es de noche).
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
        var sun = DFLight.Add(new GameObject("map_sol"), LightType.Directional, 1.1f);
        sun.transform.rotation = Quaternion.Euler(70f, 30f, 0f);
        sun.shadows = LightShadows.None;

        var camGo = new GameObject("map_cam");
        var cam = camGo.AddComponent<Camera>();
        var hd = camGo.AddComponent<HDAdditionalCameraData>();
        hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
        hd.backgroundColorHDR = new Color(0.06f, 0.06f, 0.07f);
        hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;

        // --- Plano general (ortográfico, norte arriba)
        float margin = 2f;
        float w = all.size.x + margin * 2, d = all.size.z + margin * 2;
        int planH = Mathf.RoundToInt(PlanW * d / w);
        cam.orthographic = true;
        cam.orthographicSize = d / 2f;
        cam.aspect = w / d;
        camGo.transform.SetPositionAndRotation(new Vector3(all.center.x, 60f, all.center.z), Quaternion.Euler(90f, 0f, 0f));
        Render(cam, PlanW, planH, "Capturas/mapa/plano.png");

        // Posición de cada sala (Spawn_*) en píxeles del plano, para rotularlo.
        var spawns = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t.name.StartsWith("Spawn_")).OrderBy(t => t.name).ToList();
        var rows = new List<string>();
        foreach (var s in spawns)
        {
            float px = (s.position.x - (all.center.x - w / 2f)) / w * PlanW;
            float py = ((all.center.z + d / 2f) - s.position.z) / d * planH;
            rows.Add($"{s.name.Substring(6)}\t{px:F0}\t{py:F0}\t{s.position.x:F1}\t{s.position.z:F1}");
        }
        File.WriteAllLines("Capturas/mapa/salas.txt", rows);

        // --- Una vista aérea de cada sala (3/4 desde el sur, sin techo)
        cam.orthographic = false;
        cam.fieldOfView = 55f;
        foreach (var s in spawns)
        {
            Vector3 c = s.position;
            camGo.transform.position = c + new Vector3(0f, 9f, -6.5f);
            camGo.transform.LookAt(c);
            Render(cam, 1600, 1000, "Capturas/mapa/sala_" + s.name.Substring(6) + ".png");
        }
        Debug.Log($"[DF] Mapa: plano {PlanW}x{planH}, {spawns.Count} salas, área {all.size.x:F1} x {all.size.z:F1} m");
    }

    static void Render(Camera cam, int w, int h, string path)
    {
        var rt = new RenderTexture(w, h, 24);
        cam.targetTexture = rt;
        for (int i = 0; i < 4; i++) cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
    }
}
