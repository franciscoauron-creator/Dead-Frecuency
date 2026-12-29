using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Sala del generador nueva (concepto A, «sala de máquinas», elegido por el usuario el 21-11-2026):
///  - más ancha: la pared oeste (wall_e.009, x −3,55) pasa a x −7,1 (al otro lado solo había hueco) y se prolongan
///    suelo, techo y paredes norte y sur, con colisión;
///  - el generador de siempre, con más detalle: línea de gasoil desde el depósito y mazo de cables al cuadro;
///  - modelos CC0 de Poly Haven (Assets/Models/PolyHaven): bidones, armario eléctrico, caja de fusibles de pared,
///    compresor, estanterías con cajas, carro de herramientas, garrafas, bombona, cajas militares, sacos, escalera;
///  - tuberías por paredes y techo, dos lámparas de jaula colgantes con su luz y manchas de aceite;
///  - la cámara 6 (CCTV_generador) en la esquina alta junto a la puerta, para ver la sala entera.
/// Se llama desde DFStationFixes.Apply (paseo y noches) antes de ensuciar el paseo y de configurar las luces.</summary>
public static class DFGeneratorRoom
{
    const float X0 = -7.1f;                         // nueva pared oeste
    const float Z0 = 5.95f, Z1 = 12.05f, H = 3.40f;  // paredes norte/sur y altura del techo

