using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Planta de la estación para el minimapa del CCTV (02-12-2026): sale de la geometría real del paseo, no a ojo.
/// Rejilla de 20 cm: una celda es suelo si un rayo hacia abajo encuentra suelo a la altura de la planta baja y no hay
/// pared a la altura del pecho. Se rellena desde la oficina (solo lo conectado) y se guardan los BORDES como contorno.
///   Unity -batchmode -quit -projectPath . -executeMethod DFMinimapBake.Run
/// Escribe Assets/Resources/UI/minimapa_planta.png (contorno blanco sobre transparente) y minimapa_planta.txt
/// (límites del mundo y la posición real de cada cámara y de la oficina).
/// </summary>
public static class DFMinimapBake
{
    const float Cell = 0.2f;

    // Sala de cada cámara → objeto que marca su sitio en la planta (los Spawn_* del FBX).
    static readonly (string id, string spawn)[] Cams =
    {
        ("1A", "Spawn_estudio_butacas"), ("1B", "Spawn_control"), ("1C", "Spawn_vestibulo"), ("2", "Spawn_archivo"),
        ("3A", "Spawn_pasillo_o_c"), ("3B", "Spawn_pasillo_o_s"), ("4A", "Spawn_pasillo_e_n"), ("4B", "Spawn_pasillo_e_s"),
        ("5", "Spawn_antena"), ("6", "Spawn_generador"), ("TU", "Spawn_oficina"),
    };

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var player = GameObject.Find("Jugador");
        if (player != null) player.SetActive(false);
        var puertaA = GameObject.Find("CA_puerta"); if (puertaA != null) puertaA.SetActive(false);   // la sala de control del Estudio A se mide con su puerta abierta
        Physics.SyncTransforms();
        var all = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
        Transform T(string n) => all.FirstOrDefault(t => t.name == n);

        var floor = new Dictionary<Vector2Int, bool>();
        bool Floor(Vector2Int c)
        {
            if (floor.TryGetValue(c, out var f)) return f;
            var p = new Vector3(c.x * Cell, 0f, c.y * Cell);
            f = false;
            var hits = Physics.RaycastAll(p + Vector3.up * 2.4f, Vector3.down, 3f);
            if (hits.Length > 0)
            {
                float fy = hits.Min(h => h.point.y);
                // Suelo de la planta baja y sin pared a la altura del pecho (los muebles no cuentan: radio fino y alto).
                if (fy < 0.35f && fy > -0.35f)
                    f = !Physics.CheckCapsule(new Vector3(p.x, 1.6f, p.z), new Vector3(p.x, 2.0f, p.z), 0.05f, ~0, QueryTriggerInteraction.Ignore);
            }
            floor[c] = f;
            return f;
        }

        Vector3 start = T("Spawn_oficina") != null ? T("Spawn_oficina").position : Vector3.zero;
        var origin = new Vector2Int(Mathf.RoundToInt(start.x / Cell), Mathf.RoundToInt(start.z / Cell));
        var seen = new HashSet<Vector2Int>();
        var q = new Queue<Vector2Int>();
        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        if (Floor(origin)) { seen.Add(origin); q.Enqueue(origin); }
        while (q.Count > 0 && seen.Count < 300000)
        {
            var c = q.Dequeue();
            foreach (var d in dirs)
            {
                var n = c + d;
                if (seen.Contains(n) || !Floor(n)) continue;
                seen.Add(n); q.Enqueue(n);
            }
        }
        // Las salas cuyo Spawn no se alcanzó (puertas cerradas en la escena) también se rellenan desde su Spawn.
        foreach (var t in all.Where(t => t.name.StartsWith("Spawn_")))
        {
            var o = new Vector2Int(Mathf.RoundToInt(t.position.x / Cell), Mathf.RoundToInt(t.position.z / Cell));
            if (seen.Contains(o) || !Floor(o)) continue;
            seen.Add(o); q.Enqueue(o);
            while (q.Count > 0 && seen.Count < 300000)
            {
                var c = q.Dequeue();
                foreach (var d in dirs)
                {
                    var n = c + d;
                    if (seen.Contains(n) || !Floor(n)) continue;
                    seen.Add(n); q.Enqueue(n);
                }
            }
        }

