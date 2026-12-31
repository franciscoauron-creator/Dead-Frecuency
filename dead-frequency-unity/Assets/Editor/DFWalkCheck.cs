using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Paseo: qué tiene delante cada punto (4 direcciones) y qué puntos se alcanzan andando desde el jugador
/// (relleno por rejilla de 20 cm con la cápsula del jugador). Escribe Capturas/delante.txt y Capturas/alcance.txt
/// </summary>
public static class DFWalkCheck
{
    const float Cell = 0.2f;

    /// <summary>Recorre en línea recta desde cada antesala/pasillo y apunta qué choca con la cápsula.</summary>
    public static void Probe()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var player = GameObject.Find("Jugador");
        if (player != null) player.SetActive(false);
        var puertaA = GameObject.Find("CA_puerta"); if (puertaA != null) puertaA.SetActive(false);   // la sala de control del Estudio A se mide con su puerta abierta
        Physics.SyncTransforms();
        var rows = new List<string>();
        foreach (var s in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Spawn_")).OrderBy(t => t.name))
            for (int k = 0; k < 4; k++)
            {
                var dir = Quaternion.Euler(0, k * 90f, 0) * Vector3.forward;
                for (float d = 0; d < 6f; d += 0.2f)
                {
                    var p = s.position + dir * d;
                    var hits = Physics.RaycastAll(p + Vector3.up * 2.4f, Vector3.down, 3f);
                    float fy = hits.Length > 0 ? hits.Min(h => h.point.y) : float.NaN;
                    var b = new Vector3(p.x, (float.IsNaN(fy) ? 0 : fy) + 0.3f, p.z);
                    var cols = Physics.OverlapCapsule(b, b + Vector3.up * 1.05f, 0.22f, ~0, QueryTriggerInteraction.Ignore);
                    if (float.IsNaN(fy) || fy > 0.3f || fy < -0.3f || cols.Length > 0)
                    {
                        rows.Add($"{s.name}_{k}\ta {d:F1} m: suelo={fy:F2} choca={string.Join(",", cols.Select(c => c.name))}");
                        break;
                    }
                }
            }
        File.WriteAllLines("Capturas/sonda.txt", rows);
    }

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var player = GameObject.Find("Jugador");
        if (player != null) player.SetActive(false);
        var puertaA = GameObject.Find("CA_puerta"); if (puertaA != null) puertaA.SetActive(false);   // la sala de control del Estudio A se mide con su puerta abierta
        Physics.SyncTransforms();
        var spawns = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Spawn_")).OrderBy(t => t.name).ToList();

        var rows = new List<string>();
        foreach (var s in spawns)
        {
            for (int k = 0; k < 4; k++)
            {
                var dir = Quaternion.Euler(0, k * 90f, 0) * Vector3.forward;
                string hit = Physics.Raycast(s.position + Vector3.up, dir, out var h, 30f) ? $"{h.collider.name} a {h.distance:F2} m" : "nada";
                rows.Add($"{s.name}_{k}\t{hit}");
            }
        }
        File.WriteAllLines("Capturas/delante.txt", rows);