    public static void Build(GameObject station, bool walk)
    {
        var all = station.GetComponentsInChildren<Transform>(true);
        Transform T(string n) => all.FirstOrDefault(t => t.name == n);
        Material M(string n) { var t = T(n); var r = t != null ? t.GetComponent<Renderer>() : null; return r != null ? r.sharedMaterial : null; }
        var wallE = T("wall_e.009");
        if (wallE == null) { Debug.LogWarning("[DF] Sala del generador: no encuentro wall_e.009"); return; }

        var root = new GameObject("SalaGenerador").transform;
        root.SetParent(station.transform, true);

        // ---- 1) Más ancha.
        float dx = X0 - (-3.55f);
        wallE.position += new Vector3(dx, 0f, 0f);
        Material wallM = M("wall_n.009"), floorM = M("floor.010"), ceilM = M("ceil.009");
        Slab(root, "Gen_suelo", floorM, new Vector3(X0, -0.04f, Z0 - 0.05f), new Vector3(-3.5f, 0f, Z1 + 0.05f));
        Slab(root, "Gen_techo", ceilM, new Vector3(X0, H, Z0 - 0.05f), new Vector3(-3.5f, H + 0.04f, Z1 + 0.05f));
        Slab(root, "Gen_pared_n", wallM, new Vector3(X0 - 0.05f, 0f, Z0 - 0.05f), new Vector3(-3.6f, H, Z0 + 0.05f));
        Slab(root, "Gen_pared_s", wallM, new Vector3(X0 - 0.05f, 0f, Z1 - 0.05f), new Vector3(-3.6f, H, Z1 + 0.05f));

        // ---- 2) Mobiliario (Poly Haven, CC0). Posiciones en metros del mundo; giro en Y.
        Put(root, "utility_box_02", new Vector3(-5.0f, 0f, 6.25f), 0f);          // armario eléctrico grande, contra la pared norte
        Put(root, "power_box_01", new Vector3(X0 + 0.25f, 1.25f, 8.1f), 90f, floor: false);   // caja de fusibles de pared
        Put(root, "old_military_compressor", new Vector3(-5.9f, 0f, 10.7f), 75f);
        Put(root, "tool_cart", new Vector3(-4.45f, 0f, 9.1f), 12f);
        Put(root, "oil_tin", new Vector3(-4.75f, 0.96f, 9.05f), 30f);           // encima del carro
        Put(root, "steel_frame_shelves_01", new Vector3(-6.15f, 0f, 11.72f), 180f);
        Put(root, "worn_metal_rack", new Vector3(-4.75f, 0f, 11.68f), 180f);
        Put(root, "cardboard_box_01", new Vector3(-3.95f, 0f, 11.5f), 8f);
        Put(root, "cardboard_box_01", new Vector3(-3.97f, 0.36f, 11.48f), -15f);
        Put(root, "oil_tin", new Vector3(-5.25f, 0f, 11.15f), 0f);
        Put(root, "oil_tin", new Vector3(-5.05f, 0f, 11.25f), 40f);
        Put(root, "Barrel_01", new Vector3(-6.6f, 0f, 6.65f), 20f);
        Put(root, "barrel_03", new Vector3(-6.05f, 0f, 6.75f), 70f);
        Put(root, "barrel_03", new Vector3(-6.55f, 0f, 7.35f), 140f);
        Put(root, "propane_tank", new Vector3(-3.95f, 0f, 6.55f), 0f);
        Put(root, "wooden_military_crate", new Vector3(-6.75f, 0f, 9.4f), 90f);
        Put(root, "wooden_military_crate", new Vector3(-6.72f, 0.46f, 9.45f), 86f);
        Put(root, "cement_bag", new Vector3(-5.0f, 0f, 7.55f), 15f);
        Put(root, "cement_bag", new Vector3(-4.95f, 0.14f, 7.5f), -10f);
        Put(root, "cement_bag", new Vector3(-5.4f, 0f, 8.0f), 70f);
        var ladder = Put(root, "ladder_sectioned_01", new Vector3(X0 + 0.35f, 0f, 11.1f), 90f);
        if (ladder != null) ladder.rotation = Quaternion.AngleAxis(-12f, Vector3.forward) * ladder.rotation;   // apoyada en la pared

        // ---- 3) Lámparas de jaula colgadas del techo, con luz (horneada; el paseo las oscurece como el resto).
        foreach (var p in new[] { new Vector3(-5.3f, 0f, 9.0f), new Vector3(0.6f, 0f, 9.8f) })
        {
            var lamp = Put(root, "caged_hanging_light", new Vector3(p.x, 0f, p.z), 0f, floor: false, collider: false, ceiling: true);
            if (lamp == null) continue;
            var lg = new GameObject("GenRoomLamp");
            lg.transform.SetParent(root, false);
            lg.transform.position = new Vector3(p.x, Bounds(lamp).min.y - 0.08f, p.z);
            var l = lg.AddComponent<Light>();
            l.type = LightType.Point;
            l.intensity = 3.2f;                     // el paseo la baja al 40 % como al resto
            l.range = 9f;
            l.color = new Color(1f, 0.84f, 0.62f);
            l.shadows = LightShadows.Soft;
        }

        // ---- 4) Tuberías y cables.
        Material rust = M("gen_exhaust") ?? M("gen_muffler"), steel = M("gen_fuel_line0"), cable = M("fuse_cable0");
        Pipe(root, rust, new Vector3(X0 + 0.1f, 2.95f, Z1 - 0.16f), new Vector3(3.45f, 2.95f, Z1 - 0.16f), 0.07f);
        Pipe(root, steel, new Vector3(X0 + 0.1f, 3.14f, Z1 - 0.14f), new Vector3(3.45f, 3.14f, Z1 - 0.14f), 0.045f);
        Pipe(root, rust, new Vector3(-3.0f, 0.15f, Z1 - 0.16f), new Vector3(-3.0f, 2.95f, Z1 - 0.16f), 0.07f);
        Pipe(root, rust, new Vector3(X0 + 0.1f, 3.05f, Z0 + 0.16f), new Vector3(-1.6f, 3.05f, Z0 + 0.16f), 0.06f);
        Pipe(root, steel, new Vector3(X0 + 0.12f, 0.1f, 6.6f), new Vector3(X0 + 0.12f, 3.05f, 6.6f), 0.035f);
        Pipe(root, steel, new Vector3(-2.85f, 0.25f, 8.85f), new Vector3(-1.45f, 0.25f, 8.0f), 0.025f);   // gasoil: depósito → generador
        Pipe(root, cable, new Vector3(-2.4f, 0.03f, 6.4f), new Vector3(-1.25f, 0.03f, 7.3f), 0.03f);       // mazo de cables al cuadro
        Pipe(root, cable, new Vector3(-2.0f, 0.03f, 6.35f), new Vector3(-1.2f, 0.03f, 7.05f), 0.025f);

        // El depósito de gasoil antiguo salía blanquecino: con el óxido del escape.
        var tank = T("fuel_tank");
        if (tank != null && rust != null) tank.GetComponent<Renderer>().sharedMaterial = rust;

        // Sin el cartel «GENERADOR 1980» del lateral (lo pidió el usuario).
        foreach (var n in new[] { "gen_plate", "gen_plate_txt" }) { var p = T(n); if (p != null) p.gameObject.SetActive(false); }

        // La tapa del cuadro de fusibles salía suelta y metida en la pared: una nueva colgada de la bisagra izquierda
        // (x −3,22, frente del cuadro), abierta 100º hacia la sala.
        var fuseDoor = T("fuse_door");
        if (fuseDoor != null)
        {
            var doorM = M("fuse_door");
            fuseDoor.gameObject.SetActive(false);
            Slab(root, "Fuse_tapa", doorM, new Vector3(-0.7f, -0.575f, -0.04f), new Vector3(0f, 0.575f, 0f));
            var tapa = root.Find("Fuse_tapa");
            tapa.SetPositionAndRotation(new Vector3(-3.22f, 1.5f, 6.26f), Quaternion.Euler(0f, 80f, 0f));
        }

        // Fuera el cartel rojo «PUERTAS·LUCES·RADIO» (lo atravesaban los pilotos) y palancas nuevas: las de antes eran
        // bloques sueltos girados. Cada una: base de cromo en la placa y mango rojo inclinado 50º hacia fuera.
        var leverM = M("fuse_lever0"); var leverBaseM = M("fuse_cap_t0");
        foreach (var n in new[] { "gn_fuse_names", "fuse_lever0", "fuse_lever1", "fuse_lever2" }) { var p = T(n); if (p != null) p.gameObject.SetActive(false); }
        float[] fuseX = { -1.96f, -2.40f, -2.84f };
        for (int i = 0; i < 3; i++)
        {
            float lx = fuseX[i] - 0.13f;
            Slab(root, "Fuse_palanca_base" + i, leverBaseM, new Vector3(lx - 0.03f, 1.48f, 6.235f), new Vector3(lx + 0.03f, 1.56f, 6.27f));
            Slab(root, "Fuse_palanca" + i, leverM, new Vector3(-0.012f, 0f, -0.012f), new Vector3(0.012f, 0.12f, 0.012f));
            root.Find("Fuse_palanca" + i).SetPositionAndRotation(new Vector3(lx, 1.52f, 6.27f), Quaternion.Euler(50f, 0f, 0f));
        }

        // El panel de relojes del generador flotaba sobre el alternador: dos patas de acero hasta la bancada.
        Material ctrlM = M("gen_ctrl");
        foreach (float px in new[] { -0.86f, -0.38f })
            Slab(root, "Gen_pata", ctrlM, new Vector3(px - 0.025f, 0.16f, 7.975f), new Vector3(px + 0.025f, 1.35f, 8.025f));
        Slab(root, "Gen_travesano", ctrlM, new Vector3(-0.88f, 0.7f, 7.985f), new Vector3(-0.36f, 0.74f, 8.015f));

        // ---- 5) Manchas de aceite y suciedad en el suelo nuevo y bajo el generador.
        var oil = DFStationFixes.GrimeMat("suelo_mancha", 1, new Color(0.16f, 0.12f, 0.08f), 0.85f);
        var rnd = new System.Random(612);
        foreach (var p in new[] { new Vector3(-0.2f, 0f, 7.0f), new Vector3(1.6f, 0f, 8.6f), new Vector3(-5.6f, 0f, 10.3f), new Vector3(-6.3f, 0f, 7.2f), new Vector3(-4.6f, 0f, 9.4f), new Vector3(-2.5f, 0f, 9.0f) })
        {
            float s = 0.7f + (float)rnd.NextDouble() * 1.1f;
            DFStationFixes.Decal(root, oil, p, Quaternion.Euler(90f, (float)rnd.NextDouble() * 360f, 0f), new Vector3(s, s * 0.8f, 0.3f));
        }

        // ---- 6) Cámara 6 en la esquina alta junto a la puerta: se ve la sala entera, generador incluido.
        var cam = T("CCTV_generador");
        if (cam != null) cam.position = new Vector3(3.15f, 2.55f, 11.2f);   // por debajo de las tuberías de la pared sur
        Recolocar(station);
        Debug.Log("[DF] Sala del generador nueva: " + root.childCount + " piezas");
    }

