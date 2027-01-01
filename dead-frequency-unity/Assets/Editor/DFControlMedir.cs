// Medidas para la sala de control del Estudio A (noche 8, 31-12-2026). Solo lee la escena. Salida: Capturas/control_a_*.txt y .jpg
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using DeadFrequency;

public static class DFControlMedir
{
    public static void Run()
    {
        Directory.CreateDirectory("Capturas");
        foreach (var esc in new[] { "Paseo", "Noche" })
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + esc + ".unity");
            var sb = new StringBuilder(); var caja = new Bounds(); caja.SetMinMax(new Vector3(-9f, -1f, 30.8f), new Vector3(9f, 6f, 45f)); var ctl = new Bounds(); ctl.SetMinMax(new Vector3(5.5f, -0.2f, 14.6f), new Vector3(12f, 3.5f, 20.3f));
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(r => r.name))
            {
                var b = r.bounds; bool a = caja.Intersects(b), c = ctl.Intersects(b) && !r.name.StartsWith("Rack") && !r.name.StartsWith("Bobina");
                if (!a && !c && !r.name.Contains("curtain") && !r.name.StartsWith("coro_stool0")) continue;
                var mf = r.GetComponent<MeshFilter>(); var me = mf != null ? mf.sharedMesh : null;
                sb.AppendLine($"{(a ? "FONDO" : c ? "CONTROL" : "OTRO")} {r.name} < {(r.transform.parent ? r.transform.parent.name : "")} | {(r.gameObject.activeInHierarchy ? "" : "OFF ")}c {b.center:F2} s {b.size:F2} | {string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "null"))} | v {(me ? me.vertexCount : 0)} lee {(me && me.isReadable)} lm {r.lightmapIndex} col {(r.GetComponent<Collider>() != null)}");
            }
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(l => l.transform.position.z > 20f && Mathf.Abs(l.transform.position.x) < 8f)) sb.AppendLine($"LUZ {l.name} {l.type} {l.transform.position:F2} i {l.intensity:F0} r {l.range:F1} {l.lightmapBakeType} {l.isActiveAndEnabled}");
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("CCTV_") || t.name.StartsWith("Spawn_") || t.name.StartsWith("Anchor_") || t.name.StartsWith("N8_"))) sb.AppendLine($"PUNTO {t.name} {t.position:F2} f {t.forward:F2}");
            File.WriteAllText($"Capturas/control_a_{esc}.txt", sb.ToString());
        }
        Foto("Capturas/control_a_", new[] { ("fondo", new Vector3(0f, 1.7f, 26.8f), new Vector3(-1f, 1.5f, 33f)), ("cabina", new Vector3(-3.8f, 1.6f, 28.4f), new Vector3(-6f, 1.2f, 33f)), ("escenario", new Vector3(-1f, 1.9f, 32.9f), new Vector3(0f, 1.2f, 22f)),
            ("mesa_control", new Vector3(8.6f, 1.6f, 18.6f), new Vector3(8.6f, 0.9f, 15.4f)), ("coro_cam", new Vector3(-9.6f, 1.6f, 10f), new Vector3(-12f, 1.2f, 8f)) }, false);
        Debug.Log("[DF] medidas de la sala de control escritas");
    }

    /// <summary>Fotos desde la escena abierta, con luz de obra o con la del mapa.</summary>
    public static void Foto(string pre, (string n, Vector3 p, Vector3 q)[] tomas, bool obra, float fov = 72f)
    {
        var go = new GameObject("FotoCam"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.useOcclusionCulling = false;
        DFRender.SetupPlayerCamera(cam);
        if (obra) { var lg = new GameObject("Obra"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0.4f, 0.5f, -0.2f); var l = DFLight.Add(lg, LightType.Point, 1.7f); l.range = 18f; }
        var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        foreach (var (n, p, q) in tomas)
        {
            go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(q - p));
            for (int f = 0; f < 8; f++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply(); File.WriteAllBytes(pre + n + ".jpg", tex.EncodeToJPG(90));
        }
        RenderTexture.active = null; Object.DestroyImmediate(go);
    }
}
