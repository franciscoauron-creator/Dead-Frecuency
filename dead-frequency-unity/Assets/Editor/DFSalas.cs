using System.Collections.Generic;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Arreglos del 29-12-2026 en tres salas (aprobados por fran): aseos, sala de control y vestíbulo.
/// Se llama desde DFStationFixes.Apply al montar las escenas. DFSalas.Instalar los pone en las escenas ya montadas sin volver a
/// hornear: las piezas nuevas no son estáticas y toman la luz de las sondas. Se puede repetir: quita lo anterior y lo rehace.</summary>
public static partial class DFSalas
{
    const string Raiz = "SalasArregladas", MatDir = "Assets/Materials/DF/";
    static Transform root;
    static System.Random rnd;
    static Material M(string n)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");
        if (m == null) Debug.LogError("[DF] Salas: falta el material " + n);
        return m;
    }
    static float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();

    public static void Instalar()
    {
        foreach (var p in new[] { "Assets/Scenes/Paseo.unity", "Assets/Scenes/Noche.unity" })
        {
            var sc = EditorSceneManager.OpenScene(p);
            var v = StationTransform("Spawn_vestibulo");
            if (v == null) { Debug.LogError("[DF] Salas: sin estación en " + p); continue; }
            DFGeneratorRoom.Recolocar(v.root.gameObject);
            Arreglar(v.root.gameObject);
            if (p.Contains("Noche")) CerrarAntesala(v.root.gameObject);
            EditorSceneManager.MarkSceneDirty(sc);
            EditorSceneManager.SaveScene(sc);
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>29-12 (fran: «desde la oficina no se pueden ver los pasillos»): en la noche, el hueco entre la antesala y el
    /// pasillo oeste lleva una puerta doble de madera cerrada. En el paseo sigue abierto, porque se pasa por él.</summary>
    static void CerrarAntesala(GameObject station)
    {
        var jamba = station.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "ante_door_jamb1_0");
        if (jamba == null) { Debug.LogError("[DF] Salas: no encuentro el marco de la antesala oeste"); return; }
        Material madera = jamba.sharedMaterial, metal = station.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "end_door").Select(r => r.sharedMaterial).FirstOrDefault() ?? madera;
        void Caja(Material m, float x0, float x1, float y0, float y1, float z0, float z1) => DFGeneratorRoom.Slab(root, "Antesala_puerta", m, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1));
        foreach (float z in new[] { -1.60f, -0.945f })   // dos hojas de 64 cm, con una rendija entre ellas
        {
            Caja(madera, -6.80f, -6.76f, 0.01f, 2.2f, z, z + 0.645f);
            foreach (var (a, b) in new[] { (0.2f, 0.95f), (1.12f, 2.02f) })   // moldura de los cuarterones
            {
                Caja(madera, -6.76f, -6.742f, a, a + 0.05f, z + 0.1f, z + 0.545f); Caja(madera, -6.76f, -6.742f, b - 0.05f, b, z + 0.1f, z + 0.545f);
                Caja(madera, -6.76f, -6.742f, a, b, z + 0.1f, z + 0.15f); Caja(madera, -6.76f, -6.742f, a, b, z + 0.495f, z + 0.545f);
            }
        }
        foreach (float z in new[] { -1.03f, -0.89f }) Caja(metal, -6.76f, -6.70f, 0.98f, 1.10f, z, z + 0.02f);
        Debug.Log("[DF] Antesala oeste cerrada en la noche");
    }

    static Transform StationTransform(string n) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == n);

    public static void Arreglar(GameObject station)
    {
        foreach (var n in new[] { Raiz, "RellenoPuertaAseo" }) { var viejo = GameObject.Find(n); if (viejo != null) Object.DestroyImmediate(viejo); }
        root = new GameObject(Raiz).transform; rnd = new System.Random(1983);
        var all = station.GetComponentsInChildren<Transform>(true);
        Aseos(all); Control(); Vestibulo(); TabiqueTelon(station);
        Debug.Log($"[DF] Salas arregladas: {root.childCount} piezas");
    }

    /// <summary>29-12 (fran: «parpadea entre texturas»): en el canto del tabique junto al telón del Archivo, la pared y su zócalo
    /// acababan en el mismo plano. DFFlicker adelantaba el zócalo por un extremo y lo devolvía por el otro. El zócalo asoma 4 mm.</summary>
    public static bool TabiqueTelon(GameObject station)
    {
        var rs = station.GetComponentsInChildren<Renderer>(true);
        Renderer pared = rs.FirstOrDefault(r => r.name == "ar_store_partition"), zocalo = rs.FirstOrDefault(r => r.name == "ar_store_partition_lo");
        if (pared == null || zocalo == null) { Debug.LogError("[DF] Salas: no encuentro el tabique del telón"); return false; }
        float d = pared.bounds.max.z + 0.004f - zocalo.bounds.max.z;
        zocalo.transform.position += Vector3.forward * d;
        Debug.Log($"[DF] Tabique del telón: zócalo {d * 1000f:F1} mm");
        return true;
    }

    /// <summary>Solo el arreglo del tabique, en las escenas ya montadas.</summary>
    public static void InstalarTabique()
    {
        foreach (var p in new[] { "Assets/Scenes/Paseo.unity", "Assets/Scenes/Noche.unity" })
        {
            var sc = EditorSceneManager.OpenScene(p);
            if (!TabiqueTelon(StationTransform("Spawn_vestibulo").root.gameObject)) continue;
            EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
    }

    /// <summary>Fotos de las tres salas con luz de obra, sin compilar el juego (batch): Pruebas_probador/salas/*.jpg.</summary>
    public static void Fotos()
    {
        const string dir = "Pruebas_probador/salas/"; System.IO.Directory.CreateDirectory(dir);
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var go = new GameObject("FotoCam"); var cam = go.AddComponent<Camera>(); cam.fieldOfView = 75f; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        DFRender.SetupPlayerCamera(cam);
        var lg = new GameObject("Obra"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0.4f, 0.5f, -0.2f); var l = DFLight.Add(lg, LightType.Point, 1.7f); l.range = 18f;
        var rt = new RenderTexture(960, 540, 24); cam.targetTexture = rt; var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        foreach (var (n, p, q) in new[] {
            ("aseos_puertas", new Vector3(-16.2f, 1.6f, 16.6f), new Vector3(-16.9f, 1.3f, 13.2f)), ("aseos_espejo_m", new Vector3(-15.3f, 1.6f, 10.6f), new Vector3(-14.1f, 1.3f, 8.8f)),
            ("aseos_espejo_h", new Vector3(-18.6f, 1.6f, 10.6f), new Vector3(-17.2f, 1.3f, 9.0f)), ("aseos_fondo", new Vector3(-15.4f, 1.6f, 8.6f), new Vector3(-15.0f, 1.2f, 12f)),
            ("control_racks", new Vector3(7.2f, 1.6f, 17.3f), new Vector3(8.9f, 0.9f, 19.9f)), ("control_suelo", new Vector3(10.6f, 1.6f, 17.3f), new Vector3(8.2f, 0.4f, 19.6f)),
            ("control_mesa", new Vector3(6.4f, 1.4f, 17.5f), new Vector3(8.6f, 0.9f, 15.8f)), ("vestibulo_escombro", new Vector3(-12.6f, 1.6f, 21.0f), new Vector3(-15.5f, 0.6f, 19.7f)),
            ("vestibulo_general", new Vector3(-8.4f, 1.6f, 14.8f), new Vector3(-13f, 0.9f, 21.5f)), ("vestibulo_bancos", new Vector3(-13f, 1.6f, 25.2f), new Vector3(-10f, 0.6f, 21f)),
            ("pasillo_generador", new Vector3(-8.3f, 1.6f, 2.2f), new Vector3(-7.0f, 1.3f, 7f)), ("pasillo_generador_n", new Vector3(-8.3f, 1.6f, 12.4f), new Vector3(-7.0f, 1.3f, 7f)),
            ("generador_oeste", new Vector3(-0.8f, 1.6f, 9.2f), new Vector3(-6f, 1.2f, 6f)), ("generador_fusibles", new Vector3(-2.4f, 1.6f, 6.0f), new Vector3(-2.7f, 1.5f, 4.3f)), ("generador_fondo", new Vector3(-6.2f, 1.6f, 5.2f), new Vector3(-1f, 1.2f, 9.5f)), ("generador_cam6", new Vector3(3.15f, 2.55f, 9.47f), new Vector3(-2f, 0.8f, 6f)),
            ("vestibulo_techo", new Vector3(-13.6f, 1.6f, 20.9f), new Vector3(-15.5f, 3.6f, 18.7f)), ("vestibulo_salida", new Vector3(-10f, 1.6f, 18.2f), new Vector3(-19f, 1.0f, 20f)) })
        {
            go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(q - p));
            for (int f = 0; f < 6; f++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(dir + n + ".jpg", tex.EncodeToJPG(88));
        }
        RenderTexture.active = null;
    }

    // ------------------------------------------------------------------ Aseos
    static void Aseos(Transform[] all)
    {
        // El hueco del vestíbulo es más grande que la puerta de cada aseo: relleno con papel y zócalo. Desde el mapa v3 el relleno
        // se había quedado en su sitio antiguo (z 16,4), como una pared suelta en medio del vestíbulo.
        foreach (var t in all.Where(t => new[] { "dc16_", "dl16_", "dc18_", "dl18_" }.Any(p => t.name.StartsWith(p)))) t.gameObject.SetActive(false);
        Relleno(-16.84f, -14.64f, -16.39f, -15.09f, 13.02f); Relleno(-19.14f, -17.04f, -18.79f, -17.49f, 13.17f);
        foreach (var t in all.Where(t => t.name.StartsWith("dc17_0") || t.name.StartsWith("dc19_0")))
        {   // el marco de la puerta, a la cara del vestíbulo (posición absoluta: se puede repetir)
            var r = t.GetComponent<Renderer>(); if (r != null) t.position += Vector3.forward * (13.27f - r.bounds.min.z);
        }
        // Espejos: sin azogue por los bordes, golpeados y con trozos que faltan.
        var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "as_espejo.mat");
        if (m == null) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, MatDir + "as_espejo.mat"); }
        const string T = "Assets/Textures/Desgaste/espejo_";
        if (AssetImporter.GetAtPath(T + "mask.png") is TextureImporter ti && ti.sRGBTexture) { ti.sRGBTexture = false; ti.SaveAndReimport(); }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "color.png"));
        m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(T + "mask.png"));
        m.SetFloat("_SmoothnessRemapMax", 0.82f); m.SetFloat("_MetallicRemapMax", 0.55f);
        UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(m); EditorUtility.SetDirty(m);
        foreach (var (n, x, z0, z1) in new[] { ("as_mirror", -14.075f, 7.62f, 10.52f), ("as_mirror.001", -17.175f, 8.32f, 10.12f) })
        {
            var v = all.FirstOrDefault(t => t.name == n); if (v != null) v.gameObject.SetActive(false);
            var q = Cuadro("Espejo", m, new Vector3(x, 1.55f, (z0 + z1) * 0.5f), Quaternion.Euler(0f, 90f, 0f), new Vector2(z1 - z0, 0.9f));
            q.GetComponent<Renderer>().reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            // trozos caídos en la encimera y en el suelo
            for (int i = 0; i < 14; i++)
            {
                bool suelo = i > 5; float zz = Mathf.Lerp(z0, z1, 0.62f) + R(-0.55f, 0.55f);
                Trozo("EspejoTrozo", m, new Vector3(x - (suelo ? R(0.65f, 1.15f) : R(0.08f, 0.2f)), suelo ? 0.012f : 0.912f, zz), new Vector3(R(0.04f, 0.13f), 0.005f, R(0.03f, 0.09f)), R(0, 360), 0f, false);
            }
        }
        // Azulejos caídos al pie de la pared y manchas de humedad.
        var az = M("pw_azulejo"); var hum = DFStationFixes.GrimeMat("pared_humedad", 3, new Color(0.20f, 0.17f, 0.11f), 0.8f); var man = DFStationFixes.GrimeMat("suelo_mancha", 1, new Color(0.16f, 0.12f, 0.08f), 0.85f);
        foreach (var c in new[] { new Vector3(-14.35f, 0f, 11.6f), new Vector3(-20.3f, 0f, 11.7f), new Vector3(-17.35f, 0f, 7.6f) })
        {
            for (int i = 0; i < 22; i++) Trozo("Azulejo", az, c + new Vector3(R(-0.28f, 0.28f), 0.008f + R(0f, 0.03f), R(-0.55f, 0.55f)), new Vector3(R(0.05f, 0.15f), 0.012f, R(0.05f, 0.1f)), R(0, 360), R(-14f, 14f), false);
            DFStationFixes.Decal(root, man, c + Vector3.up * 0.01f, Quaternion.Euler(90f, R(0, 360), 0f), new Vector3(1.5f, 1.2f, 0.3f));
        }
        foreach (var (p, yaw) in new[] { (new Vector3(-13.94f, 1.7f, 11.6f), 90f), (new Vector3(-20.64f, 1.7f, 11.7f), -90f), (new Vector3(-17.14f, 1.6f, 7.4f), 90f), (new Vector3(-15.2f, 1.7f, 6.07f), 180f), (new Vector3(-18.2f, 1.7f, 6.07f), 180f) })
            DFStationFixes.Decal(root, hum, p, Quaternion.Euler(0f, yaw, 0f), new Vector3(1.5f, 1.9f, 0.3f));
        // Fluorescente descolgado de un extremo en el de mujeres y cable suelto.
        Tubo("CableAseo", M("of_cable"), 0.006f, new Vector3(-15.0f, 2.79f, 11.2f), new Vector3(-14.95f, 2.2f, 11.25f), new Vector3(-14.85f, 1.95f, 11.1f));
        Caja("PantallaCaida", M("of_radiador"), new Vector3(-15.0f, 2.42f, 10.65f), new Vector3(0.14f, 0.06f, 1.25f), Quaternion.Euler(34f, 6f, 0f), false);
        // Papelera volcada con su basura.
        for (int i = 0; i < 9; i++) Papel(M(i % 2 == 0 ? "of_periodico" : "of_papel"), new Vector3(-18.0f + R(-0.6f, 0.4f), 0.014f + i * 0.001f, 11.4f + R(-0.5f, 0.5f)), R(0, 360), new Vector2(R(0.1f, 0.24f), R(0.1f, 0.2f)));
    }

    /// <summary>Pared de papel y madera entre el hueco grande del vestíbulo y la puerta del aseo (cara a z 13,27).</summary>
    static void Relleno(float hx0, float hx1, float dx0, float dx1, float z0)
    {
        const float z1 = 13.27f, top = 2.83f, door = 2.2f;
        var wall = new List<CombineInstance>(); var wood = new List<CombineInstance>();
        foreach (var (x0, x1, y0, y1) in new[] { (hx0, dx0, 0f, top), (dx1, hx1, 0f, top), (dx0, dx1, door, top) })
        {
            wall.Add(DFStationFixes.BoxCI(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)));
            if (y0 > 1f) continue;
            wood.Add(DFStationFixes.BoxCI(new Vector3(x0, y0, z1), new Vector3(x1, 1.3f, z1 + 0.03f)));
            wood.Add(DFStationFixes.BoxCI(new Vector3(x0, 1.28f, z1), new Vector3(x1, 1.36f, z1 + 0.035f)));
        }
        Malla("RellenoAseo_papel", M("pe_papel_rayas"), wall, true); Malla("RellenoAseo_madera", M("pe_madera"), wood, true);
    }

    // ------------------------------------------------------------------ Sala de control
    static void Control()
    {
        Material osc = M("sl_metal_oscuro"), ac = M("of_acero"), neg = M("of_plastico_negro"), cab = M("of_cable"), gris = M("of_cable_gris"), cinta = M("ar_cinta_magnetica"), vu = M("decal_vumetro");
        // Tres armarios de equipo contra la pared sur (detrás del asiento): uno abierto y destripado, otro con un cajón a medio sacar.
        for (int k = 0; k < 3; k++)
        {
            float x = 7.55f + k * 0.78f; const float zb = 20.04f, zf = 19.46f;
            Caja("RackLado", osc, new Vector3(x - 0.32f, 1f, (zb + zf) / 2), new Vector3(0.03f, 2f, zb - zf), Quaternion.identity, true);
            Caja("RackLado", osc, new Vector3(x + 0.32f, 1f, (zb + zf) / 2), new Vector3(0.03f, 2f, zb - zf), Quaternion.identity, true);
            Caja("RackTecho", osc, new Vector3(x, 1.985f, (zb + zf) / 2), new Vector3(0.64f, 0.03f, zb - zf), Quaternion.identity, false);
            Caja("RackBase", osc, new Vector3(x, 0.05f, (zb + zf) / 2), new Vector3(0.64f, 0.1f, zb - zf), Quaternion.identity, true);
            Caja("RackFondo", osc, new Vector3(x, 1f, zb - 0.01f), new Vector3(0.62f, 1.96f, 0.02f), Quaternion.identity, true);
            float y = 0.12f; int u = 0;
            while (y < 1.86f)
            {
                float h = new[] { 0.09f, 0.135f, 0.18f, 0.27f }[rnd.Next(4)]; h = Mathf.Min(h, 1.95f - y); u++;
                bool falta = k == 1 ? rnd.NextDouble() < 0.5 : rnd.NextDouble() < 0.12;
                if (!falta)
                {
                    bool fuera = k == 2 && u == 5; float z = zf + 0.02f - (fuera ? 0.22f : 0f);
                    Caja("RackEquipo", rnd.NextDouble() < 0.55 ? ac : neg, new Vector3(x, y + h / 2, z + 0.15f), new Vector3(0.6f, h - 0.008f, 0.3f), Quaternion.Euler(fuera ? -6f : 0f, 0f, 0f), false);
                    float zc = z - 0.012f;
                    if (h > 0.17f) { Cuadro("RackVu", vu, new Vector3(x - 0.17f, y + h / 2, z - 0.004f), Quaternion.identity, new Vector2(0.14f, 0.09f)); Cuadro("RackVu", vu, new Vector3(x + 0.0f, y + h / 2, z - 0.004f), Quaternion.identity, new Vector2(0.14f, 0.09f)); }
                    for (int b = 0; b < 4; b++) Cilindro("RackMando", neg, new Vector3(x + (h > 0.17f ? 0.13f + b * 0.04f : -0.22f + b * 0.11f), y + h / 2, zc), Quaternion.Euler(90f, 0f, 0f), 0.013f, 0.02f);
                }
                else for (int c = 0; c < 2; c++)
                {   // hueco: cables colgando
                    float cx = x + R(-0.22f, 0.22f);
                    Tubo("RackCable", c == 0 ? cab : gris, 0.005f, new Vector3(cx, y + h, zf + 0.2f), new Vector3(cx + R(-0.1f, 0.1f), y + R(-0.05f, 0.05f), zf - 0.03f), new Vector3(cx + R(-0.15f, 0.15f), y - R(0.1f, 0.3f), zf - 0.06f));
                }
                y += h;
            }
        }
        // Mazo de cables del armario destripado hasta la mesa, por el suelo.
        for (int i = 0; i < 5; i++)
            Tubo("CableControl", i % 2 == 0 ? cab : gris, R(0.007f, 0.012f), new Vector3(8.2f + i * 0.05f, 0.35f, 19.5f), new Vector3(8.3f + R(-0.2f, 0.2f), 0.012f, 19.0f), new Vector3(8.9f + R(-0.5f, 0.3f), 0.012f, 18.1f + R(-0.2f, 0.2f)), new Vector3(9.6f + R(-0.4f, 0.4f), 0.012f, 17.3f), new Vector3(9.5f + i * 0.12f, 0.02f, 16.75f));
        // Bobinas: un montón junto a los armarios, otras rodadas por el suelo y cinta desenrollada.
        for (int i = 0; i < 6; i++) Bobina(new Vector3(10.15f + R(-0.03f, 0.03f), 0.012f + i * 0.026f, 19.78f + R(-0.03f, 0.03f)), Quaternion.Euler(0f, R(0, 360), 0f), 0.135f);
        Bobina(new Vector3(10.42f, 0.128f, 19.55f), Quaternion.Euler(76f, 20f, 0f), 0.135f);
        Bobina(new Vector3(9.25f, 0.012f, 18.55f), Quaternion.identity, 0.135f); Bobina(new Vector3(6.75f, 0.012f, 19.55f), Quaternion.identity, 0.09f); Bobina(new Vector3(8.0f, 0.012f, 18.75f), Quaternion.identity, 0.09f);
        for (int k = 0; k < 3; k++)
        {
            var p = new List<Vector3>(); Vector3 c = new[] { new Vector3(9.4f, 0.006f, 18.6f), new Vector3(8.1f, 0.006f, 18.9f), new Vector3(10.1f, 0.006f, 19.3f) }[k]; float a = R(0, 6), rr = 0.1f;
            for (int i = 0; i < 34; i++) { a += R(0.35f, 0.75f); rr += R(-0.03f, 0.045f); p.Add(c + new Vector3(Mathf.Cos(a) * rr, 0.004f + 0.012f * (i % 3), Mathf.Sin(a) * rr * 0.8f)); }
            Tubo("CintaSuelta", cinta, 0.0035f, p.ToArray());
        }
        // Placas del techo caídas y papeles.
        var placa = M("of_placa_techo");
        Caja("PlacaTecho", placa, new Vector3(10.0f, 0.03f, 18.2f), new Vector3(0.6f, 0.025f, 0.58f), Quaternion.Euler(3f, 31f, 0f), false);
        Trozo("PlacaTecho", placa, new Vector3(9.55f, 0.02f, 18.0f), new Vector3(0.3f, 0.02f, 0.24f), 70f, 2f, false); Trozo("PlacaTecho", placa, new Vector3(10.45f, 0.02f, 18.55f), new Vector3(0.2f, 0.02f, 0.28f), 12f, -3f, false);
        Caja("HuecoTecho", M("of_vacio"), new Vector3(10.05f, 2.995f, 18.3f), new Vector3(0.6f, 0.012f, 0.6f), Quaternion.identity, false);
        Tubo("CableTecho", cab, 0.008f, new Vector3(9.95f, 3.0f, 18.35f), new Vector3(9.98f, 2.6f, 18.4f), new Vector3(9.9f, 2.25f, 18.3f));
        foreach (var n in new[] { "decal_parte_guardia", "decal_guion_214", "decal_registro_papel", "decal_parte_guardia", "decal_registro_papel", "decal_guion_214" })
            Papel(M(n), new Vector3(R(6.6f, 9.4f), R(0.012f, 0.018f), R(17.9f, 19.1f)), R(0, 360), new Vector2(0.21f, 0.297f));
        DFGeneratorRoom.Put(root, "cardboard_box_01", new Vector3(11.2f, 0f, 19.75f), 12f); DFGeneratorRoom.Put(root, "cardboard_box_01", new Vector3(11.25f, 0f, 17.75f), -22f);
    }

    // ------------------------------------------------------------------ Vestíbulo
    static void Vestibulo()
    {
        Material mad = M("pe_madera"), yeso = M("of_pared_beige"), horm = M("sl_hormigon"), hierro = M("sl_oxido");
        // Bancos de espera: uno contra la pared de los discos y dos volcados.
        Banco(new Vector3(-7.62f, 0f, 20.4f), Quaternion.Euler(0f, 90f, 0f)); Banco(new Vector3(-12.9f, 0.24f, 22.3f), Quaternion.Euler(-90f, 24f, 0f)); Banco(new Vector3(-9.25f, 0.24f, 21.3f), Quaternion.Euler(-90f, -62f, 0f));
        // Techo hundido bajo la mancha de humedad: agujero con cañas, y el montón de escombros debajo.
        Vector3 c = new Vector3(-15.54f, 0f, 18.69f);   // en el centro de un cuarterón del techo, entre vigas
        // al centro de un cuarterón: se prueba alrededor hasta que todo el hueco dé en el techo (y 4,0) y no en una viga (3,76)
        Physics.SyncTransforms(); float mejor = -1f; Vector3 c0 = c;
        for (float dx = -1.3f; dx <= 1.3f; dx += 0.1f) for (float dz = -1.3f; dz <= 1.3f; dz += 0.1f)
        {
            float libre = 9f;
            for (int i = 0; i < 16; i++) for (float d = 0.2f; d < 1.6f; d += 0.1f)
                if (Physics.Raycast(new Vector3(c0.x + dx + Mathf.Cos(i * 0.3927f) * d, 3.5f, c0.z + dz + Mathf.Sin(i * 0.3927f) * d), Vector3.up, out var h, 1f) && h.point.y < 3.95f) { libre = Mathf.Min(libre, d); break; }
            libre -= 0.05f * new Vector2(dx, dz).magnitude;
            if (libre > mejor) { mejor = libre; c = c0 + new Vector3(dx, 0f, dz); }
        }
        Debug.Log($"[DF] Hueco del techo en {c}, viga más cercana a {mejor:F2} m");
        for (int i = 0; i < 9; i++) Trozo("HuecoTecho", M("of_vacio"), c + new Vector3(R(-0.35f, 0.35f), 3.992f, R(-0.35f, 0.35f)), new Vector3(R(0.6f, 0.95f), 0.012f, R(0.5f, 0.8f)), R(0, 360), 0f, false);
        for (int i = 0; i < 26; i++) { float a = i / 26f * 6.283f + R(-0.1f, 0.1f), d = R(0.58f, 0.78f); Trozo("BordeTecho", yeso, c + new Vector3(Mathf.Cos(a) * d, 3.985f - R(0f, 0.03f), Mathf.Sin(a) * d), new Vector3(R(0.12f, 0.34f), 0.03f, R(0.1f, 0.26f)), R(0, 360), R(-16f, 16f), false); }
        for (int i = 0; i < 9; i++) Caja("Liston", mad, c + new Vector3(-0.7f + i * 0.17f, 3.93f - R(0f, 0.16f), R(-0.1f, 0.1f)), new Vector3(0.035f, 0.012f, R(0.7f, 1.5f)), Quaternion.Euler(R(-14f, 14f), R(-5f, 5f), R(-10f, 10f)), false);
        Tubo("CableTecho", M("of_cable"), 0.009f, c + new Vector3(0.3f, 3.98f, 0.1f), c + new Vector3(0.34f, 3.3f, 0.15f), c + new Vector3(0.22f, 2.75f, 0.05f), c + new Vector3(0.3f, 2.5f, 0.1f));
        for (int i = 0; i < 64; i++)
        {
            float d = Mathf.Sqrt((float)rnd.NextDouble()) * 1.05f, a = R(0f, 6.283f), g = Mathf.Lerp(0.42f, 0.1f, d / 1.05f) * R(0.6f, 1.2f);
            Trozo("Escombro", rnd.NextDouble() < 0.7 ? yeso : horm, c + new Vector3(Mathf.Cos(a) * d, g * 0.2f + Mathf.Max(0f, 0.24f - d * 0.32f) * R(0.3f, 1f), Mathf.Sin(a) * d), new Vector3(g, g * R(0.25f, 0.55f), g * R(0.6f, 1f)), R(0, 360), R(-22f, 22f), false);
        }
        for (int i = 0; i < 40; i++) { float a = R(0f, 6.283f), d = R(0.8f, 2.1f), g = R(0.025f, 0.08f); Trozo("Cascote", yeso, c + new Vector3(Mathf.Cos(a) * d, g * 0.25f + 0.01f, Mathf.Sin(a) * d), new Vector3(g, g * 0.6f, g), R(0, 360), R(-20f, 20f), false); }
        for (int i = 0; i < 5; i++) Caja("Viga", mad, c + new Vector3(R(-0.5f, 0.5f), 0.2f + i * 0.05f, R(-0.4f, 0.4f)), new Vector3(0.07f, 0.05f, R(0.9f, 1.7f)), Quaternion.Euler(R(-14f, 14f), R(0, 360), 0f), false);
        var col = new GameObject("EscombroColision"); col.transform.SetParent(root, false); col.transform.position = c + Vector3.up * 0.2f; col.AddComponent<BoxCollider>().size = new Vector3(1.5f, 0.4f, 1.5f);
        var polvo = DFStationFixes.GrimeMat("suelo_polvo", 2, new Color(0.42f, 0.40f, 0.36f), 0.55f); var hum = DFStationFixes.GrimeMat("pared_humedad", 3, new Color(0.20f, 0.17f, 0.11f), 0.8f);
        DFStationFixes.Decal(root, polvo, c + Vector3.up * 0.02f, Quaternion.Euler(90f, 0f, 0f), new Vector3(4.2f, 3.8f, 0.3f)); DFStationFixes.Decal(root, polvo, c + Vector3.up * 0.02f, Quaternion.Euler(90f, 130f, 0f), new Vector3(3f, 3f, 0.3f));
        foreach (float z in new[] { 15.6f, 20.6f, 22.4f }) DFStationFixes.Decal(root, hum, new Vector3(-7.14f, 2.8f, z), Quaternion.Euler(0f, 90f, 0f), new Vector3(1.8f, 2.4f, 0.3f));
        // Obra abandonada junto a la columna: escalera, sacos, cajas y periódicos.
        var esc = DFGeneratorRoom.Put(root, "ladder_sectioned_01", new Vector3(-16.1f, 0f, 25.95f), 0f); if (esc != null) esc.rotation = Quaternion.AngleAxis(10f, Vector3.right) * esc.rotation;
        DFGeneratorRoom.Put(root, "cement_bag", new Vector3(-8.7f, 0f, 25.6f), 20f); DFGeneratorRoom.Put(root, "cement_bag", new Vector3(-8.65f, 0.14f, 25.55f), -8f);
        DFGeneratorRoom.Put(root, "cardboard_box_01", new Vector3(-8.05f, 0f, 14.0f), 15f); DFGeneratorRoom.Put(root, "cardboard_box_01", new Vector3(-9.0f, 0f, 24.4f), -30f);
        for (int i = 0; i < 12; i++) Papel(M(i % 3 == 0 ? "decal_programa_mano" : "of_periodico"), new Vector3(R(-13.5f, -8.2f), R(0.016f, 0.022f), R(17.8f, 24.8f)), R(0, 360), i % 3 == 0 ? new Vector2(0.15f, 0.21f) : new Vector2(0.4f, 0.29f));
        // El globo del centro (el único que iluminaba el paso) ahora falla: luz en tiempo real que parpadea encima de la horneada.
        var go = new GameObject("vestibulo_parpadeo"); go.transform.SetParent(root, false); go.transform.position = new Vector3(-11.14f, 3.0f, 19.77f);
        var l = DFLight.Add(go, LightType.Point, 1.1f); l.color = new Color(1f, 0.80f, 0.55f); l.range = 9f; l.shadows = LightShadows.None;
        var f = go.AddComponent<FlickerLight>(); f.lamp = l;
        var globo = StationTransform("v2_pendant0"); if (globo != null) f.bulb = globo.GetComponent<Renderer>();
    }

    static void Banco(Vector3 at, Quaternion rot)
    {
        var b = new GameObject("Banco").transform; b.SetParent(root, false); Material mad = M("pe_madera"), hie = M("sl_metal_oscuro");
        void P(Material m, Vector3 p, Vector3 s, float inc = 0f) { var t = Caja("BancoPieza", m, p, s, Quaternion.Euler(inc, 0f, 0f), true); t.SetParent(b, false); }
        for (int i = 0; i < 4; i++) P(mad, new Vector3(0f, 0.44f, -0.18f + i * 0.115f), new Vector3(1.75f, 0.03f, 0.1f));
        for (int i = 0; i < 3; i++) P(mad, new Vector3(0f, 0.58f + i * 0.13f, 0.235f + i * 0.025f), new Vector3(1.75f, 0.105f, 0.025f), 11f);
        foreach (float x in new[] { -0.72f, 0.72f }) { P(hie, new Vector3(x, 0.21f, -0.17f), new Vector3(0.04f, 0.42f, 0.04f)); P(hie, new Vector3(x, 0.45f, 0.24f), new Vector3(0.04f, 0.9f, 0.03f), 8f); P(hie, new Vector3(x, 0.41f, 0f), new Vector3(0.04f, 0.03f, 0.42f)); }
        b.SetPositionAndRotation(at, rot);
        // Apoyado de verdad en el suelo, esté como esté.
        var rs = b.GetComponentsInChildren<Renderer>(); b.position += Vector3.up * (0.005f - rs.Min(r => r.bounds.min.y));
    }

    static void Bobina(Vector3 at, Quaternion rot, float r)
    {
        var g = new GameObject("Bobina").transform; g.SetParent(root, false);
        foreach (var (m, y, rr, h) in new[] { (M("ar_bobina_metal"), -0.009f, r, 0.002f), (M("ar_cinta_magnetica"), 0f, r * 0.82f, 0.014f), (M("ar_bobina_metal"), 0.009f, r, 0.002f), (M("of_plastico_negro"), 0.0105f, r * 0.25f, 0.002f) })
        { var c = Cilindro("BobinaPieza", m, new Vector3(0f, y, 0f), Quaternion.identity, rr, h); c.SetParent(g, false); }
        g.SetPositionAndRotation(at, rot);
    }

    // ------------------------------------------------------------------ Piezas
    static Transform Malla(string n, Material m, List<CombineInstance> ci, bool col)
    {
        var mesh = new Mesh { name = n }; mesh.CombineMeshes(ci.ToArray(), true, true);
        return Objeto(n, m, mesh, col);
    }

    static Transform Objeto(string n, Material m, Mesh mesh, bool col)
    {
        var go = new GameObject(n); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.lightProbeUsage = LightProbeUsage.BlendProbes;
        if (col) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go.transform;
    }

    static Transform Caja(string n, Material m, Vector3 at, Vector3 s, Quaternion rot, bool col)
    {
        var t = Malla(n, m, new List<CombineInstance> { DFStationFixes.BoxCI(-s / 2, s / 2) }, false);
        if (col) t.gameObject.AddComponent<BoxCollider>();
        t.SetPositionAndRotation(at, rot); return t;
    }

    static Transform Cilindro(string n, Material m, Vector3 at, Quaternion rot, float r, float h)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = n; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(at, rot); go.transform.localScale = new Vector3(r * 2f, h / 2f, r * 2f);
        go.GetComponent<Renderer>().sharedMaterial = m; return go.transform;
    }

    /// <summary>Lámina rectangular con su material (la cara visible mira a -Z local). Encoge la UV entera al rectángulo.</summary>
    static Transform Cuadro(string n, Material m, Vector3 at, Quaternion rot, Vector2 s)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Quad); go.name = n; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(at, rot); go.transform.localScale = new Vector3(s.x, s.y, 1f);
        var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.BlendProbes; return go.transform;
    }

    static void Papel(Material m, Vector3 at, float yaw, Vector2 s) => Cuadro("Papel", m, at, Quaternion.Euler(90f, yaw, 0f), s);

    /// <summary>Trozo irregular: un bloque de 5 a 7 lados con las esquinas movidas.</summary>
    static Transform Trozo(string n, Material m, Vector3 at, Vector3 s, float yaw, float inc, bool col)
    {
        int k = rnd.Next(5, 8); var a = new Vector3[k]; var b = new Vector3[k];
        for (int i = 0; i < k; i++)
        {
            float t = (i + R(-0.3f, 0.3f)) / k * Mathf.PI * 2f, q = R(0.36f, 0.55f), q2 = q * R(0.75f, 1f);
            a[i] = new Vector3(Mathf.Cos(t) * q * s.x, -s.y / 2, Mathf.Sin(t) * q * s.z); b[i] = new Vector3(Mathf.Cos(t) * q2 * s.x, s.y / 2 * R(0.6f, 1.2f), Mathf.Sin(t) * q2 * s.z);
        }
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        void T(Vector3 p, Vector3 q, Vector3 r)
        {
            Vector3 nn = Vector3.Cross(q - p, r - p); if (Vector3.Dot(nn, p + q + r) < 0f) (q, r) = (r, q);
            foreach (var w in new[] { p, q, r }) { tri.Add(v.Count); v.Add(w); uv.Add(Mathf.Abs(nn.normalized.y) > 0.6f ? new Vector2(w.x + at.x, w.z + at.z) : new Vector2(w.x + w.z + at.x, w.y)); }
        }
        for (int i = 0; i < k; i++) { int j = (i + 1) % k; T(a[i], b[i], b[j]); T(a[i], b[j], a[j]); T(Vector3.up * s.y / 2, b[i], b[j]); T(Vector3.down * s.y / 2, a[i], a[j]); }
        var mesh = new Mesh { name = n }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        var o = Objeto(n, m, mesh, false); if (col) o.gameObject.AddComponent<BoxCollider>(); o.SetPositionAndRotation(at, Quaternion.Euler(inc, yaw, inc * 0.6f)); return o;
    }

    /// <summary>Cable redondo que pasa por los puntos (Catmull-Rom).</summary>
    static void Tubo(string n, Material m, float r, params Vector3[] p)
    {
        const int L = 6, S = 6; var c = new List<Vector3>();
        for (int i = 0; i < p.Length - 1; i++) for (int k = 0; k < S; k++)
        {
            Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], d = p[i + 1], e = p[Mathf.Min(p.Length - 1, i + 2)]; float t = k / (float)S;
            c.Add(0.5f * (2f * b + (d - a) * t + (2f * a - 5f * b + 4f * d - e) * t * t + (3f * b - a - 3f * d + e) * t * t * t));
        }
        c.Add(p[p.Length - 1]);
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var nor = new List<Vector3>(); var tri = new List<int>(); Vector3 up = Vector3.up;
        for (int i = 0; i < c.Count; i++)
        {
            Vector3 dir = (c[Mathf.Min(i + 1, c.Count - 1)] - c[Mathf.Max(i - 1, 0)]).normalized; if (Mathf.Abs(Vector3.Dot(dir, up)) > 0.95f) up = Vector3.right;
            Vector3 x = Vector3.Cross(up, dir).normalized, y = Vector3.Cross(dir, x);
            for (int k = 0; k <= L; k++) { float a = k * Mathf.PI * 2f / L; var nn = x * Mathf.Cos(a) + y * Mathf.Sin(a); v.Add(c[i] + nn * r); nor.Add(nn); uv.Add(new Vector2(k / (float)L, i * 0.2f)); }
            if (i == 0) continue;
            for (int k = 0; k < L; k++) { int q = i * (L + 1) + k, w = q - L - 1; tri.AddRange(new[] { w, w + 1, q, q, w + 1, q + 1 }); }
        }
        var mesh = new Mesh { name = n }; mesh.SetVertices(v); mesh.SetNormals(nor); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        Objeto(n, m, mesh, false);
    }
}