    /// <summary>29-12: en el mapa v3 la sala del generador está 1,73 m más al norte y todo lo de aquí seguía en el sitio del mapa
    /// anterior: una franja sin suelo ni pared, las palancas y la tapa de los fusibles flotando y la CAM 6 fuera de la sala.
    /// Mueve la ampliación y la cámara de una vez. Se puede repetir: si ya está en su sitio no hace nada.</summary>
    internal static void Recolocar(GameObject station)
    {
        const float dz = -1.73f;
        var all = station.GetComponentsInChildren<Transform>(true);
        var muro = all.FirstOrDefault(t => t.name == "Gen_pared_n"); var sala = all.FirstOrDefault(t => t.name == "SalaGenerador"); var cam = all.FirstOrDefault(t => t.name == "CCTV_generador");
        if (muro == null || sala == null) return;
        if (muro.GetComponent<Renderer>().bounds.min.z > 5f) sala.position += Vector3.forward * dz;
        if (cam != null && cam.position.z > 10.3f) cam.position += Vector3.forward * dz;
        // En el cuadro del mapa v3 las palancas caen dentro de los propios fusibles: solo asomaba una punta roja.
        foreach (var t in all) if (t.name.StartsWith("Fuse_palanca")) t.gameObject.SetActive(false);
        SacarDelPasillo(all, sala);
        Physics.SyncTransforms();
        Debug.Log($"[DF] Sala del generador: muro norte en z {muro.GetComponent<Renderer>().bounds.min.z:F2}, CAM 6 en {(cam != null ? cam.position.ToString("F2") : "-")}");
    }

