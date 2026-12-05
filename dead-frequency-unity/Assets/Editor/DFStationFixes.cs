using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Retoques de la estación al montar las escenas (sin volver a exportar el FBX de Blender):
/// aseos, puerta de cine de la entrada y cinta policial del estudio con físicas.</summary>
public static class DFStationFixes
{
    const string MatDir = "Assets/Materials/DF/";

    public static void Apply(GameObject station, bool walk)
    {
        var all = station.GetComponentsInChildren<Transform>(true);
        Transform T(string n) => all.FirstOrDefault(t => t.name == n);
        Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat");

        // ---- Aseos: su pared sur (azulejo) estaba 5 cm por delante del papel del vestíbulo y asomaba por él.
        // Se mete 15 cm hacia dentro del aseo con su marco; fuera los remates rojos que sobresalían del vestíbulo.
        foreach (var t in all.Where(t => t.name == "wall_s.007" || t.name.StartsWith("dc17_1")))
            t.position += Vector3.back * 0.15f;
        foreach (var n in new[] { "st_wall9_0_1", "st_wall9_0_-1", "st_ceil9_0" })
            if (T(n) != null) T(n).gameObject.SetActive(false);
        // El hueco del vestíbulo (2,0 x 2,8 m) se estrecha al de la puerta del aseo (1,3 x 2,2 m): relleno de pared
        // con papel, zócalo y moldura, y el marco del aseo pasa a la cara del vestíbulo.
        foreach (var t in all.Where(t => t.name.StartsWith("dc16_") || t.name.StartsWith("dl16_"))) t.gameObject.SetActive(false);
        foreach (var t in all.Where(t => t.name.StartsWith("dc17_0"))) t.position += Vector3.back * 0.04f;
        foreach (var t in all.Where(t => t.name.StartsWith("dl17_"))) t.position += Vector3.back * 0.05f;
        AseoInfill(M);
        // El espejo: cristal transparente (no se veía) y un "trozo roto" que parecía un rombo flotando.
        var mirror = T("as_mirror");
        if (mirror != null && M("of_cromo") != null) mirror.GetComponent<Renderer>().sharedMaterial = M("of_cromo");
        if (T("as_mirror_crack") != null) T("as_mirror_crack").gameObject.SetActive(false);

        // Texturas que parpadean (z-fighting): de cada pareja de caras en el mismo plano, la pieza más pequeña se adelanta 3 mm.
        int nz = 0;
        foreach (var h in DFFlicker.Find(station, 0.004f, 0.006f))
        {
            var small = h.a.bounds.size.sqrMagnitude < h.b.bounds.size.sqrMagnitude ? h.a : h.b;
            small.transform.position += h.normal * 0.003f;   // hacia donde mira la cara compartida: queda por delante
            nz++;
        }
        Debug.Log("[DF] Z-fighting corregido: " + nz + " parejas");
        CinemaDoor(all, M);
        if (walk) { StudioTape(all, "v2_cinta_estudio", "CintaEstudio", false); StudioTape(all, "v2_cinta_entrada", "CintaEntrada", true); }
        DFGeneratorRoom.Build(station, walk);   // sala del generador nueva (concepto A), antes de ensuciar y hornear
        if (walk) Abandon(station);
    }

    // ------------------------------------------------------------------ Paseo: estación abandonada
    // Más oscura (luces al 40 % y una de cada cuatro fundida, siempre las mismas) y sucia: manchas de humedad y
    // chorretones en las paredes, suciedad y polvo en el suelo (decals de HDRP repartidos con rayos). Solo en el paseo
    // (también la noche 3); la oficina de las noches no cambia. Antes de ConfigureScene: se hornea ya oscuro.
    const string GrimeDir = MatDir + "Grime/";

