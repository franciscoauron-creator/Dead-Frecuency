// Menos lámparas encendidas en el paseo, con la misma iluminación general (30-12-2026, fran).
//   u.ps1 -Methods DFLuces.Aplicar → apaga lámparas en Paseo.unity, ajusta el relleno sala por sala midiendo las sondas de luz,
//   hornea, guarda y deja fotos de antes y después en Pruebas_probador/luces/ (medidas en luces.txt).
// La lámpara apagada pierde la luz y el brillo del cristal; lo que daba lo ponen las que quedan (×Queda) y un relleno sin foco visible.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class DFLuces
{
    const float Queda = 1.4f;
    /// <summary>Lámparas que se apagan (nombre y z aproximada; NaN = todas las de ese nombre).</summary>
    static readonly (string n, float z)[] Fuera =
    {
        ("pe_globe_light2", float.NaN), ("pe_globe_light3", float.NaN), ("pe_sconce0_light", float.NaN), ("pe_sconce1_light", float.NaN), ("pe_sconce2_light", float.NaN),
        ("pw_fluo0_light", float.NaN), ("pw_fluo4_light", float.NaN), ("GenRoomLamp", 8.1f), ("arch_bulb2", float.NaN), ("as_light", float.NaN),
        ("pend_light1", float.NaN),
    };
    /// <summary>Sala: caja en planta (x0, x1, z0, z1), puntos de relleno y candelas de cada punto (calibradas con Aplicar).</summary>
    class Sala { public string n; public float x0, x1, z0, z1, cd; public Vector3[] p; public double a0, g0, a1, g1; }
    static readonly Sala[] Salas =
    {
        new Sala { n = "pasillo oeste", x0 = -9.4f, x1 = -7.1f, z0 = -1.6f, z1 = 13f, cd = 27.2f, p = new[] { new Vector3(-8.25f, 1.7f, 0.6f), new Vector3(-8.25f, 1.7f, 4.6f), new Vector3(-8.25f, 1.7f, 11.6f) } },
        new Sala { n = "pasillo este", x0 = 3.8f, x1 = 5.4f, z0 = 1.6f, z1 = 14.4f, cd = 2.3f, p = new[] { new Vector3(4.6f, 1.7f, 3.4f), new Vector3(4.6f, 1.7f, 12.4f) } },
        new Sala { n = "generador", x0 = -6f, x1 = 3f, z0 = 4f, z1 = 9.8f, cd = 18.2f, p = new[] { new Vector3(-2.3f, 2.8f, 7f) } },
        new Sala { n = "archivo", x0 = -4.4f, x1 = 2.6f, z0 = 11f, z1 = 17f, cd = 11.8f, p = new[] { new Vector3(1.6f, 2.3f, 14.6f) } },
        new Sala { n = "aseos", x0 = -20f, x1 = -14f, z0 = 7f, z1 = 12.5f, cd = 9.5f, p = new[] { new Vector3(-16.6f, 2.2f, 9.6f) } },
        new Sala { n = "vestíbulo", x0 = -18f, x1 = -7.8f, z0 = 14.6f, z1 = 25.6f, cd = 10.9f, p = new[] { new Vector3(-15.1f, 2.4f, 21.6f), new Vector3(-15.1f, 2.4f, 17.6f) } },
        new Sala { n = "estudio (no se toca)", x0 = -6.2f, x1 = 6.2f, z0 = 22.6f, z1 = 32.4f, p = new Vector3[0] },
        new Sala { n = "oficina (no se toca)", x0 = -2f, x1 = 2f, z0 = -2f, z1 = 1.6f, p = new Vector3[0] },
        new Sala { n = "control", x0 = 5.8f, x1 = 11f, z0 = 15.4f, z1 = 19f, cd = 2.2f, p = new[] { new Vector3(7.4f, 2.0f, 16.4f) } },
    };
    static readonly string[] Cristales = { "pe_tulipa", "ar_bombilla", "ar_bombilla_tenue", "caged_hanging_light", "caged_hanging_light_001", "fluo_tube_001", "mounted_fluorescent_lights",
        "mounted_fluorescent_lights_001", "r_tube_on", "r_bulb", "desk_lamp_arm_01_light_001", "desk_lamp_arm_01_light_002" };

    static Material Apagada(Material m)
    {
        const string dir = "Assets/Materials/DF/apagadas"; if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Materials/DF", "apagadas");
        string p = $"{dir}/{m.name}_apagada.mat"; var o = AssetDatabase.LoadAssetAtPath<Material>(p); if (o != null) return o;
        o = new Material(m); o.SetColor("_EmissiveColor", Color.black); o.SetColor("_EmissiveColorLDR", Color.black); o.SetFloat("_EmissiveIntensity", 0f);
        o.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; AssetDatabase.CreateAsset(o, p); return o;
    }

    /// <summary>Apaga las lámparas y pone el relleno. Después de DeadFrequencyLook.ConfigureScene y antes de hornear.</summary>
    public static void Poner(GameObject station)
    {
        var root = station.transform.Find("RellenoLuces"); if (root != null) { Rellenar(root); return; }
        root = new GameObject("RellenoLuces").transform; root.SetParent(station.transform, true); root.position = Vector3.zero;
        var todas = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); int off = 0;
        foreach (var l in todas)
            if (l.enabled && Fuera.Any(f => f.n == l.name && (float.IsNaN(f.z) || Mathf.Abs(l.transform.position.z - f.z) < 0.5f))) { l.enabled = false; off++; }
        var cristal = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude).Where(r => r.enabled && r.sharedMaterials.Any(m => m != null && Cristales.Contains(m.name))).ToList();
        var on = todas.Where(l => l.enabled && l.type != LightType.Directional).ToList(); int ap = 0;
        foreach (var r in cristal.OrderBy(r => r.name))
        {
            Vector3 c = r.bounds.center; if (c.x > -6.6f && c.x < 6.6f && c.z < 2.9f && c.z > -4f && Mathf.Abs(c.x - 4.6f) > 1f) continue;   // oficina y antesalas: como estaban
            var cerca = on.OrderBy(l => Vector3.Distance(l.transform.position, c)).First(); float d = Vector3.Distance(cerca.transform.position, c); bool queda = d < 0.9f;
            Debug.Log($"[DF] Luces: {r.name} {c:F1} → {(queda ? "encendida con " + cerca.name : "APAGADA")} ({d:F2} m)");
            if (queda) continue;
            r.sharedMaterials = r.sharedMaterials.Select(m => m != null && Cristales.Contains(m.name) ? Apagada(m) : m).ToArray(); ap++;
        }
        foreach (var l in on) if (Conserva(l)) l.intensity *= Queda;
        Rellenar(root); AssetDatabase.SaveAssets();
        Debug.Log($"[DF] Luces: {off} apagadas, {ap} cristales sin brillo, {on.Count(Conserva)} de las que quedan ×{Queda}");
    }
    static bool Conserva(Light l) => l.name == "pe_globe_light0" || l.name == "pe_sconce4_light" || l.name == "pw_fluo2_light" || l.name == "GenRoomLamp" || l.name == "as_light.001" || l.name == "pend_light0";

    static void Rellenar(Transform root)
    {
        foreach (var s in Salas) for (int i = 0; i < s.p.Length; i++)
        {
            string n = $"Relleno {s.n} {i}"; var t = root.Find(n); Light l;
            if (t == null)
            {
                var go = new GameObject(n); go.transform.SetParent(root, false); go.transform.position = s.p[i]; l = DFLight.Add(go, LightType.Point, 1f);
                l.color = s.n == "pasillo este" || s.n == "control" || s.n == "aseos" ? new Color(0.85f, 0.93f, 1f) : new Color(1f, 0.74f, 0.5f);
                l.range = 9f; l.shadows = LightShadows.Soft; l.shapeRadius = 0.3f; l.lightmapBakeType = LightmapBakeType.Baked;
            }
            else l = t.GetComponent<Light>();
            l.intensity = s.cd;
        }
    }

    static void Medir(Sala s, out double a, out double g)
    {
        double sa = 0, sg = 0; int n = 0; var sh = new SphericalHarmonicsL2();
        for (float x = s.x0; x <= s.x1; x += 0.5f) for (float z = s.z0; z <= s.z1; z += 0.5f) foreach (float y in new[] { 0.6f, 1.2f, 1.8f })
        {
            LightProbes.GetInterpolatedProbe(new Vector3(x, y, z), null, out sh);
            double v = System.Math.Max(1e-5, 0.2126 * sh[0, 0] + 0.7152 * sh[1, 0] + 0.0722 * sh[2, 0]); sa += v; sg += System.Math.Log(v); n++;
        }
        a = sa / n; g = System.Math.Exp(sg / n);
    }

    public static void Aplicar()
    {
        const string dir = "Pruebas_probador/luces/"; Directory.CreateDirectory(dir); var inf = new List<string>();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity"); var st = GameObject.Find("Estacion");
        if (st.transform.Find("RellenoLuces") != null) { Debug.LogError("[DF] Luces: la escena ya las tiene; parte de la versión de git anterior"); return; }
        LightProbes.Tetrahedralize(); foreach (var s in Salas) Medir(s, out s.a0, out s.g0);
        Fotos(dir, "a"); Poner(st);
        for (int v = 0; v < 4; v++)
        {
            DeadFrequencyLook.Bake(); LightProbes.Tetrahedralize();
            foreach (var s in Salas) { Medir(s, out s.a1, out s.g1); inf.Add($"vuelta {v}\t{s.n}\trelleno {s.cd:F2} cd\tmedia {s.a0:F3} → {s.a1:F3}\ttípica {s.g0:F3} → {s.g1:F3}"); }
            if (v == 3) break;
            // Regla: que la media de «media» y «típica» quede como antes.
            foreach (var s in Salas) if (s.p.Length > 0) { double r = System.Math.Sqrt(s.a0 / s.a1 * s.g0 / s.g1); s.cd = Mathf.Clamp(s.cd * Mathf.Clamp((float)System.Math.Pow(r, 1.8), 0.3f, 3f), 0.1f, 120f); }
            Rellenar(st.transform.Find("RellenoLuces"));
        }
        File.WriteAllLines(dir + "luces.txt", inf); Fotos(dir, "b"); EditorSceneManager.SaveScene(scene); Debug.Log("[DF] Luces: guardado");
    }

    static void Fotos(string dir, string suf)
    {
        const int W = 960, H = 540; var go = new GameObject("FotoCam"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.03f; cam.farClipPlane = 60f; cam.fieldOfView = 70f; DFRender.SetupPlayerCamera(cam);
        var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        var v = new (string n, Vector3 p, Vector3 a)[]
        {
            ("1_pasillo_o_norte", new Vector3(-8.2f, 1.65f, 13f), new Vector3(-8.2f, 1.4f, 0f)), ("2_pasillo_o_sur", new Vector3(-8.2f, 1.65f, -1f), new Vector3(-8.2f, 1.4f, 12f)),
            ("3_pasillo_e", new Vector3(4.6f, 1.65f, 14f), new Vector3(4.6f, 1.4f, 2f)), ("4_generador", new Vector3(-5.6f, 1.65f, 5f), new Vector3(1f, 1.1f, 8f)),
            ("5_archivo", new Vector3(2.4f, 1.65f, 16.6f), new Vector3(-3f, 1.1f, 12f)), ("6_aseos", new Vector3(-14.6f, 1.65f, 12f), new Vector3(-18.5f, 1.2f, 8f)),
            ("7_vestibulo", new Vector3(-17f, 1.65f, 25f), new Vector3(-9f, 1.3f, 16f)), ("8_vestibulo_entrada", new Vector3(-8.6f, 1.65f, 15.4f), new Vector3(-15f, 1.3f, 24f)), ("9_estudio", new Vector3(5.5f, 1.65f, 32f), new Vector3(-3f, 1.4f, 24f)),
        };
        foreach (var (n, p, a) in v)
        {
            go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(a - p)); for (int f = 0; f < 8; f++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); File.WriteAllBytes($"{dir}{n}_{suf}.jpg", tex.EncodeToJPG(92));
            Debug.Log($"[DF] Foto {n}_{suf}: brillo medio {tex.GetPixels32().Average(c => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b):F1}");
        }
        RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(go);
    }
}
