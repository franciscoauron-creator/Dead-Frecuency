// Sala de control del Estudio A (31-12-2026, noche 8). Fran: «en la pared de atrás de la cabina, y esta quiero que la quites».
// Va detrás de la pared del fondo (z 33,37 a 39,6), con el suelo 34 cm más alto para ver el escenario por encima de las butacas.
// DFSalas.InstalarControlA la pone en Paseo y Noche sin volver a hornear (luces propias, piezas con sondas). Se puede repetir.
// Lo que se toca durante la noche se llama CA_*; el resto del decorado se funde por material.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class DFSalas
{
    public const string RaizA = "ControlEstudioA";
    const float AX0 = -6.5f, AX1 = 3.3f, AZ0 = 33.37f, AZ1 = 39.6f, AF = 0.34f, AC = 3.34f;      // planta, suelo y techo
    const float GX0 = -4.2f, GX1 = 2.9f, GY0 = 1.3f, GY1 = 2.9f;                                   // cristal
    const float PX0 = -6.15f, PX1 = -5.05f, PY1 = 2.54f;                                           // puerta
    public static readonly Vector3 HuecoKila = new Vector3(-1.6f, AC, 36.65f);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y + AF, z);

    public static void InstalarControlA()
    {
        foreach (var p in new[] { "Assets/Scenes/Paseo.unity", "Assets/Scenes/Noche.unity" })
        {
            var sc = EditorSceneManager.OpenScene(p);
            var v = StationTransform("Spawn_vestibulo");
            if (v == null) { Debug.LogError("[DF] Control A: sin estación en " + p); continue; }
            ControlA(v.root.gameObject);
            EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc);
        }
        AssetDatabase.SaveAssets();
        FotosControlA();
    }

    public static void ControlA(GameObject station)
    {
        var viejo = GameObject.Find(RaizA); if (viejo != null) Object.DestroyImmediate(viejo);
        var antes = root; root = new GameObject(RaizA).transform; rnd = new System.Random(1978);
        var all = station.GetComponentsInChildren<Transform>(true).Concat(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)).Distinct().Where(t => t != null && !t.IsChildOf(root)).ToArray();
        QuitarCabina(all); Pared(all); Caparazon(); Mesa(all); Ordenador(all); PanelCoro(); Impresora(); Maquinas(); Cintas(); Suciedad(all); Focos(); Luces();
        Revisar(); Fundir(); root = antes;
        Debug.Log("[DF] Control del Estudio A montado");
    }

    // ------------------------------------------------------------------ Lo que había
    static void QuitarCabina(Transform[] all)
    {
        int n = 0;
        foreach (var t in all)
        {
            bool cab = t.name.StartsWith("booth_") || t.name.StartsWith("n8_moho_cabina") || t.name == "n8_techo_gotera6" || t.name == "n8_moqueta_mojada6"
                || (t.name.StartsWith("GreenChair_01") && Vector3.Distance(t.GetComponent<Renderer>() ? t.GetComponent<Renderer>().bounds.center : t.position, new Vector3(-6.03f, 0.5f, 32.43f)) < 0.6f)
                // humedades pintadas en el paño de pared que ahora es cristal o puerta
                || ((t.name.StartsWith("n8_") || t.name.StartsWith("mancha")) && t.GetComponent<Renderer>() != null && t.GetComponent<Renderer>().bounds.center.z > 33.1f && t.GetComponent<Renderer>().bounds.center.z < 33.4f && CaeEnHueco(t.GetComponent<Renderer>().bounds));
            if (cab) { t.gameObject.SetActive(false); n++; }
        }
        // La gotera de la cabina pasa a la sala nueva, con su gota y su charco.
        var g = all.FirstOrDefault(t => t.name == "N8_Gotera_6"); if (g != null) g.position = new Vector3(1.75f, AC - 0.05f, 37.6f);
        foreach (var (nom, y) in new[] { ("n8_gota6", AC - 0.03f), ("n8_charco6", AF + 0.006f) })
        { var t = all.FirstOrDefault(q => q.name == nom); if (t == null) continue; var r = t.GetComponent<Renderer>(); var c = r != null ? r.bounds.center : t.position; t.position += new Vector3(1.75f, y, 37.6f) - c; }
        Debug.Log($"[DF] Control A: cabina quitada, {n} piezas");
    }
    static bool CaeEnHueco(Bounds b) => (b.max.x > GX0 - 0.05f && b.min.x < GX1 + 0.05f && b.max.y > GY0 - 0.1f && b.min.y < GY1 + 0.1f) || (b.max.x > PX0 - 0.05f && b.min.x < PX1 + 0.05f && b.min.y < PY1 + 0.1f);

    /// <summary>Quita el paño del fondo y pone otro con los huecos del cristal y de la puerta; los paneles acolchados que caen en un hueco se recortan.</summary>
    static void Pared(Transform[] all)
    {
        var wall = all.FirstOrDefault(t => t.name == "wall_s" && t.GetComponent<Renderer>() != null && t.GetComponent<Renderer>().bounds.center.z > 33f);
        foreach (var t in all) if (t == wall || ((t.name == "st2_wains2" || t.name == "st2_wains_rail2") && t.GetComponent<Renderer>().bounds.center.z > 33f)) t.gameObject.SetActive(false);
        Material ac = M("sl_acustico"), mad = M("pe_madera"), osc = M("sl_metal_oscuro"), marco = M("door_casing");
        void P(float x0, float x1, float y0, float y1) => S("Pared", ac, x0, x1, y0, y1, 33.27f, AZ0);
        P(-7.04f, PX0, 0f, 4.6f); P(PX0, PX1, PY1, 4.6f); P(PX0, PX1, 0f, AF); P(PX1, GX0, 0f, 4.6f); P(GX0, GX1, 0f, GY0); P(GX0, GX1, GY1, 4.6f); P(GX1, 7.16f, 0f, 4.6f);
        foreach (var (a, b) in new[] { (-6.94f, PX0 - 0.1f), (PX1 + 0.1f, 7.06f) }) { S("Zocalo", mad, a, b, 0f, 1.2f, 33.245f, 33.272f, false); S("Zocalo", mad, a, b, 1.185f, 1.255f, 33.235f, 33.272f, false); }
        // Marco del cristal: grueso, de metal, con dos montantes y repisa por los dos lados.
        S("Marco", osc, GX0 - 0.07f, GX1 + 0.07f, GY0 - 0.045f, GY0 + 0.03f, 33.2f, 33.44f, false); S("Marco", osc, GX0 - 0.07f, GX1 + 0.07f, GY1 - 0.03f, GY1 + 0.07f, 33.23f, 33.41f, false);
        foreach (float x in new[] { GX0 - 0.07f, GX1 - 0.03f }) S("Marco", osc, x, x + 0.1f, GY0, GY1, 33.23f, 33.41f, false);
        foreach (float x in new[] { GX0 + 2.34f, GX1 - 2.39f }) S("Marco", osc, x, x + 0.045f, GY0, GY1, 33.28f, 33.36f, false);
        var cr = S("CA_cristal", Vidrio(), GX0, GX1, GY0, GY1, 33.315f, 33.325f); cr.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        // Puerta: marco, umbral, dos escalones por fuera y la hoja (cerrada), que gira por el lado de la pared.
        foreach (float z in new[] { 33.235f, 33.37f }) { S("Marco", marco, PX0 - 0.09f, PX0, 0f, PY1 + 0.09f, z, z + 0.035f, false); S("Marco", marco, PX1, PX1 + 0.09f, 0f, PY1 + 0.09f, z, z + 0.035f, false); S("Marco", marco, PX0 - 0.09f, PX1 + 0.09f, PY1, PY1 + 0.09f, z, z + 0.035f, false); }
        S("Escalon", mad, PX0 - 0.12f, PX1 + 0.12f, 0f, 0.17f, 32.86f, 33.27f); S("Canto", M("of_laton"), PX0 - 0.12f, PX1 + 0.12f, 0.155f, 0.175f, 32.85f, 32.88f, false); S("Canto", M("of_laton"), PX0, PX1, AF - 0.015f, AF + 0.005f, 33.262f, 33.285f, false);
        var hoja = new GameObject("CA_puerta").transform; hoja.SetParent(root, false); hoja.position = new Vector3(PX0 + 0.01f, AF, 33.32f);
        void H(string n, Material m, float x0, float x1, float y0, float y1, float g, bool col = false) { var t = S(n, m, PX0 + 0.01f + x0, PX0 + 0.01f + x1, AF + y0, AF + y1, 33.32f - g, 33.32f + g, col); t.SetParent(hoja, true); }
        float w = PX1 - PX0 - 0.02f, alto = PY1 - AF - 0.01f;
        H("Hoja", mad, 0f, 0.33f, 0.01f, alto, 0.022f, true); H("Hoja", mad, w - 0.33f, w, 0.01f, alto, 0.022f, true); H("Hoja", mad, 0.33f, w - 0.33f, 0.01f, 1.3f, 0.022f, true); H("Hoja", mad, 0.33f, w - 0.33f, 1.85f, alto, 0.022f, true);
        H("Hoja_cristal", Vidrio(), 0.33f, w - 0.33f, 1.3f, 1.85f, 0.004f, true);
        foreach (var (a, b, c, d) in new[] { (0.31f, w - 0.31f, 1.28f, 1.31f), (0.31f, w - 0.31f, 1.84f, 1.87f), (0.31f, 0.34f, 1.28f, 1.87f), (w - 0.34f, w - 0.31f, 1.28f, 1.87f) }) H("Hoja_marco", osc, a, b, c, d, 0.03f);
        H("Hoja_chapa", M("of_acero"), 0.05f, w - 0.05f, 0.04f, 0.3f, 0.025f); H("Hoja_chapa", M("of_acero"), w - 0.12f, w - 0.05f, 0.92f, 1.14f, 0.027f);
        foreach (float s in new[] { -1f, 1f }) { var m = Cilindro("Hoja_pomo", M("of_laton"), new Vector3(PX0 + 0.01f + w - 0.085f, AF + 1.03f, 33.32f + s * 0.055f), Quaternion.Euler(90f, 0f, 0f), 0.026f, 0.05f); m.SetParent(hoja, true); }
        Rotulo("control", new Vector3(-5.6f, PY1 + 0.21f, 33.262f), Quaternion.identity, new Vector2(0.62f, 0.116f));
        Panelado(all);
    }

    static void Panelado(Transform[] all)
    {
        var t = all.FirstOrDefault(q => q.name == "st2_acoustic_panels"); if (t == null) { Debug.LogError("[DF] Control A: no están los paneles"); return; }
        const string ruta = "Assets/Station/ControlA_paneles.asset";
        var mf = t.GetComponent<MeshFilter>(); if (AssetDatabase.GetAssetPath(mf.sharedMesh) == ruta) return;
        var src = mf.sharedMesh; var me = Object.Instantiate(src); me.name = "ControlA_paneles"; var v = src.vertices; int[] padre = Enumerable.Range(0, v.Length).ToArray();
        int Raiz(int i) { while (padre[i] != i) i = padre[i] = padre[padre[i]]; return i; }
        var por = new Dictionary<Vector3Int, int>();
        for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(t.TransformPoint(v[i]) * 1000f); if (por.TryGetValue(k, out int j)) padre[Raiz(i)] = Raiz(j); else por[k] = i; }
        for (int s = 0; s < src.subMeshCount; s++) { var tr = src.GetTriangles(s); for (int i = 0; i < tr.Length; i += 3) { padre[Raiz(tr[i])] = Raiz(tr[i + 1]); padre[Raiz(tr[i + 1])] = Raiz(tr[i + 2]); } }
        var cajas = new Dictionary<int, Bounds>();
        for (int i = 0; i < v.Length; i++) { int r = Raiz(i); var p = t.TransformPoint(v[i]); if (cajas.TryGetValue(r, out var b)) { b.Encapsulate(p); cajas[r] = b; } else cajas[r] = new Bounds(p, Vector3.zero); }
        int fuera = 0; foreach (var c in cajas.Values) if (c.min.z > 33f && CaeEnHueco(c)) fuera++;
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var tr = src.GetTriangles(s); var q = new List<int>();
            for (int i = 0; i < tr.Length; i += 3) { var c = cajas[Raiz(tr[i])]; if (!(c.min.z > 33f && CaeEnHueco(c))) { q.Add(tr[i]); q.Add(tr[i + 1]); q.Add(tr[i + 2]); } }
            me.SetTriangles(q, s);
        }
        AssetDatabase.DeleteAsset(ruta); AssetDatabase.CreateAsset(me, ruta); mf.sharedMesh = me; var mc = t.GetComponent<MeshCollider>(); if (mc != null) mc.sharedMesh = me;
        Debug.Log($"[DF] Control A: {fuera} de {cajas.Count} paneles quitados");
    }

    // ------------------------------------------------------------------ La sala
    static void Caparazon()
    {
        Material bei = M("of_pared_beige"), mad = M("of_madera_moldura"), mol = M("of_madera_moldura"), placa = M("of_placa_techo"), perf = M("of_perfil_techo"), vac = M("of_vacio"), esp = M("gr_espuma");
        S("Suelo", M("sl_moqueta_gris"), AX0 - 0.1f, AX1 + 0.1f, 0f, AF, 33.27f, AZ1 + 0.1f);
        S("ParedO", bei, AX0 - 0.1f, AX0, AF, AC + 1.3f, AZ0, AZ1); S("ParedE", bei, AX1, AX1 + 0.1f, AF, AC + 1.3f, AZ0, AZ1); S("ParedS", bei, AX0 - 0.1f, AX1 + 0.1f, AF, AC + 1.3f, AZ1, AZ1 + 0.1f);
        // Tablones de madera hasta la cintura y espuma por encima del cristal.
        for (float z = AZ0 + 0.02f; z < AZ1 - 0.1f; z += 0.3f) { S("Tabla", mad, AX0, AX0 + 0.018f, AF, AF + 1.1f, z, Mathf.Min(z + 0.292f, AZ1), false); S("Tabla", mad, AX1 - 0.018f, AX1, AF, AF + 1.1f, z, Mathf.Min(z + 0.292f, AZ1), false); }
        for (float x = AX0; x < AX1 - 0.05f; x += 0.3f) S("Tabla", mad, x, Mathf.Min(x + 0.292f, AX1), AF, AF + 1.1f, AZ1 - 0.018f, AZ1, false);
        S("Junquillo", mol, AX0, AX0 + 0.03f, AF + 1.1f, AF + 1.15f, AZ0, AZ1, false); S("Junquillo", mol, AX1 - 0.03f, AX1, AF + 1.1f, AF + 1.15f, AZ0, AZ1, false); S("Junquillo", mol, AX0, AX1, AF + 1.1f, AF + 1.15f, AZ1 - 0.03f, AZ1, false);
        for (float x = GX0; x < GX1 - 0.3f; x += 0.6f) S("Espuma", esp, x + 0.01f, x + 0.59f, GY1 + 0.09f, AC - 0.02f, AZ0, AZ0 + 0.05f, false);
        // Techo de placas de 60×60 con su perfil; falta la de Kila y hay varias descolgadas. Encima, hueco cerrado y negro.
        float hx0 = HuecoKila.x - 0.6f, hx1 = HuecoKila.x + 0.6f, hz0 = HuecoKila.z - 0.6f, hz1 = HuecoKila.z + 0.6f;
        S("Techo", placa, AX0, hx0, AC, AC + 0.02f, AZ0, AZ1); S("Techo", placa, hx1, AX1, AC, AC + 0.02f, AZ0, AZ1); S("Techo", placa, hx0, hx1, AC, AC + 0.02f, AZ0, hz0); S("Techo", placa, hx0, hx1, AC, AC + 0.02f, hz1, AZ1);
        for (float x = hx0 - 0.6f * Mathf.Floor((hx0 - AX0) / 0.6f); x < AX1; x += 0.6f) { if (x > hx0 + 0.1f && x < hx1 - 0.1f) { S("Perfil", perf, x - 0.012f, x + 0.012f, AC - 0.006f, AC + 0.004f, AZ0, hz0, false); S("Perfil", perf, x - 0.012f, x + 0.012f, AC - 0.006f, AC + 0.004f, hz1, AZ1, false); } else S("Perfil", perf, x - 0.012f, x + 0.012f, AC - 0.006f, AC + 0.004f, AZ0, AZ1, false); }
        for (float z = hz0 - 0.6f * Mathf.Floor((hz0 - AZ0) / 0.6f); z < AZ1; z += 0.6f) { if (z > hz0 + 0.1f && z < hz1 - 0.1f) { S("Perfil", perf, AX0, hx0, AC - 0.007f, AC + 0.003f, z - 0.012f, z + 0.012f, false); S("Perfil", perf, hx1, AX1, AC - 0.007f, AC + 0.003f, z - 0.012f, z + 0.012f, false); } else S("Perfil", perf, AX0, AX1, AC - 0.007f, AC + 0.003f, z - 0.012f, z + 0.012f, false); }
        float ty = AC + 1.3f; S("Falso", vac, AX0, AX1, ty, ty + 0.05f, AZ0, AZ1); foreach (var (a, b, c, d) in new[] { (hx0 - 1.2f, hx0 - 1.15f, hz0 - 1f, hz1 + 1f), (hx1 + 1.15f, hx1 + 1.2f, hz0 - 1f, hz1 + 1f), (hx0 - 1.2f, hx1 + 1.2f, hz0 - 1f, hz0 - 0.95f), (hx0 - 1.2f, hx1 + 1.2f, hz1 + 0.95f, hz1 + 1f) }) S("Falso", vac, a, b, AC + 0.02f, ty, c, d);
        foreach (float x in new[] { hx0 - 0.3f, hx1 + 0.25f }) Tubo("Tirante", M("of_hierro"), 0.006f, new Vector3(x, AC, hz0 - 0.2f), new Vector3(x, ty, hz0 - 0.2f));
        // Lo que hay encima del falso techo. Todo va de pared a pared del hueco, y el centro (0,46 m alrededor) queda libre para Kila.
        float vx0 = hx0 - 1.19f, vx1 = hx1 + 1.19f, vz0 = hz0 - 0.99f, vz1 = hz1 + 0.99f; Material oxi = M("sl_oxido"), ace = M("of_acero"), hie = M("of_hierro"), cab = M("of_cable"), gri = M("of_cable_gris"), mad2 = M("pe_madera"), lana = M("gr_espuma");
        foreach (float z in new[] { HuecoKila.z + 0.77f, HuecoKila.z - 0.77f }) { S("Viga", oxi, vx0, vx1, AC + 0.72f, AC + 0.735f, z - 0.06f, z + 0.06f, false); S("Viga", oxi, vx0, vx1, AC + 0.735f, AC + 0.885f, z - 0.006f, z + 0.006f, false); S("Viga", oxi, vx0, vx1, AC + 0.885f, AC + 0.9f, z - 0.06f, z + 0.06f, false); }
        for (float x = vx0 + 0.25f; x < vx1; x += 0.62f) if (Mathf.Abs(x - HuecoKila.x) > 0.5f) S("Vigueta", mad2, x - 0.03f, x + 0.03f, AC + 0.9f, AC + 1.02f, vz0, vz1, false);
        S("Forjado", M("ar_carton_oscuro"), vx0, vx1, AC + 1.28f, AC + 1.3f, vz0, vz1, false); for (float x = vx0 + 0.56f; x < vx1; x += 0.62f) S("Tabla", mad2, x - 0.28f, x + 0.28f, AC + 1.02f, AC + 1.045f, vz0, HuecoKila.z - 0.5f, false);
        Tubo("TuboAire", ace, 0.11f, new Vector3(vx0, AC + 0.48f, hz0 - 0.55f), new Vector3(vx1, AC + 0.5f, hz0 - 0.55f)); Tubo("TuboAgua", oxi, 0.028f, new Vector3(vx0, AC + 0.36f, hz1 + 0.42f), new Vector3(vx1, AC + 0.36f, hz1 + 0.42f)); Tubo("TuboAgua", oxi, 0.02f, new Vector3(hx0 - 0.35f, AC + 0.36f, vz0), new Vector3(hx0 - 0.35f, AC + 0.36f, vz1));
        foreach (float x in new[] { hx0 - 0.55f, hx1 + 0.55f }) { Tubo("Abrazadera", hie, 0.006f, new Vector3(x, AC + 0.72f, hz0 - 0.44f), new Vector3(x, AC + 0.5f, hz0 - 0.435f), new Vector3(x, AC + 0.37f, hz0 - 0.55f), new Vector3(x, AC + 0.5f, hz0 - 0.665f), new Vector3(x, AC + 0.72f, hz0 - 0.66f)); S("Abrazadera", hie, x - 0.02f, x + 0.02f, AC + 0.715f, AC + 0.9f, hz0 - 0.68f, hz0 - 0.42f, false); Tubo("Tirante", hie, 0.005f, new Vector3(x, AC + 0.36f, hz1 + 0.42f), new Vector3(x, AC + 1.28f, hz1 + 0.42f)); }
        // Lana de aislar, a rollos sobre las placas que quedan alrededor, y mazos de cable grapados a las dos vigas.
        foreach (var (x, z, an, la, g) in new[] { (hx0 - 0.5f, HuecoKila.z + 0.1f, 0.55f, 1.3f, 4f), (hx1 + 0.48f, HuecoKila.z - 0.25f, 0.5f, 1.1f, -6f), (HuecoKila.x + 0.15f, hz1 + 0.5f, 1.2f, 0.45f, 3f) }) for (int k = 0; k < 3; k++) Caja("Lana", lana, new Vector3(x + R(-0.02f, 0.02f), AC + 0.06f + k * 0.05f, z + R(-0.03f, 0.03f)), new Vector3(an * (1f - 0.08f * k), 0.07f, la * (1f - 0.06f * k)), Quaternion.Euler(R(-2f, 2f), g + R(-4f, 4f), R(-2f, 2f)), false);
        foreach (float s in new[] { 1f, -1f }) for (int k = 0; k < 4; k++) { float z = HuecoKila.z + s * (0.69f - 0.012f * (k % 2)), y = AC + 0.75f + 0.026f * k; Tubo("CableViga", k % 2 == 0 ? cab : gri, 0.007f, new Vector3(vx0, y, z), new Vector3(hx0 - 0.3f, y - 0.01f, z), new Vector3(HuecoKila.x, y - 0.028f, z + s * 0.01f), new Vector3(hx1 + 0.3f, y - 0.008f, z), new Vector3(vx1, y, z)); }
        foreach (float s in new[] { 1f, -1f }) foreach (float x in new[] { hx0 - 0.3f, hx1 + 0.3f }) S("Grapa", hie, x - 0.008f, x + 0.008f, AC + 0.72f, AC + 0.86f, HuecoKila.z + s * 0.68f - 0.012f, HuecoKila.z + s * 0.68f + 0.085f * Mathf.Max(0f, s) + 0.012f, false);
        // De dónde salen los dos cables que cuelgan: una caja de conexiones atornillada a cada viga.
        foreach (var (x, s) in new[] { (-0.5f, 1f), (0.5f, -1f) }) { var c = HuecoKila + new Vector3(x, 0.76f, s * 0.70f); Caja("CajaConexion", M("of_plastico_beige"), c, new Vector3(0.15f, 0.15f, 0.09f), Quaternion.identity, false); Caja("CajaTapa", hie, c - new Vector3(0f, 0f, s * 0.047f), new Vector3(0.135f, 0.135f, 0.006f), Quaternion.identity, false); Cilindro("Prensa", M("of_plastico_negro"), HuecoKila + new Vector3(x, 0.675f, s * 0.69f), Quaternion.identity, 0.016f, 0.05f); }
        // Bordes rotos, un trozo que cuelga y cables que asoman.
        // El agujero es a la medida de Kila (fran, 1-1-2027: «como si saliera del suelo pero del techo»): redondo y roto, con sitio fuera para las manos.
        AnilloRoto(placa); foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) { Vector3 a = HuecoKila + d * 0.52f, b = HuecoKila + d * 0.6f, l = new Vector3(Mathf.Abs(d.z), 0f, Mathf.Abs(d.x)) * 0.012f; S("Perfil", perf, Mathf.Min(a.x, b.x) - l.x, Mathf.Max(a.x, b.x) + l.x, AC - 0.006f, AC + 0.004f, Mathf.Min(a.z, b.z) - l.z, Mathf.Max(a.z, b.z) + l.z, false); }
        CableColgado(0, M("of_cable"), 0.008f, HuecoKila + new Vector3(-0.5f, 0.66f, 0.69f), new[] { new Vector3(0.01f, -0.06f, -0.01f), new Vector3(0.07f, -0.3f, -0.1f), new Vector3(0.11f, -0.62f, -0.225f), new Vector3(0.09f, -0.8f, -0.25f), new Vector3(0.05f, -0.96f, -0.22f), new Vector3(-0.01f, -1.02f, -0.19f) });
        CableColgado(1, M("of_cable_gris"), 0.006f, HuecoKila + new Vector3(0.5f, 0.66f, -0.69f), new[] { new Vector3(-0.01f, -0.06f, 0.01f), new Vector3(-0.05f, -0.28f, 0.12f), new Vector3(-0.11f, -0.62f, 0.23f), new Vector3(-0.08f, -0.78f, 0.24f), new Vector3(-0.1f, -0.9f, 0.2f) });
        // Pantallas de fluorescentes empotradas.
        foreach (var (x, z, ok) in new[] { (-4.3f, 35.2f, false), (1.1f, 35.2f, true), (-4.3f, 38.1f, true), (1.1f, 38.1f, false) }) { S("Pantalla", M("sl_metal_oscuro"), x - 0.6f, x + 0.6f, AC - 0.05f, AC, z - 0.16f, z + 0.16f, false); for (int i = -1; i <= 1; i += 2) { var c = Cilindro(ok ? "CA_tubo" : "TuboFundido", M(ok ? "r_tube_on" : "of_tubo_fundido"), new Vector3(x, AC - 0.065f, z + i * 0.07f), Quaternion.Euler(0f, 0f, 90f), 0.016f, 1.12f); c.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; } }
    }

    /// <summary>Lo que queda de las cuatro placas del agujero de Kila: un anillo roto, del cuadrado de las placas a un círculo de 49 cm, con dos mellas para los cables.</summary>
    static void AnilloRoto(Material m)
    {
        const int N = 120; var v = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); var ri = new float[N]; for (int i = 0; i < N; i++) { float g = i * 360f / N, me = Mathf.Min(Mathf.Abs(Mathf.DeltaAngle(g, 130f)), Mathf.Abs(Mathf.DeltaAngle(g, 310f))); ri[i] = 0.495f + R(0f, 0.012f) + (R(0f, 1f) < 0.3f ? R(0.01f, 0.045f) : 0f) + 0.16f * Mathf.Clamp01((9f - me) / 4f); }
        Vector3 P(int i, bool fuera, float y) { i = (i + N) % N; float a = i * Mathf.PI * 2f / N, c = Mathf.Cos(a), s = Mathf.Sin(a), q = fuera ? 0.602f / Mathf.Max(Mathf.Abs(c), Mathf.Abs(s)) : ri[i]; return HuecoKila + new Vector3(c * q, y, s * q); }
        void Q(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool canto) { int k = v.Count; foreach (var p in new[] { a, b, c, d }) { v.Add(p); uv.Add(canto ? new Vector2(p.x + p.z, p.y) : new Vector2(p.x, p.z)); } tr.AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 }); }
        for (int i = 0; i < N; i++) { Q(P(i, false, 0f), P(i, true, 0f), P(i + 1, true, 0f), P(i + 1, false, 0f), false); Q(P(i, false, 0.02f), P(i + 1, false, 0.02f), P(i + 1, true, 0.02f), P(i, true, 0.02f), false); Q(P(i, false, 0f), P(i + 1, false, 0f), P(i + 1, false, 0.02f), P(i, false, 0.02f), true); }
        var me2 = new Mesh { name = "AnilloRoto" }; me2.SetVertices(v); me2.SetUVs(0, uv); me2.SetTriangles(tr, 0); me2.RecalculateNormals(); me2.RecalculateTangents(); me2.RecalculateBounds(); Objeto("AnilloRoto", m, me2, true);
    }

    /// <summary>Un cable que cuelga de verdad: nace dentro del prensaestopas de su caja, cae con su peso y acaba con el cobre al aire. Gira en su arranque.</summary>
    static void CableColgado(int id, Material m, float r, Vector3 nace, Vector3[] cae)
    {
        int antes = root.childCount; var p = new List<Vector3> { nace + Vector3.up * 0.06f }; foreach (var c in cae) p.Add(nace + c); Tubo("Cable", m, r, p.ToArray());
        Vector3 fin = p[p.Count - 1], dir = (fin - p[p.Count - 2]).normalized; for (int i = 0; i < 5; i++) { Vector3 ab = Quaternion.Euler(R(-22f, 22f), R(0f, 360f), R(-22f, 22f)) * dir; Tubo("Cobre", M("ar_bobina_metal", "of_acero"), 0.0016f, fin - dir * 0.006f, fin + ab * 0.02f, fin + ab * R(0.032f, 0.05f) + Vector3.down * 0.006f); }
        var g = new GameObject("CA_cable_" + id).transform; g.SetParent(root, false); g.position = nace; for (int i = root.childCount - 2; i >= antes; i--) root.GetChild(i).SetParent(g, true);
    }

    // ------------------------------------------------------------------ Mesa de mezclas: ambiente (fran: «añade más cosas, que no sea solo eso»)
    static void Mezclas(Transform[] all)
    {
        Material osc = M("sl_metal_oscuro"), bei = M("of_plastico_beige"), neg = M("of_plastico_negro"), ac = M("of_acero"), cro = M("of_cromo"), mad = M("pe_madera"), rojo = M("of_boton_rojo"), verde = M("of_boton_verde"), vu = M("decal_vumetro"), gris = M("of_cable_gris"), cab = M("of_cable");
        Material[] col = { rojo, M("ar_libro1"), verde, M("r_ink_yellow"), bei, M("r_blue_glass") };
        const float x0 = -4.2f, x1 = -0.16f, zf = 34.4f, zb = 33.46f; var q = Quaternion.Euler(14f, 0f, 0f); var cen = new Vector3(0f, AF + 0.915f, (zb + zf) / 2 - 0.02f); Vector3 T(float x, float h, float d) => cen + q * new Vector3(x, h + 0.04f, d); var plano = q * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f);
        S("MezBase", osc, x0, x1, AF, AF + 0.78f, zb, zf - 0.06f); S("MezCanto", mad, x0 - 0.02f, x1 + 0.02f, AF + 0.76f, AF + 0.81f, zf - 0.08f, zf + 0.02f, false); S("MezFrente", osc, x0, x1, AF + 0.7f, AF + 0.86f, zf - 0.1f, zf - 0.05f, false);
        Vector3 medio = cen + Vector3.right * (x0 + x1) / 2f; Caja("MezCuna", osc, medio - q * new Vector3(0f, 0.14f, 0f), new Vector3(x1 - x0 - 0.02f, 0.2f, 0.78f), q, false); Caja("MezTablero", osc, medio, new Vector3(x1 - x0, 0.08f, 0.9f), q, true);
        foreach (float x in new[] { x0 + 0.012f, x1 - 0.012f }) Caja("MezLateral", mad, cen + q * new Vector3(x, 0.01f, 0f), new Vector3(0.03f, 0.14f, 0.92f), q, false);
        void Placa(float a, float b, Material m) => Caja("MezPlaca", m, T((a + b) / 2, 0.004f, 0f), new Vector3(Mathf.Abs(b - a) - 0.012f, 0.01f, 0.86f), q, false);
        void Pote(float x, float d, float r, Material m) { Cilindro("MezPote", neg, T(x, 0.016f, d), q, r, 0.016f); Cilindro("MezPoteTapa", m, T(x, 0.03f, d), q, r * 0.72f, 0.014f); var g = q * Quaternion.Euler(0f, R(-130f, 130f), 0f); Caja("MezPoteRaya", bei, T(x, 0.038f, d) + g * new Vector3(0f, 0f, r * 0.36f), new Vector3(0.003f, 0.003f, r * 0.65f), g, false); }
        void Desliza(float x, float d, float largo, float ancho, Material m, bool roto) { Caja("MezRanura", neg, T(x, 0.0095f, d), new Vector3(0.007f, 0.004f, largo), q, false); for (int k = 0; k <= 6; k++) Caja("MezRaya", neg, T(x + ancho * 0.8f, 0.0095f, d - largo / 2 + k * largo / 6), new Vector3(k % 3 == 0 ? 0.018f : 0.01f, 0.002f, 0.002f), q, false); float p = d + R(-0.42f, 0.42f) * largo; Caja("MezVastago", cro, T(x, 0.018f, p), new Vector3(0.004f, 0.022f, 0.01f), q, false); if (roto) return; Caja("MezCapuchon", m, T(x, 0.03f, p), new Vector3(ancho, 0.018f, ancho * 1.7f), q, false); Caja("MezCapuchonRaya", m == bei ? neg : bei, T(x, 0.0395f, p), new Vector3(ancho, 0.002f, 0.003f), q, false); }
        int luz = 0; void Boton(float x, float d, Material m, bool enc) { Caja("MezBotonAro", neg, T(x, 0.011f, d), new Vector3(0.034f, 0.01f, 0.034f), q, false); var t = Caja(enc ? "CA_mz_luz" + luz++ : "MezBoton", m, T(x, 0.02f, d), new Vector3(0.026f, 0.014f, 0.026f), q, false); if (enc) t.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off; }
        Material amb = M("r_amber"), lg = M("r_led_g"), lr = M("r_led_r");

        // 1) Ocho canales, con su tira de cinta y los nombres a mano. El 6 está sin capuchón.
        Placa(-0.2f, -1.48f, ac); for (int i = 0; i < 8; i++)
        {
            float x = -0.28f - i * 0.16f; for (int k = 0; k < 5; k++) Pote(x, -0.385f + k * 0.072f, k == 0 ? 0.022f : 0.017f, col[k]);
            for (int k = 0; k < 2; k++) Boton(x - 0.022f + k * 0.044f, 0.0f, k == 0 ? (i % 3 == 0 ? amb : bei) : (i == 4 ? lr : rojo), k == 0 && i % 3 == 0 || k == 1 && i == 4); Desliza(x, 0.17f, 0.24f, 0.026f, i == 0 ? rojo : i == 3 ? M("ar_libro1") : neg, i == 5); if (i > 0) Caja("MezSepara", neg, T(x + 0.08f, 0.0095f, 0f), new Vector3(0.002f, 0.002f, 0.82f), q, false);
        }
        Rotulo("tira0", T(-0.84f, 0.0105f, 0.355f), plano, new Vector2(1.26f, 0.062f));
        // 2) Interfono: altavoz, micrófono de cuello y conmutadores.
        Placa(-1.5f, -2.1f, bei); Caja("MezAltavoz", neg, T(-1.8f, 0.012f, -0.24f), new Vector3(0.3f, 0.012f, 0.3f), q, false); for (int k = 0; k < 11; k++) Caja("MezRejilla", ac, T(-1.8f, 0.02f, -0.37f + k * 0.026f), new Vector3(0.27f, 0.006f, 0.009f), q, false);
        for (int k = 0; k < 6; k++) { float x = -1.59f - k * 0.084f; Cilindro("MezConmAro", cro, T(x, 0.012f, 0.02f), q, 0.013f, 0.008f); var g = q * Quaternion.Euler(k % 2 == 0 ? 22f : -22f, 0f, 0f); Cilindro("MezConmutador", cro, T(x, 0.014f, 0.02f) + g * Vector3.up * 0.016f, g, 0.0045f, 0.034f); Cilindro("CA_mz_piloto" + k, k == 1 ? lr : lg, T(x, 0.013f, -0.045f), q, 0.007f, 0.01f); }
        Cilindro("MezHablarAro", cro, T(-1.66f, 0.014f, 0.17f), q, 0.045f, 0.014f); Cilindro("MezHablar", rojo, T(-1.66f, 0.026f, 0.17f), q, 0.036f, 0.022f); Rotulo("tira3", T(-1.8f, 0.0105f, 0.29f), plano, new Vector2(0.34f, 0.062f)); Cilindro("MezCuelloPie", neg, T(-1.98f, 0.02f, 0.16f), q, 0.03f, 0.03f);
        Vector3 cp = T(-1.98f, 0.03f, 0.16f); Tubo("MezCuello", cro, 0.0055f, cp, cp + new Vector3(0f, 0.1f, 0.0f), cp + new Vector3(0.02f, 0.2f, 0.03f), cp + new Vector3(0.05f, 0.26f, 0.1f)); Cilindro("MezCapsula", neg, cp + new Vector3(0.056f, 0.268f, 0.118f), Quaternion.Euler(66f, 20f, 0f), 0.016f, 0.05f);
        // 3) Maestro: tres deslizadores grandes, dos mandos gordos y la botonera encendida a medias.
        Placa(-2.12f, -2.88f, neg); for (int i = 0; i < 3; i++) Desliza(-2.25f - i * 0.2f, 0.12f, 0.34f, 0.046f, i == 0 ? rojo : bei, false); Rotulo("tira1", T(-2.45f, 0.0105f, 0.36f), plano, new Vector2(0.6f, 0.062f));
        for (int i = 0; i < 2; i++) { Cilindro("MezMandoAro", ac, T(-2.26f - i * 0.17f, 0.012f, -0.28f), q, 0.068f, 0.006f); Pote(-2.26f - i * 0.17f, -0.28f, 0.052f, i == 0 ? ac : rojo); } int nb = 0; for (int a = 0; a < 4; a++) for (int b = 0; b < 5; b++) { bool e = nb++ % 4 == 1; Boton(-2.62f - b * 0.05f, -0.37f + a * 0.05f, e ? (a % 2 == 0 ? amb : lg) : (b == 4 ? rojo : bei), e); }
        // 4) Panel de conexiones con latiguillos.
        Placa(-2.9f, -3.5f, ac); for (int a = 0; a < 6; a++) for (int b = 0; b < 11; b++) { Cilindro("MezClavija", cro, T(-2.955f - b * 0.049f, 0.011f, -0.36f + a * 0.066f), q, 0.0135f, 0.005f); Cilindro("MezClavija", neg, T(-2.955f - b * 0.049f, 0.0135f, -0.36f + a * 0.066f), q, 0.007f, 0.003f); }
        foreach (var (a, b, c, d, m) in new[] { (0, 1, 3, 4, 0), (2, 0, 4, 2, 1), (4, 1, 5, 6, 2), (1, 7, 4, 9, 3), (3, 5, 0, 8, 0), (5, 9, 2, 10, 5) })
        {
            Vector3 u = T(-2.955f - b * 0.049f, 0.014f, -0.36f + a * 0.066f), v = T(-2.955f - d * 0.049f, 0.014f, -0.36f + c * 0.066f), n = q * Vector3.up; foreach (var w in new[] { u, v }) Cilindro("MezJack", cro, w + n * 0.018f, q, 0.007f, 0.034f);
            Tubo("MezLatiguillo", col[m], 0.0045f, u + n * 0.035f, u + n * 0.075f + (v - u) * 0.12f, (u + v) / 2f + n * R(0.05f, 0.08f) + q * new Vector3(0f, 0f, R(0.02f, 0.06f)), v + n * 0.075f + (u - v) * 0.12f, v + n * 0.035f);
        }
        Rotulo("tira4", T(-3.2f, 0.0105f, 0.09f), plano, new Vector2(0.5f, 0.062f)); for (int i = 0; i < 6; i++) Pote(-2.98f - i * 0.088f, 0.2f, 0.02f, col[(i * 2 + 1) % 6]); for (int i = 0; i < 6; i++) Boton(-2.98f - i * 0.088f, 0.3f, i == 2 ? lg : bei, i == 2);
        // 5) Cintas y plato: cuatro deslizadores cortos, mandos grandes y un hueco sin tapa.
        Placa(-3.52f, -4.16f, bei); for (int i = 0; i < 4; i++) { float x = -3.61f - i * 0.15f; Desliza(x, 0.2f, 0.18f, 0.03f, i == 3 ? rojo : neg, false); Pote(x, -0.02f, 0.026f, col[(i + 3) % 6]); Pote(x, 0.06f, 0.015f, neg); Cilindro("CA_mz_piloto" + (6 + i), i == 3 ? lr : lg, T(x, 0.013f, -0.09f), q, 0.007f, 0.01f); } Rotulo("tira2", T(-3.84f, 0.0105f, 0.355f), plano, new Vector2(0.6f, 0.062f));
        Caja("MezHueco", M("of_vacio"), T(-3.96f, 0.0095f, -0.26f), new Vector3(0.24f, 0.003f, 0.2f), q, false); for (int i = 0; i < 5; i++) { Vector3 a = T(-3.88f - i * 0.04f, 0.008f, -0.2f); Tubo("MezCableRoto", col[i], 0.003f, a, a + new Vector3(R(-0.02f, 0.02f), 0.04f, 0.01f), a + new Vector3(R(-0.05f, 0.05f), 0.05f + R(0f, 0.03f), 0.05f)); } Caja("MezTapaSuelta", ac, T(-3.68f, 0.016f, -0.27f), new Vector3(0.24f, 0.006f, 0.2f), q * Quaternion.Euler(0f, 19f, 2f), false);
        // Puente de vúmetros, con la cara hacia quien se sienta.
        S("MezPuente", osc, x0, x1, AF + 1.0f, AF + 1.27f, zb - 0.02f, zb + 0.1f, false); Caja("MezPuenteCara", neg, new Vector3((x0 + x1) / 2, AF + 1.17f, zb + 0.125f), new Vector3(x1 - x0, 0.2f, 0.02f), Quaternion.Euler(-14f, 0f, 0f), false); S("MezPuenteTapa", mad, x0 - 0.02f, x1 + 0.02f, AF + 1.265f, AF + 1.285f, zb - 0.03f, zb + 0.13f, false);
        var cara = Quaternion.Euler(-14f, 0f, 0f); for (int i = 0; i < 12; i++)
        {
            Vector3 C(float dx, float dy, float dz) => new Vector3(-0.42f - i * 0.32f, AF + 1.17f, zb + 0.125f) + cara * new Vector3(dx, dy, 0.011f + dz); if (i == 6) { for (int k = 0; k < 4; k++) Cilindro("CA_mz_piloto" + (10 + k), k == 3 ? lr : amb, C(0.09f - k * 0.06f, 0.02f, 0.004f), cara * Quaternion.Euler(90f, 0f, 0f), 0.012f, 0.014f); continue; }
            Caja("MezVuMarco", ac, C(0f, 0f, 0.002f), new Vector3(0.2f, 0.13f, 0.006f), cara, false); Cuadro("CA_mz_vu" + i, vu, C(0f, 0f, 0.0065f), cara * Quaternion.Euler(0f, 180f, 0f), new Vector2(0.18f, 0.11f)); if (i == 9) { Caja("MezVuRoto", M("of_vacio"), C(0.03f, 0.01f, 0.008f), new Vector3(0.05f, 0.06f, 0.001f), cara * Quaternion.Euler(0f, 0f, 30f), false); continue; }
            var pv = new GameObject("CA_mz_aguja" + i).transform; pv.SetParent(root, false); pv.SetPositionAndRotation(C(0f, -0.045f, 0.009f), cara); Caja("Aguja", neg, C(0f, -0.007f, 0.009f), new Vector3(0.0022f, 0.076f, 0.0012f), cara, false).SetParent(pv, true);
        }
        // Encima: auriculares, taza, cenicero, escaleta, bolígrafo y cronómetro.
        Vector3 au = T(-0.62f, 0.02f, -0.3f) + Vector3.up * 0.02f; for (int k = -1; k <= 1; k += 2) { var gq = q * Quaternion.Euler(0f, 30f, 0f); Cilindro("AurAlmohada", neg, au + gq * new Vector3(k * 0.08f, 0.012f, 0f), gq * Quaternion.Euler(0f, 0f, k * 12f), 0.044f, 0.028f); Cilindro("AurCasco", ac, au + gq * new Vector3(k * 0.08f, 0.032f, 0f), gq * Quaternion.Euler(0f, 0f, k * 12f), 0.036f, 0.018f); }
        { var gq = q * Quaternion.Euler(0f, 30f, 0f); var arco = new List<Vector3>(); for (int k = 0; k <= 10; k++) { float a = Mathf.PI * k / 10f; arco.Add(au + gq * new Vector3(Mathf.Cos(a) * 0.085f, 0.034f, -Mathf.Sin(a) * 0.15f)); } Tubo("AurArco", neg, 0.007f, arco.ToArray()); Tubo("AurCable", cab, 0.003f, au + gq * new Vector3(0.08f, 0.02f, 0.04f), T(-0.45f, 0.012f, -0.1f), T(-0.6f, 0.012f, 0.06f), T(-0.36f, 0.012f, 0.3f), T(-0.3f, 0.0f, 0.45f), new Vector3(-0.3f, AF + 0.55f, zf + 0.0f), new Vector3(-0.32f, AF + 0.45f, zf - 0.08f)); }
        var esc = q * Quaternion.Euler(0f, -9f, 0f); Caja("EscTabla", mad, T(-2.62f, 0.05f, 0.18f), new Vector3(0.24f, 0.006f, 0.33f), esc, false); Cuadro("Papel", M("decal_guion_214"), T(-2.62f, 0.0545f, 0.18f), esc * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f), new Vector2(0.21f, 0.297f)); Caja("EscPinza", cro, T(-2.62f, 0.058f, 0.18f) + esc * new Vector3(0f, 0f, -0.15f), new Vector3(0.09f, 0.01f, 0.025f), esc, false);
        Cilindro("Boli", M("ar_libro1"), T(-2.56f, 0.06f, 0.2f), esc * Quaternion.Euler(0f, 38f, 0f) * Quaternion.Euler(90f, 0f, 0f), 0.0045f, 0.14f); Cilindro("CronoCaja", cro, T(-2.36f, 0.022f, 0.33f), q, 0.032f, 0.016f); Cilindro("CronoEsfera", M("ar_papel"), T(-2.36f, 0.0305f, 0.33f), q, 0.027f, 0.002f); Caja("CronoAguja", neg, T(-2.36f, 0.032f, 0.322f), new Vector3(0.0015f, 0.001f, 0.022f), q * Quaternion.Euler(0f, 0f, 0f), false); Cilindro("CronoBoton", cro, T(-2.36f, 0.022f, 0.292f), q * Quaternion.Euler(90f, 0f, 0f), 0.006f, 0.014f);
        float yt = AF + 1.285f; var ce = new Vector3(-3.72f, yt, zb + 0.05f); Cilindro("Cenicero", M("of_cenicero_glass"), ce + Vector3.up * 0.012f, Quaternion.identity, 0.055f, 0.024f); Cilindro("Ceniza", M("of_ceniza"), ce + Vector3.up * 0.0245f, Quaternion.identity, 0.043f, 0.003f); for (int i = 0; i < 4; i++) Cilindro("Colilla", M("of_filtro"), ce + new Vector3(R(-0.025f, 0.025f), 0.03f, R(-0.025f, 0.025f)), Quaternion.Euler(80f, i * 80f, 0f), 0.004f, 0.03f);
        var ta = new Vector3(-3.35f, yt, zb + 0.05f); Cilindro("Taza", M("of_loza"), ta + Vector3.up * 0.045f, Quaternion.identity, 0.037f, 0.09f); Cilindro("TazaCafe", M("of_cafe"), ta + Vector3.up * 0.0895f, Quaternion.identity, 0.032f, 0.003f); Tubo("TazaAsa", M("of_loza"), 0.006f, ta + new Vector3(0.034f, 0.072f, 0f), ta + new Vector3(0.062f, 0.066f, 0f), ta + new Vector3(0.062f, 0.03f, 0f), ta + new Vector3(0.034f, 0.022f, 0f));
        // El flexo de siempre, sujeto al puente y bajo, sin ponerse delante del escenario.
        Vector3 fl = new Vector3(-2.9f, yt, zb + 0.06f); Cilindro("FlexoPie", neg, fl + Vector3.up * 0.012f, Quaternion.identity, 0.045f, 0.024f); Tubo("FlexoCuello", M("of_laton"), 0.008f, fl, fl + new Vector3(0f, 0.16f, 0f), fl + new Vector3(0f, 0.27f, 0.06f), fl + new Vector3(0f, 0.28f, 0.17f)); Cilindro("FlexoPantalla", verde, fl + new Vector3(0f, 0.262f, 0.21f), Quaternion.Euler(18f, 0f, 0f), 0.07f, 0.055f);
    }

    // ------------------------------------------------------------------ Mesa de regidor, bajo el cristal
    static void Mesa(Transform[] all)
    {
        Mezclas(all);
        Material osc = M("sl_metal_oscuro"), bei = M("of_plastico_beige"), neg = M("of_plastico_negro"), ac = M("of_acero"), rojo = M("of_boton_rojo"), vu = M("decal_vumetro");
        const float x0 = -0.12f, x1 = 2.86f, zf = 34.4f, zb = 33.46f;   // regidor: a la derecha de la mesa, centrado con el escenario
        S("RegidorBase", osc, x0, x1, AF, AF + 0.78f, zb, zf - 0.06f); S("RegidorCanto", M("pe_madera"), x0 - 0.02f, x1 + 0.02f, AF + 0.76f, AF + 0.81f, zf - 0.08f, zf + 0.02f, false);
        var q = Quaternion.Euler(14f, 0f, 0f); Vector3 cen = new Vector3((x0 + x1) / 2, AF + 0.915f,   // el tablero cae hacia la sala (fran: «está al revés»)
            (zb + zf) / 2 - 0.02f); Vector3 T(float x, float h, float d) => cen + q * new Vector3(x, h + 0.04f, d);   // d: hacia Mikel
        Caja("RegidorCuna", osc, cen - q * new Vector3(0f, 0.14f, 0f), new Vector3(x1 - x0 - 0.02f, 0.2f, 0.78f), q, false); Caja("RegidorTablero", bei, cen, new Vector3(x1 - x0, 0.08f, 0.9f), q, true); S("RegidorFrente", osc, x0, x1, AF + 0.7f, AF + 0.83f, zf - 0.1f, zf - 0.05f, false);
        var plano = q * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, 180f); string[] mandos = { "foco", "micro", "telon", "aplausos" };
        for (int i = 0; i < 4; i++)
        {
            float x = -1.12f + i * 0.745f; string n = mandos[i];
            Caja("RegidorMarco", osc, T(x, 0.002f, 0f), new Vector3(0.68f, 0.012f, 0.8f), q, false); Caja("RegidorPlaca", ac, T(x, 0.006f, 0f), new Vector3(0.65f, 0.012f, 0.77f), q, false);
            Rotulo(n, T(x, 0.0135f, 0.32f), plano, new Vector2(0.4f, 0.075f));
            var luz = Cilindro("CA_piloto_" + n, M("of_piloto_rojo"), T(x + 0.24f, 0.02f, -0.3f), q, 0.02f, 0.03f); Cilindro("PilotoAro", M("of_cromo"), T(x + 0.24f, 0.013f, -0.3f), q, 0.027f, 0.012f);
            Caja("VuCaja", neg, T(x - 0.08f, 0.02f, -0.27f), new Vector3(0.3f, 0.03f, 0.17f), q, false); Cuadro("Vu", vu, T(x - 0.08f, 0.0365f, -0.27f), plano, new Vector2(0.27f, 0.145f)); Caja("CA_aguja_" + n, neg, T(x - 0.08f, 0.04f, -0.25f), new Vector3(0.004f, 0.003f, 0.1f), q * Quaternion.Euler(0f, -28f, 0f), false);
            for (int k = 0; k < 4; k++) Cilindro("Tornillo", M("of_cromo"), T(x + (k % 2 == 0 ? -0.3f : 0.3f), 0.013f, k < 2 ? -0.36f : 0.365f), q, 0.008f, 0.006f);
            var pieza = new GameObject("CA_" + n).transform; pieza.SetParent(root, false); pieza.SetPositionAndRotation(T(x, 0.012f, 0.06f), q);
            Transform H(Transform t) { t.SetParent(pieza, true); return t; }
            switch (i)
            {
                case 0: H(Cilindro("Rueda", neg, T(x, 0.035f, 0.06f), q, 0.095f, 0.045f)); H(Cilindro("RuedaTapa", ac, T(x, 0.06f, 0.06f), q, 0.075f, 0.008f)); H(Caja("RuedaMarca", M("of_plastico_beige"), T(x, 0.066f, 0.0f), new Vector3(0.012f, 0.006f, 0.08f), q, false)); break;
                case 1: Caja("Ranura", neg, T(x, 0.013f, 0.06f), new Vector3(0.022f, 0.006f, 0.36f), q, false); for (int k = 0; k < 9; k++) Caja("Raya", neg, T(x + 0.075f, 0.0125f, -0.1f + k * 0.04f), new Vector3(k % 4 == 0 ? 0.05f : 0.028f, 0.003f, 0.004f), q, false); H(Caja("Corredera", neg, T(x, 0.035f, 0.06f), new Vector3(0.095f, 0.045f, 0.055f), q, false)); H(Caja("CorrederaRaya", bei, T(x, 0.059f, 0.06f), new Vector3(0.095f, 0.004f, 0.006f), q, false)); break;
                case 2: Caja("Ranura", neg, T(x, 0.013f, 0.06f), new Vector3(0.05f, 0.006f, 0.3f), q, false); H(Cilindro("PalancaEje", M("of_cromo"), T(x, 0.02f, 0.06f), q * Quaternion.Euler(0f, 0f, 90f), 0.03f, 0.09f)); H(Cilindro("PalancaVara", M("of_cromo"), T(x, 0.11f, 0.06f), q, 0.012f, 0.19f)); H(Cilindro("PalancaPuno", neg, T(x, 0.225f, 0.06f), q, 0.026f, 0.09f)); break;
                default: Cilindro("BotonAro", M("of_cromo"), T(x, 0.02f, 0.06f), q, 0.088f, 0.02f); H(Cilindro("Boton", rojo, T(x, 0.045f, 0.06f), q, 0.07f, 0.045f)); break;
            }
            var bc = pieza.gameObject.AddComponent<BoxCollider>(); bc.center = new Vector3(0f, 0.08f, 0f); bc.size = i == 2 ? new Vector3(0.2f, 0.3f, 0.36f) : new Vector3(0.28f, 0.16f, 0.4f);
        }
        // Papeles, taza, auriculares y una silla caída delante.
        Silla(all, new Vector3(-2.35f, AF, 35.25f), 205f); Silla(all, new Vector3(2.05f, AF, 35.2f), 158f);
        Copiar(all, new Vector3(-11.45f, 0.42f, 18.25f), new Vector3(9.6f, 2.7f, 15.13f), new Vector3(0.3f, 0.3f, 0.1f), n => n.StartsWith("wall_clock"));
    }

    // ------------------------------------------------------------------ Ordenador, en la pared de enfrente
    static void Ordenador(Transform[] all)
    {
        Material bei = M("of_plastico_beige"), neg = M("of_plastico_negro"), osc = M("sl_metal_oscuro"), tab = M("of_tablero"), met = M("of_metal_mesa", "of_acero"), cab = M("of_cable"), gris = M("of_cable_gris");
        const float cx = -1.3f, z = 39.12f; float my = AF + 0.74f;
        S("MesaPC", tab, cx - 1f, cx + 1f, my - 0.035f, my, z - 0.42f, z + 0.44f); foreach (float x in new[] { cx - 0.97f, cx + 0.93f }) S("PataPC", met, x, x + 0.04f, AF, my - 0.035f, z - 0.38f, z + 0.4f); S("FaldonPC", met, cx - 0.93f, cx + 0.93f, my - 0.5f, my - 0.06f, z + 0.36f, z + 0.38f, false);
        S("CajoneraCuerpo", osc, cx + 0.44f, cx + 0.91f, AF, my - 0.035f, z - 0.34f, z + 0.32f); for (int i = 0; i < 3; i++) { S("Cajonera", met, cx + 0.45f, cx + 0.9f, AF + 0.05f + i * 0.21f, AF + 0.25f + i * 0.21f, z - 0.36f, z + 0.3f); S("CajoneraTirador", M("of_cromo"), cx + 0.6f, cx + 0.75f, AF + 0.17f + i * 0.21f, AF + 0.185f + i * 0.21f, z - 0.385f, z - 0.36f, false); }
        // El ordenador entero (Arte/nuevo/scripts/ordenador_modelo.py): monitor de tubo, torre, teclado, ratón, altavoces, disquetes y cables.
        float f = z - 0.04f; var pc = (GameObject)Object.Instantiate(ModeloPc(), root); pc.name = "OrdenadorPC"; pc.transform.SetPositionAndRotation(new Vector3(cx, my, f), Quaternion.Euler(0f, 180f, 0f) * pc.transform.rotation);
        foreach (var r in pc.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = MatPc(r.name); if (r.name == "CA_pc_pantalla" || r.name.Contains("cable")) r.shadowCastingMode = ShadowCastingMode.Off; }
        foreach (var (o, t) in new[] { (new Vector3(0f, 0.27f, 0.13f), new Vector3(0.46f, 0.5f, 0.34f)), (new Vector3(0.375f, 0.215f, 0.25f), new Vector3(0.19f, 0.43f, 0.42f)) }) { var g = new GameObject("PcTope"); g.transform.SetParent(root, false); g.transform.position = new Vector3(cx, my, f) + o; g.AddComponent<BoxCollider>().size = t; }
        Rotulo("kilos", new Vector3(cx - 0.145f, my + 0.1145f, f - 0.0235f), Quaternion.identity, new Vector2(0.1f, 0.0188f));
        var bc = new GameObject("CA_ordenador"); bc.transform.SetParent(root, false); bc.transform.position = new Vector3(cx, my + 0.3f, z - 0.05f); bc.AddComponent<BoxCollider>().size = new Vector3(0.85f, 0.65f, 0.62f);
        // Batería con luz verde y papeles.
        S("Bateria", osc, cx - 0.92f, cx - 0.6f, AF, AF + 0.42f, z - 0.2f, z + 0.26f); S("BateriaFrente", M("of_acero"), cx - 0.9f, cx - 0.62f, AF + 0.24f, AF + 0.39f, z - 0.21f, z - 0.2f, false); Cilindro("BateriaLed", M("r_led_g"), new Vector3(cx - 0.66f, AF + 0.35f, z - 0.213f), Quaternion.Euler(90f, 0f, 0f), 0.007f, 0.01f); Tubo("BateriaCable", cab, 0.008f, new Vector3(cx - 0.76f, AF + 0.4f, z + 0.27f), new Vector3(cx - 0.66f, AF + 0.62f, z + 0.37f), new Vector3(cx - 0.4f, my + 0.02f, z + 0.41f), new Vector3(cx - 0.2f, my + 0.06f, z + 0.31f));
        foreach (var (n, x, dz, g) in new[] { ("decal_registro_papel", -0.62f, -0.2f, 12f), ("decal_parte_guardia", -0.8f, 0.04f, -24f) }) Cuadro("Papel", M(n), new Vector3(cx + x, my + 0.003f, z + dz), Quaternion.Euler(90f, g, 0f), new Vector2(0.21f, 0.297f));
        Silla(all, new Vector3(cx + 0.95f, AF, 38.05f), 60f);
        foreach (var (n, x, y, s) in new[] { ("decal_plano_coro", -2.05f, 1.75f, new Vector2(0.42f, 0.3f)), ("decal_tablon_turnos", -0.25f, 1.82f, new Vector2(0.5f, 0.36f)), ("decal_telefonos", -1.05f, 1.92f, new Vector2(0.22f, 0.3f)) }) Cuadro("Papel", M(n), V(x, y, AZ1 - 0.006f), Quaternion.Euler(0f, 0f, R(-3f, 3f)), s);
    }

    const string DirPc = "Assets/Models/Ordenador/";
    static GameObject ModeloPc()
    {
        var imp = (ModelImporter)AssetImporter.GetAtPath(DirPc + "ordenador.fbx"); if (imp.materialImportMode != ModelImporterMaterialImportMode.None || imp.importAnimation) { imp.materialImportMode = ModelImporterMaterialImportMode.None; imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.SaveAndReimport(); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(DirPc + "ordenador.fbx");
    }
    /// <summary>El material de cada pieza del ordenador, por el nombre de la pieza.</summary>
    static Material MatPc(string n)
    {
        switch (n) { case "PC_negro": case "PC_rejilla": return M("of_plastico_negro"); case "PC_metal": return M("of_acero"); case "PC_cable": return M("of_cable_gris"); case "PC_led": case "CA_pc_led": return M("r_led_g"); }
        var (tex, color, brillo) = n == "PC_plastico" ? ("pc_plastico", "#dccfae", 0.42f) : n == "PC_plastico2" ? ("pc_plastico", "#a39a84", 0.38f) : n == "PC_teclas" ? ("pc_teclas", "#d8ccb0", 0.46f) : n == "PC_alfombrilla" ? ("pc_alfombrilla", "#ffffff", 0.15f) : n == "PC_etiquetas" ? ("pc_etiquetas", "#ffffff", 0.3f) : n == "CA_pc_pantalla" ? ("pc_cristal", "#ffffff", 0.9f) : (null, n == "PC_led2" ? "#a8641c" : "#1b2233", 0.5f);
        string ruta = MatDir + (n == "CA_pc_pantalla" ? "pc_pantalla" : n.ToLowerInvariant()) + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(ruta); if (m == null) { m = new Material(M(n == "CA_pc_pantalla" ? "tv_screen_mat" : "of_plastico_negro")); AssetDatabase.CreateAsset(m, ruta); }
        ColorUtility.TryParseHtmlString(color, out var c); var t = tex == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(DirPc + tex + ".png"); foreach (var k in new[] { "_BaseColorMap", "_MainTex" }) if (m.HasProperty(k)) { m.SetTexture(k, t); m.SetTextureScale(k, Vector2.one); m.SetTextureOffset(k, Vector2.zero); } foreach (var k in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(k)) m.SetColor(k, c);
        foreach (var k in new[] { "_NormalMap", "_MaskMap" }) if (m.HasProperty(k)) m.SetTexture(k, null); m.DisableKeyword("_NORMALMAP"); m.DisableKeyword("_NORMALMAP_TANGENT_SPACE"); m.DisableKeyword("_MASKMAP"); m.SetFloat("_Smoothness", brillo); m.SetFloat("_Metallic", 0f); EditorUtility.SetDirty(m); return m;
    }

    // ------------------------------------------------------------------ Panel del Coro, en la esquina junto al cristal
    static void PanelCoro()
    {
        Material osc = M("sl_metal_oscuro"), ac = M("of_acero"), neg = M("of_plastico_negro"), bei = M("of_plastico_beige"); const float x = AX1, z = 36.1f;
        S("CoroArmario", osc, x - 0.5f, x - 0.02f, AF, AF + 0.95f, z - 0.75f, z + 0.75f); for (int i = 0; i < 2; i++) { S("CoroPuerta", ac, x - 0.512f, x - 0.5f, AF + 0.08f, AF + 0.9f, z - 0.72f + i * 0.73f, z - 0.02f + i * 0.73f, false); for (int k = 0; k < 7; k++) S("CoroRejilla", neg, x - 0.516f, x - 0.511f, AF + 0.16f + k * 0.03f, AF + 0.172f + k * 0.03f, z - 0.58f + i * 0.73f, z - 0.16f + i * 0.73f, false); }
        S("CoroPanel", osc, x - 0.16f, x - 0.02f, AF + 0.95f, AF + 1.95f, z - 0.75f, z + 0.75f);
        // Pantalla de la cámara: monitor de vigilancia de verdad, con visera.
        float s0 = z - 0.66f, s1 = z + 0.1f; S("CoroMonitor", neg, x - 0.44f, x - 0.1f, AF + 1.1f, AF + 1.72f, s0, s1); foreach (var (a, b, c, d) in new[] { (1.1f, 1.155f, s0, s1), (1.665f, 1.72f, s0, s1), (1.1f, 1.72f, s0, s0 + 0.06f), (1.1f, 1.72f, s1 - 0.06f, s1) }) S("CoroMarco", bei, x - 0.475f, x - 0.44f, AF + a, AF + b, c, d, false);
        S("CoroVisera", neg, x - 0.6f, x - 0.44f, AF + 1.715f, AF + 1.735f, s0, s1, false);
        Cuadro("CA_coro_pantalla", M("tv_screen_mat"), new Vector3(x - 0.447f, AF + 1.41f, (s0 + s1) / 2), Quaternion.Euler(0f, 90f, 0f), new Vector2(s1 - s0 - 0.12f, 0.51f)); Rotulo("coro", new Vector3(x - 0.166f, AF + 1.85f, (s0 + s1) / 2), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.5f, 0.094f));
        // Sobrecarga: botón gordo con aro amarillo, fusibles, vúmetro y pilotos.
        float bz = z + 0.42f; Caja("SobreBase", M("of_franja_peligro"), new Vector3(x - 0.17f, AF + 1.3f, bz), new Vector3(0.02f, 0.34f, 0.34f), Quaternion.identity, false); Caja("SobrePlaca", ac, new Vector3(x - 0.185f, AF + 1.3f, bz), new Vector3(0.02f, 0.27f, 0.27f), Quaternion.identity, false); Cilindro("SobreAro", M("of_cromo"), new Vector3(x - 0.2f, AF + 1.3f, bz), Quaternion.Euler(0f, 0f, 90f), 0.095f, 0.025f);
        var bot = new GameObject("CA_sobrecarga").transform; bot.SetParent(root, false); bot.position = new Vector3(x - 0.23f, AF + 1.3f, bz); Cilindro("Boton", M("of_boton_rojo"), bot.position, Quaternion.Euler(0f, 0f, 90f), 0.075f, 0.055f).SetParent(bot, true); bot.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.16f, 0.3f, 0.3f);
        Rotulo("sobrecarga", new Vector3(x - 0.166f, AF + 1.545f, bz), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.42f, 0.079f));
        for (int i = 0; i < 3; i++) { Cilindro(i == 0 ? "CA_piloto_coro" : "CA_piloto_ok", M(i == 0 ? "of_piloto_rojo" : "r_led_g"), new Vector3(x - 0.168f, AF + 1.72f, bz - 0.12f + i * 0.12f), Quaternion.Euler(0f, 0f, 90f), 0.018f, 0.03f); Cilindro("Fusible", M("of_loza"), new Vector3(x - 0.18f, AF + 1.04f, bz - 0.14f + i * 0.14f), Quaternion.Euler(0f, 0f, 90f), 0.035f, 0.06f); }
        for (int i = 0; i < 6; i++) Tubo("CoroCable", i % 2 == 0 ? M("of_cable") : M("of_cable_gris"), R(0.007f, 0.013f), new Vector3(x - 0.06f, AF + 1.93f, z - 0.5f + i * 0.12f), new Vector3(x - 0.05f + R(-0.03f, 0.01f), AF + 2.4f, z - 0.45f + i * 0.09f), new Vector3(x - 0.05f, AC + 0.05f, z - 0.3f + i * 0.04f));
        CuadroLuz(new Vector3(x, AF + 1.52f, z + 1.35f), z + 0.75f);
    }

    // ------------------------------------------------------------------ Impresora, en la esquina del fondo junto a las cintas
    static void Impresora()
    {
        Material bei = M("of_plastico_beige"), neg = M("of_plastico_negro"), met = M("of_acero"), pap = M("ar_papel"); const float x = -5.35f, z = 39.16f; float y = AF + 0.72f;
        S("ImpMesa", M("of_tablero"), x - 0.42f, x + 0.42f, y - 0.03f, y, z - 0.34f, z + 0.36f); foreach (float a in new[] { x - 0.4f, x + 0.36f }) foreach (float b in new[] { z - 0.32f, z + 0.3f }) S("ImpPata", met, a, a + 0.04f, AF, y - 0.03f, b, b + 0.04f, false);
        S("ImpCuerpo", bei, x - 0.3f, x + 0.3f, y, y + 0.13f, z - 0.18f, z + 0.2f); S("ImpTapa", neg, x - 0.27f, x + 0.27f, y + 0.13f, y + 0.165f, z - 0.02f, z + 0.17f, false); Cilindro("ImpRodillo", neg, new Vector3(x, y + 0.14f, z - 0.06f), Quaternion.Euler(0f, 0f, 90f), 0.022f, 0.52f); Cilindro("ImpPerilla", neg, new Vector3(x + 0.325f, y + 0.09f, z - 0.06f), Quaternion.Euler(0f, 0f, 90f), 0.03f, 0.05f);
        for (int i = 0; i < 3; i++) S("ImpBoton", i == 0 ? M("of_boton_verde") : neg, x + 0.14f + i * 0.045f, x + 0.17f + i * 0.045f, y + 0.128f, y + 0.137f, z - 0.16f, z - 0.135f, false);
        // Papel continuo: sube de la caja del suelo por detrás y cae doblado por delante.
        S("ImpCajaPapel", M("ar_carton"), x - 0.2f, x + 0.2f, AF + 0.01f, AF + 0.2f, z - 0.05f, z + 0.27f); S("ImpPapelCaja", pap, x - 0.12f, x + 0.12f, AF + 0.19f, AF + 0.215f, z + 0.0f, z + 0.22f, false);
        var hoja = new GameObject("CA_papel").transform; hoja.SetParent(root, false); hoja.position = new Vector3(x, y + 0.15f, z - 0.08f); Caja("PapelSale", pap, new Vector3(x, y + 0.21f, z - 0.045f), new Vector3(0.24f, 0.13f, 0.0015f), Quaternion.Euler(-14f, 0f, 0f), false).SetParent(hoja, true); hoja.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.5f, 0.35f, 0.4f);
        var im = new GameObject("CA_impresora"); im.transform.SetParent(root, false); im.transform.position = new Vector3(x, y + 0.08f, z);
        TuboSuelo("ImpCable", M("of_cable_gris"), 0.007f, new Vector3(x + 0.3f, y + 0.05f, z + 0.16f), new Vector3(x + 0.6f, AF + 0.3f, z + 0.36f), new Vector3(-3.6f, AF + 0.02f, z + 0.4f), new Vector3(-2.4f, AF + 0.02f, z + 0.38f), new Vector3(-1.7f, AF + 0.72f, z + 0.43f));
    }

    // ------------------------------------------------------------------ Armarios de equipo y magnetófonos, en la pared del fondo
    static void Maquinas()
    {
        Material osc = M("sl_metal_oscuro"), ac = M("of_acero"), neg = M("of_plastico_negro"), cab = M("of_cable"), gris = M("of_cable_gris"), vu = M("decal_vumetro"), bei = M("of_plastico_beige");
        for (int k = 0; k < 4; k++)
        {
            float x = 0.55f + k * 0.72f; const float zb = 39.56f, zf = 38.98f; var qi = Quaternion.identity;
            foreach (float s in new[] { -0.32f, 0.32f }) Caja("RackLado", osc, V(x + s, 1.05f, (zb + zf) / 2), new Vector3(0.03f, 2.1f, zb - zf), qi, true);
            Caja("RackTecho", osc, V(x, 2.085f, (zb + zf) / 2), new Vector3(0.64f, 0.03f, zb - zf), qi, false); Caja("RackBase", osc, V(x, 0.05f, (zb + zf) / 2), new Vector3(0.64f, 0.1f, zb - zf), qi, true); Caja("RackFondo", osc, V(x, 1.05f, zb - 0.01f), new Vector3(0.62f, 2.06f, 0.02f), qi, true);
            float y = 0.12f; int u = 0;
            while (y < 1.96f)
            {
                float h = Mathf.Min(new[] { 0.09f, 0.135f, 0.18f, 0.27f }[rnd.Next(4)], 2.05f - y); u++; bool falta = k == 2 ? rnd.NextDouble() < 0.4 : rnd.NextDouble() < 0.08;
                if (!falta)
                {
                    float z = zf + 0.02f; Caja("RackEquipo", rnd.NextDouble() < 0.55 ? ac : neg, V(x, y + h / 2, z + 0.15f), new Vector3(0.6f, h - 0.008f, 0.3f), qi, false);
                    if (h > 0.2f) { for (int a = -1; a <= 1; a += 2) for (int l = 0; l < 6; l++) Caja("RackRejilla", neg, V(x + a * 0.15f, y + 0.05f + l * 0.03f, z - 0.002f), new Vector3(0.24f, 0.012f, 0.006f), qi, false); }
                    else if (h > 0.17f) { Cuadro("RackVu", vu, V(x - 0.17f, y + h / 2, z - 0.004f), qi, new Vector2(0.14f, 0.09f)); Cuadro("RackVu", vu, V(x, y + h / 2, z - 0.004f), qi, new Vector2(0.14f, 0.09f)); for (int b = 0; b < 4; b++) Cilindro("RackMando", neg, V(x + 0.13f + b * 0.04f, y + h / 2, z - 0.012f), Quaternion.Euler(90f, 0f, 0f), 0.013f, 0.02f); }
                    else if (h > 0.1f) { for (int f = 0; f < 2; f++) for (int b = 0; b < 16; b++) Cilindro("RackClavija", (b * 7 + f * 3 + k) % 5 == 0 ? M("of_laton") : osc, V(x - 0.255f + b * 0.034f, y + 0.045f + f * 0.045f, z - 0.003f), Quaternion.Euler(90f, 0f, 0f), 0.008f, 0.012f); for (int c = 0; c < 3; c++) { float c0 = x + R(-0.25f, 0.25f), c1 = x + R(-0.25f, 0.25f); Tubo("RackLatiguillo", c == 0 ? M("wire0") : c == 1 ? M("wire2") : cab, 0.004f, V(c0, y + 0.06f, z), V(c0, y - 0.01f, z - 0.06f), V((c0 + c1) / 2, y - R(0.05f, 0.14f), z - 0.07f), V(c1, y - 0.01f, z - 0.06f), V(c1, y + 0.06f, z)); } }
                    else { for (int b = 0; b < 4; b++) Cilindro("RackMando", neg, V(x - 0.22f + b * 0.11f, y + h / 2, z - 0.012f), Quaternion.Euler(90f, 0f, 0f), 0.013f, 0.02f); if (u % 2 == 0) Cilindro("CA_led", M(rnd.NextDouble() < 0.3 ? "r_led_r" : "r_led_g"), V(x + 0.24f, y + h / 2, z - 0.004f), Quaternion.Euler(90f, 0f, 0f), 0.006f, 0.008f); }
                }
                else for (int c = 0; c < 2; c++) { float cx = x + R(-0.22f, 0.22f); TuboSuelo("RackCable", c == 0 ? cab : gris, 0.005f, V(cx, y + h, zf + 0.2f), V(cx + R(-0.1f, 0.1f), y, zf - 0.03f), V(cx + R(-0.15f, 0.15f), y - R(0.1f, 0.3f), zf - 0.06f)); }
                y += h;
            }
        }
        // Tres magnetófonos de estudio, entre la impresora y el ordenador: mueble, plano inclinado, bobinas y cabezas.
        for (int k = 0; k < 3; k++)
        {
            float x = -4.45f + k * 0.76f; const float z = 39.22f; var q = Quaternion.Euler(-68f, 0f, 0f); var c = V(x, 1.18f, z + 0.02f); Vector3 T(float a, float h, float d) => c + q * new Vector3(a, h, d);   // d positivo: hacia abajo
            S("MagMueble", bei, x - 0.34f, x + 0.34f, AF + 0.06f, AF + 0.86f, z - 0.24f, z + 0.34f); S("MagRodapie", neg, x - 0.32f, x + 0.32f, AF, AF + 0.06f, z - 0.2f, z + 0.3f, false); S("MagEspalda", bei, x - 0.34f, x + 0.34f, AF + 0.86f, AF + 1.45f, z + 0.16f, z + 0.34f);
            Caja("MagPlano", ac, c, new Vector3(0.68f, 0.03f, 0.66f), q, false); for (int s = -1; s <= 1; s += 2) if (!(k == 1 && s == 1)) Carrete(T(s * 0.165f, 0.035f, -0.12f), q * Quaternion.Euler(0f, R(0f, 360f), 0f), 0.135f); else Cilindro("MagEje", M("of_cromo"), T(0.165f, 0.03f, -0.12f), q, 0.02f, 0.04f);
            Caja("MagCabezas", neg, T(0f, 0.035f, 0.13f), new Vector3(0.2f, 0.05f, 0.07f), q, false); foreach (float a in new[] { -0.17f, 0.17f, 0.11f }) Cilindro("MagRodillo", M("of_cromo"), T(a, 0.03f, 0.1f), q, 0.014f, 0.04f); if (k != 1) { Tubo("MagCinta", M("ar_cinta_magnetica"), 0.003f, T(-0.28f, 0.035f, -0.08f), T(-0.17f, 0.035f, 0.115f), T(0f, 0.035f, 0.17f), T(0.17f, 0.035f, 0.115f), T(0.28f, 0.035f, -0.08f)); }
            for (int b = 0; b < 5; b++) Caja("MagTecla", b == 4 ? M("of_boton_rojo") : neg, T(-0.13f + b * 0.06f, 0.024f, 0.26f), new Vector3(0.045f, 0.022f, 0.035f), q, false); Cuadro("MagVu", vu, V(x - 0.13f, 0.72f, z - 0.243f), Quaternion.identity, new Vector2(0.18f, 0.11f)); Cuadro("MagVu", vu, V(x + 0.1f, 0.72f, z - 0.243f), Quaternion.identity, new Vector2(0.18f, 0.11f)); for (int b = 0; b < 4; b++) Cilindro("MagMando", neg, V(x - 0.18f + b * 0.12f, 0.57f, z - 0.25f), Quaternion.Euler(90f, 0f, 0f), 0.02f, 0.025f);
            for (int l = 0; l < 8; l++) S("MagRejilla", neg, x - 0.25f, x + 0.25f, AF + 0.16f + l * 0.03f, AF + 0.172f + l * 0.03f, z - 0.245f, z - 0.238f, false);
        }
    }

    // ------------------------------------------------------------------ Estantería de cintas, a lo largo de la pared de la puerta
    static void Cintas()
    {
        Material hie = M("sl_metal_oscuro"), mad = M("pe_madera"), lomo = M("ar_lomos_cintas"), car = M("ar_carton"), osc = M("ar_carton_oscuro"); const float x0 = AX0 + 0.03f, x1 = AX0 + 0.37f;
        foreach (var (z0, z1) in new[] { (34.75f, 36.2f), (36.25f, 37.7f) })
        {
            foreach (float z in new[] { z0, z1 - 0.03f }) S("EstMontante", hie, x0, x1, AF, AF + 2.35f, z, z + 0.03f); S("EstFondo", mad, x0 - 0.01f, x0, AF, AF + 2.35f, z0, z1, false);
            for (int e = 0; e < 6; e++)
            {
                float y = AF + 0.08f + e * 0.38f; S("EstBalda", mad, x0, x1, y, y + 0.022f, z0 + 0.03f, z1 - 0.03f, false); if (e == 5) { for (int i = 0; i < 3; i++) if (rnd.NextDouble() < 0.7) Caja("EstCaja", rnd.NextDouble() < 0.5 ? car : osc, new Vector3((x0 + x1) / 2, y + 0.13f, z0 + 0.27f + i * 0.46f), new Vector3(0.3f, 0.21f, R(0.3f, 0.4f)), Quaternion.Euler(0f, R(-9f, 9f), 0f), false); continue; }
                float z = z0 + 0.04f; while (z < z1 - 0.12f)
                {   // tandas de cajas de cinta de pie, con huecos y alguna tumbada
                    float g = Mathf.Min(R(0.12f, 0.5f), z1 - 0.05f - z); if (rnd.NextDouble() < 0.14) { for (int i = 0; i < 3; i++) Caja("CintaTumbada", rnd.NextDouble() < 0.5 ? car : osc, new Vector3(x1 - 0.15f, y + 0.036f + i * 0.026f, z + 0.14f), new Vector3(0.27f, 0.024f, 0.27f), Quaternion.Euler(0f, R(-8f, 8f), 0f), false); z += 0.3f; continue; }
                    float h = R(0.262f, 0.275f); Caja("CintasCuerpo", car, new Vector3(x1 - 0.16f, y + 0.022f + h / 2, z + g / 2), new Vector3(0.27f, h, g), Quaternion.identity, false); var c = Cuadro("CintasLomo", lomo, new Vector3(x1 - 0.0235f, y + 0.022f + h / 2, z + g / 2), Quaternion.Euler(0f, -90f, 0f), new Vector2(g, h)); EncogerUV(c, g / 1.45f, (float)rnd.NextDouble()); z += g + (rnd.NextDouble() < 0.3 ? R(0.04f, 0.16f) : 0.004f);
                }
            }
            var col = new GameObject("EstColision"); col.transform.SetParent(root, false); col.transform.position = new Vector3((x0 + x1) / 2, AF + 1.2f, (z0 + z1) / 2); col.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, 2.4f, z1 - z0);
        }
    }
    static void EncogerUV(Transform t, float an, float de)
    {
        var mf = t.GetComponent<MeshFilter>(); var m = Object.Instantiate(mf.sharedMesh); m.uv = m.uv.Select(u => new Vector2(u.x * an + de * (1f - an), u.y)).ToArray(); mf.sharedMesh = m;
    }

    // ------------------------------------------------------------------ Abandono
    /// <summary>Bola de papel: una esfera basta con los vértices movidos y las caras planas.</summary>
    static void Arrugado(Vector3 en)
    {
        var v = new List<Vector3>(); var tr = new List<int>(); var uv = new List<Vector2>(); const int na = 9, nb = 6; var q = new Vector3[na, nb + 1];
        for (int a = 0; a < na; a++) for (int b = 0; b <= nb; b++) { float f = a * 6.2832f / na, g = b * 3.1416f / nb; q[a, b] = b == 0 || b == nb ? new Vector3(0f, b == 0 ? 0.032f : -0.032f, 0f) : new Vector3(Mathf.Cos(f) * Mathf.Sin(g), Mathf.Cos(g), Mathf.Sin(f) * Mathf.Sin(g)) * R(0.026f, 0.041f); }
        void T(Vector3 x, Vector3 y, Vector3 z) { int k = v.Count; v.Add(x); v.Add(y); v.Add(z); tr.Add(k); tr.Add(k + 1); tr.Add(k + 2); uv.Add(new Vector2(0.1f, 0.1f)); uv.Add(new Vector2(0.2f, 0.1f)); uv.Add(new Vector2(0.1f, 0.2f)); }
        for (int a = 0; a < na; a++) for (int b = 0; b < nb; b++) { int s = (a + 1) % na; if (b < nb - 1) T(q[a, b], q[s, b + 1], q[a, b + 1]); if (b > 0) T(q[a, b], q[s, b], q[s, b + 1]); }
        var m = new Mesh { name = "papel_arrugado" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
        var go = new GameObject("PapelArrugado"); go.transform.SetParent(root, false); go.transform.position = en; go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = M("ar_papel");
    }

    static void Suciedad(Transform[] all)
    {
        Material placa = M("of_placa_techo"), cinta = M("ar_cinta_magnetica"), cab = M("of_cable"), gris = M("of_cable_gris");
        Caja("PlacaTecho", placa, V(-1.35f, 0.03f, 36.4f), new Vector3(0.6f, 0.02f, 0.58f), Quaternion.Euler(3f, 24f, 0f), false); for (int i = 0; i < 16; i++) { float a = R(0f, 6.28f), d = R(0.1f, 0.8f), g = R(0.04f, 0.24f); Trozo("Cascote", placa, V(HuecoKila.x + Mathf.Cos(a) * d, 0.012f, HuecoKila.z + Mathf.Sin(a) * d), new Vector3(g, 0.018f, g * 0.7f), R(0f, 360f), R(-4f, 4f), false); }
        var polvo = DFStationFixes.GrimeMat("suelo_polvo", 2, new Color(0.42f, 0.40f, 0.36f), 0.55f); var hum = DFStationFixes.GrimeMat("pared_humedad", 3, new Color(0.20f, 0.17f, 0.11f), 0.8f);
        DFStationFixes.Decal(root, polvo, V(HuecoKila.x, 0.02f, HuecoKila.z), Quaternion.Euler(90f, 0f, 0f), new Vector3(2.4f, 2.2f, 0.2f)); DFStationFixes.Decal(root, polvo, V(-4.4f, 0.02f, 35.6f), Quaternion.Euler(90f, 40f, 0f), new Vector3(3f, 2.6f, 0.2f));
        foreach (var (p, g, s) in new[] { (V(2.2f, 2.2f, AZ1 - 0.02f), 0f, new Vector3(2.2f, 1.7f, 0.2f)), (V(-3.4f, 2.15f, AZ1 - 0.02f), 0f, new Vector3(1.6f, 1.6f, 0.2f)), (V(AX1 - 0.02f, 2.1f, 38.1f), 90f, new Vector3(1.8f, 1.9f, 0.2f)), (V(AX0 + 0.02f, 2.2f, 38.6f), -90f, new Vector3(1.5f, 1.8f, 0.2f)) }) DFStationFixes.Decal(root, hum, p, Quaternion.Euler(0f, g, 0f), s);
        // Mazos de cable por el suelo: de los armarios a la mesa y al panel del Coro.
        // Cada uno va apoyado en la moqueta de punta a punta, con sus curvas, y entra en el armario y en la mesa.
        for (int i = 0; i < 6; i++) CableApoyado(i % 2 == 0 ? cab : gris, R(0.006f, 0.011f), new Vector2(0.55f + i * 0.09f + R(-0.03f, 0.03f), 39.25f), new Vector2(0.55f + i * 0.05f + R(-0.12f, 0.12f), 38.3f), new Vector2(0.25f + i * 0.07f + R(-0.2f, 0.2f), 37.2f), new Vector2(0.75f + i * 0.04f + R(-0.18f, 0.18f), 35.9f), new Vector2(0.35f + i * 0.13f + R(-0.1f, 0.1f), 34.9f), new Vector2(0.25f + i * 0.17f, 34.15f));
        for (int i = 0; i < 3; i++) CableApoyado(i == 1 ? gris : cab, 0.009f, new Vector2(2.3f + i * 0.07f, 39.25f), new Vector2(2.35f + i * 0.05f + R(-0.08f, 0.08f), 38.3f), new Vector2(2.5f + R(-0.08f, 0.1f), 37.4f), new Vector2(2.72f + i * 0.02f, 36.95f - i * 0.12f), new Vector2(3.05f, 36.6f - i * 0.16f));
        for (int k = 0; k < 3; k++) { var p = new List<Vector3>(); var c = new[] { V(-3.7f, 0.006f, 38.3f), V(-4.9f, 0.006f, 36.4f), V(-2.9f, 0.006f, 38.55f) }[k]; float a = R(0, 6), rr = 0.1f; for (int i = 0; i < 40; i++) { a += R(0.35f, 0.75f); rr += R(-0.03f, 0.045f); p.Add(c + new Vector3(Mathf.Cos(a) * rr, 0.004f + 0.012f * (i % 3), Mathf.Sin(a) * rr * 0.8f)); } Tubo("CintaSuelta", cinta, 0.0035f, p.ToArray()); }
        for (int i = 0; i < 4; i++) Bobina(V(-5.75f + R(-0.02f, 0.02f), 0.012f + i * 0.026f, 38.3f), Quaternion.Euler(0f, R(0f, 360f), 0f), 0.135f); Bobina(V(-3.95f, 0.012f, 37.95f), Quaternion.identity, 0.135f); Bobina(V(-5.6f, 0.134f, 38.05f), Quaternion.Euler(74f, 30f, 0f), 0.135f);
        int nPap = 0; foreach (var n in new[] { "decal_guion_214", "decal_registro_papel", "decal_parte_guardia", "decal_guion_214", "decal_programa_mano", "decal_registro_papel", "decal_guion_214", "decal_parte_guardia" }) Papel(M(n), V(R(-4.8f, 1.9f), 0.0015f + 0.0005f * nPap++, R(35.3f, 38.2f)), R(0f, 360f), new Vector2(0.21f, 0.297f));
        DFGeneratorRoom.Put(root, "cardboard_box_01", V(2.75f, 0f, 38.45f), 14f); DFGeneratorRoom.Put(root, "cardboard_box_01", V(-6.1f, 0f, 38.55f), -8f);
        var salida = Cuadro("Salida", M("decal_salida"), new Vector3(-5.6f, PY1 + 0.24f, AZ0 + 0.03f), Quaternion.Euler(0f, 180f, 0f), new Vector2(0.4f, 0.17f)); S("SalidaCaja", M("of_plastico_beige"), -5.81f, -5.39f, PY1 + 0.145f, PY1 + 0.335f, AZ0, AZ0 + 0.026f, false);
        // Entre el cuadro de la luz y el rincón: extintor en la pared y papelera de chapa con papeles arrugados.
        { Material rojo = M("of_boton_rojo"), neg = M("of_plastico_negro"), met = M("of_metal_mesa", "of_acero"), pap = M("ar_papel"); float x = AX1 - 0.1f, y = AF + 1.0f, z = 38.35f;
          Cilindro("ExtintorCuerpo", rojo, new Vector3(x, y, z), Quaternion.identity, 0.075f, 0.42f); Cilindro("ExtintorHombro", rojo, new Vector3(x, y + 0.235f, z), Quaternion.identity, 0.05f, 0.05f); Cilindro("ExtintorValvula", M("of_acero"), new Vector3(x, y + 0.285f, z), Quaternion.identity, 0.02f, 0.06f); Caja("ExtintorManeta", neg, new Vector3(x - 0.03f, y + 0.325f, z), new Vector3(0.13f, 0.018f, 0.026f), Quaternion.Euler(0f, 0f, 12f), false);
          Tubo("ExtintorManguera", neg, 0.009f, new Vector3(x - 0.02f, y + 0.29f, z), new Vector3(x - 0.05f, y + 0.2f, z + 0.1f), new Vector3(x - 0.03f, y - 0.02f, z + 0.105f), new Vector3(x - 0.02f, y - 0.16f, z + 0.09f)); Caja("ExtintorSoporte", neg, new Vector3(AX1 - 0.018f, y + 0.05f, z), new Vector3(0.03f, 0.06f, 0.12f), Quaternion.identity, false); Cuadro("ExtintorEtiqueta", pap, new Vector3(x - 0.077f, y + 0.02f, z), Quaternion.Euler(0f, 90f, 0f), new Vector2(0.06f, 0.1f));
          float px = AX1 - 0.2f, pz = 37.72f; for (int i = 0; i < 14; i++) { float g = i * 360f / 14f; var d = Quaternion.Euler(0f, g, 0f); Caja("PapeleraLama", met, new Vector3(px, AF + 0.17f, pz) + d * new Vector3(0f, 0f, 0.135f), new Vector3(0.05f, 0.32f, 0.004f), d * Quaternion.Euler(5f, 0f, 0f), false); }
          Cilindro("PapeleraFondo", met, new Vector3(px, AF + 0.012f, pz), Quaternion.identity, 0.122f, 0.02f); for (int i = 0; i < 6; i++) Arrugado(new Vector3(px + R(-0.05f, 0.05f), AF + 0.2f + 0.022f * i, pz + R(-0.05f, 0.05f))); foreach (var q in new[] { new Vector2(-0.24f, 0.05f), new Vector2(-0.14f, -0.24f) }) Arrugado(new Vector3(px + q.x, AF + 0.03f, pz + q.y)); }
    }

    /// <summary>Cable tirado por la moqueta: toca el suelo en todo el recorrido. Los extremos se dan dentro de un mueble.</summary>
    static void CableApoyado(Material m, float r, params Vector2[] p)
    {
        var l = new List<Vector3>(); float f0 = R(0f, 6f), f1 = R(0f, 6f), s = 0f;
        for (int i = 0; i + 1 < p.Length; i++)
        {
            Vector2 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            for (int k = 0; k < 10; k++) { float t = k / 10f; Vector2 q = 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t); s += (c - b).magnitude / 10f; l.Add(new Vector3(q.x + 0.022f * Mathf.Sin(s * 4.1f + f0) + 0.009f * Mathf.Sin(s * 11f + f1), AF + r * 0.92f, q.y)); }
        }
        l.Add(new Vector3(p[p.Length - 1].x, AF + r * 0.92f, p[p.Length - 1].y)); Tubo("CableSuelo", m, r, l.ToArray());
        // el apoyo: una franja oscura muy fina debajo, donde no llega la luz
        for (int i = 0; i + 1 < l.Count; i++) { Vector3 d = l[i + 1] - l[i]; Caja("CableSombra", M("of_vacio"), (l[i] + l[i + 1]) / 2f + Vector3.up * (0.0012f - r * 0.92f), new Vector3(r * 1.5f, 0.0024f, d.magnitude * 1.04f), Quaternion.LookRotation(d), false); }
    }

    /// <summary>Como Tubo, pero la curva nunca se mete en el suelo.</summary>
    static void TuboSuelo(string n, Material m, float r, params Vector3[] p)
    {
        Tubo(n, m, r, p); var mf = root.GetChild(root.childCount - 1).GetComponent<MeshFilter>(); var t = mf.transform; var v = mf.sharedMesh.vertices; float lo = float.MaxValue; foreach (var q in v) lo = Mathf.Min(lo, t.TransformPoint(q).y); if (lo >= AF) return;
        for (int i = 0; i < v.Length; i++) { var w = t.TransformPoint(v[i]); if (w.y < AF + 2f * r) w.y = AF + 0.001f + 2f * r * Mathf.InverseLerp(lo, AF + 2f * r, w.y); v[i] = t.InverseTransformPoint(w); }
        mf.sharedMesh.vertices = v; mf.sharedMesh.RecalculateNormals(); mf.sharedMesh.RecalculateBounds();
    }

    /// <summary>Silla de oficina con ruedas: copia de la de la oficina (todas sus piezas), a su sitio y girada.</summary>
    static void Silla(Transform[] all, Vector3 at, float giro)
    {
        var a = all.FirstOrDefault(t => t.name.StartsWith("chair_seat") && t.GetComponent<MeshRenderer>() != null); if (a == null) { Debug.LogError("[DF] Control A: falta la silla de oficina"); return; }
        var c = a.GetComponent<MeshRenderer>().bounds.center; var ps = all.Where(t => t.name.StartsWith("chair_") && t.GetComponent<MeshRenderer>() != null && StationFind.Flat(t.GetComponent<MeshRenderer>().bounds.center - c).magnitude < 0.7f).ToArray();
        float y = ps.Min(t => t.GetComponent<MeshRenderer>().bounds.min.y); var m = Matrix4x4.Translate(at) * Matrix4x4.Rotate(Quaternion.Euler(0f, giro, 0f)) * Matrix4x4.Translate(-new Vector3(c.x, y, c.z));
        foreach (var t in ps) Clon(t, m * t.localToWorldMatrix, false);
        var col = new GameObject("SillaColision"); col.transform.SetParent(root, false); col.transform.SetPositionAndRotation(at + Vector3.up * 0.5f, Quaternion.Euler(0f, giro, 0f)); col.AddComponent<BoxCollider>().size = new Vector3(0.5f, 1f, 0.5f);
        Debug.Log($"[DF] Control A: silla de {ps.Length} piezas");
    }

    /// <summary>Cuadro eléctrico plano contra la pared este (en = punto de la pared), con la puerta hacia la sala, y su cable grapado hasta el panel.</summary>
    static void CuadroLuz(Vector3 en, float zPanel)
    {
        // El modelo de Poly Haven trae la puerta abierta hacia un lado (fran: «está atravesado»): este va cerrado y pegado a la pared.
        Material chapa = M("of_acero"), osc = M("sl_metal_oscuro"), neg = M("of_plastico_negro"); const float an = 0.40f, al = 0.52f, fo = 0.13f; float x1 = en.x, x0 = en.x - fo, y0 = en.y - al / 2, y1 = en.y + al / 2, z0 = en.z - an / 2, z1 = en.z + an / 2;
        S("CuadroCaja", osc, x0, x1, y0, y1, z0, z1); S("CuadroPuerta", chapa, x0 - 0.014f, x0, y0 + 0.012f, y1 - 0.012f, z0 + 0.012f, z1 - 0.012f, false); S("CuadroTejadillo", osc, x0 - 0.03f, x1, y1, y1 + 0.012f, z0 - 0.012f, z1 + 0.012f, false);
        foreach (float y in new[] { y0 + 0.09f, y1 - 0.09f }) Cilindro("CuadroBisagra", M("of_cromo"), new Vector3(x0 - 0.012f, y, z1 - 0.008f), Quaternion.identity, 0.009f, 0.06f);
        Cilindro("CuadroCierre", neg, new Vector3(x0 - 0.02f, en.y, z0 + 0.05f), Quaternion.Euler(0f, 0f, 90f), 0.017f, 0.014f); Caja("CuadroCierre", M("of_cromo"), new Vector3(x0 - 0.03f, en.y, z0 + 0.05f), new Vector3(0.008f, 0.034f, 0.008f), Quaternion.identity, false);
        Caja("CuadroAviso", M("of_franja_peligro"), new Vector3(x0 - 0.0155f, en.y + 0.13f, en.z), new Vector3(0.003f, 0.05f, 0.24f), Quaternion.identity, false); for (int k = 0; k < 4; k++) Caja("CuadroRejilla", neg, new Vector3(x0 - 0.015f, y0 + 0.07f + k * 0.018f, en.z), new Vector3(0.003f, 0.007f, 0.2f), Quaternion.identity, false);
        float xc = en.x - 0.035f, yb = y0, zc = en.z; Cilindro("CuadroPrensa", neg, new Vector3(xc, yb - 0.012f, zc), Quaternion.identity, 0.022f, 0.026f);
        Tubo("CoroCable", M("of_cable"), 0.013f, new Vector3(xc, yb + 0.02f, zc), new Vector3(xc, yb - 0.08f, zc - 0.01f), new Vector3(xc, yb - 0.14f, zc - 0.08f), new Vector3(xc, yb - 0.15f, (zc + zPanel) / 2f), new Vector3(xc, yb - 0.14f, zPanel - 0.03f));
        Caja("CoroGrapa", chapa, new Vector3(en.x - 0.025f, yb - 0.147f, (zc + zPanel) / 2f), new Vector3(0.05f, 0.045f, 0.02f), Quaternion.identity, false);
    }

    // ------------------------------------------------------------------ Tres focos de teatro sobre el cristal, por el lado del estudio (fran, 31-12)
    static readonly Vector3 FocoMira = new Vector3(0.06f, 1.35f, 22.4f);
    static Vector3 FocoPos(int i) => new Vector3(-3.3f + i * 2.65f, 3.6f, 32.72f);
    static void Focos()
    {
        Material osc = M("sl_metal_oscuro"), neg = M("of_plastico_negro"), ac = M("of_acero"); const float pared = 33.27f;
        Tubo("FocoBarra", osc, 0.024f, new Vector3(-4.1f, 3.93f, 32.72f), new Vector3(2.8f, 3.93f, 32.72f));
        foreach (float x in new[] { -4.0f, -1.95f, 0.7f, 2.7f }) { Tubo("FocoBrazo", osc, 0.018f, new Vector3(x, 3.93f, 32.72f), new Vector3(x, 3.93f, pared)); Caja("FocoPletina", osc, new Vector3(x, 3.93f, pared - 0.012f), new Vector3(0.12f, 0.16f, 0.024f), Quaternion.identity, false); }
        for (int i = 0; i < 3; i++)
        {
            var p = FocoPos(i); Caja("FocoGarra", ac, p + Vector3.up * 0.325f, new Vector3(0.05f, 0.09f, 0.07f), Quaternion.identity, false);
            Caja("FocoLira", osc, p + Vector3.up * 0.265f, new Vector3(0.36f, 0.03f, 0.04f), Quaternion.identity, false); for (int s = -1; s <= 1; s += 2) Caja("FocoLira", osc, p + new Vector3(s * 0.172f, 0.13f, 0f), new Vector3(0.016f, 0.3f, 0.04f), Quaternion.identity, false);
            var cab = new GameObject("CA_foco_cabeza" + i).transform; cab.SetParent(root, false); cab.SetPositionAndRotation(p, Quaternion.LookRotation(FocoMira - p)); var q = cab.rotation; var tum = q * Quaternion.Euler(90f, 0f, 0f);
            Vector3 T(float x, float y, float z) => p + q * new Vector3(x, y, z); void H(Transform t) => t.SetParent(cab, true);
            H(Cilindro("FocoCuerpo", neg, T(0f, 0f, 0.02f), tum, 0.135f, 0.34f)); H(Cilindro("FocoCulata", neg, T(0f, 0f, -0.18f), tum, 0.1f, 0.08f)); H(Cilindro("FocoAro", osc, T(0f, 0f, 0.185f), tum, 0.15f, 0.03f));
            for (int k = 0; k < 4; k++) H(Caja("FocoAleta", neg, T(0f, 0.128f, -0.1f + k * 0.045f), new Vector3(0.14f, 0.03f, 0.012f), q, false)); for (int s = -1; s <= 1; s += 2) H(Cilindro("FocoPomo", ac, T(s * 0.165f, 0f, 0f), q * Quaternion.Euler(0f, 0f, 90f), 0.03f, 0.06f));
            H(Cilindro("CA_lente" + i, M("of_cristal_glass"), T(0f, 0f, 0.202f), tum, 0.122f, 0.006f));
            for (int s = -1; s <= 1; s += 2) { H(Caja("FocoVisera", neg, T(0f, s * 0.185f, 0.27f), new Vector3(0.25f, 0.006f, 0.17f), q * Quaternion.Euler(-s * 24f, 0f, 0f), false)); H(Caja("FocoVisera", neg, T(s * 0.185f, 0f, 0.27f), new Vector3(0.006f, 0.25f, 0.17f), q * Quaternion.Euler(0f, s * 24f, 0f), false)); }
            Tubo("FocoCable", M("of_cable"), 0.008f, T(0f, 0f, -0.22f), p + new Vector3(0.05f, -0.02f, 0.36f), p + new Vector3(0.12f, 0.2f, 0.3f), new Vector3(p.x + 0.2f, 3.96f, 32.74f));
        }
    }

    // ------------------------------------------------------------------ Revisión por medidas: nada flotando, atravesando la sala ni metido en otro mueble
    static void Revisar()
    {
        var sb = new System.Text.StringBuilder(); var ps = root.GetComponentsInChildren<Renderer>(true).Where(r => !(r.name.StartsWith("CA_l_"))).ToArray(); var bs = ps.Select(r => r.bounds).ToArray(); int n = ps.Length;
        bool Casa(string s) => new[] { "Pared", "Suelo", "Techo", "Falso", "Tabla", "Junquillo", "Perfil", "Espuma", "Viga", "Tirante", "TuboAire" }.Any(s.StartsWith);
        // 1) fuera de la sala (los focos y el marco del cristal van por el lado del estudio)
        for (int i = 0; i < n; i++)
        {
            if (Casa(ps[i].name) || bs[i].center.z < AZ0 + 0.1f) continue; var b = bs[i]; const float e = 0.004f;
            if (b.min.x < AX0 - e || b.max.x > AX1 + e || b.max.z > AZ1 + e || b.min.y < AF - e || (b.max.y > AC + e && Vector2.Distance(new Vector2(b.center.x, b.center.z), new Vector2(HuecoKila.x, HuecoKila.z)) > 1f)) sb.AppendLine($"FUERA {ps[i].name} {b.min:F3} a {b.max:F3}");
        }
        // 2) sueltos: se parte del suelo, las paredes y el techo y se sigue por contacto (12 mm)
        var toca = new bool[n]; var cola = new Queue<int>(); for (int i = 0; i < n; i++) if (Casa(ps[i].name)) { toca[i] = true; cola.Enqueue(i); }
        while (cola.Count > 0) { var b = bs[cola.Dequeue()]; b.Expand(0.024f); for (int j = 0; j < n; j++) if (!toca[j] && b.Intersects(bs[j])) { toca[j] = true; cola.Enqueue(j); } }
        for (int i = 0; i < n; i++) if (!toca[i]) sb.AppendLine($"SUELTO {ps[i].name} {bs[i].min:F3} a {bs[i].max:F3}");
        // 3) muebles que se atraviesan
        var cs = root.GetComponentsInChildren<Collider>(true).Where(c => !Casa(c.name) && !c.isTrigger).ToArray(); Physics.SyncTransforms();
        string Grupo(string s) => s.StartsWith("CA_") ? s : new string(s.TakeWhile((ch, k) => k == 0 || char.IsLower(ch)).ToArray());
        for (int i = 0; i < cs.Length; i++) for (int j = i + 1; j < cs.Length; j++)
        {
            if (Grupo(cs[i].name) == Grupo(cs[j].name) || cs[i].name.StartsWith("CA_") || cs[j].name.StartsWith("CA_")) continue;
            if (Physics.ComputePenetration(cs[i], cs[i].transform.position, cs[i].transform.rotation, cs[j], cs[j].transform.position, cs[j].transform.rotation, out _, out float d) && d > 0.01f) sb.AppendLine($"CHOCA {cs[i].name} {cs[i].bounds.center:F2} con {cs[j].name} {cs[j].bounds.center:F2}: {d * 100f:F1} cm");
        }
        // 4) piezas del suelo que flotan: papeles, cajas, bobinas y cables apoyados
        for (int i = 0; i < n; i++) if ((ps[i].name.StartsWith("Bobina") || ps[i].name.StartsWith("cardboard") || ps[i].name.StartsWith("Cascote") || ps[i].name.StartsWith("chair_caster")) && bs[i].min.y > AF + 0.15f) sb.AppendLine($"ALTO {ps[i].name} {bs[i].min:F3}");
        Directory.CreateDirectory("Capturas"); File.WriteAllText("Capturas/sala_a_revision.txt", sb.ToString()); Debug.Log($"[DF] Control A: revisión de {n} piezas, {sb.ToString().Split('\n').Length - 1} avisos");
    }

    // ------------------------------------------------------------------ Luces propias: apagadas en la escena, las enciende la noche 8
    static void Luces()
    {
        var g = new GameObject("CA_luces").transform; g.SetParent(root, false);
        Light L(string n, LightType t, Vector3 p, float i, Color c, float r, Vector3? a = null, float ang = 60f, bool sombra = false)
        { var o = new GameObject(n); o.transform.SetParent(g, false); o.transform.position = p; if (a != null) o.transform.rotation = Quaternion.LookRotation(a.Value - p); var l = DFLight.Add(o, t, i); l.color = c; l.range = r; if (t == LightType.Spot) { l.spotAngle = ang; l.innerSpotAngle = ang * 0.5f; } l.shadows = sombra ? LightShadows.Soft : LightShadows.None; return l; }
        var frio = new Color(0.80f, 0.92f, 0.82f); L("CA_l_techo0", LightType.Spot, new Vector3(1.1f, AC - 0.08f, 35.2f), 3.0f, frio, 7f, new Vector3(0.9f, 0f, 35.7f), 150f, true); L("CA_l_techo1", LightType.Spot, new Vector3(-4.3f, AC - 0.08f, 38.1f), 2.8f, frio, 7f, new Vector3(-4.1f, 0f, 37.6f), 150f, true);
        L("CA_l_flexo", LightType.Spot, new Vector3(-2.9f, AF + 1.52f, 33.75f), 1.0f, new Color(1f, 0.78f, 0.45f), 3f, new Vector3(-2.7f, AF + 0.8f, 34.05f), 118f); L("CA_l_pc", LightType.Point, new Vector3(-1.32f, AF + 1.12f, 38.62f), 0.5f, new Color(0.5f, 0.72f, 1f), 3f);
        L("CA_l_coro", LightType.Point, new Vector3(2.65f, AF + 1.42f, 35.8f), 0.42f, new Color(0.55f, 0.72f, 1f), 2.6f); L("CA_l_salida", LightType.Point, new Vector3(-5.6f, PY1 + 0.2f, AZ0 + 0.25f), 0.4f, new Color(0.25f, 1f, 0.45f), 3.5f);
        L("CA_l_relleno", LightType.Point, new Vector3(-1.4f, AF + 2.2f, 35.9f), 0.62f, new Color(0.62f, 0.74f, 0.70f), 9f); L("CA_l_regidor", LightType.Spot, new Vector3(1.37f, AF + 2.35f, 34.3f), 1.7f, new Color(1f, 0.82f, 0.55f), 4f, new Vector3(1.37f, AF + 0.9f, 33.9f), 88f);
        // El foco del escenario: lo mueve y lo gradúa la mesa de regidor.
        for (int i = 0; i < 3; i++)
        {   // los tres de la pared del cristal: el haz se ve en el aire; sombra solo en el central
            var l = L("CA_l_foco" + i, LightType.Spot, FocoPos(i) + (FocoMira - FocoPos(i)).normalized * 0.24f, 15f, i == 1 ? new Color(1f, 0.93f, 0.80f) : new Color(1f, 0.84f, 0.62f), 16f, FocoMira, 15f, i == 1); l.innerSpotAngle = 10f;
            var hd = l.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>(); hd.affectsVolumetric = true; hd.volumetricDimmer = 6f;
        }
        L("CA_l_escena", LightType.Spot, new Vector3(0.06f, 4.3f, 24.6f), 6f, new Color(0.62f, 0.42f, 0.72f), 8f, new Vector3(0f, 0.8f, 21.2f), 110f);
        g.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ Ayudas
    /// <summary>Cristal limpio: el de la sala de grabación es esmerilado y no dejaría ver el escenario.</summary>
    static Material Vidrio()
    {
        const string mat = MatDir + "ca_vidrio.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mat); if (m == null) { m = new Material(M("of_cristal_glass")) { name = "ca_vidrio" }; AssetDatabase.CreateAsset(m, mat); }
        m.SetTexture("_BaseColorMap", null); m.SetTexture("_MainTex", null); m.SetTexture("_NormalMap", null); m.SetTexture("_MaskMap", null); m.SetColor("_BaseColor", new Color(0.02f, 0.03f, 0.03f, 0.10f)); m.SetFloat("_Smoothness", 0.96f); m.SetFloat("_Metallic", 0f); if (m.HasProperty("_RefractionModel")) m.SetFloat("_RefractionModel", 0f); if (m.HasProperty("_EnableBlendModePreserveSpecularLighting")) m.SetFloat("_EnableBlendModePreserveSpecularLighting", 0f);
        UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(m); EditorUtility.SetDirty(m); return m;
    }
    /// <summary>Carrete puesto en un magnetófono: plato, cinta a la vista, tres radios y el cubo.</summary>
    static void Carrete(Vector3 at, Quaternion q, float r)
    {
        Material cro = M("of_cromo"), cin = M("ar_cinta_magnetica"); Cilindro("Carrete", cro, at, q, r, 0.004f); Cilindro("Carrete", cin, at + q * new Vector3(0f, 0.008f, 0f), q, r * R(0.62f, 0.93f), 0.013f); Cilindro("Carrete", cro, at + q * new Vector3(0f, 0.017f, 0f), q, r * 0.33f, 0.006f); Cilindro("Carrete", M("of_plastico_negro"), at + q * new Vector3(0f, 0.022f, 0f), q, r * 0.12f, 0.012f);
        for (int i = 0; i < 3; i++) { var g = q * Quaternion.Euler(0f, i * 120f, 0f); Caja("Carrete", cro, at + g * new Vector3(0f, 0.017f, r * 0.63f), new Vector3(r * 0.3f, 0.003f, r * 0.74f), g, false); }
    }
    static Transform S(string n, Material m, float x0, float x1, float y0, float y1, float z0, float z1, bool col = true)
    { DFGeneratorRoom.Slab(root, n, m, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1)); var t = root.GetChild(root.childCount - 1); if (!col) Object.DestroyImmediate(t.GetComponent<Collider>()); return t; }
    static Material M(string n, string otro) => AssetDatabase.LoadAssetAtPath<Material>(MatDir + n + ".mat") ?? M(otro);

    static void Rotulo(string id, Vector3 at, Quaternion rot, Vector2 s)
    {
        string tex = "Assets/Textures/ControlA/ca_" + id + ".png", mat = MatDir + "decal_ca_" + id + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(mat);
        if (m == null) { m = new Material(M("decal_lbl_luz")) { name = "decal_ca_" + id }; var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tex); m.SetTexture("_BaseColorMap", t); m.SetTexture("_MainTex", t); AssetDatabase.CreateAsset(m, mat); }
        Cuadro("Rotulo", m, at, rot, s);
    }

    /// <summary>Copia a la sala nueva las piezas de la estación que estén en la caja indicada, movidas.</summary>
    static void Copiar(Transform[] all, Vector3 d, Vector3 c, Vector3 s, System.Func<string, bool> si)
    {
        var caja = new Bounds(c, s * 2f); int n = 0;
        foreach (var t in all) { var r = t.GetComponent<MeshRenderer>(); if (r == null || !si(t.name) || !caja.Contains(r.bounds.center)) continue; Clon(t, Matrix4x4.Translate(d) * t.localToWorldMatrix, t.name.StartsWith("console_")); n++; }
        if (n == 0) Debug.LogError("[DF] Control A: nada que copiar en " + c); else Debug.Log($"[DF] Control A: {n} piezas copiadas");
    }
    static void CopiarMalla(Transform[] all, string nombre, Vector3 at, Quaternion giro)
    {
        var t = all.FirstOrDefault(q => q.name == nombre && q.GetComponent<MeshRenderer>() != null); if (t == null) { Debug.LogError("[DF] Control A: falta " + nombre); return; }
        var b = t.GetComponent<MeshRenderer>().bounds; var pie = new Vector3(b.center.x, b.min.y, b.center.z); Clon(t, Matrix4x4.Translate(at) * Matrix4x4.Rotate(giro) * Matrix4x4.Translate(-pie) * t.localToWorldMatrix, true);
    }
    static void Clon(Transform t, Matrix4x4 m, bool col)
    {
        var go = new GameObject(t.name + "_A"); go.transform.SetParent(root, false); go.transform.SetPositionAndRotation(m.GetColumn(3), m.rotation); go.transform.localScale = m.lossyScale;
        go.AddComponent<MeshFilter>().sharedMesh = t.GetComponent<MeshFilter>().sharedMesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = t.GetComponent<MeshRenderer>().sharedMaterials; r.lightProbeUsage = LightProbeUsage.BlendProbes; if (col) go.AddComponent<BoxCollider>();
    }

    /// <summary>Une en una sola malla por material todo lo que no se toca (nada que cuelgue de un CA_* ni los modelos grandes).</summary>
    static void Fundir()
    {
        var por = new Dictionary<(Material, ShadowCastingMode), List<CombineInstance>>(); var quitar = new List<GameObject>(); int n = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = r.GetComponent<MeshFilter>(); if (mf.sharedMesh == null || mf.sharedMesh.vertexCount > 1200) continue; bool ca = false; for (var p = r.transform; p != null && p != root; p = p.parent) ca |= p.name.StartsWith("CA_"); if (ca) continue;
            var ms = r.sharedMaterials; for (int s = 0; s < mf.sharedMesh.subMeshCount && s < ms.Length; s++) { var k = (ms[s], r.shadowCastingMode); if (!por.TryGetValue(k, out var l)) por[k] = l = new List<CombineInstance>(); l.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = r.transform.localToWorldMatrix }); }
            quitar.Add(r.gameObject); n++;
        }
        var nuevas = new List<Transform>();
        foreach (var kv in por)
        {
            var me = new Mesh { name = "ca_" + kv.Key.Item1.name, indexFormat = IndexFormat.UInt32 }; me.CombineMeshes(kv.Value.ToArray(), true, true); me.RecalculateBounds(); if (me.vertexCount < 3) Debug.LogError("[DF] Control A: malla vacía " + me.name);
            var t = Objeto("ControlA_" + kv.Key.Item1.name, kv.Key.Item1, me, false); t.GetComponent<Renderer>().shadowCastingMode = kv.Key.Item2; nuevas.Add(t);
        }
        foreach (var g in quitar) { if (g == null) continue; if (g.GetComponent<Collider>() != null || g.transform.childCount > 0) { Object.DestroyImmediate(g.GetComponent<MeshRenderer>()); Object.DestroyImmediate(g.GetComponent<MeshFilter>()); } else Object.DestroyImmediate(g); }
        foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t != null && t != root && t.childCount == 0 && t.GetComponents<Component>().Length == 1 && !t.name.StartsWith("CA_")).ToArray()) Object.DestroyImmediate(t.gameObject);
        Debug.Log($"[DF] Control A: {n} piezas fundidas en {nuevas.Count}; quedan {root.GetComponentsInChildren<Renderer>(true).Length} dibujos");
    }

    // ------------------------------------------------------------------ Fotos
    public static void FotosControlA()
    {
        Directory.CreateDirectory("Capturas"); EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity"); var luces = StationTransform("CA_luces"); luces.gameObject.SetActive(true);
        var t = new[] { ("1_puerta", new Vector3(-5.6f, 1.95f, 34.0f), new Vector3(-1.2f, 1.2f, 37.2f)), ("2_mesa", new Vector3(-0.7f, 2.0f, 36.0f), new Vector3(-0.5f, 1.35f, 33.2f)), ("3_escenario", new Vector3(1.2f, 2.02f, 34.92f), new Vector3(1.15f, 1.3f, 33.6f)), ("4_ordenador", new Vector3(-1.2f, 1.95f, 37.3f), new Vector3(-1.3f, 1.25f, 39.5f)), ("5_coro", new Vector3(1.0f, 1.95f, 36.7f), new Vector3(3.3f, 1.55f, 36.1f)), ("6_impresora", new Vector3(-3.6f, 1.95f, 37.0f), new Vector3(-5.2f, 1.1f, 39.4f)), ("7_techo", new Vector3(-1.4f, 1.5f, 38.3f), HuecoKila), ("8_desde_estudio", new Vector3(-0.4f, 1.7f, 27.5f), new Vector3(-1.2f, 1.7f, 33.3f)), ("9_puerta_fuera", new Vector3(-4.6f, 1.6f, 29.6f), new Vector3(-5.7f, 1.4f, 33.3f)), ("11_regidor", new Vector3(1.37f, 2.05f, 34.85f), new Vector3(1.37f, 1.2f, 33.9f)), ("12_estudio", new Vector3(-3.2f, 1.9f, 24.6f), new Vector3(-1.4f, 1.6f, 33.3f)), ("10_fondo", new Vector3(-2.2f, 1.95f, 34.7f), new Vector3(1.6f, 1.2f, 39.4f)) };
        var lente = new MaterialPropertyBlock(); for (int i = 0; i < 3; i++) { var l = StationTransform("CA_lente" + i); lente.SetColor("_EmissiveColor", new Color(1f, 0.9f, 0.7f) * DFLight.EmissionNits(3f)); l.GetComponent<Renderer>().SetPropertyBlock(lente); }
        var loc = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/locutor.fbx"), new Vector3(0.06f, 0.5f, 22.35f), Quaternion.identity);
        var ojo = new Vector3(1.2f, 2.02f, 34.92f); var mira = new Vector3(0.06f, 1.75f, 22.4f);
        DFControlMedir.Foto("Capturas/sala_a_", new[] { ("loc_mesa", ojo, mira) }, false, 60f); DFControlMedir.Foto("Capturas/sala_a_", new[] { ("loc_zoom", ojo, mira) }, false, 26f);
        DFControlMedir.Foto("Capturas/sala_a_", new[] { ("focos", new Vector3(-1.6f, 1.7f, 28.6f), new Vector3(-0.4f, 2.7f, 33.2f)) }, false); DFControlMedir.Foto("Capturas/sala_a_obra_", new[] { ("focos", new Vector3(-1.6f, 2.2f, 30.6f), new Vector3(-0.6f, 3.3f, 33.2f)), ("cuadro", new Vector3(1.9f, 1.95f, 37.0f), new Vector3(3.3f, 1.6f, 37.3f)), ("sillas", new Vector3(-0.4f, 2.1f, 36.9f), new Vector3(-0.2f, 0.7f, 34.3f)), ("mezclas", new Vector3(-2.3f, 2.05f, 35.1f), new Vector3(-2.3f, 1.35f, 33.7f)), ("regidor", new Vector3(1.37f, 2.05f, 35.05f), new Vector3(1.37f, 1.3f, 33.8f)), ("suelo", new Vector3(-1.2f, 0.52f, 36.2f), new Vector3(0.9f, 0.4f, 35.2f)), ("papel", new Vector3(1.2f, 2.0f, 37.2f), new Vector3(1.6f, 0.34f, 38.1f)), ("suelo2", new Vector3(1.0f, 0.52f, 36.9f), new Vector3(1.2f, 0.42f, 39.2f)), ("mz_canales", new Vector3(-1.1f, 1.85f, 34.6f), new Vector3(-1.15f, 1.35f, 33.75f)), ("mz_parche", new Vector3(-3.3f, 1.85f, 34.6f), new Vector3(-3.35f, 1.35f, 33.75f)), ("silla_pc", new Vector3(-2.4f, 1.8f, 36.9f), new Vector3(-0.5f, 0.8f, 38.4f)) }, true);
        DFControlMedir.Foto("Capturas/sala_a_", new[] { ("agujero", new Vector3(-1.3f, 1.95f, 35.4f), new Vector3(-1.6f, 3.75f, 36.8f)), ("agujero2", new Vector3(-1.1f, 1.95f, 37.3f), new Vector3(-1.5f, 3.9f, 36.4f)), ("extintor", new Vector3(1.5f, 1.9f, 37.9f), new Vector3(3.2f, 0.95f, 38.0f)), ("pc_cerca", new Vector3(-1.75f, 1.62f, 38.1f), new Vector3(-1.1f, 1.22f, 39.1f)), ("pc_lado", new Vector3(-0.35f, 1.5f, 38.25f), new Vector3(-1.1f, 1.2f, 39.15f)) }, true); DFControlMedir.Foto("Capturas/sala_a_", t, false); DFControlMedir.Foto("Capturas/sala_a_obra_", t, true);
        Debug.Log("[DF] fotos de la sala A");
    }
}
