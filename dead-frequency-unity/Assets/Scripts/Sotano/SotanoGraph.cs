// Sótano: grafo de puntos de paso (lo monta el editor, DFSotanoBuild). Sin NavMesh: A* sobre los nodos.
//  Room   centro de una sala (patrulla)
//  Pass   paso de puerta o tramo de pasillo
//  Corner esquina: antes de doblarla, El Oyente se asoma (peek = hacia dónde mira)
//  Hide   escondite (taquilla, hueco): lo revisa cuando busca; peek = hacia dentro
//  Low    tramo de techo bajo (tiene que agacharse)
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public static class SotanoGraph
    {
        static SotanoNode[] _all;
        public static SotanoNode[] All
        {
            get
            {
                if (_all == null || _all.Length == 0 || _all[0] == null) _all = Object.FindObjectsByType<SotanoNode>(FindObjectsSortMode.InstanceID);
                return _all;
            }
        }

        public static SotanoNode Nearest(Vector3 p, bool needSight = true, int wallMask = ~0, bool skipHide = false)
        {
            SotanoNode best = null; float bd = float.MaxValue;
            foreach (var n in All)
            {
                if (skipHide && n.kind == NodeKind.Hide) continue;
                float d = (n.Pos - p).sqrMagnitude;
                if (d >= bd) continue;
                if (needSight)
                {
                    Vector3 a = p + Vector3.up * 0.5f, b = n.Pos + Vector3.up * 0.5f;
                    if (Physics.Linecast(a, b, wallMask, QueryTriggerInteraction.Ignore)) continue;
                }
                bd = d; best = n;
            }
            if (best == null && needSight) return Nearest(p, false, wallMask, skipHide);
            return best;
        }

        /// <summary>A*: lista de nodos desde 'from' hasta 'to' (ambos incluidos). Null si no hay camino.</summary>
        public static List<SotanoNode> Path(SotanoNode from, SotanoNode to)
        {
            if (from == null || to == null) return null;
            var open = new List<SotanoNode> { from };
            var came = new Dictionary<SotanoNode, SotanoNode>();
            var g = new Dictionary<SotanoNode, float> { [from] = 0f };
            var f = new Dictionary<SotanoNode, float> { [from] = Vector3.Distance(from.Pos, to.Pos) };
            var closed = new HashSet<SotanoNode>();
            while (open.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < open.Count; i++) if (f[open[i]] < f[open[bi]]) bi = i;
                var cur = open[bi];
                if (cur == to)
                {
                    var path = new List<SotanoNode> { cur };
                    while (came.TryGetValue(cur, out var prev)) { cur = prev; path.Insert(0, cur); }
                    return path;
                }
                open.RemoveAt(bi);
                closed.Add(cur);
                foreach (var nb in cur.links)
                {
                    if (nb == null || closed.Contains(nb)) continue;
                    float cost = Vector3.Distance(cur.Pos, nb.Pos) * (nb.kind == NodeKind.Low ? 1.6f : 1f);
                    float ng = g[cur] + cost;
                    if (g.TryGetValue(nb, out var og) && ng >= og) continue;
                    came[nb] = cur; g[nb] = ng; f[nb] = ng + Vector3.Distance(nb.Pos, to.Pos);
                    if (!open.Contains(nb)) open.Add(nb);
                }
            }
            return null;
        }

        public static float PathLength(List<SotanoNode> p)
        {
            if (p == null) return float.MaxValue;
            float L = 0f;
            for (int i = 1; i < p.Count; i++) L += Vector3.Distance(p[i - 1].Pos, p[i].Pos);
            return L;
        }

        public static void Reset() { _all = null; }
    }
}