    static void Abandon(GameObject station)
    {
        var rnd = new System.Random(1983);
        int off = 0;
        foreach (var l in station.GetComponentsInChildren<Light>(true))
        {
            l.intensity *= 0.4f;
            if (rnd.NextDouble() < 0.25) { l.enabled = false; off++; }
        }

        var mats = new[]
        {
            GrimeMat("suelo_mancha", 1, new Color(0.16f, 0.12f, 0.08f), 0.85f),
            GrimeMat("suelo_polvo", 2, new Color(0.42f, 0.40f, 0.36f), 0.55f),
            GrimeMat("pared_humedad", 3, new Color(0.20f, 0.17f, 0.11f), 0.8f),
            GrimeMat("pared_roce", 4, new Color(0.08f, 0.07f, 0.06f), 0.7f),
        };
        var root = new GameObject("Suciedad").transform;
        root.SetParent(station.transform, true);
        Physics.SyncTransforms();
        Bounds b = new Bounds(station.transform.position, Vector3.zero);
        foreach (var r in station.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        int nf = 0, nw = 0;
        for (int i = 0; i < 1400 && (nf < 260 || nw < 240); i++)
        {
            var p = new Vector3(Lerp(rnd, b.min.x, b.max.x), 0f, Lerp(rnd, b.min.z, b.max.z));
            if (nf < 260 && i % 2 == 0)
            {
                if (!Physics.Raycast(p + Vector3.up * 2.3f, Vector3.down, out RaycastHit h, 3f) || h.normal.y < 0.85f) continue;
                bool dust = rnd.NextDouble() < 0.4;
                float s = Lerp(rnd, dust ? 0.8f : 0.4f, dust ? 2.2f : 1.4f);
                Decal(root, mats[dust ? 1 : 0], h.point, Quaternion.Euler(90f, Lerp(rnd, 0f, 360f), 0f), new Vector3(s, s * Lerp(rnd, 0.6f, 1f), 0.3f));
                nf++;
            }
            else if (nw < 240)
            {
                p.y = Lerp(rnd, 0.3f, 2.2f);
                float a = Lerp(rnd, 0f, Mathf.PI * 2f);
                if (!Physics.Raycast(p, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), out RaycastHit h, 4f) || Mathf.Abs(h.normal.y) > 0.2f) continue;
                bool damp = rnd.NextDouble() < 0.6;
                // Humedad: alargada en vertical, desde arriba (chorretones); roce: a la altura de la mano o del zócalo.
                float w = damp ? Lerp(rnd, 0.5f, 1.6f) : Lerp(rnd, 0.4f, 1.0f), hgt = damp ? Lerp(rnd, 0.9f, 2.0f) : Lerp(rnd, 0.2f, 0.5f);
                Vector3 at = damp ? new Vector3(h.point.x, Mathf.Max(h.point.y, 1.2f), h.point.z) : new Vector3(h.point.x, rnd.NextDouble() < 0.5 ? 0.25f : 1.0f, h.point.z);
                Decal(root, mats[damp ? 2 : 3], at, Quaternion.LookRotation(-h.normal, Vector3.up), new Vector3(w, hgt, 0.25f));
                nw++;
            }
        }
        Debug.Log($"[DF] Paseo abandonado: {off} luces fundidas, {nf} manchas de suelo, {nw} de pared");
    }

