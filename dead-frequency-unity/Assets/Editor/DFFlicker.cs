using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Z-fighting (texturas que parpadean): caras de mallas distintas en el mismo plano (≤ 3 mm), mirando hacia el
/// mismo lado y solapadas. Find() devuelve las parejas; Report() las vuelca a dfflicker.txt (batchmode).</summary>
public static class DFFlicker
{
    public struct Hit { public Renderer a, b; public Vector3 normal; public float area; public Vector3 at; }

    struct Tri { public int ri; public Renderer r; public Vector3 n, c; public float d; public Bounds b; public float area; }

    public static List<Hit> Find(GameObject root, float minArea = 0.004f, float tol = 0.003f)
    {
        var tris = new List<Tri>();
        int rIndex = 0;
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            rIndex++;
            var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var M = r.transform.localToWorldMatrix;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 p0 = M.MultiplyPoint3x4(v[t[i]]), p1 = M.MultiplyPoint3x4(v[t[i + 1]]), p2 = M.MultiplyPoint3x4(v[t[i + 2]]);
                Vector3 cr = Vector3.Cross(p1 - p0, p2 - p0);
                float area = cr.magnitude * 0.5f;
                if (area < minArea) continue;
                var n = cr.normalized;
                var b = new Bounds(p0, Vector3.zero); b.Encapsulate(p1); b.Encapsulate(p2);
                tris.Add(new Tri { ri = rIndex, r = r, n = n, d = Vector3.Dot(n, p0), c = (p0 + p1 + p2) / 3f, b = b, area = area });
            }
        }
        // Cubos por normal redondeada y distancia al origen a 1 cm (se mira también el cubo vecino en distancia).
        var buckets = new Dictionary<(int, int, int, int), List<int>>();
        (int, int, int, int) Key(Tri x, int dd) => (Mathf.RoundToInt(x.n.x * 20), Mathf.RoundToInt(x.n.y * 20), Mathf.RoundToInt(x.n.z * 20), Mathf.FloorToInt(x.d * 100) + dd);
        for (int i = 0; i < tris.Count; i++)
        {
            var k = Key(tris[i], 0);
            if (!buckets.TryGetValue(k, out var l)) buckets[k] = l = new List<int>();
            l.Add(i);
        }
        var found = new Dictionary<(int, int), Hit>();
        for (int i = 0; i < tris.Count; i++)
            for (int dd = -1; dd <= 1; dd++)
            {
                if (!buckets.TryGetValue(Key(tris[i], dd), out var l)) continue;
                foreach (int j in l)
                {
                    if (j <= i) continue;
                    Tri A = tris[i], B = tris[j];
                    if (A.r == B.r || Vector3.Dot(A.n, B.n) < 0.995f || Mathf.Abs(A.d - B.d) > tol) continue;
                    var ba = A.b; ba.Expand(-0.002f);
                    if (!ba.Intersects(B.b)) continue;
                    int ia = A.ri, ib = B.ri;
                    var key = ia < ib ? (ia, ib) : (ib, ia);
                    found.TryGetValue(key, out var h);
                    h.a = A.r; h.b = B.r; h.normal = A.n; h.area += Mathf.Min(A.area, B.area); h.at = A.c;
                    found[key] = h;
                }
            }
        return found.Values.OrderByDescending(h => h.area).ToList();
    }

    public static void Report()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
        var sb = new StringBuilder();
        int n = 0;
        foreach (var root in roots)
            foreach (var h in Find(root, 0.004f, 0.01f))
            {
                n++;
                sb.AppendLine($"{h.area:F3} m2 d={Mathf.Abs(Vector3.Dot(h.normal, h.a.bounds.center - h.b.bounds.center)):F3} | {h.a.name} [{h.a.sharedMaterial?.name}] <> {h.b.name} [{h.b.sharedMaterial?.name}] | n {h.normal:F2} en {h.at:F2}");
            }
        File.WriteAllText("dfflicker.txt", sb.ToString());
        Debug.Log("[DF] Z-fighting: " + n + " parejas");
    }
}