    /// <summary>29-12 (captura de fran: «esta parte del generador atraviesa el pasillo»): la pared oeste estaba en x −7,25 y el
    /// pasillo oeste llega hasta su propia pared, en x −6,94..−6,84, así que la sala asomaba 31 cm dentro del pasillo.
    /// Retira la pared hasta detrás de la del pasillo, recorta suelo, techo, muros y tubos y arrima los muebles hacia dentro.</summary>
    static void SacarDelPasillo(Transform[] all, Transform sala)
    {
        const float Tope = -6.84f, Cara = -6.74f;   // cara de la pared del pasillo que da a la sala; cara interior de la nuestra
        var pared = all.FirstOrDefault(t => t.name == "wall_e.009");
        if (pared == null) return;
        float mueve = Tope - pared.GetComponent<Renderer>().bounds.min.x;
        if (mueve < 0.01f) return;
        pared.position += Vector3.right * mueve;
        foreach (Transform t in sala)
        {
            var r = t.GetComponent<Renderer>();
            if (r != null && (t.name.StartsWith("Gen_")))
            {
                Bounds b = r.bounds; float tope = t.name == "Gen_tubo" ? Cara : Tope;
                if (b.min.x >= tope - 0.001f) continue;
                if (b.size.x < 0.5f) { t.position += Vector3.right * mueve; continue; }   // el tubo vertical, entero
                float k = (b.max.x - tope) / b.size.x;
                Vector3 s = t.localScale; if (t.name == "Gen_tubo") s.y *= k; else s.x *= k;   // los tubos son cilindros tumbados
                t.localScale = s;
                t.position += Vector3.right * (b.max.x - t.GetComponent<Renderer>().bounds.max.x);
            }
            else if (t.GetComponentInChildren<Renderer>() != null && Bounds(t).center.x < -5.8f) t.position += Vector3.right * mueve;
        }
        var cajas = sala.Cast<Transform>().Where(t => !t.name.StartsWith("Gen_") && t.GetComponentInChildren<Renderer>() != null).ToList();
        for (int i = 0; i < cajas.Count; i++)
        {
            Bounds a = Bounds(cajas[i]);
            if (a.min.x < Cara - 0.02f && a.center.x < -5f) Debug.LogWarning($"[DF] Generador: {cajas[i].name} se mete en la pared ({a.min.x:F2})");
            for (int j = i + 1; j < cajas.Count; j++)
            {
                Bounds b = Bounds(cajas[j]); Vector3 o = Vector3.Min(a.max, b.max) - Vector3.Max(a.min, b.min);
                if (o.x > 0.05f && o.y > 0.05f && o.z > 0.05f) Debug.Log($"[DF] Generador: {cajas[i].name} {a.center:F2} y {cajas[j].name} {b.center:F2} se tocan {o:F2}");
            }
        }
        Debug.Log($"[DF] Sala del generador: pared oeste retirada {mueve:F2} m del pasillo");
    }

