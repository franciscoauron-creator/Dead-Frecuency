// Busca caras que parpadean (dos superficies en el mismo plano, a menos de 4 mm, mirando al mismo lado y solapadas).
//   u.ps1 -Methods DFParpadeo.Archivo   → Capturas/parpadeo_<escena>.txt
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFParpadeo
{
    public static readonly Bounds SalaArchivo = new Bounds { min = new Vector3(-3.7f, -0.2f, 10.3f), max = new Vector3(3.55f, 4.2f, 17.7f) };
    const float Cerca = 0.004f;
    class Tri { public Renderer r; public int sub; public Vector3 a, b, c, n; public float d; }

    public static void Archivo()
    {
        Directory.CreateDirectory("Capturas");
        foreach (var e in new[] { "Noche", "Paseo" })
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{e}.unity");
            var l = Buscar(SalaArchivo);
            File.WriteAllLines($"Capturas/parpadeo_{e}.txt", l);
            Debug.Log($"[DF] Parpadeo {e}: {l.Count} parejas");
        }
    }

    /// <summary>La vista de la cámara 2 con micromovimientos: foto y mapa de lo que cambia → Pruebas_probador/parpadeo/&lt;DF_TAG&gt;_*.png.</summary>
    public static void Vista()
    {
        const int W = 1280, H = 720; string dir = "Pruebas_probador/parpadeo/" + (System.Environment.GetEnvironmentVariable("DF_TAG") ?? "antes") + "_"; Directory.CreateDirectory("Pruebas_probador/parpadeo");
        EditorSceneManager.OpenScene("Assets/Scenes/Noche.unity");
        Transform T(string n) => Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).FirstOrDefault(t => t.name == n);
        Vector3 ojo = T("CCTV_archivo").position; var tel = T("Curtain_archivo_left"); var inf = new List<string>();
        foreach (var n in new[] { "Curtain_archivo_left", "Curtain_archivo_right" }) foreach (var r in T(n).GetComponentsInChildren<Renderer>(true)) inf.Add($"{n}/{r.name} [{r.sharedMaterial.name}] {r.bounds.min:F3} .. {r.bounds.max:F3}");
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude)) if (r.enabled && r.bounds.Intersects(new Bounds(tel.position, new Vector3(3f, 6f, 1.2f))) && r.bounds.size.magnitude < 12f) inf.Add($"cerca: {r.name} [{(r.sharedMaterial != null ? r.sharedMaterial.name : "-")}] {r.bounds.min:F3} .. {r.bounds.max:F3}");
        inf.Insert(0, $"ojo {ojo:F3} telon {tel.position:F3} {tel.rotation.eulerAngles:F0}");
        File.WriteAllLines(dir + "piezas.txt", inf);
        var go = new GameObject("FotoCam"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        DeadFrequency.DFRender.SetupPlayerCamera(cam);
        var lg = new GameObject("Obra"); lg.transform.SetParent(go.transform, false); var l = DeadFrequency.DFLight.Add(lg, LightType.Point, 2f); l.range = 18f;
        var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        foreach (var (nombre, mira, fov) in new[] { ("general", new Vector3(-1.5f, 1.2f, 17.5f), 78f), ("telon", tel.position, 34f), ("telon_abajo", new Vector3(tel.position.x, 0.4f, tel.position.z), 16f), ("telon_d", T("Curtain_archivo_right").position, 34f) })
        {
            cam.fieldOfView = fov; Color32[] mn = null, mx = null;
            for (int k = 0; k < 10; k++)
            {
                go.transform.SetPositionAndRotation(ojo + new Vector3(0.0007f * k, 0.0004f * k, 0f), Quaternion.LookRotation(mira - ojo));
                for (int f = 0; f < (k == 0 ? 8 : 2); f++) cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); if (k == 0) File.WriteAllBytes(dir + nombre + ".jpg", tex.EncodeToJPG(90));
                var px = tex.GetPixels32(); if (mn == null) { mn = (Color32[])px.Clone(); mx = (Color32[])px.Clone(); continue; }
                for (int i = 0; i < px.Length; i++) { mn[i] = Color32.Lerp(mn[i], new Color32((byte)Mathf.Min(mn[i].r, px[i].r), (byte)Mathf.Min(mn[i].g, px[i].g), (byte)Mathf.Min(mn[i].b, px[i].b), 255), 1f); mx[i] = new Color32((byte)Mathf.Max(mx[i].r, px[i].r), (byte)Mathf.Max(mx[i].g, px[i].g), (byte)Mathf.Max(mx[i].b, px[i].b), 255); }
            }
            int malos = 0; var o = new Color32[mn.Length];
            for (int i = 0; i < o.Length; i++) { int d = Mathf.Max(mx[i].r - mn[i].r, Mathf.Max(mx[i].g - mn[i].g, mx[i].b - mn[i].b)); if (d > 30) malos++; byte v = (byte)Mathf.Min(255, d * 4); o[i] = new Color32(v, v, v, 255); }
            tex.SetPixels32(o); tex.Apply(); File.WriteAllBytes(dir + nombre + "_cambia.jpg", tex.EncodeToJPG(90)); Debug.Log($"[DF] Parpadeo {nombre}: {malos} píxeles cambian");
        }
        RenderTexture.active = null;
    }

    public static List<string> Buscar(Bounds zona)
    {
        var caras = new Dictionary<(int, int, int, int), List<Tri>>();
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (!r.enabled || !r.bounds.Intersects(zona)) continue;
            var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null; if (m == null) continue;
            var v = m.vertices.Select(p => r.transform.TransformPoint(p)).ToArray(); bool gira = r.transform.localToWorldMatrix.determinant < 0f;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], n = Vector3.Cross(b - a, c - a) * (gira ? -1f : 1f);
                    if (n.magnitude < 2e-4f) continue;   // menos de 1 cm²
                    var bb = new Bounds(a, Vector3.zero); bb.Encapsulate(b); bb.Encapsulate(c); if (!bb.Intersects(zona)) continue;
                    n.Normalize(); var x = new Tri { r = r, sub = s, a = a, b = b, c = c, n = n, d = Vector3.Dot(n, a) };
                    var k = (Mathf.RoundToInt(n.x * 20), Mathf.RoundToInt(n.y * 20), Mathf.RoundToInt(n.z * 20), Mathf.FloorToInt(x.d / 0.02f));
                    if (!caras.TryGetValue(k, out var l)) caras[k] = l = new List<Tri>(); l.Add(x);
                }
            }
        }
        var res = new Dictionary<string, (float area, Bounds b, float sep)>();
        foreach (var kv in caras)
        {
            var otros = new List<Tri>(kv.Value); if (caras.TryGetValue((kv.Key.Item1, kv.Key.Item2, kv.Key.Item3, kv.Key.Item4 + 1), out var sig)) otros.AddRange(sig);
            for (int i = 0; i < kv.Value.Count; i++) for (int j = i + 1; j < otros.Count; j++)
            {
                Tri p = kv.Value[i], q = otros[j]; float sep = Mathf.Abs(Vector3.Dot(p.n, q.a - p.a));
                if (sep > Cerca || Vector3.Dot(p.n, q.n) < 0.9995f) continue;
                var poly = Recorte(p, q); if (poly.Count < 3) continue;
                float ar = 0f; var bb = new Bounds(poly[0], Vector3.zero);
                for (int k = 1; k < poly.Count; k++) { bb.Encapsulate(poly[k]); if (k > 1) ar += Vector3.Cross(poly[k - 1] - poly[0], poly[k] - poly[0]).magnitude * 0.5f; }
                if (ar < 5e-4f || !zona.Contains(bb.center)) continue;
                string Nom(Tri t) => $"{t.r.name}[{(t.sub < t.r.sharedMaterials.Length && t.r.sharedMaterials[t.sub] != null ? t.r.sharedMaterials[t.sub].name : "-")}]";
                string A = Nom(p), B = Nom(q); if (string.CompareOrdinal(A, B) > 0) (A, B) = (B, A);
                string key = $"{A} | {B} | n={p.n:F1}";
                if (res.TryGetValue(key, out var o)) { o.b.Encapsulate(bb); res[key] = (o.area + ar, o.b, Mathf.Min(o.sep, sep)); } else res[key] = (ar, bb, sep);
            }
        }
        return res.OrderByDescending(x => x.Value.area).Select(x => $"{x.Value.area * 1e4f:F0} cm2\tsep {x.Value.sep * 1000f:F1} mm\t{x.Key}\t{x.Value.b.min:F2} .. {x.Value.b.max:F2}").ToList();
    }

    /// <summary>Parte común de dos triángulos del mismo plano (Sutherland-Hodgman).</summary>
    static List<Vector3> Recorte(Tri p, Tri q)
    {
        var pol = new List<Vector3> { q.a, q.b, q.c }; var t = new[] { p.a, p.b, p.c };
        for (int e = 0; e < 3 && pol.Count > 0; e++)
        {
            Vector3 a = t[e], dentro = Vector3.Cross(p.n, t[(e + 1) % 3] - a).normalized; if (Vector3.Dot(dentro, t[(e + 2) % 3] - a) < 0f) dentro = -dentro;
            var s = new List<Vector3>();
            for (int i = 0; i < pol.Count; i++)
            {
                Vector3 u = pol[i], w = pol[(i + 1) % pol.Count]; float du = Vector3.Dot(u - a, dentro), dw = Vector3.Dot(w - a, dentro);
                if (du >= 0f) s.Add(u);
                if (du >= 0f != dw >= 0f) s.Add(Vector3.Lerp(u, w, du / (du - dw)));
            }
            pol = s;
        }
        return pol;
    }
}
