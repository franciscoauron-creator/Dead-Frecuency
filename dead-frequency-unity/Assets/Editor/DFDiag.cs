using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Capturas de revisión del aspecto (oficina hacia puertas y animatrónicos en la puerta) sin jugar.</summary>
public static class DFDiag
{
    public static void CaptureOffice()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Noche.unity");
        string outDir = System.Environment.GetEnvironmentVariable("DF_DIAG_OUT") ?? "Capturas";
        Directory.CreateDirectory(outDir);
        var st = GameObject.Find("Estacion").transform;
        Transform F(string n) => st.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
        var eye = F("OfficeCam"); var mon = F("Monitor");
        var cam = GameObject.Find("OfficeView").GetComponent<Camera>();
        cam.fieldOfView = 70f;
        var lights = st.GetComponentsInChildren<Light>(true);
        Vector3 to = mon.position - eye.position; to.y = 0;
        float yaw0 = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 1;
        cam.targetTexture = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        // Animatrónico en la puerta izquierda para ver cómo queda iluminado.
        GameObject loc = null;
        var anchor = st.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("Anchor_") && t.name.Contains("left"));
        var locModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/locutor.fbx");

        void Shot(string name, float yaw, string hallOn, bool withLoc)
        {
            foreach (var l in lights) if (l.name.StartsWith("Hall")) l.enabled = hallOn != null && l.name.EndsWith(hallOn);
            if (loc != null) Object.DestroyImmediate(loc);
            if (withLoc)
            {
                var hall = F("HallLight_" + hallOn);
                Vector3 p = Vector3.Lerp(eye.position, hall.position, 0.62f); p.y = 0f;
                loc = (GameObject)Object.Instantiate(locModel, p, Quaternion.LookRotation(new Vector3(eye.position.x - p.x, 0, eye.position.z - p.z)));
            }
            cam.transform.SetPositionAndRotation(eye.position, Quaternion.Euler(6f, yaw0 + yaw, 0));
            // HDRP: varias pasadas para que TAA, niebla volumétrica y exposición tengan historia.
            for (int k = 0; k < 6; k++) cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes(Path.Combine(outDir, name + ".png"), tex.EncodeToPNG());
        }
        Shot("o_frente", 0, null, false);
        if (System.Environment.GetEnvironmentVariable("DF_DIAG_ARM") == "1")
        {
            var arm = st.GetComponentsInChildren<MeshRenderer>(true).First(r => r.name == "desk_lamp_arm_01");
            Debug.Log("[DF] arm lm=" + arm.lightmapIndex + " probes=" + arm.lightProbeUsage + " refl=" + arm.reflectionProbeUsage + " mats=" + string.Join(",", arm.sharedMaterials.Select(m => m.name + ":" + m.shader.name)));
            var rp = Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
            foreach (var p in rp) p.enabled = false;
            Shot("t_sin_reflejos", 0, null, false);
            foreach (var p in rp) p.enabled = true;
            var spot = lights.First(l => l.name == "lamp_spot"); spot.enabled = false;
            Shot("t_sin_flexo", 0, null, false);
            spot.enabled = true;
            var sm = arm.sharedMaterials; arm.sharedMaterials = new Material[sm.Length].Select(_ => new Material(Shader.Find("HDRP/Lit")) { color = Color.gray }).ToArray();
            Shot("t_brazo_gris", 0, null, false);
            arm.sharedMaterials = sm;
            return;
        }
        // 29-12: con las persianas subidas, como se juega (así se ve lo que hay detrás de cada puerta).
        foreach (var n in new[] { "Shutter_left", "Shutter_right" }) { var s = F(n); if (s != null) s.gameObject.SetActive(false); }
        foreach (var r in st.GetComponentsInChildren<Transform>(true)) if (r.name.StartsWith("Anchor_door") || r.name.StartsWith("Hall") || r.name == "OfficeCam" || r.name == "end_door") Debug.Log($"[DF] {r.name} {r.position:F2} activo={r.gameObject.activeInHierarchy}");
        foreach (var r in st.GetComponentsInChildren<Renderer>()) { var b = r.bounds; if (b.center.z < -2.2f && b.center.z > -2.35f && b.center.x > -1.25f && b.center.x < -0.5f && b.center.y > 1.3f && b.center.y < 1.82f) Debug.Log($"[DF] corcho: {r.name} {b.min:F3} {b.max:F3}"); }
        Shot("o_der_oscuro", 80, null, false);
        Shot("o_izq_luz", -80, "left", false);
        Shot("o_der_luz", 80, "right", false);
        Shot("o_izq_oscuro", -80, null, false);
        Shot("o_izq_locutor", -80, "left", true);
        Shot("o_der_locutor", 80, "right", true);
        RenderTexture.active = null;
        Debug.Log("[DF] Capturas de revisión en " + outDir);
    }
}