    static float Lerp(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

    internal static void Decal(Transform root, Material m, Vector3 at, Quaternion rot, Vector3 size)
    {
        var go = new GameObject("mancha");
        go.transform.SetParent(root, false);
        go.transform.SetPositionAndRotation(at - rot * Vector3.forward * (size.z * 0.5f), rot);
        var d = go.AddComponent<UnityEngine.Rendering.HighDefinition.DecalProjector>();
        d.material = m;
        d.size = size;
        d.pivot = new Vector3(0f, 0f, size.z * 0.5f);
        d.fadeFactor = 1f;
        d.drawDistance = 40f;
    }

    /// <summary>Material de decal con una textura de suciedad hecha con ruido. tipo: 1 mancha, 2 polvo, 3 humedad con
    /// chorretones hacia abajo, 4 roce/rozadura alargada.</summary>
    internal static Material GrimeMat(string name, int tipo, Color tint, float opacity)
    {
        System.IO.Directory.CreateDirectory(GrimeDir);
        string texPath = GrimeDir + name + ".png", matPath = GrimeDir + name + ".mat";
        if (!System.IO.File.Exists(texPath))
        {
            const int N = 256;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            float seed = tipo * 37.1f;
            var rnd = new System.Random(tipo);
            var drips = Enumerable.Range(0, 14).Select(_ => ((float)rnd.NextDouble(), 0.3f + 0.7f * (float)rnd.NextDouble())).ToArray();
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float n = 0f, amp = 0.5f, f = 3f;
                    for (int o = 0; o < 5; o++) { n += amp * Mathf.PerlinNoise(seed + u * f, seed * 0.7f + v * f); amp *= 0.5f; f *= 2.1f; }
                    float dx = u - 0.5f, dy = v - 0.5f, a;
                    switch (tipo)
                    {
                        case 2:   // polvo: manchas suaves y grano
                            a = Mathf.Clamp01((0.5f - Mathf.Sqrt(dx * dx + dy * dy)) * 2.5f) * Mathf.Clamp01((n - 0.35f) * 2.5f);
                            a *= 0.6f + 0.4f * Mathf.PerlinNoise(u * 60f, v * 60f);
                            break;
                        case 3:   // humedad: mancha arriba y chorretones que bajan (v = 1 arriba)
                            float top = Mathf.Clamp01((v - 0.55f) * 3f) * Mathf.Clamp01((n - 0.3f) * 3f);
                            float drip = 0f;
                            foreach (var (dxp, len) in drips)
                            {
                                float w = 0.008f + 0.01f * Mathf.PerlinNoise(dxp * 9f, v * 4f);
                                if (Mathf.Abs(u - dxp) < w && v > 1f - len) drip = Mathf.Max(drip, (1f - Mathf.Abs(u - dxp) / w) * Mathf.Clamp01((v - (1f - len)) * 6f));
                            }
                            a = Mathf.Max(top, drip * 0.8f) * Mathf.Clamp01((0.5f - Mathf.Abs(dx)) * 4f);
                            break;
                        case 4:   // roce: banda horizontal irregular
                            a = Mathf.Clamp01((0.35f - Mathf.Abs(dy) * (1.2f + n)) * 4f) * Mathf.Clamp01((0.5f - Mathf.Abs(dx)) * 3f) * Mathf.Clamp01(n * 1.6f);
                            break;
                        default:  // mancha: borde irregular, más oscura en el centro
                            float r = Mathf.Sqrt(dx * dx + dy * dy) * (1.4f - n);
                            a = Mathf.Clamp01((0.38f - r) * 4f) * (0.6f + 0.4f * n);
                            break;
                    }
                    float shade = 0.75f + 0.5f * n;
                    tex.SetPixel(x, y, new Color(shade, shade, shade, Mathf.Clamp01(a)));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(texPath);
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null) { m = new Material(Shader.Find("HDRP/Decal")); AssetDatabase.CreateAsset(m, matPath); }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, opacity));
        m.SetFloat("_AffectAlbedo", 1f);
        m.SetFloat("_AffectNormal", 0f);
        m.SetFloat("_DecalBlend", opacity);
        UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(m);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Relleno entre el hueco grande del vestíbulo y la puerta del aseo (pared z 16,40–16,50, cara al vestíbulo
    /// en +z). UV en metros de mundo como las paredes de Blender (uvize), para que el papel siga el de la pared.</summary>
    static void AseoInfill(System.Func<string, Material> M)
    {
        const float z0 = 16.40f, z1 = 16.50f, hx0 = -17.96f, hx1 = -16.04f, dx0 = -17.655f, dx1 = -16.355f, top = 2.81f, door = 2.2f;
        var root = new GameObject("RellenoPuertaAseo").transform;
        var rects = new[] { (hx0, dx0, 0f, top), (dx1, hx1, 0f, top), (dx0, dx1, door, top) };
        var wall = new List<CombineInstance>(); var wood = new List<CombineInstance>();
        foreach (var (x0, x1, y0, y1) in rects)
        {
            wall.Add(BoxCI(new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)));
            // Zócalo de madera (hasta 1,3 m) y moldura a 1,32 m, como el resto de la pared.
            if (y0 < 1.3f) wood.Add(BoxCI(new Vector3(x0, y0, z1), new Vector3(x1, 1.3f, z1 + 0.03f)));
            if (y0 < 1.28f) wood.Add(BoxCI(new Vector3(x0, 1.28f, z1), new Vector3(x1, 1.36f, z1 + 0.035f)));
        }
        foreach (var (list, mat) in new[] { (wall, M("pe_papel_rayas")), (wood, M("pe_madera")) })
        {
            if (mat == null || list.Count == 0) continue;
            var mesh = new Mesh { name = "RellenoAseo_" + mat.name };
            mesh.CombineMeshes(list.ToArray(), true, true);
            var go = new GameObject("RellenoAseo_" + mat.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }

    /// <summary>Caja entre dos esquinas con UV de caja en metros de mundo.</summary>
    internal static CombineInstance BoxCI(Vector3 a, Vector3 b)
    {
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        void Face(Vector3 o, Vector3 du, Vector3 dv, Vector3 n)
        {
            int i = v.Count;
            var q = new[] { o, o + du, o + du + dv, o + dv };
            foreach (var p in q)
            {
                v.Add(p);
                uv.Add(Mathf.Abs(n.z) > 0.5f ? new Vector2(-p.x, p.y) : Mathf.Abs(n.x) > 0.5f ? new Vector2(p.z, p.y) : new Vector2(p.x, p.z));
            }
            // Orden según la normal para que la cara mire hacia fuera.
            if (Vector3.Dot(Vector3.Cross(du, dv), n) > 0) tri.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else tri.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }
        Vector3 s = b - a;
        Face(new Vector3(a.x, a.y, b.z), Vector3.right * s.x, Vector3.up * s.y, Vector3.forward);
        Face(a, Vector3.right * s.x, Vector3.up * s.y, Vector3.back);
        Face(a, Vector3.forward * s.z, Vector3.up * s.y, Vector3.left);
        Face(new Vector3(b.x, a.y, a.z), Vector3.forward * s.z, Vector3.up * s.y, Vector3.right);
        Face(new Vector3(a.x, b.y, a.z), Vector3.right * s.x, Vector3.forward * s.z, Vector3.up);
        Face(a, Vector3.right * s.x, Vector3.forward * s.z, Vector3.down);
        var m = new Mesh();
        m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        return new CombineInstance { mesh = m, transform = Matrix4x4.identity };
    }

    // ------------------------------------------------------------------ Puerta de cine
    /// <summary>La entrada (pared este del vestíbulo, x = -19.5) era una lámina de cristal pegada a la pared:
    /// se cambia por dos hojas acolchadas de cine con botones de latón, ojos de buey, barras de empuje y zócalo.</summary>
    static void CinemaDoor(Transform[] all, System.Func<string, Material> M)
    {
        var glass = all.FirstOrDefault(t => t.name == "v_entry");
        if (glass == null) { Debug.LogWarning("[DF] Sin v_entry: no se monta la puerta de cine"); return; }
        Bounds b = glass.GetComponent<Renderer>().bounds;
        foreach (var t in all.Where(t => t.name.StartsWith("v_entry")))
            t.gameObject.SetActive(false);

        float wallX = b.min.x;                       // cara de la pared hacia el vestíbulo
        float cz = b.center.z, H = b.size.y, W = b.size.z;
        var root = new GameObject("PuertaCine").transform;
        // Fuera de la estación: no entra en el horneado (sin UV2); la iluminan las sondas.
        root.position = new Vector3(wallX, 0f, cz);
        root.rotation = Quaternion.LookRotation(Vector3.right);   // +z local = hacia el vestíbulo; +x local = -z mundo

        Material pad = M("sl_terciopelo") ?? M("r_velvet"), brass = M("pe_laton"), wood = M("pe_madera"),
                 dark = M("r_metal_dark") ?? M("sl_metal_oscuro");
        var parts = new Dictionary<Material, List<CombineInstance>>();
        void Add(PrimitiveType p, Material m, Vector3 pos, Vector3 scale, Quaternion rot)
        {
            if (m == null) return;
            var go = GameObject.CreatePrimitive(p);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            if (!parts.TryGetValue(m, out var l)) parts[m] = l = new List<CombineInstance>();
            l.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(pos, rot, scale) });
        }
        void Box(Material m, Vector3 c, Vector3 s) => Add(PrimitiveType.Cube, m, c, s, Quaternion.identity);
        Quaternion faceZ = Quaternion.Euler(90f, 0f, 0f);   // cilindro con el eje hacia el vestíbulo
        Quaternion alongX = Quaternion.Euler(0f, 0f, 90f);

        // Marco de madera alrededor del hueco.
        float fw = 0.14f, fd = 0.07f;
        Box(wood, new Vector3(-W / 2 - fw / 2, H / 2, fd / 2), new Vector3(fw, H + fw, fd));
        Box(wood, new Vector3(W / 2 + fw / 2, H / 2, fd / 2), new Vector3(fw, H + fw, fd));
        Box(wood, new Vector3(0f, H + fw / 2, fd / 2), new Vector3(W + fw * 2, fw, fd));

        float lw = W / 2 - 0.01f, d = 0.045f;
        foreach (int s in new[] { -1, 1 })
        {
            float cx = s * (lw / 2 + 0.005f);
            // Hoja acolchada.
            Box(pad, new Vector3(cx, H / 2, d / 2), new Vector3(lw, H - 0.02f, d));
            // Capitoné: botones de latón al tresbolillo.
            for (int row = 0; row < 8; row++)
                for (int col = 0; col < (row % 2 == 0 ? 4 : 3); col++)
                {
                    float x = cx + (col - (row % 2 == 0 ? 1.5f : 1f)) * lw / 4.4f, y = 0.45f + row * (H - 0.75f) / 7.5f;
                    if (Mathf.Abs(y - 1.65f) < 0.26f && Mathf.Abs(x - cx) < 0.24f) continue;   // ojo de buey
                    Add(PrimitiveType.Sphere, brass, new Vector3(x, y, d), Vector3.one * 0.026f, Quaternion.identity);
                }
            // Clavos de latón alrededor de la hoja.
            for (float t = 0.03f; t < 1f; t += 0.025f)
            {
                Add(PrimitiveType.Sphere, brass, new Vector3(cx - lw / 2 + 0.035f, 0.035f + t * (H - 0.09f), d), Vector3.one * 0.014f, Quaternion.identity);
                Add(PrimitiveType.Sphere, brass, new Vector3(cx + lw / 2 - 0.035f, 0.035f + t * (H - 0.09f), d), Vector3.one * 0.014f, Quaternion.identity);
            }
            for (float t = 0.05f; t < 1f; t += 0.05f)
                Add(PrimitiveType.Sphere, brass, new Vector3(cx - lw / 2 + 0.035f + t * (lw - 0.07f), H - 0.05f, d), Vector3.one * 0.014f, Quaternion.identity);
            // Ojo de buey: aro de latón y cristal oscuro.
            Add(PrimitiveType.Cylinder, brass, new Vector3(cx, 1.65f, d + 0.005f), new Vector3(0.4f, 0.012f, 0.4f), faceZ);
            Add(PrimitiveType.Cylinder, dark, new Vector3(cx, 1.65f, d + 0.012f), new Vector3(0.32f, 0.008f, 0.32f), faceZ);
            // Barra de empuje con sus soportes y zócalo de latón.
            float bx0 = cx - s * 0.05f, blen = lw * 0.62f;
            Add(PrimitiveType.Cylinder, brass, new Vector3(bx0, 1.05f, d + 0.07f), new Vector3(0.035f, blen / 2, 0.035f), alongX);
            foreach (int e in new[] { -1, 1 })
                Add(PrimitiveType.Cylinder, brass, new Vector3(bx0 + e * blen * 0.42f, 1.05f, d + 0.035f), new Vector3(0.022f, 0.035f, 0.022f), faceZ);
            Box(brass, new Vector3(cx, 0.13f, d + 0.002f), new Vector3(lw - 0.02f, 0.24f, 0.006f));
        }
        // Junta central entre las dos hojas.
        Box(dark, new Vector3(0f, H / 2, d / 2), new Vector3(0.012f, H - 0.02f, d + 0.004f));

        foreach (var kv in parts)
        {
            var mesh = new Mesh { name = "PuertaCine_" + kv.Key.name, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(kv.Value.ToArray(), true, true);
            mesh.RecalculateBounds();
            var go = new GameObject("PuertaCine_" + kv.Key.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = kv.Key;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
        }
        var box = root.gameObject.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, H / 2, fd / 2);
        box.size = new Vector3(W + fw * 2, H + fw, fd);
        Debug.Log($"[DF] Puerta de cine en la entrada (x {wallX:F2}, z {cz:F2}, {W:F2} x {H:F2} m)");
    }

    // ------------------------------------------------------------------ Cinta policial del estudio
    /// <summary>Las dos cintas en aspa de la puerta del estudio eran láminas pegadas (una cara): se cambian por
    /// cintas con físicas (DeadFrequency.PoliceTape) que se rasgan al pasar.</summary>
    /// La de la entrada empieza ya rota: Mikel entra cada noche por esa puerta.
    static void StudioTape(Transform[] all, string prefix, string goName, bool startTorn)
    {
        var strips = all.Where(t => t.name.StartsWith(prefix)).Select(t => t.GetComponent<MeshRenderer>()).Where(r => r != null).ToList();
        if (strips.Count == 0) { Debug.LogWarning("[DF] Sin " + prefix + "*: no hay cinta con físicas"); return; }
        var go = new GameObject(goName);
        var tape = go.AddComponent<DeadFrequency.PoliceTape>();
        tape.material = strips[0].sharedMaterial;
        var ends = new List<Vector3>();
        foreach (var r in strips)
        {
            var mf = r.GetComponent<MeshFilter>();
            var v = mf.sharedMesh.vertices.Select(p => r.transform.TransformPoint(p)).ToArray();
            // Los dos extremos: los vértices más alejados entre sí y, de cada uno, la media con su vecino de ese extremo.
            Vector3 a = v[0], c = v[0]; float best = -1f;
            foreach (var p in v) foreach (var q in v) if ((p - q).sqrMagnitude > best) { best = (p - q).sqrMagnitude; a = p; c = q; }
            Vector3 Mid(Vector3 e) { var near = v.Where(p => (p - e).magnitude < 0.2f).ToArray(); return near.Aggregate(Vector3.zero, (s, p) => s + p) / near.Length; }
            ends.Add(Mid(a)); ends.Add(Mid(c));
            r.gameObject.SetActive(false);
        }
        tape.ends = ends.ToArray();
        tape.width = 0.075f;
        tape.startTorn = startTorn;
        Debug.Log($"[DF] {goName} con físicas: {strips.Count} tiras" + (startTorn ? " (rota)" : ""));
    }
}
