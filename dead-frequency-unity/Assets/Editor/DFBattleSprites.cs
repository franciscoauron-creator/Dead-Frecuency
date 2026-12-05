// Sprites de la pelea (BattleController): renderiza los modelos 3D de los animatrónicos de frente y los pasa a pixel art
// (fondo transparente, paleta reducida, contorno oscuro). Salen en Assets/Resources/Battle/<clave>.png.
// Uso: u.ps1 -Methods DFBattleSprites.Render   (también deja Capturas/rev/battle_<clave>_raw.png para revisar)
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using DeadFrequency;

public static class DFBattleSprites
{
    const int Raw = 768;          // render 3D
    const int PixelH = 112;       // alto del sprite en píxeles «gordos»
    static readonly Color Key = new Color(1f, 0f, 1f);

    static readonly (string key, string fbx, float yaw)[] Chars =
    {
        ("locutor", "Assets/Characters/locutor.fbx", 0f),
        ("mascota", "Assets/Characters/mascota.fbx", 0f),
        ("coro", "Assets/Characters/coro_v2.fbx", 0f),
    };

    [MenuItem("Dead Frequency/Sprites de la pelea")]
    public static void Render()
    {
        DFMeshyChars.Setup();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory("Assets/Resources/Battle");
        Directory.CreateDirectory("Capturas/rev");

        var camGo = new GameObject("BattleCam");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 22f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60f;
        var hd = camGo.AddComponent<HDAdditionalCameraData>();
        hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
        hd.backgroundColorHDR = Key;
        hd.volumeLayerMask = 0;
        hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
        var rt = new RenderTexture(Raw, Raw, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;

        // Luz de estudio de terror: clave cálida desde arriba-delante, contra fría detrás, relleno muy bajo.
        Light key = DFLight.Add(new GameObject("Key"), LightType.Spot, 4.5f);
        key.color = new Color(1f, 0.82f, 0.6f); key.spotAngle = 60f; key.range = 30f;
        Light rim = DFLight.Add(new GameObject("Rim"), LightType.Spot, 7f);
        rim.color = new Color(0.55f, 0.75f, 1f); rim.spotAngle = 70f; rim.range = 30f;
        Light fill = DFLight.Add(new GameObject("Fill"), LightType.Point, 0.5f);
        fill.color = new Color(0.9f, 0.55f, 0.45f); fill.range = 30f;

        var tex = new Texture2D(Raw, Raw, TextureFormat.RGBA32, false);
        foreach (var (k, fbx, yaw) in Chars)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (prefab == null) { Debug.LogWarning("[DF] Sprites: falta " + fbx); continue; }
            var root = new GameObject("Model_" + k);
            var model = (GameObject)Object.Instantiate(prefab, root.transform, false);
            root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Bounds b = Measure(model);
            float h = b.size.y;
            Vector3 c = b.center;
            float dist = h * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.12f;
            camGo.transform.position = c + Vector3.forward * dist + Vector3.up * h * 0.04f;
            camGo.transform.LookAt(c);
            key.transform.position = c + new Vector3(-h * 0.6f, h * 0.9f, h * 1.6f); key.transform.LookAt(c);
            rim.transform.position = c + new Vector3(h * 0.7f, h * 0.6f, -h * 1.4f); rim.transform.LookAt(c);
            fill.transform.position = c + new Vector3(h * 0.8f, -h * 0.2f, h * 1.2f);

            for (int i = 0; i < 6; i++) cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, Raw, Raw), 0, 0);
            tex.Apply();
            File.WriteAllBytes("Capturas/rev/battle_" + k + "_raw.png", tex.EncodeToPNG());
            File.WriteAllBytes("Assets/Resources/Battle/" + k + ".png", Pixelate(tex).EncodeToPNG());
            Object.DestroyImmediate(root);
        }
        RenderTexture.active = null;
        AssetDatabase.Refresh();
        foreach (var (k, _, _) in Chars)
        {
            var imp = AssetImporter.GetAtPath("Assets/Resources/Battle/" + k + ".png") as TextureImporter;
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
        }
        Debug.Log("[DF] Sprites de la pelea listos en Assets/Resources/Battle");
    }

    /// <summary>Revisión: la cabeza del Locutor de frente, a 35°, 70° y de perfil → Capturas/rev/locutor_cabeza_<grados>.png.</summary>
    public static void HeadShots()
    {
        DFMeshyChars.Setup();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Directory.CreateDirectory("Capturas/rev");
        var camGo = new GameObject("HeadCam");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 20f; cam.nearClipPlane = 0.05f;
        var hd = camGo.AddComponent<HDAdditionalCameraData>();
        hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color; hd.backgroundColorHDR = new Color(0.2f, 0.2f, 0.22f); hd.volumeLayerMask = 0;
        var rt = new RenderTexture(512, 512, 24); cam.targetTexture = rt;
        Light key = DFLight.Add(new GameObject("Key"), LightType.Directional, 2f);
        key.transform.rotation = Quaternion.Euler(30f, 160f, 0f);
        var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/locutor.fbx"));
        Bounds b = Measure(model);
        Vector3 head = new Vector3(b.center.x, b.max.y - b.size.y * 0.12f, b.center.z);
        var tex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
        foreach (float yaw in new[] { 0f, 35f, 70f, 90f })
        {
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            camGo.transform.position = head + dir * b.size.y * 0.9f;
            camGo.transform.LookAt(head);
            for (int i = 0; i < 4; i++) cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 512, 512), 0, 0); tex.Apply();
            File.WriteAllBytes("Capturas/rev/locutor_cabeza_" + yaw + ".png", tex.EncodeToPNG());
        }
        RenderTexture.active = null;
    }

    static Bounds Measure(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static bool IsKey(Color c) => c.r > 0.55f && c.b > 0.55f && c.g < 0.35f;

    /// <summary>Recorta al contenido, reduce a PixelH de alto, cuantiza la paleta y añade contorno de 1 píxel.</summary>
    static Texture2D Pixelate(Texture2D src)
    {
        int n = src.width;
        Color[] px = src.GetPixels();
        int x0 = n, y0 = n, x1 = -1, y1 = -1;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                if (!IsKey(px[y * n + x])) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return src;
        int w = x1 - x0 + 1, h = y1 - y0 + 1;
        int oh = PixelH, ow = Mathf.Max(1, Mathf.RoundToInt(w * (float)oh / h));
        var dst = new Texture2D(ow + 2, oh + 2, TextureFormat.RGBA32, false);
        var outPx = new Color[(ow + 2) * (oh + 2)];
        for (int oy = 0; oy < oh; oy++)
            for (int ox = 0; ox < ow; ox++)
            {
                // Media de la celda (sin el fondo) → color del píxel; menos del 45 % de cobertura → transparente.
                int sx0 = x0 + ox * w / ow, sx1 = x0 + (ox + 1) * w / ow, sy0 = y0 + oy * h / oh, sy1 = y0 + (oy + 1) * h / oh;
                Color sum = Color.clear; int cnt = 0, tot = 0;
                for (int sy = sy0; sy < Mathf.Max(sy0 + 1, sy1); sy++)
                    for (int sx = sx0; sx < Mathf.Max(sx0 + 1, sx1); sx++)
                    {
                        tot++;
                        Color c = px[sy * n + sx];
                        if (IsKey(c)) continue;
                        sum += c; cnt++;
                    }
                Color o = Color.clear;
                if (cnt > tot * 0.45f)
                {
                    o = sum / cnt;
                    const float lv = 7f;   // paleta: 8 niveles por canal y un poco de contraste
                    o.r = Mathf.Round(Mathf.Clamp01((o.r - 0.5f) * 1.15f + 0.5f) * lv) / lv;
                    o.g = Mathf.Round(Mathf.Clamp01((o.g - 0.5f) * 1.15f + 0.5f) * lv) / lv;
                    o.b = Mathf.Round(Mathf.Clamp01((o.b - 0.5f) * 1.15f + 0.5f) * lv) / lv;
                    o.a = 1f;
                }
                outPx[(oy + 1) * (ow + 2) + ox + 1] = o;
            }
        // Contorno: píxel transparente pegado a uno opaco → casi negro.
        var final = (Color[])outPx.Clone();
        int W = ow + 2, H = oh + 2;
        Color line = new Color(0.05f, 0.03f, 0.04f, 1f);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (outPx[y * W + x].a > 0f) continue;
                bool edge = (x > 0 && outPx[y * W + x - 1].a > 0f) || (x < W - 1 && outPx[y * W + x + 1].a > 0f)
                         || (y > 0 && outPx[(y - 1) * W + x].a > 0f) || (y < H - 1 && outPx[(y + 1) * W + x].a > 0f);
                if (edge) final[y * W + x] = line;
            }
        dst.SetPixels(final);
        dst.Apply();
        return dst;
    }
}
