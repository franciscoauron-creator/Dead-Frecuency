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