    internal static void Slab(Transform root, string name, Material m, Vector3 a, Vector3 b)
    {
        var mesh = new Mesh { name = name };
        mesh.CombineMeshes(new[] { DFStationFixes.BoxCI(a, b) }, true, true);
        mesh.RecalculateBounds();
        var go = new GameObject(name);
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.lightProbeUsage = LightProbeUsage.BlendProbes;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
    }

    internal static Bounds Bounds(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    /// <summary>Coloca un modelo de Poly Haven: apoyado en el suelo a la altura dada (floor), pegado al techo (ceiling) o
    /// centrado en el punto; con una caja de colisión de su tamaño.</summary>
    internal static Transform Put(Transform root, string id, Vector3 at, float yaw, bool floor = true, bool collider = true, bool ceiling = false)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{DFPolyHaven.Root}/{id}/{id}_2k.fbx");
        if (prefab == null) { Debug.LogWarning("[DF] Falta el modelo " + id); return null; }
        var go = (GameObject)Object.Instantiate(prefab, root);
        go.name = id;
        var t = go.transform;
        t.rotation = Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation;
        t.position = at;
        var b = Bounds(t);
        Vector3 off = new Vector3(at.x - b.center.x, 0f, at.z - b.center.z);
        if (ceiling) off.y = H - b.max.y;
        else if (floor) off.y = at.y - b.min.y;
        else off.y = at.y - b.center.y;
        t.position += off;
        if (collider)
        {
            b = Bounds(t);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = t.InverseTransformPoint(b.center);
            var s = t.InverseTransformVector(b.size);
            bc.size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
        }
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.lightProbeUsage = LightProbeUsage.BlendProbes;
        return t;
    }

    internal static void Pipe(Transform root, Material m, Vector3 a, Vector3 b, float radius)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "Gen_tubo";
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(root, false);
        go.transform.position = (a + b) * 0.5f;
        go.transform.rotation = Quaternion.FromToRotation(Vector3.up, b - a);
        go.transform.localScale = new Vector3(radius * 2f, (b - a).magnitude * 0.5f, radius * 2f);
        if (m != null) go.GetComponent<Renderer>().sharedMaterial = m;
    }
}
