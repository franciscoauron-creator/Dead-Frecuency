using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using DeadFrequency;

/// <summary>Herramientas de revisiÃ³n del paseo (solo editor, batchmode):
/// Run: vuelca nombre, caja y material de las piezas cuyo nombre contiene un filtro o que tocan la caja de dfbox.txt.
/// Shots: capturas desde las posiciones de dfshots.txt ("nombre x y z pitch yaw" por lÃ­nea).</summary>
public static class DFDump
{
    public static void Run()
    {
        string[] keys = File.Exists("dfkeys.txt") ? File.ReadAllText("dfkeys.txt").Trim().Split(',') : new[] { "as_" };
        Bounds? box = null;
        if (File.Exists("dfbox.txt"))
        {
            var v = File.ReadAllText("dfbox.txt").Trim().Split(' ').Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            var bx = new Bounds(); bx.SetMinMax(new Vector3(v[0], v[1], v[2]), new Vector3(v[3], v[4], v[5])); box = bx;
        }
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var sb = new StringBuilder();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var b = r.bounds;
            string path = r.name + " < " + (r.transform.parent ? r.transform.parent.name : "");
            if (!keys.Any(k => k.Length > 0 && path.Contains(k)) && !(box.HasValue && box.Value.Intersects(b))) continue;
            sb.AppendLine($"{path} | c {b.center:F2} s {b.size:F2} | {string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}");
        }
        File.WriteAllText("dfdump.txt", sb.ToString());
    }

    /// <summary>Como Run, pero en la escena de la noche (la oficina con sus mandos).</summary>
    public static void RunNight()
    {
        string[] keys = File.ReadAllText("dfkeys.txt").Trim().Split(',');
        EditorSceneManager.OpenScene("Assets/Scenes/Noche.unity");
        var sb = new StringBuilder();
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            var b = r.bounds;
            string path = r.name + " < " + (r.transform.parent ? r.transform.parent.name : "");
            if (!keys.Any(k => k.Length > 0 && path.Contains(k))) continue;
            sb.AppendLine($"{path} | c {b.center:F2} s {b.size:F2} | {string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))}");
        }
        File.WriteAllText("dfdump.txt", sb.ToString());
    }

    public static void Shots()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        // Las cintas con fÃ­sicas se montan en Start (solo al jugar): se arrancan a mano para verlas en la captura.
        Physics.SyncTransforms();
        foreach (var t in Object.FindObjectsByType<PoliceTape>(FindObjectsSortMode.None))
            typeof(PoliceTape).GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(t, null);
        Directory.CreateDirectory("Capturas/rev");
        var go = new GameObject("CaptureCam");
        var cam = go.AddComponent<Camera>();
        cam.fieldOfView = 75f; cam.nearClipPlane = 0.05f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        DFRender.SetupPlayerCamera(cam);
        var fl = DFLight.Add(new GameObject("Flash"), LightType.Spot, 2.5f);
        fl.transform.SetParent(go.transform, false);
        fl.spotAngle = 70f; fl.range = 14f;
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var line in File.ReadAllLines("dfshots.txt"))
        {
            var p = line.Split(' ');
            if (p.Length < 6) continue;
            go.transform.position = new Vector3(float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[3], System.Globalization.CultureInfo.InvariantCulture));
            go.transform.rotation = Quaternion.Euler(float.Parse(p[4], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[5], System.Globalization.CultureInfo.InvariantCulture), 0f);
            for (int r = 0; r < 4; r++) cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"Capturas/rev/{p[0]}.png", tex.EncodeToPNG());
        }
        RenderTexture.active = null;
        Object.DestroyImmediate(go);
    }
}
