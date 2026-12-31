// Por dónde entra y sale el Coro (31-12-2026, fran: «quiero que no aparezca de la nada el Coro»).
// Busca cerca de su sitio un punto donde no se le vea NADA del cuerpo y al que se llegue sin atravesar paredes ni muebles, y da el
// camino. En las cámaras de la oficina vale también salirse de la imagen; en las noches 3D, que el jugador gira, solo quedar tapado.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class CoroCamino
    {
        const float Alto = 1.95f, Medio = 0.42f, Paso = 0.3f;
        static readonly RaycastHit[] hits = new RaycastHit[32];

        /// <summary>Desde dónde se mira. fov = 0: en todas direcciones (un jugador que gira). margen: grados de más alrededor de la imagen.</summary>
        public struct Ojo { public Vector3 pos; public Quaternion rot; public float fov, aspecto, margen; }

        /// <summary>¿Se ve algo del Coro puesto en 'pie'? Lo que no se dibuja y los cristales no tapan.</summary>
        public static bool SeVe(Ojo o, Vector3 pie)
        {
            Vector3 lado = Vector3.Cross(Vector3.up, StationFind.Flat(o.pos - pie).normalized) * Medio;
            foreach (float h in new[] { 0.8f, 0.5f, 1f, 0.25f, 0.05f })
                for (int k = 0; k < 5; k++)
                {
                    Vector3 q = pie + Vector3.up * Alto * h + lado * (k == 0 ? 0f : k == 1 ? -1f : k == 2 ? 1f : k == 3 ? -0.5f : 0.5f);
                    if (EnCuadro(o, q) && Libre(o.pos, q)) return true;
                }
            return false;
        }

        static bool EnCuadro(Ojo o, Vector3 q)
        {
            if (o.fov <= 0f) return true;
            Vector3 l = Quaternion.Inverse(o.rot) * (q - o.pos);
            if (l.z < 0.03f) return false;
            float v = o.fov * 0.5f, h = Mathf.Atan(Mathf.Tan(v * Mathf.Deg2Rad) * o.aspecto) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.Atan2(l.x, l.z)) * Mathf.Rad2Deg < h + o.margen && Mathf.Abs(Mathf.Atan2(l.y, l.z)) * Mathf.Rad2Deg < v + o.margen;
        }

        static bool Libre(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a; float l = d.magnitude;
            if (l < 0.05f) return true;
            int n = Physics.RaycastNonAlloc(a, d / l, hits, l, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (Tapa(hits[i].collider)) return false;
            return true;
        }

        static bool Tapa(Collider c)
        {
            if (c is CharacterController) return false;
            var r = c.GetComponent<Renderer>();
            if (r == null || !r.enabled) return false;
            foreach (var m in r.sharedMaterials)
                if (m != null && (m.renderQueue >= 2500 || (m.HasProperty("_AlphaCutoffEnable") && m.GetFloat("_AlphaCutoffEnable") > 0.5f))) return false;
            return true;
        }

        /// <summary>Metros que se pueden recorrer desde 'a' en esa dirección sin chocar y con suelo debajo.</summary>
        static float Recorre(Vector3 a, Vector3 dir, float max)
        {
            float libre = max;
            if (Physics.CapsuleCast(a + Vector3.up * 0.55f, a + Vector3.up * 1.6f, 0.26f, dir, out RaycastHit h, max, ~0, QueryTriggerInteraction.Ignore)) libre = h.distance - 0.03f;
            for (float d = Paso; d <= libre; d += Paso)
                if (!Physics.Raycast(a + dir * d + Vector3.up * 0.5f, Vector3.down, out RaycastHit s, 0.8f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(s.point.y - a.y) > 0.2f) return d - Paso;
            return libre;
        }

        /// <summary>Camino desde el sitio hasta donde no se le ve: [sitio, (esquina), escondite]. Null si no hay ninguno.</summary>
        public static List<Vector3> Busca(Ojo o, Vector3 sitio, float max, bool conEsquina)
        {
            var recto = Rayo(o, sitio, max, out float mejor, out Vector3 fin);
            if (mejor < float.PositiveInfinity) return new List<Vector3> { sitio, fin };
            if (!conEsquina) return null;
            // Dando la vuelta a algo: primero hasta un punto a la vista y desde ahí al escondite.
            List<Vector3> camino = null; mejor = float.PositiveInfinity;
            foreach (Vector3 e in recto)
            {
                float a = (e - sitio).magnitude;
                if (a > max * 0.75f || a >= mejor) continue;
                Rayo(o, e, max - a, out float b, out Vector3 f);
                if (a + b < mejor) { mejor = a + b; camino = new List<Vector3> { sitio, e, f }; }
            }
            return camino;
        }

        /// <summary>Lo mismo rodeando lo que haga falta: se abre en rejilla desde el sitio hasta el punto escondido más cercano.</summary>
        public static List<Vector3> Rodea(Ojo o, Vector3 sitio, float max)
        {
            const float G = 0.4f; var de = new Dictionary<Vector2Int, Vector2Int>(); var lejos = new Dictionary<Vector2Int, float> { [Vector2Int.zero] = 0f };
            var abiertos = new List<Vector2Int> { Vector2Int.zero }; var hechos = new HashSet<Vector2Int>();
            Vector3 P(Vector2Int c) => sitio + new Vector3(c.x * G, 0f, c.y * G);
            bool salto = false;
            while (hechos.Count < 1400)
            {
                if (abiertos.Count == 0)
                {   // Encajonado en su sitio (tras el telón, entre los atriles): un primer paso corto hasta el hueco libre más cercano.
                    if (salto || hechos.Count > 40) break;
                    salto = true;
                    for (int x = -3; x <= 3; x++)
                        for (int y = -3; y <= 3; y++)
                        {
                            var n = new Vector2Int(x, y); Vector3 q = P(n); float l = (q - sitio).magnitude;
                            if (l < 0.3f || l > 1.25f || hechos.Contains(n) || StationFind.Flat(q - o.pos).magnitude < 0.8f) continue;
                            if (Physics.CheckCapsule(q + Vector3.up * 0.55f, q + Vector3.up * 1.6f, 0.24f, ~0, QueryTriggerInteraction.Ignore)) continue;
                            if (!Physics.Raycast(q + Vector3.up * 0.5f, Vector3.down, out RaycastHit s, 0.8f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(s.point.y - sitio.y) > 0.2f) continue;
                            lejos[n] = l * 2f; de[n] = Vector2Int.zero; abiertos.Add(n);
                        }
                    if (abiertos.Count == 0) break;
                }
                int m = 0; for (int i = 1; i < abiertos.Count; i++) if (lejos[abiertos[i]] < lejos[abiertos[m]]) m = i;
                Vector2Int c = abiertos[m]; abiertos.RemoveAt(m);
                if (!hechos.Add(c)) continue;
                if (c != Vector2Int.zero && !SeVe(o, P(c)))
                {
                    var r = new List<Vector3>(); for (Vector2Int k = c; ; k = de[k]) { r.Add(P(k)); if (k == Vector2Int.zero) break; }
                    r.Reverse();
                    for (int i = 0; i < r.Count - 2; i++)            // se quitan los codos que sobran
                        for (int j = r.Count - 1; j > i + 1; j--)
                        {
                            Vector3 d = r[j] - r[i]; float l = d.magnitude;
                            if (Recorre(r[i], d / l, l) >= l - Paso - 0.01f && !Physics.CheckCapsule(r[j] + Vector3.up * 0.55f, r[j] + Vector3.up * 1.6f, 0.2f)) { r.RemoveRange(i + 1, j - i - 1); break; }
                        }
                    return r;
                }
                for (int x = -1; x <= 1; x++)
                    for (int y = -1; y <= 1; y++)
                    {
                        var n = new Vector2Int(c.x + x, c.y + y); float l = G * (x != 0 && y != 0 ? 1.4142f : 1f), t = lejos[c] + l;
                        if ((x == 0 && y == 0) || hechos.Contains(n) || t > max || (lejos.TryGetValue(n, out float ya) && ya <= t)) continue;
                        if (StationFind.Flat(P(n) - o.pos).magnitude < 0.8f || Recorre(P(c), (P(n) - P(c)) / l, l) < l * 0.5f || Choca(P(c), P(n))) continue;
                        lejos[n] = t; de[n] = c; abiertos.Add(n);
                    }
            }
            Debug.Log("[Coro] sin salida desde " + sitio.ToString("F2") + ": " + hechos.Count + " puntos mirados");
            return null;
        }

        static bool Choca(Vector3 a, Vector3 b) => Physics.CapsuleCast(a + Vector3.up * 0.55f, a + Vector3.up * 1.6f, 0.24f, (b - a).normalized, (b - a).magnitude, ~0, QueryTriggerInteraction.Ignore);

        /// <summary>Prueba 24 direcciones en línea recta; devuelve los puntos intermedios por si hace falta doblar una esquina.</summary>
        static List<Vector3> Rayo(Ojo o, Vector3 desde, float max, out float mejor, out Vector3 fin)
        {
            var medios = new List<Vector3>(); mejor = float.PositiveInfinity; fin = desde;
            for (int k = 0; k < 24; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, k * 15f, 0f) * Vector3.forward;
                float libre = Recorre(desde, dir, Mathf.Min(max, mejor));
                for (int i = 2; i * Paso <= libre; i++)
                {
                    Vector3 p = desde + dir * i * Paso;
                    if (o.fov > 0f && StationFind.Flat(p - o.pos).magnitude < 0.8f) break;   // que no le pase rozando a la cámara
                    if (i % 3 == 0) medios.Add(p);
                    if (SeVe(o, p)) continue;
                    if (i * Paso < mejor) { mejor = i * Paso; fin = p; }
                    break;
                }
            }
            return medios;
        }

        // ------------------------------------------------------------------ Noches 3D (el jugador está fijo y gira)
        static Vector3 Punto(Vector3 at, Vector3 eye, Vector3 respaldo, out bool bien)
        {
            var c = Busca(new Ojo { pos = eye }, at, 4.5f, false);
            bien = c != null;
            Debug.Log("[Coro] escondite cerca de " + at.ToString("F2") + ": " + (bien ? c[1].ToString("F2") + ", a " + (c[1] - at).magnitude.ToString("F1") + " m" : "NO HAY, sale de " + respaldo.ToString("F2")));
            return bien ? c[1] : respaldo;
        }

        /// <summary>Llega desde donde no se le ve. Tarda como mucho unos 2,3 s, para no quitar tiempo de linterna.</summary>
        public static void Llegar(GameObject coro, Vector3 eye, Vector3? respaldo = null)
        {
            if (coro == null) return;
            Vector3 at = coro.transform.position, p = Punto(at, eye, respaldo ?? Marcha.Escondite(at, eye, 2.6f), out _);
            Marcha.LlegarDesde(coro, p, 0f, Mathf.Max(1f, (p - at).magnitude / 2f));
        }

        public static void Irse(GameObject coro, Vector3 eye, Vector3? respaldo = null)
        {
            if (coro == null || !coro.activeInHierarchy) return;
            Vector3 at = Marcha.On(coro).Now;
            Marcha.IrseA(coro, Punto(at, eye, respaldo ?? Marcha.Escondite(at, eye, 2.6f), out _));
        }
    }
}