        // Relleno desde el jugador.
        Vector3 start = player != null ? player.transform.position : spawns.First(t => t.name == "Spawn_oficina").position;
        var walk = new Dictionary<Vector2Int, bool>();
        bool Walkable(Vector2Int c)
        {
            if (walk.TryGetValue(c, out var w)) return w;
            var p = new Vector3(c.x * Cell, 0, c.y * Cell);
            var hits = Physics.RaycastAll(p + Vector3.up * 2.4f, Vector3.down, 3f);
            w = false;
            if (hits.Length > 0)
            {
                float fy = hits.Min(h => h.point.y);
                if (fy < 0.3f && fy > -0.3f)
                {
                    var b = new Vector3(p.x, fy + 0.3f, p.z);
                    w = !Physics.CheckCapsule(b, b + Vector3.up * 1.05f, 0.22f, ~0, QueryTriggerInteraction.Ignore);
                }
            }
            walk[c] = w;
            return w;
        }
        var origin = new Vector2Int(Mathf.RoundToInt(start.x / Cell), Mathf.RoundToInt(start.z / Cell));
        var seen = new HashSet<Vector2Int>();
        var q = new Queue<Vector2Int>();
        if (Walkable(origin)) { q.Enqueue(origin); seen.Add(origin); }
        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (q.Count > 0 && seen.Count < 200000)
        {
            var c = q.Dequeue();
            foreach (var d in dirs)
            {
                var n = c + d;
                if (seen.Contains(n) || !Walkable(n)) continue;
                seen.Add(n);
                q.Enqueue(n);
            }
        }
        var res = new List<string> { $"inicio {start} transitable={Walkable(origin)} celdas alcanzadas={seen.Count}" };
        // Barreras finas (≤ 1,2 m) entre lo alcanzado y zonas transitables no alcanzadas: qué objetos las forman.
        var barrier = new Dictionary<string, int>();
        var where = new Dictionary<string, Vector3>();
        foreach (var c in seen.ToList())
            foreach (var d in dirs)
            {
                var blocked = new List<Vector2Int>();
                for (int k = 1; k <= 6; k++)
                {
                    var n = c + d * k;
                    if (seen.Contains(n)) break;
                    if (Walkable(n))
                    {
                        if (blocked.Count == 0) break;
                        foreach (var bc in blocked)
                        {
                            var p = new Vector3(bc.x * Cell, 0.3f, bc.y * Cell);
                            foreach (var col in Physics.OverlapCapsule(p, p + Vector3.up * 1.05f, 0.22f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                barrier[col.name] = barrier.TryGetValue(col.name, out var v) ? v + 1 : 1;
                                where[col.name] = col.bounds.center;
                            }
                        }
                        break;
                    }
                    blocked.Add(n);
                }
            }
        foreach (var kv in barrier.OrderByDescending(k => k.Value)) res.Add($"BARRERA {kv.Key} x{kv.Value} en {where[kv.Key]:F2}");
        foreach (var s in spawns)
        {
            var sc = new Vector2Int(Mathf.RoundToInt(s.position.x / Cell), Mathf.RoundToInt(s.position.z / Cell));
            bool ok = false;
            for (int dx = -3; dx <= 3 && !ok; dx++)
                for (int dz = -3; dz <= 3 && !ok; dz++)
                    ok = seen.Contains(sc + new Vector2Int(dx, dz));
            res.Add($"{s.name}\t{(ok ? "SE LLEGA" : "NO SE LLEGA")}");
        }
        File.WriteAllLines("Capturas/alcance.txt", res);

        // Mapa en texto (celda de 40 cm): o alcanzado · . transitable sin alcanzar · # bloqueado · letra = punto del paseo.
        var st = GameObject.Find("Estacion");
        var bb = new Bounds(st.transform.position, Vector3.zero);
        foreach (var r in st.GetComponentsInChildren<MeshRenderer>()) if (r.bounds.size.magnitude < 60f) bb.Encapsulate(r.bounds);
        var map = new List<string> { $"x {bb.min.x:F1}..{bb.max.x:F1}  z {bb.max.z:F1} (arriba) .. {bb.min.z:F1} (abajo)" };
        var marks = new Dictionary<Vector2Int, char>();
        var legend = new List<string>();
        for (int i = 0; i < spawns.Count; i++)
        {
            char ch = (char)('A' + i);
            marks[new Vector2Int(Mathf.RoundToInt(spawns[i].position.x / 0.4f), Mathf.RoundToInt(spawns[i].position.z / 0.4f))] = ch;
            legend.Add($"{ch}={spawns[i].name.Substring(6)} {spawns[i].position:F1}");
        }
        for (float z = bb.max.z; z >= bb.min.z; z -= 0.4f)
        {
            var sb = new System.Text.StringBuilder();
            for (float x = bb.min.x; x <= bb.max.x; x += 0.4f)
            {
                var m = new Vector2Int(Mathf.RoundToInt(x / 0.4f), Mathf.RoundToInt(z / 0.4f));
                if (marks.TryGetValue(m, out var ch)) { sb.Append(ch); continue; }
                var c = new Vector2Int(Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(z / Cell));
                sb.Append(seen.Contains(c) ? 'o' : Walkable(c) ? '.' : '#');
            }
            map.Add(sb.ToString());
        }
        map.AddRange(legend);
        File.WriteAllLines("Capturas/mapa.txt", map);
        Debug.Log("[DF] alcance: " + string.Join(" | ", res));
    }
}
