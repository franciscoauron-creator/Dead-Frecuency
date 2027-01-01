// SÃ³tano (2Âº mapa, primera persona) Â· blockout + El Oyente (04-12-2026).
//   Unity -batchmode -quit -projectPath <proyecto> -executeMethod DFSotanoBuild.Build
// Monta Assets/Scenes/Sotano.unity con:
//  - Salas: Escalera (entrada), pasillo, Calderas (suelo mÃ¡s bajo, escalones), conducto de techo bajo (1,70 m libres),
//    Lavadero, pasillo con recodo y Trastero. Bucle cerrado: se puede rodear a El Oyente.
//  - Escondites: hueco bajo la escalera, detrÃ¡s de la caldera, armario del lavadero y dos taquillas del trastero.
//  - Cristales en el suelo del pasillo (crujen aunque vayas agachado).
//  - Grafo de paso para la IA (SotanoNode) con salas, pasos, esquinas, escondites y tramos bajos.
//  - Texturas HORNEADAS por cÃ³digo a PNG (Assets/Sotano/Texturas): hormigÃ³n, suelo hÃºmedo, azulejo y Ã“XIDO
//    (tuberÃ­as, puertas, taquillas, caldera). ProyecciÃ³n triplanar para no estirarlas en los bloques.
//  - El Oyente: modelo de Meshy (Arte/nuevo/oyente_meshy) con el rig de 31 huesos, OyenteBody (IK propio) y OyenteMind.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using DeadFrequency.Sotano;
using UnityEditor;
using UnityEditor.Rendering.HighDefinition;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFSotanoBuild
{
    const string ScenePath = "Assets/Scenes/Sotano.unity";
    const string Dir = "Assets/Sotano";
    const string TexDir = Dir + "/Texturas";
    const string MatDir = Dir + "/Materiales";
    const string OyenteDir = "Assets/Characters/Oyente";
    const string OyenteSrc = "Arte/nuevo/oyente_meshy";

    static Material mWall, mFloor, mRust, mTile, mBulb, mGlass, mDark, mBoilerGlow;
    static Transform geo;

    [MenuItem("Dead Frequency/Montar sÃ³tano (prueba)")]
    public static void Build()
    {
        Directory.CreateDirectory(TexDir); Directory.CreateDirectory(MatDir); Directory.CreateDirectory(OyenteDir);
        BakeTextures();
        MakeMaterials();
        var oyentePrefab = ImportOyente();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        DFHdrpSetup.AddNightVolumes();
        geo = new GameObject("Sotano_Geometria").transform;

        BuildRooms();
        BuildProps();
        var nodes = BuildGraph();
        BuildLights();

        // Jugador
        var player = new GameObject("Jugador");
        player.layer = 2;   // Ignore Raycast: los rayos de los pies de El Oyente no lo pisan
        player.transform.SetPositionAndRotation(new Vector3(-1.5f, 0.05f, -1.5f), Quaternion.Euler(0, 90f, 0));
        player.AddComponent<CharacterController>();
        var eye = new GameObject("Eye"); eye.transform.SetParent(player.transform, false);
        var cam = eye.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        eye.AddComponent<AudioListener>(); eye.tag = "MainCamera";
        DFRender.SetupPlayerCamera(cam);
        player.AddComponent<FirstPersonWalker>();
        var spawn = new GameObject("Spawn_escalera").transform;
        spawn.SetPositionAndRotation(player.transform.position, player.transform.rotation);

        // El Oyente
        var oy = new GameObject("ElOyente");
        oy.transform.SetPositionAndRotation(new Vector3(15.5f, -0.35f, 15.5f), Quaternion.Euler(0, 200f, 0));
        if (oyentePrefab != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(oyentePrefab);
            model.name = "modelo";
            model.transform.SetParent(oy.transform, false);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            if (OyenteMats != null)
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                        if (ms[i] == null || !ms[i].name.StartsWith("Oyente_v3"))
                            ms[i] = r.name.Contains("piezas") ? OyenteMats[1] : OyenteMats[0];
                    r.sharedMaterials = ms;
                }
        }
        var body = oy.AddComponent<OyenteBody>(); body.groundMask = 1;
        oy.AddComponent<OyenteMind>();

        var dir = new GameObject("SotanoDirector").AddComponent<SotanoDirector>();
        dir.spawn = spawn;

        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == ScenePath)) { list.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); }
        AssetDatabase.SaveAssets();
        Debug.Log($"[DF] SÃ³tano montado: {ScenePath} Â· {nodes} nodos Â· Oyente {(oyentePrefab != null ? "OK" : "SIN MODELO")}");
    }

    // ================================================================== entorno de pruebas de El Oyente (04-12-2026)
    // fran: «Por ahora al sótano le falta mucho por lo que crea un entorno de pruebas para su mecánica».
    // Pasillos de 2 m con recodos, un cruce, un marco de puerta, salas al norte y al sur y objetos que hacen ruido.
    //
    //            [SALA NORTE]──┐
    //   ┌───────── P.OESTE ────┘ │ (puerta)
    //   │ bajada                 P.NORTE
    //   │                        │
    // [INICIO]── PASILLO ─────[CRUCE]
    //                            │
    //                            P.SUR (marco de puerta)
    //                            │
    //                         [SALA SUR] (radio vieja que suena sola)
    const string PruebaPath = "Assets/Scenes/SotanoPrueba.unity";

    [MenuItem("Dead Frequency/Montar entorno de pruebas de El Oyente")]
    public static void BuildPrueba()
    {
        Directory.CreateDirectory(TexDir); Directory.CreateDirectory(MatDir); Directory.CreateDirectory(OyenteDir);
        MakeMaterials();
        var oyentePrefab = ImportOyente();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        DFHdrpSetup.AddNightVolumes();
        geo = new GameObject("Prueba_Geometria").transform;

        // 05-12-2026 (fran: «que tenga más luz y que sea más abierto»): pasillos de 4 m en vez de 2, salas más grandes,
        // techo a 3,2 m y el doble de bombillas, más fuertes y casi sin parpadeo. Mismo recorrido y mismas esquinas.
        const float H = 3.2f;
        Room("Inicio", -4, 4, -4, 4, 0f, H, mWall, D('E', -2, 2, 3.0f));
        Room("Pasillo", 4, 12, -2, 2, 0f, H, mWall, Open('W'), Open('E'), D('N', 5, 9, 3.0f));
        Room("Cruce", 12, 20, -2, 2, 0f, H, mWall, Open('W'), D('N', 14, 18, 3.0f), D('S', 14, 18, 3.0f));
        Room("PasilloNorte", 14, 18, 2, 10, 0f, H, mWall, Open('S'), Open('N'));
        Room("SalaNorte", 10, 22, 10, 19, 0f, H, mTile, D('S', 14, 18, 3.0f), D('W', 12, 16, 3.0f));
        Room("PasilloOeste", 5, 10, 12, 16, 0f, H, mWall, Open('E'), D('S', 5, 9, 3.0f));
        Room("Bajada", 5, 9, 2, 12, 0f, H, mWall, Open('N'), Open('S'));
        Room("PasilloSur", 14, 18, -10, -2, 0f, H, mWall, Open('N'), Open('S'));
        Room("SalaSur", 10, 22, -18, -10, 0f, H, mWall, D('N', 14, 18, 3.0f));
        // marco de puerta en mitad del pasillo sur (hueco de 1,4 m y dintel a 2,1 m): obliga a pasar justo
        Box("marco_izq", new Vector3(14.65f, H / 2, -6.5f), new Vector3(1.3f, H, 0.25f), mRust);
        Box("marco_der", new Vector3(17.35f, H / 2, -6.5f), new Vector3(1.3f, H, 0.25f), mRust);
        Box("marco_dintel", new Vector3(16f, 2.1f + (H - 2.1f) / 2f, -6.5f), new Vector3(1.4f, H - 2.1f, 0.25f), mRust);
        Box("puerta_abierta", new Vector3(16.75f, 1.02f, -5.95f), new Vector3(0.05f, 2.04f, 1.0f), mRust, true, 0f);
        // pilares en el cruce y en la sala norte (más esquinas que rodear)
        Box("pilar_cruce", new Vector3(19f, H / 2, 1.2f), new Vector3(0.5f, H, 0.5f), mWall);
        Box("pilar_norte", new Vector3(19f, H / 2, 14.5f), new Vector3(0.6f, H, 0.6f), mWall);
        Locker("taquilla_norte", new Vector3(10.45f, 0f, 17.8f));
        Prop("steel_frame_shelves_01", new Vector3(21.4f, 0f, -15f), 90);
        Prop("wooden_military_crate", new Vector3(11f, 0f, -17f), 15);

        // objetos ruidosos
        void Ruido(string name, Vector3 p, string what, float radius, float interval, Vector3 size, Material mat)
        {
            var g = Box(name, p + Vector3.up * size.y / 2f, size, mat, false);
            GameObjectUtility.SetStaticEditorFlags(g, 0);
            var r = g.AddComponent<SotanoRuidoso>(); r.what = what; r.noiseRadius = radius; r.interval = interval; r.tips = interval <= 0f && what != "cristales";
        }
        Ruido("lata_pasillo", new Vector3(9f, 0f, 1.0f), "lata", 10f, 0f, new Vector3(0.08f, 0.12f, 0.08f), mRust);
        Ruido("lata_bajada", new Vector3(6f, 0f, 7f), "lata", 10f, 0f, new Vector3(0.08f, 0.12f, 0.08f), mRust);
        Ruido("cubo_norte", new Vector3(16.8f, 0f, 6f), "cubo", 12f, 0f, new Vector3(0.3f, 0.32f, 0.3f), mRust);
        Ruido("cristales_cruce", new Vector3(13.6f, 0f, -1.2f), "cristales", 9f, 0f, new Vector3(0.8f, 0.01f, 0.8f), mGlass);
        Ruido("radio_vieja", new Vector3(20.8f, 0.8f, -17.4f), "radio", 14f, 25f, new Vector3(0.45f, 0.28f, 0.2f), mDark);
        Box("mesa_radio", new Vector3(20.8f, 0.4f, -17.4f), new Vector3(1.0f, 0.8f, 0.6f), mRust);

        // grafo
        var root = new GameObject("Sotano_Nodos").transform;
        var N = new Dictionary<string, SotanoNode>();
        void Add(string id, NodeKind k, string room, Vector3 p, Vector3 peek = default)
        {
            var g = new GameObject("Nodo_" + k + "_" + id);
            g.transform.SetParent(root, false); g.transform.position = p;
            var n = g.AddComponent<SotanoNode>(); n.kind = k; n.room = room; n.peek = peek; N[id] = n;
        }
        void L(string a, string b) { N[a].links.Add(N[b]); N[b].links.Add(N[a]); }
        // las esquinas, algo arrimadas al canto de dentro del giro (en pasillos de 4 m el canto queda más lejos)
        Add("inicio", NodeKind.Room, "Inicio", new Vector3(0, 0, 0));
        Add("esquina_bajada", NodeKind.Corner, "Pasillo", new Vector3(6.6f, 0, 0.8f));
        Add("pasillo", NodeKind.Pass, "Pasillo", new Vector3(10f, 0, 0));
        Add("cruce", NodeKind.Corner, "Cruce", new Vector3(15.2f, 0, 0));
        Add("pasillo_norte", NodeKind.Pass, "PasilloNorte", new Vector3(16f, 0, 6.5f));
        Add("sala_norte", NodeKind.Room, "SalaNorte", new Vector3(16f, 0, 14.5f));
        Add("puerta_oeste_norte", NodeKind.Corner, "SalaNorte", new Vector3(11.2f, 0, 14f));
        Add("pasillo_oeste", NodeKind.Pass, "PasilloOeste", new Vector3(9.2f, 0, 14f));
        Add("esquina_oeste", NodeKind.Corner, "PasilloOeste", new Vector3(7.6f, 0, 12.8f));
        Add("bajada", NodeKind.Pass, "Bajada", new Vector3(7f, 0, 7f));
        Add("pasillo_sur", NodeKind.Pass, "PasilloSur", new Vector3(16f, 0, -4.5f));
        Add("marco", NodeKind.Pass, "PasilloSur", new Vector3(16f, 0, -8f));
        Add("sala_sur", NodeKind.Room, "SalaSur", new Vector3(16f, 0, -14f));
        Add("taquilla", NodeKind.Hide, "taquilla", new Vector3(10.45f, 0, 17.8f), Vector3.left);
        L("inicio", "esquina_bajada"); L("esquina_bajada", "pasillo"); L("pasillo", "cruce");
        L("cruce", "pasillo_norte"); L("pasillo_norte", "sala_norte");
        L("sala_norte", "puerta_oeste_norte"); L("puerta_oeste_norte", "pasillo_oeste"); L("pasillo_oeste", "esquina_oeste");
        L("esquina_oeste", "bajada"); L("bajada", "esquina_bajada");
        L("cruce", "pasillo_sur"); L("pasillo_sur", "marco"); L("marco", "sala_sur");
        L("sala_norte", "taquilla");

        // luces
        var warm = new Color(1f, 0.72f, 0.42f);
        // luces (05-12-2026): el doble de bombillas y mucho más fuertes (06-12: ×2 otra vez, las primeras salían oscuras); con sombra solo las 6 principales (rendimiento)
        var cold = new Color(0.8f, 0.9f, 1f);
        Bulb("luz_inicio", new Vector3(0f, 2.9f, 0f), 3.2f, 15f, warm, 0.03f);
        Bulb("luz_pasillo", new Vector3(8f, 2.9f, 0f), 2.8f, 14f, warm, 0.12f, false);
        Bulb("luz_cruce", new Vector3(16f, 2.9f, 0f), 3f, 14f, warm, 0.05f);
        Bulb("luz_pasillo_norte", new Vector3(16f, 2.9f, 6.5f), 2.4f, 13f, warm, 0.08f, false);
        Bulb("luz_norte", new Vector3(13f, 2.9f, 14.5f), 3f, 15f, cold, 0.05f);
        Bulb("luz_norte_2", new Vector3(19.5f, 2.9f, 16.5f), 2.6f, 14f, cold, 0.05f, false);
        Bulb("luz_bajada", new Vector3(7f, 2.9f, 7f), 2.6f, 14f, warm, 0.15f, false);
        Bulb("luz_oeste", new Vector3(7.5f, 2.9f, 14f), 2.6f, 13f, warm, 0.1f);
        Bulb("luz_pasillo_sur", new Vector3(16f, 2.9f, -4.5f), 2.4f, 13f, warm, 0.08f, false);
        Bulb("luz_sur", new Vector3(13f, 2.9f, -14f), 3f, 15f, warm, 0.05f);
        Bulb("luz_sur_2", new Vector3(19f, 2.9f, -14f), 2.6f, 14f, warm, 0.05f);

        // jugador y El Oyente
        var player = new GameObject("Jugador");
        player.layer = 2;
        player.transform.SetPositionAndRotation(new Vector3(-1.5f, 0.05f, -1.5f), Quaternion.Euler(0, 90f, 0));
        player.AddComponent<CharacterController>();
        var eye = new GameObject("Eye"); eye.transform.SetParent(player.transform, false);
        var cam = eye.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        eye.AddComponent<AudioListener>(); eye.tag = "MainCamera";
        DFRender.SetupPlayerCamera(cam);
        player.AddComponent<FirstPersonWalker>();
        var spawn = new GameObject("Spawn_inicio").transform;
        spawn.SetPositionAndRotation(player.transform.position, player.transform.rotation);
        var oy = new GameObject("ElOyente");
        oy.transform.SetPositionAndRotation(new Vector3(16f, 0f, -14f), Quaternion.Euler(0, 0f, 0));
        if (oyentePrefab != null)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(oyentePrefab);
            model.name = "modelo";
            model.transform.SetParent(oy.transform, false);
            foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
            if (OyenteMats != null)
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    var ms = r.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                        if (ms[i] == null || !ms[i].name.StartsWith("Oyente_v3"))
                            ms[i] = r.name.Contains("piezas") ? OyenteMats[1] : OyenteMats[0];
                    r.sharedMaterials = ms;
                }
        }
        var body = oy.AddComponent<OyenteBody>(); body.groundMask = 1;
        oy.AddComponent<OyenteMind>();
        var dir = new GameObject("SotanoDirector").AddComponent<SotanoDirector>();
        dir.spawn = spawn; dir.label = "PRUEBA: OYENTE (entorno de pruebas)";

        EditorSceneManager.SaveScene(scene, PruebaPath);
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == PruebaPath)) { list.Add(new EditorBuildSettingsScene(PruebaPath, true)); EditorBuildSettings.scenes = list.ToArray(); }
        AssetDatabase.SaveAssets();
        Debug.Log($"[DF] Entorno de pruebas de El Oyente montado: {PruebaPath} · {N.Count} nodos · Oyente {(oyentePrefab != null ? "OK" : "SIN MODELO")}");
    }

    // ================================================================== texturas horneadas
    static float Fbm(float x, float y, int oct = 5)
    {
        float s = 0f, a = 0.5f, f = 1f;
        for (int i = 0; i < oct; i++) { s += a * Mathf.PerlinNoise(x * f + 13.1f * i, y * f + 7.7f * i); a *= 0.5f; f *= 2.03f; }
        return s;
    }

    // Ruido que se repite en los bordes (para que la textura no tenga costuras): mezcla de 4 muestras.
    static float TileFbm(float u, float v, float scale, int oct = 5)
    {
        float a = Fbm(u * scale, v * scale, oct), b = Fbm((u - 1f) * scale, v * scale, oct);
        float c = Fbm(u * scale, (v - 1f) * scale, oct), d = Fbm((u - 1f) * scale, (v - 1f) * scale, oct);
        float ab = Mathf.Lerp(a, b, u), cd = Mathf.Lerp(c, d, u);
        return Mathf.Lerp(ab, cd, v);
    }

    static void Save(string name, int n, System.Func<float, float, Color> f, bool srgb)
    {
        string path = TexDir + "/" + name + ".png";
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false, !srgb);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) px[y * n + x] = f((x + 0.5f) / n, (y + 0.5f) / n);
        t.SetPixels(px); t.Apply();
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.sRGBTexture = srgb; ti.wrapMode = TextureWrapMode.Repeat; ti.mipmapEnabled = true; ti.maxTextureSize = 1024;
        ti.SaveAndReimport();
    }

    static void BakeTextures()
    {
        const int N = 512;
        // HormigÃ³n de pared: gris sucio, manchas de humedad y salpicaduras de Ã³xido que escurren.
        Save("hormigon_albedo", N, (u, v) =>
        {
            float n = TileFbm(u, v, 6f), m = TileFbm(u + 0.3f, v, 2.5f), sp = TileFbm(u, v, 40f, 2);
            float damp = Mathf.SmoothStep(0.45f, 0.7f, m);
            float rustStreak = Mathf.SmoothStep(0.62f, 0.75f, TileFbm(u, v * 0.15f, 9f, 3)) * 0.6f;
            var c = Color.Lerp(new Color(0.34f, 0.33f, 0.31f), new Color(0.22f, 0.21f, 0.2f), n);
            c = Color.Lerp(c, new Color(0.13f, 0.13f, 0.12f), damp * 0.7f);
            c = Color.Lerp(c, new Color(0.33f, 0.16f, 0.07f), rustStreak);
            c *= 0.85f + sp * 0.3f;
            c.a = 1f; return c;
        }, true);
        Save("hormigon_mask", N, (u, v) =>
        {
            float damp = Mathf.SmoothStep(0.45f, 0.7f, TileFbm(u + 0.3f, v, 2.5f));
            return new Color(0f, 1f, 0f, Mathf.Lerp(0.12f, 0.55f, damp));   // R metal, G AO, B detalle, A suavidad
        }, false);
        // Suelo: hormigÃ³n mÃ¡s oscuro con charcos (mÃ¡s brillantes).
        Save("suelo_albedo", N, (u, v) =>
        {
            float n = TileFbm(u, v, 5f), cr = TileFbm(u, v, 22f, 3), pud = Mathf.SmoothStep(0.55f, 0.62f, TileFbm(u + 0.5f, v + 0.2f, 2f));
            var c = Color.Lerp(new Color(0.2f, 0.19f, 0.18f), new Color(0.1f, 0.095f, 0.09f), n);
            c = Color.Lerp(c, c * 0.45f, Mathf.SmoothStep(0.62f, 0.66f, cr));   // grietas
            c = Color.Lerp(c, new Color(0.05f, 0.05f, 0.05f), pud * 0.6f);
            c.a = 1f; return c;
        }, true);
        Save("suelo_mask", N, (u, v) =>
        {
            float pud = Mathf.SmoothStep(0.55f, 0.62f, TileFbm(u + 0.5f, v + 0.2f, 2f));
            return new Color(0f, 1f, 0f, Mathf.Lerp(0.18f, 0.88f, pud));
        }, false);
        // Ã“XIDO horneado: metal pintado de verde industrial, desconchado, con costras de Ã³xido y chorretones.
        Save("oxido_albedo", N, (u, v) =>
        {
            float big = TileFbm(u, v, 3f), mid = TileFbm(u + 0.2f, v + 0.7f, 9f), fine = TileFbm(u, v, 48f, 2);
            float streak = TileFbm(u * 1f, v * 0.12f, 14f, 3);
            float rust = Mathf.SmoothStep(0.48f, 0.6f, big * 0.6f + mid * 0.4f + (streak - 0.5f) * 0.5f);
            float peel = Mathf.SmoothStep(0.56f, 0.6f, mid);   // pintura saltada: se ve el metal
            var paint = Color.Lerp(new Color(0.16f, 0.22f, 0.17f), new Color(0.1f, 0.14f, 0.11f), fine);
            var metal = new Color(0.32f, 0.31f, 0.3f);
            var rustC = Color.Lerp(new Color(0.42f, 0.17f, 0.05f), new Color(0.18f, 0.07f, 0.03f), fine * 0.8f + mid * 0.4f);
            var c = Color.Lerp(paint, metal, peel * (1f - rust));
            c = Color.Lerp(c, rustC, rust);
            c.a = 1f; return c;
        }, true);
        Save("oxido_mask", N, (u, v) =>
        {
            float big = TileFbm(u, v, 3f), mid = TileFbm(u + 0.2f, v + 0.7f, 9f);
            float streak = TileFbm(u * 1f, v * 0.12f, 14f, 3);
            float rust = Mathf.SmoothStep(0.48f, 0.6f, big * 0.6f + mid * 0.4f + (streak - 0.5f) * 0.5f);
            float peel = Mathf.SmoothStep(0.56f, 0.6f, mid) * (1f - rust);
            return new Color(peel * 0.9f, 1f, 0f, Mathf.Lerp(0.42f, 0.08f, rust) + peel * 0.2f);
        }, false);
        // Azulejo del lavadero: blanco amarillento, juntas negras, desconchones.
        Save("azulejo_albedo", N, (u, v) =>
        {
            float gu = Mathf.Repeat(u * 6f, 1f), gv = Mathf.Repeat(v * 6f, 1f);
            bool grout = gu < 0.04f || gv < 0.04f;
            float dirt = TileFbm(u, v, 4f), chip = Mathf.SmoothStep(0.66f, 0.7f, TileFbm(u + 0.1f, v, 12f, 3));
            var c = grout ? new Color(0.08f, 0.07f, 0.06f) : Color.Lerp(new Color(0.62f, 0.6f, 0.5f), new Color(0.35f, 0.32f, 0.24f), dirt);
            c = Color.Lerp(c, new Color(0.26f, 0.25f, 0.23f), chip);
            c.a = 1f; return c;
        }, true);
        Save("azulejo_mask", N, (u, v) =>
        {
            float gu = Mathf.Repeat(u * 6f, 1f), gv = Mathf.Repeat(v * 6f, 1f);
            bool grout = gu < 0.04f || gv < 0.04f;
            return new Color(0f, 1f, 0f, grout ? 0.1f : 0.7f);
        }, false);
    }

    static Material Lit(string name, string tex, float worldScale, Color tint)
    {
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var lit = Shader.Find("HDRP/Lit");
        if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
        m.shader = lit;
        m.SetColor("_BaseColor", tint);
        if (tex != null)
        {
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + tex + "_albedo.png"));
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + tex + "_mask.png"));
            m.SetFloat("_MetallicRemapMin", 0f); m.SetFloat("_MetallicRemapMax", 1f);
            m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 1f);
            m.SetFloat("_UVBase", 5f);            // triplanar
            m.SetFloat("_TexWorldScale", worldScale);
        }
        HDShaderUtils.ResetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Emissive(string name, Color c, float nits)
    {
        var m = Lit(name, null, 1f, Color.black);
        m.SetColor("_EmissiveColor", c * nits);
        m.SetColor("_EmissiveColorLDR", c);
        m.SetFloat("_UseEmissiveIntensity", 0f);
        m.EnableKeyword("_EMISSIVE_COLOR_MAP");
        HDShaderUtils.ResetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void MakeMaterials()
    {
        mWall = Lit("Sotano_Hormigon", "hormigon", 0.45f, Color.white);
        mFloor = Lit("Sotano_Suelo", "suelo", 0.4f, Color.white);
        mRust = Lit("Sotano_Oxido", "oxido", 0.9f, Color.white);
        mTile = Lit("Sotano_Azulejo", "azulejo", 0.5f, Color.white);
        mDark = Lit("Sotano_Oscuro", null, 1f, new Color(0.03f, 0.03f, 0.03f));
        mGlass = Lit("Sotano_Cristal", null, 1f, new Color(0.25f, 0.3f, 0.3f));
        mGlass.SetFloat("_Smoothness", 0.95f);
        mBulb = Emissive("Sotano_Bombilla", new Color(1f, 0.75f, 0.45f), DFLight.EmissionNits(6f));
        mBoilerGlow = Emissive("Sotano_Brasas", new Color(1f, 0.25f, 0.05f), DFLight.EmissionNits(3f));
        DFAge.ApplyIn(MatDir);
    }

    // ================================================================== El Oyente
    // El Oyente v3 (04-12-2026): cuerpo de Meshy limpio + cabeza de radio de la v2, brazo corto, vértebras lumbares y
    // cables colgantes con huesos (44 huesos). Dos materiales: cuerpo (textura de Meshy) y piezas (atlas horneado).
    const string OyenteV3Src = "Arte/nuevo/oyente_v3";
    static Material[] OyenteMats;
    static GameObject ImportOyente()
    {
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string src = Path.Combine(root, OyenteV3Src);
        if (!File.Exists(Path.Combine(src, "oyente_v3.fbx"))) return ImportOyenteMeshy();
        string fbxDst = OyenteDir + "/oyente_v3.fbx";
        string[] files = { "oyente_v3.fbx", "oyente_v3_tex.png", "oyente_v3_piezas_base.png", "oyente_v3_piezas_mask.png" };
        bool changed = false;
        foreach (var f in files)
        {
            string s = Path.Combine(src, f), d = OyenteDir + "/" + f;
            if (!File.Exists(s)) continue;
            if (!File.Exists(d) || File.GetLastWriteTimeUtc(s) > File.GetLastWriteTimeUtc(d)) { File.Copy(s, d, true); changed = true; }
        }
        if (changed) AssetDatabase.Refresh();
        foreach (var f in files.Skip(1))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(OyenteDir + "/" + f);
            if (ti == null) continue;
            bool data = f.EndsWith("_mask.png");
            if (ti.maxTextureSize != 2048 || ti.sRGBTexture == data) { ti.maxTextureSize = 2048; ti.sRGBTexture = !data; ti.SaveAndReimport(); }
        }
        var cuerpo = Lit("Oyente_v3_Cuerpo", null, 1f, Color.white);
        cuerpo.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(OyenteDir + "/oyente_v3_tex.png"));
        cuerpo.SetFloat("_Smoothness", 0.42f); cuerpo.SetFloat("_Metallic", 0f);
        HDShaderUtils.ResetMaterialKeywords(cuerpo);
        var piezas = Lit("Oyente_v3_Piezas", null, 1f, Color.white);
        piezas.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(OyenteDir + "/oyente_v3_piezas_base.png"));
        piezas.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(OyenteDir + "/oyente_v3_piezas_mask.png"));
        piezas.SetFloat("_MetallicRemapMin", 0f); piezas.SetFloat("_MetallicRemapMax", 1f);
        piezas.SetFloat("_SmoothnessRemapMin", 0f); piezas.SetFloat("_SmoothnessRemapMax", 0.85f);
        HDShaderUtils.ResetMaterialKeywords(piezas);
        EditorUtility.SetDirty(cuerpo); EditorUtility.SetDirty(piezas);

        var imp = (ModelImporter)AssetImporter.GetAtPath(fbxDst);
        imp.globalScale = 1f; imp.useFileScale = true;
        imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        imp.importCameras = false; imp.importLights = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_oyente_v3_cuerpo"), cuerpo);
        imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MAT_oyente_v3_piezas"), piezas);
        imp.SaveAndReimport();
        // red de seguridad: cualquier material que no se haya reasignado se cambia en el modelo al instanciarlo (Build)
        OyenteMats = new[] { cuerpo, piezas };
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxDst);
        int nb = go != null ? go.GetComponentsInChildren<Transform>(true).Length : 0;
        Debug.Log($"[DF] Oyente v3 importado: {fbxDst} · {nb} transformaciones · {(go != null ? go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length : 0)} mallas");
        return go;
    }

    static GameObject ImportOyenteMeshy()
    {
        string fbxDst = OyenteDir + "/oyente_meshy.fbx", texDst = OyenteDir + "/oyente_meshy_tex.png";
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string fbxSrc = Path.Combine(root, OyenteSrc, "oyente_meshy.fbx"), texSrc = Path.Combine(root, OyenteSrc, "oyente_meshy_tex.png");
        if (!File.Exists(fbxSrc)) { Debug.LogWarning("[DF] Falta " + fbxSrc); return null; }
        bool changed = !File.Exists(fbxDst) || File.GetLastWriteTimeUtc(fbxSrc) > File.GetLastWriteTimeUtc(fbxDst);
        if (changed) { File.Copy(fbxSrc, fbxDst, true); if (File.Exists(texSrc)) File.Copy(texSrc, texDst, true); AssetDatabase.Refresh(); }
        var ti = (TextureImporter)AssetImporter.GetAtPath(texDst);
        if (ti != null && ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; ti.SaveAndReimport(); }

        var mat = Lit("Oyente_Meshy", null, 1f, Color.white);
        mat.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texDst));
        mat.SetFloat("_Smoothness", 0.42f);
        mat.SetFloat("_Metallic", 0f);
        HDShaderUtils.ResetMaterialKeywords(mat);

        var imp = (ModelImporter)AssetImporter.GetAtPath(fbxDst);
        imp.globalScale = 1f; imp.useFileScale = true;
        imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.Generic;
        imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
        imp.importCameras = false; imp.importLights = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        foreach (var src in AssetDatabase.LoadAllAssetsAtPath(fbxDst).OfType<Material>())
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), src.name), mat);
        imp.SaveAndReimport();
        // por si el material embebido tenÃ­a otro nombre: se fuerza en el prefab al instanciar
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(fbxDst);
        return go;
    }

    // ================================================================== geometrÃ­a
    static GameObject Box(string name, Vector3 center, Vector3 size, Material m, bool collider = true, float rotY = 0f, Transform parent = null)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        g.transform.SetParent(parent ?? geo, false);
        g.transform.position = center;
        g.transform.rotation = Quaternion.Euler(0, rotY, 0);
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        return g;
    }

    static GameObject Pipe(string name, Vector3 a, Vector3 b, float r, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(geo, false);
        g.transform.position = (a + b) / 2f;
        g.transform.up = (b - a).normalized;
        g.transform.localScale = new Vector3(r * 2f, Vector3.Distance(a, b) / 2f, r * 2f);
        g.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    struct Door { public char side; public float a, b, top; public bool open; }
    static Door D(char side, float a, float b, float top) => new Door { side = side, a = a, b = b, top = top };
    static Door Open(char side) => new Door { side = side, open = true };

    const float T = 0.2f;   // grosor de muro

    /// <summary>Sala rectangular: suelo, techo y 4 muros con huecos de puerta (o lado abierto).</summary>
    static void Room(string name, float x0, float x1, float z0, float z1, float floor, float ceil, Material wall, params Door[] doors)
    {
        var parent = new GameObject(name).transform; parent.SetParent(geo, false);
        Box(name + "_suelo", new Vector3((x0 + x1) / 2, floor - 0.1f, (z0 + z1) / 2), new Vector3(x1 - x0 + T, 0.2f, z1 - z0 + T), mFloor, true, 0, parent);
        Box(name + "_techo", new Vector3((x0 + x1) / 2, ceil + 0.1f, (z0 + z1) / 2), new Vector3(x1 - x0 + T, 0.2f, z1 - z0 + T), wall == mTile ? mWall : wall, true, 0, parent);
        foreach (char s in "NSEW")
        {
            var ds = doors.Where(d => d.side == s).ToList();
            if (ds.Any(d => d.open)) continue;
            bool alongX = s == 'N' || s == 'S';
            float lo = alongX ? x0 : z0, hi = alongX ? x1 : z1;
            float fixedC = s == 'N' ? z1 : s == 'S' ? z0 : s == 'E' ? x1 : x0;
            float h = ceil - floor;
            var gaps = ds.OrderBy(d => d.a).ToList();
            float cur = lo - T / 2;
            void Seg(float from, float to, float y0, float y1)
            {
                if (to - from < 0.01f || y1 - y0 < 0.01f) return;
                float c = (from + to) / 2, len = to - from;
                var center = alongX ? new Vector3(c, (y0 + y1) / 2, fixedC) : new Vector3(fixedC, (y0 + y1) / 2, c);
                var size = alongX ? new Vector3(len, y1 - y0, T) : new Vector3(T, y1 - y0, len);
                Box(name + "_muro_" + s, center, size, wall, true, 0, parent);
            }
            foreach (var g in gaps)
            {
                Seg(cur, g.a, floor, ceil);
                Seg(g.a, g.b, g.top, ceil);       // dintel
                cur = g.b;
            }
            Seg(cur, hi + T / 2, floor, ceil);
        }
    }

    static void BuildRooms()
    {
        // R0 Escalera (entrada)
        Room("Escalera", -3, 3, -3, 3, 0f, 2.6f, mWall, D('E', -1, 1, 2.2f));
        // escalera que sube a una trampilla tapiada: macizos a la izquierda, losas en vuelo a la derecha (hueco debajo)
        for (int i = 0; i < 7; i++)
        {
            float x = -2.6f + i * 0.8f + 0.4f, top = 0.35f * (i + 1);
            if (x < 0.2f) Box("peldano_" + i, new Vector3(x, top / 2, 2.4f), new Vector3(0.8f, top, 1.2f), mWall);
            else Box("peldano_" + i, new Vector3(x, top - 0.1f, 2.4f), new Vector3(0.8f, 0.2f, 1.2f), mWall);
        }
        Box("escalera_zanca", new Vector3(1.6f, 1.35f, 1.82f), new Vector3(2.8f, 0.12f, 0.08f), mRust, false);
        Box("trampilla_tapiada", new Vector3(2.6f, 2.55f, 2.4f), new Vector3(0.8f, 0.1f, 1.2f), mRust);

        // C1 pasillo (con el paso al trastero) â€” cristales rotos en el suelo
        Room("Pasillo", 3, 12, -1, 1, 0f, 2.4f, mWall, Open('W'), Open('E'), D('N', 6, 8, 2.2f));
        // R1 Calderas: suelo 35 cm mÃ¡s bajo, escalones a la entrada
        Room("Calderas", 12, 20, -4, 4, -0.35f, 2.9f, mWall, D('W', -1, 1, 2.2f), D('N', 15.2f, 16.8f, 1.35f));
        Box("escalon_calderas", new Vector3(12.33f, -0.2625f, 0), new Vector3(0.45f, 0.175f, 2f), mFloor);
        // T1 conducto de techo bajo (1,70 m libres)
        Room("Conducto", 15.2f, 16.8f, 4, 12, -0.35f, 1.35f, mRust, Open('N'), Open('S'));
        // R3 Lavadero (azulejo)
        Room("Lavadero", 12.5f, 19.5f, 12, 18, -0.35f, 2.15f, mTile, D('S', 15.2f, 16.8f, 1.35f), D('W', 14, 16, 2.0f));
        Box("escalon_lavadero", new Vector3(12.78f, -0.2625f, 15), new Vector3(0.45f, 0.175f, 2f), mFloor);
        // C3 pasillo con recodo
        Room("PasilloNorte", 6, 12.5f, 14, 16, 0f, 2.4f, mWall, Open('E'), D('S', 6, 8, 2.4f));
        Room("Recodo", 6, 8, 10, 14, 0f, 2.4f, mWall, Open('N'), Open('S'));
        // R2 Trastero
        Room("Trastero", 4, 10, 1, 10, 0f, 2.5f, mWall, Open('S'), D('N', 6, 8, 2.2f));
    }

    static GameObject Prop(string id, Vector3 pos, float rotY, float scale = 1f, bool collide = true)
    {
        string path = $"Assets/Models/PolyHaven/{id}/{id}_2k.fbx";
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (src == null) { Debug.LogWarning("[DF] sÃ³tano: falta " + path); return null; }
        var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
        g.transform.SetParent(geo, false);
        g.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, rotY, 0));
        g.transform.localScale = Vector3.one * scale;
        if (collide)
        {
            var rs = g.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                var bc = g.AddComponent<BoxCollider>();
                bc.center = g.transform.InverseTransformPoint(b.center);
                var ls = g.transform.lossyScale;
                bc.size = new Vector3(b.size.x / ls.x, b.size.y / ls.y, b.size.z / ls.z);
                if (Mathf.Abs(rotY % 180f) > 1f) bc.size = new Vector3(bc.size.z, bc.size.y, bc.size.x);
            }
        }
        return g;
    }

    static void Locker(string name, Vector3 c)
    {
        // taquilla abierta hacia +X: fondo, laterales, techo; puerta entornada
        float w = 0.8f, dpt = 0.62f, h = 2.0f;
        Box(name + "_fondo", c + new Vector3(-dpt / 2, h / 2, 0), new Vector3(0.04f, h, w), mRust);
        Box(name + "_lado1", c + new Vector3(0, h / 2, -w / 2), new Vector3(dpt, h, 0.04f), mRust);
        Box(name + "_lado2", c + new Vector3(0, h / 2, w / 2), new Vector3(dpt, h, 0.04f), mRust);
        Box(name + "_techo", c + new Vector3(0, h, 0), new Vector3(dpt, 0.04f, w), mRust);
        var door = Box(name + "_puerta", c + new Vector3(dpt / 2 + 0.28f, h / 2, w / 2 + 0.2f), new Vector3(0.03f, h - 0.05f, w - 0.05f), mRust, true, 55f);
        // rejilla de ventilaciÃ³n (tiras oscuras)
        for (int i = 0; i < 4; i++) Box(name + "_rejilla" + i, door.transform.position + Vector3.up * (0.6f + i * 0.06f) + door.transform.right * 0.02f, new Vector3(0.01f, 0.02f, 0.4f), mDark, false, 55f);
    }

    static void BuildProps()
    {
        // Calderas: la caldera (bloque oxidado con boca de brasas), tuberÃ­as por el techo, bidones
        Box("caldera", new Vector3(16.7f, 0.85f, -1.6f), new Vector3(2.2f, 2.4f, 2.4f), mRust);
        Box("caldera_boca", new Vector3(16.7f, 0.25f, -0.38f), new Vector3(0.9f, 0.5f, 0.05f), mBoilerGlow, false);
        Pipe("caldera_chimenea", new Vector3(16.7f, 2.05f, -1.6f), new Vector3(16.7f, 2.9f, -1.6f), 0.25f, mRust);
        for (int i = 0; i < 3; i++)
            Pipe("tuberia_techo_" + i, new Vector3(12.2f, 2.55f - i * 0.18f, -3.4f + i * 0.35f), new Vector3(19.8f, 2.55f - i * 0.18f, -3.4f + i * 0.35f), 0.07f + i * 0.02f, mRust);
        Pipe("tuberia_pasillo", new Vector3(3.2f, 2.2f, 0.82f), new Vector3(12f, 2.2f, 0.82f), 0.06f, mRust);
        Pipe("tuberia_conducto_a", new Vector3(15.4f, 1.18f, 4f), new Vector3(15.4f, 1.18f, 12f), 0.08f, mRust);
        Pipe("tuberia_conducto_b", new Vector3(16.6f, 1.05f, 4f), new Vector3(16.6f, 1.05f, 12f), 0.11f, mRust);
        Prop("barrel_03", new Vector3(13.0f, -0.35f, -3.2f), 0);
        Prop("Barrel_01", new Vector3(13.8f, -0.35f, -3.3f), 40);
        Prop("old_military_compressor", new Vector3(19.0f, -0.35f, 3.0f), -90);
        Prop("propane_tank", new Vector3(12.8f, -0.35f, 3.3f), 0);
        // cascotes: suelo irregular (pisadas que buscan suelo)
        var rnd = new System.Random(83);
        for (int i = 0; i < 14; i++)
        {
            float x = 13f + (float)rnd.NextDouble() * 6f, z = 0.5f + (float)rnd.NextDouble() * 3f;
            float s = 0.15f + (float)rnd.NextDouble() * 0.35f;
            Box("cascote_" + i, new Vector3(x, -0.35f + s * 0.25f, z), new Vector3(s, s * 0.5f, s * 0.8f), mWall, true, (float)rnd.NextDouble() * 90f);
        }

        // Pasillo: sacos, una caja elÃ©ctrica y cristales rotos (zona que cruje)
        Prop("cement_bag", new Vector3(4.0f, 0f, -0.6f), 10);
        Prop("power_box_01", new Vector3(2.85f, 1.3f, -2.2f), 90, 1f, false);
        var glass = new GameObject("Cristales_pasillo");
        glass.transform.SetParent(geo, false);
        glass.transform.position = new Vector3(9.3f, 0.3f, 0);
        var gc = glass.AddComponent<BoxCollider>(); gc.isTrigger = true; gc.size = new Vector3(1.4f, 0.8f, 2f);
        for (int i = 0; i < 26; i++)
        {
            float x = 8.65f + (float)rnd.NextDouble() * 1.3f, z = -0.9f + (float)rnd.NextDouble() * 1.8f;
            Box("cristal_" + i, new Vector3(x, 0.005f, z), new Vector3(0.05f + (float)rnd.NextDouble() * 0.08f, 0.01f, 0.03f + (float)rnd.NextDouble() * 0.06f), mGlass, false, (float)rnd.NextDouble() * 180f);
        }

        // Trastero: estanterÃ­as y cajas a un lado, dos taquillas (escondites) en el muro oeste
        Prop("steel_frame_shelves_01", new Vector3(9.4f, 0f, 3.2f), 90);
        Prop("steel_frame_shelves_01", new Vector3(9.4f, 0f, 6.6f), 90);
        Prop("wooden_military_crate", new Vector3(8.9f, 0f, 8.9f), 15);
        Prop("cardboard_box_01", new Vector3(5.2f, 0f, 9.3f), 30);
        Locker("taquilla_1", new Vector3(4.45f, 0f, 4.0f));
        Locker("taquilla_2", new Vector3(4.45f, 0f, 7.0f));

        // Lavadero: pilas de piedra, carro y el armario (escondite) abierto hacia el oeste
        for (int i = 0; i < 3; i++)
            Box("pila_" + i, new Vector3(14.0f + i * 1.2f, 0.45f, 17.55f), new Vector3(1.0f, 0.9f, 0.6f), mWall);
        Prop("tool_cart", new Vector3(13.6f, -0.35f, 12.8f), 0);
        float ax = 18.85f, az = 16.5f;
        Box("armario_fondo", new Vector3(19.35f, 0.65f, az), new Vector3(0.05f, 2.0f, 1.2f), mRust);
        Box("armario_lado1", new Vector3(ax, 0.65f, az - 0.6f), new Vector3(1.0f, 2.0f, 0.05f), mRust);
        Box("armario_lado2", new Vector3(ax, 0.65f, az + 0.6f), new Vector3(1.0f, 2.0f, 0.05f), mRust);
        Box("armario_techo", new Vector3(ax, 1.65f, az), new Vector3(1.0f, 0.05f, 1.2f), mRust);
        Box("armario_puerta", new Vector3(18.15f, 0.65f, az + 0.95f), new Vector3(0.04f, 1.95f, 0.6f), mRust, true, 60f);

        // Recodo: una escalera de mano tirada
        Prop("ladder_sectioned_01", new Vector3(7.6f, 0f, 12.5f), 80);
    }

    // ================================================================== grafo de la IA
    static int BuildGraph()
    {
        var root = new GameObject("Sotano_Nodos").transform;
        var N = new Dictionary<string, SotanoNode>();
        SotanoNode Add(string id, NodeKind k, string room, Vector3 p, Vector3 peek = default)
        {
            var g = new GameObject("Nodo_" + k + "_" + id);
            g.transform.SetParent(root, false); g.transform.position = p;
            var n = g.AddComponent<SotanoNode>(); n.kind = k; n.room = room; n.peek = peek;
            N[id] = n; return n;
        }
        void L(string a, string b) { N[a].links.Add(N[b]); N[b].links.Add(N[a]); }

        Add("escalera", NodeKind.Room, "Escalera", new Vector3(0, 0, -0.5f));
        Add("hueco_escalera", NodeKind.Hide, "hueco de la escalera", new Vector3(1.9f, 0, 2.35f), Vector3.forward);
        Add("pasillo_a", NodeKind.Pass, "Pasillo", new Vector3(3.6f, 0, 0));
        Add("pasillo_b", NodeKind.Pass, "Pasillo", new Vector3(7f, 0, 0));
        Add("pasillo_c", NodeKind.Pass, "Pasillo", new Vector3(10.5f, 0, 0));
        Add("entrada_calderas", NodeKind.Corner, "Calderas", new Vector3(12.9f, -0.35f, 0), Vector3.right);
        Add("calderas", NodeKind.Room, "Calderas", new Vector3(14.5f, -0.35f, 1.6f));
        Add("calderas_este", NodeKind.Pass, "Calderas", new Vector3(18.9f, -0.35f, 1.6f));
        Add("tras_caldera", NodeKind.Hide, "detrÃ¡s de la caldera", new Vector3(19.25f, -0.35f, -1.7f), Vector3.right);
        Add("boca_conducto", NodeKind.Pass, "Calderas", new Vector3(16f, -0.35f, 3.0f));
        Add("conducto_1", NodeKind.Low, "Conducto", new Vector3(16f, -0.35f, 6f));
        Add("conducto_2", NodeKind.Low, "Conducto", new Vector3(16f, -0.35f, 10f));
        Add("entrada_lavadero", NodeKind.Corner, "Lavadero", new Vector3(16f, -0.35f, 12.7f), Vector3.forward);
        Add("lavadero", NodeKind.Room, "Lavadero", new Vector3(15.6f, -0.35f, 15.2f));
        Add("armario", NodeKind.Hide, "armario del lavadero", new Vector3(18.9f, -0.35f, 16.5f), Vector3.right);
        Add("lavadero_oeste", NodeKind.Pass, "Lavadero", new Vector3(13.4f, -0.35f, 15f));
        Add("pasillo_norte", NodeKind.Pass, "PasilloNorte", new Vector3(10.5f, 0, 15f));
        Add("recodo", NodeKind.Corner, "Recodo", new Vector3(7f, 0, 15f));
        Add("recodo_sur", NodeKind.Pass, "Recodo", new Vector3(7f, 0, 12f));
        Add("puerta_norte_trastero", NodeKind.Corner, "Trastero", new Vector3(7f, 0, 9.4f), Vector3.back);
        Add("trastero", NodeKind.Room, "Trastero", new Vector3(6.9f, 0, 5.5f));
        Add("taquilla_1", NodeKind.Hide, "taquilla 1", new Vector3(4.45f, 0, 4.0f), Vector3.left);
        Add("taquilla_2", NodeKind.Hide, "taquilla 2", new Vector3(4.45f, 0, 7.0f), Vector3.left);
        Add("puerta_sur_trastero", NodeKind.Pass, "Trastero", new Vector3(7f, 0, 1.7f));

        L("escalera", "pasillo_a"); L("escalera", "hueco_escalera");
        L("pasillo_a", "pasillo_b"); L("pasillo_b", "pasillo_c"); L("pasillo_c", "entrada_calderas");
        L("pasillo_b", "puerta_sur_trastero");
        L("entrada_calderas", "calderas"); L("calderas", "calderas_este"); L("calderas_este", "tras_caldera");
        L("calderas", "boca_conducto"); L("calderas_este", "boca_conducto");
        L("boca_conducto", "conducto_1"); L("conducto_1", "conducto_2"); L("conducto_2", "entrada_lavadero");
        L("entrada_lavadero", "lavadero"); L("lavadero", "armario"); L("lavadero", "lavadero_oeste");
        L("lavadero_oeste", "pasillo_norte"); L("pasillo_norte", "recodo"); L("recodo", "recodo_sur");
        L("recodo_sur", "puerta_norte_trastero"); L("puerta_norte_trastero", "trastero");
        L("trastero", "taquilla_1"); L("trastero", "taquilla_2"); L("trastero", "puerta_sur_trastero");
        return N.Count;
    }

    // ================================================================== luces
    static void Bulb(string name, Vector3 p, float legacy, float range, Color c, float flicker, bool shadow = true)
    {
        var cord = Pipe(name + "_cable", p + Vector3.up * 0.08f, p + Vector3.up * 0.6f, 0.008f, mDark);
        var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        b.name = name + "_bombilla"; b.transform.SetParent(geo, false); b.transform.position = p; b.transform.localScale = Vector3.one * 0.09f;
        Object.DestroyImmediate(b.GetComponent<Collider>());
        b.GetComponent<Renderer>().sharedMaterial = mBulb;
        var lg = new GameObject(name);
        lg.transform.SetParent(geo, false); lg.transform.position = p - Vector3.up * 0.08f;
        var l = DFLight.Add(lg, LightType.Point, legacy);
        l.range = range; l.color = c; l.shadows = shadow && flicker < 0.3f ? LightShadows.Soft : LightShadows.None;   // solo 3 luces con sombra (rendimiento)
        if (flicker > 0f) { var f = lg.AddComponent<SotanoFlicker>(); f.amount = flicker; f.bulb = b.GetComponent<Renderer>(); }
    }

    static void BuildLights()
    {
        var warm = new Color(1f, 0.72f, 0.42f);
        Bulb("luz_escalera", new Vector3(0.2f, 2.15f, -0.6f), 0.75f, 7f, warm, 0.05f);
        Bulb("luz_pasillo", new Vector3(7.5f, 1.95f, 0f), 0.55f, 6f, warm, 0.5f);
        Bulb("luz_calderas", new Vector3(14.2f, 2.3f, 2.0f), 0.6f, 8f, warm, 0.15f);
        var glow = new GameObject("brasas_caldera");
        glow.transform.SetParent(geo, false); glow.transform.position = new Vector3(16.7f, 0.3f, -0.1f);
        var gl = DFLight.Add(glow, LightType.Point, 0.9f); gl.range = 5f; gl.color = new Color(1f, 0.3f, 0.08f); gl.shadows = LightShadows.Soft;
        glow.AddComponent<SotanoFlicker>().amount = 0.25f;
        Bulb("luz_lavadero", new Vector3(16f, 1.85f, 15.2f), 0.5f, 6f, new Color(0.8f, 0.9f, 1f), 0.7f);
        Bulb("luz_trastero", new Vector3(7f, 2.05f, 5.5f), 0.4f, 6f, warm, 0.85f);
    }
}