        int minX = seen.Min(c => c.x) - 2, maxX = seen.Max(c => c.x) + 2, minY = seen.Min(c => c.y) - 2, maxY = seen.Max(c => c.y) + 2;
        int w = maxX - minX + 1, h = maxY - minY + 1;
        // Píxel (u, v): u crece hacia −x del mundo y v hacia −z (el estudio arriba, la oficina abajo, como el mapa de antes).
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color32[w * h];
        foreach (var c in seen)
        {
            bool edge = dirs.Any(d => !seen.Contains(c + d));
            int u = maxX - c.x, v = c.y - minY;   // en la textura, v=0 es abajo: z pequeño (la oficina) abajo
            px[v * w + u] = edge ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 18);
        }
        tex.SetPixels32(px);
        tex.Apply();
        Directory.CreateDirectory("Assets/Resources/UI");
        File.WriteAllBytes("Assets/Resources/UI/minimapa_planta.png", tex.EncodeToPNG());
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        var rows = new List<string> { string.Format(ci, "limites\t{0:F2}\t{1:F2}\t{2:F2}\t{3:F2}", minX * Cell, maxX * Cell, minY * Cell, maxY * Cell) };
        // (03-12-2026) Cada etiqueta CAM va dentro de la sala que esa cámara VIGILA, no en el Spawn (que puede caer en una
        // puerta o en una esquina): objetivo = centro de los Anchor_<sala>_* (donde se ponen los animatrónicos que enseña la
        // cámara); si no hay, el punto del suelo al que mira CCTV_<sala>; y si tampoco, el Spawn. Después se lleva al punto
        // más despejado de paredes cerca del objetivo y se separan las etiquetas que se solapen.
        var dist = WallDistance(seen, dirs);
        officeXZ = new Vector2(start.x, start.z);
        var marks = new List<(string id, Vector2 p)>();
        foreach (var (id, spawn) in Cams)
        {
            Vector2? target = null;
            string from = "";
            string room = RoomOf(id);
            if (room != null)
            {
                var anchors = all.Where(a => a.name.StartsWith("Anchor_" + room + "_")).ToList();
                if (anchors.Count > 0)
                {
                    Vector3 c = Vector3.zero; foreach (var a in anchors) c += a.position; c /= anchors.Count;
                    target = new Vector2(c.x, c.z); from = anchors.Count + " anchors";
                    // Mejor aún: el centro del suelo que la cámara ve de verdad (cono de 32° hacia los anchors, con línea de vista).
                    if (T("CCTV_" + room) is Transform cam)
                    {
                        Vector3 eye = cam.position, look = c - eye; look.y = 0f; look.Normalize();
                        Vector2 sum = Vector2.zero; int nv = 0;
                        foreach (var cell in seen)
                        {
                            var fp = new Vector3(cell.x * Cell, 0.15f, cell.y * Cell);
                            Vector3 to = fp - eye; Vector3 flat = new Vector3(to.x, 0f, to.z);
                            if (flat.magnitude < 0.8f || flat.magnitude > 14f || Vector3.Angle(flat, look) > 32f) continue;
                            if (InOffice(new Vector2(fp.x, fp.z))) continue;   // lo que se ve de la oficina por la puerta no cuenta
                            if (Physics.Linecast(eye, fp, out var lh) && (lh.point - fp).sqrMagnitude > 0.09f) continue;
                            sum += new Vector2(fp.x, fp.z); nv++;
                        }
                        if (nv > 20 && !InOffice(sum / nv)) { target = sum / nv; from = "suelo visible de CCTV_" + room + " (" + nv + " celdas)"; }
                        else if (InOffice(target.Value) || (new Vector2(c.x, c.z) - officeXZ).magnitude < 6f)
                        {
                            // Cámaras de las esquinas junto a las puertas: el sitio vigilado es el umbral, por fuera de la oficina.
                            Vector2 a2 = new Vector2(c.x, c.z), away = (a2 - officeXZ).normalized;
                            target = a2 + away * 1.0f; from += " (umbral, hacia fuera de la oficina)";
                        }
                    }
                }
                else if (T("CCTV_" + room) is Transform cam && Physics.Raycast(cam.position, cam.forward, out var hit, 30f) && hit.point.y < 0.5f)
                {
                    target = new Vector2(hit.point.x, hit.point.z); from = "mirada de CCTV_" + room;
                }
            }
            if (target == null && T(spawn) is Transform s) { target = new Vector2(s.position.x, s.position.z); from = spawn; }
            if (target == null) { Debug.LogWarning("[DF] minimapa: sin sitio para " + id); continue; }
            Vector2 p = id == "TU" ? target.Value : Roomiest(target.Value, seen, dist, 2.6f);
            marks.Add((id, p));
            Debug.Log(string.Format(ci, "[DF] minimapa: {0} ({1}) objetivo {2:F1},{3:F1} desde {4} → etiqueta {5:F1},{6:F1}", id, room, target.Value.x, target.Value.y, from, p.x, p.y));
        }
        // Separación: cada marca ocupa ~5 x 3 m de planta (34 x 20 px del minimapa a 720p).
        const float MW = 5.2f, MH = 3.0f;
        for (int it = 0; it < 60; it++)
        {
            bool moved = false;
            for (int a = 0; a < marks.Count; a++)
                for (int b = a + 1; b < marks.Count; b++)
                {
                    Vector2 d = marks[b].p - marks[a].p;
                    float ox = MW - Mathf.Abs(d.x), oz = MH - Mathf.Abs(d.y);
                    if (ox <= 0f || oz <= 0f) continue;
                    Vector2 push = ox < oz ? new Vector2(Mathf.Sign(d.x == 0f ? 1f : d.x) * ox * 0.5f, 0f) : new Vector2(0f, Mathf.Sign(d.y == 0f ? 1f : d.y) * oz * 0.5f);
                    if (marks[a].id != "TU") marks[a] = (marks[a].id, OnFloor(marks[a].p - push, marks[a].p, seen));
                    if (marks[b].id != "TU") marks[b] = (marks[b].id, OnFloor(marks[b].p + push, marks[b].p, seen));
                    moved = true;
                }
            if (!moved) break;
        }
        foreach (var (id, p) in marks)
        {
            rows.Add(string.Format(ci, "{0}\t{1:F2}\t{2:F2}", id, p.x, p.y));
            string under = Physics.Raycast(new Vector3(p.x, 2.4f, p.y), Vector3.down, out var h2, 3f) ? h2.collider.name : "(nada)";
            Debug.Log(string.Format(ci, "[DF] minimapa final: {0} en {1:F1},{2:F1} sobre «{3}»", id, p.x, p.y, under));
        }
        File.WriteAllLines("Assets/Resources/UI/minimapa_planta.txt", rows);
        AssetDatabase.Refresh();
        var imp = (TextureImporter)AssetImporter.GetAtPath("Assets/Resources/UI/minimapa_planta.png");
        imp.textureType = TextureImporterType.Default;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.alphaIsTransparency = true;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
        Debug.Log($"[DF] minimapa: {seen.Count} celdas, {w}x{h} px");
    }

    /// <summary>La oficina (alrededor de Spawn_oficina): ninguna etiqueta de cámara puede caer ahí, solo «TÚ».</summary>
    static Vector2 officeXZ;
    static bool InOffice(Vector2 xz) => (xz - officeXZ).magnitude < 4.2f;

    static string RoomOf(string id)
    {
        foreach (var c in DeadFrequency.CctvMap.Cameras) if (c.id == id) return c.room;
        return null;
    }

    static Vector2Int CellOf(Vector2 xz) => new Vector2Int(Mathf.RoundToInt(xz.x / Cell), Mathf.RoundToInt(xz.y / Cell));

    /// <summary>Distancia (en celdas) de cada celda de suelo a la pared más cercana.</summary>
    static Dictionary<Vector2Int, int> WallDistance(HashSet<Vector2Int> seen, Vector2Int[] dirs)
    {
        var d = new Dictionary<Vector2Int, int>();
        var q = new Queue<Vector2Int>();
        foreach (var c in seen) if (dirs.Any(k => !seen.Contains(c + k))) { d[c] = 0; q.Enqueue(c); }
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var k in dirs) { var n = c + k; if (seen.Contains(n) && !d.ContainsKey(n)) { d[n] = d[c] + 1; q.Enqueue(n); } }
        }
        return d;
    }

    /// <summary>Celda de suelo más despejada cerca del objetivo (sin salir de su sala: no cruza paredes).</summary>
    static Vector2 Roomiest(Vector2 target, HashSet<Vector2Int> seen, Dictionary<Vector2Int, int> dist, float radius)
    {
        Vector2Int start = CellOf(target);
        if (!seen.Contains(start))
        {
            float best = float.MaxValue;
            foreach (var c in seen) { float e = (new Vector2(c.x, c.y) * Cell - target).sqrMagnitude; if (e < best) { best = e; start = c; } }
        }
        // BFS limitado por el radio y sin pasar por puertas estrechas (celdas a menos de 0,4 m de pared).
        var visited = new HashSet<Vector2Int> { start };
        var q = new Queue<Vector2Int>(); q.Enqueue(start);
        Vector2Int bestC = start; float bestScore = float.MinValue;
        var dirs = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            Vector2 w = new Vector2(c.x, c.y) * Cell;
            float score = Mathf.Min(dist[c], 12) * Cell - 0.35f * (w - target).magnitude;
            if (score > bestScore) { bestScore = score; bestC = c; }
            foreach (var k in dirs)
            {
                var n = c + k;
                if (visited.Contains(n) || !seen.Contains(n) || dist[n] < 2 || InOffice(new Vector2(n.x, n.y) * Cell)) continue;
                if ((new Vector2(n.x, n.y) * Cell - target).magnitude > radius) continue;
                visited.Add(n); q.Enqueue(n);
            }
        }
        return new Vector2(bestC.x, bestC.y) * Cell;
    }

    /// <summary>Si el punto movido cae fuera del suelo, se queda donde estaba.</summary>
    static Vector2 OnFloor(Vector2 moved, Vector2 was, HashSet<Vector2Int> seen) => seen.Contains(CellOf(moved)) ? moved : was;
}