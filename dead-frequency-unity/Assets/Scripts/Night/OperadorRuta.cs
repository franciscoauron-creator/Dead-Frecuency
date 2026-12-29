// Por dónde puede andar el Operador (29-12-2026, fran: «que no aparezca de la nada» y «que siempre pase por las puertas»).
// Al empezar la noche mira el mapa de verdad (suelo y paredes) en una cuadrícula y con ella calcula los caminos: solo hay paso
// por los huecos y puertas que existen. Lo que se ve desde las cámaras vetadas (3B, 4B y 6) cuenta como pared.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class OperadorRuta
    {
        public const float Paso = 0.2f;
        const float Radio = 0.24f, Escalon = 0.24f;
        const int Mask = ~0; const QueryTriggerInteraction Q = QueryTriggerInteraction.Ignore;

        public int W, H; public Vector3 O; public bool Lista { get; private set; }
        public float[] suelo;           // altura del suelo (NaN = no se puede estar)
        public byte[] clase;            // 0 pared/nada · 1 libre · 2 vetada
        float[] coste; bool[] vista; const float Oculta = 6f;
        public bool SeVe(Vector3 p) { int c = Celda(p); return c >= 0 && vista[c]; }
        /// <summary>Metros de un camino que no enseña ninguna cámara.</summary>
        public float Oculto(List<Vector3> c) { float s = 0f; for (int i = 1; i < c.Count; i++) { float l = StationFind.Flat(c[i] - c[i - 1]).magnitude; int k = Mathf.CeilToInt(l / 0.1f); for (int j = 0; j < k; j++) if (!SeVe(Vector3.Lerp(c[i - 1], c[i], (j + 0.5f) / k))) s += l / k; } return s; }
        struct Ojo { public Vector3 p; public Quaternion inv; public float tx, ty; }
        readonly List<Ojo> todas = new List<Ojo>(), vetadas = new List<Ojo>(), suyas = new List<Ojo>();

        int I(int x, int z) => z * W + x;
        public Vector3 Pos(int i) => new Vector3(O.x + (i % W + 0.5f) * Paso, suelo[i], O.z + (i / W + 0.5f) * Paso);
        public int Celda(Vector3 p) { int x = Mathf.FloorToInt((p.x - O.x) / Paso), z = Mathf.FloorToInt((p.z - O.z) / Paso); return x < 0 || z < 0 || x >= W || z >= H ? -1 : I(x, z); }
        public bool Libre(int i) => i >= 0 && clase[i] == 1;

        /// <summary>Repartido en varios fotogramas para que no dé un tirón.</summary>
        public IEnumerator Preparar(CctvController cctv, OfficeController office)
        {
            float ty = Mathf.Tan(cctv.fieldOfView * 0.5f * Mathf.Deg2Rad), alto = 0f; int na = 0;
            var b = new Bounds(); bool hay = false;
            foreach (var c in CctvMap.Cameras)
            {
                if (!cctv.CamPose(c.room, out var p, out var r)) continue;
                var o = new Ojo { p = p, inv = Quaternion.Inverse(r), ty = ty, tx = ty * 16f / 9f }; todas.Add(o);
                if (System.Array.IndexOf(Operador.Vetadas, c.room) >= 0) vetadas.Add(o); else suyas.Add(o);
                if (!hay) { b = new Bounds(p, Vector3.zero); hay = true; } else b.Encapsulate(p);
                foreach (var a in StationFind.FindPrefix("Anchor_" + c.room + "_")) { b.Encapsulate(a.position); alto += a.position.y; na++; }
            }
            if (!hay) yield break;
            alto = na > 0 ? alto / na : 0f; b.Expand(9f);
            O = new Vector3(b.min.x, alto, b.min.z); W = Mathf.CeilToInt(b.size.x / Paso); H = Mathf.CeilToInt(b.size.z / Paso);
            int n = W * H; suelo = new float[n]; clase = new byte[n]; coste = new float[n];
            bool ofi = office != null && office.ViewCamera != null; Vector3 o0 = ofi ? office.ViewCamera.transform.position : Vector3.zero;   // la oficina, tampoco
            var reloj = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < n; i++)
            {
                suelo[i] = float.NaN;
                Vector3 p = new Vector3(O.x + (i % W + 0.5f) * Paso, alto + 1.5f, O.z + (i / W + 0.5f) * Paso);
                if (Physics.Raycast(p, Vector3.down, out var h, 2.1f, Mask, Q) && h.normal.y > 0.8f)
                {
                    Vector3 f = h.point;
                    if (!Physics.CheckCapsule(f + Vector3.up * (Radio + 0.28f), f + Vector3.up * 1.62f, Radio, Mask, Q))
                    { suelo[i] = f.y; clase[i] = (byte)(LoVe(vetadas, f) || (ofi && StationFind.Flat(f - o0).magnitude < 3.2f) ? 2 : 1); }
                }
                if (reloj.ElapsedMilliseconds >= 3) { yield return null; reloj.Restart(); }
            }
            // ¿se ve desde alguna cámara de las suyas? (fran: desde la 1 AM, siempre en alguna cámara)
            vista = new bool[n];
            for (int i = 0; i < n; i++) { if (clase[i] == 1) vista[i] = LoVe(suyas, Pos(i)); if (reloj.ElapsedMilliseconds >= 3) { yield return null; reloj.Restart(); } }
            // cerca de las paredes cuesta más: así cruza las puertas por el centro
            for (int i = 0; i < n; i++)
            {
                if (clase[i] != 1) continue;
                int x = i % W, z = i / W, cerca = 4;
                for (int dz = -3; dz <= 3; dz++) for (int dx = -3; dx <= 3; dx++)
                    { int X = x + dx, Z = z + dz; if (X < 0 || Z < 0 || X >= W || Z >= H || clase[I(X, Z)] != 1) cerca = Mathf.Min(cerca, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz))); }
                coste[i] = (4 - cerca) * 0.7f + (vista[i] ? 0f : Oculta);
                if (reloj.ElapsedMilliseconds >= 3) { yield return null; reloj.Restart(); }
            }
            // zonas unidas entre sí andando
            isla = new int[n]; var pila = new Stack<int>(); int num = 0;
            for (int i = 0; i < n; i++)
            {
                if (clase[i] != 1 || isla[i] != 0) continue;
                num++; isla[i] = num; pila.Push(i);
                while (pila.Count > 0)
                {
                    int c = pila.Pop(), x = c % W, z = c / W;
                    for (int k = 0; k < 4; k++)
                    {
                        int X = x + (k == 0 ? 1 : k == 1 ? -1 : 0), Z = z + (k == 2 ? 1 : k == 3 ? -1 : 0); if (X < 0 || Z < 0 || X >= W || Z >= H) continue;
                        int e = I(X, Z); if (isla[e] == 0 && Pasa(c, e)) { isla[e] = num; pila.Push(e); }
                    }
                }
                if (reloj.ElapsedMilliseconds >= 3) { yield return null; reloj.Restart(); }
            }
            Lista = true;
        }
        /// <summary>Zona a la que pertenece cada celda: solo se puede ir andando entre celdas de la misma.</summary>
        public int[] isla;

        bool LoVe(List<Ojo> ojos, Vector3 pie)
        {
            foreach (var o in ojos)
                foreach (float a in Alturas)
                {
                    Vector3 p = pie + Vector3.up * a, v = o.inv * (p - o.p);
                    if (v.z < 0.2f || Mathf.Abs(v.x / v.z) > o.tx || Mathf.Abs(v.y / v.z) > o.ty) continue;
                    if (!Physics.Linecast(o.p + (p - o.p).normalized * 0.3f, p, Mask, Q)) return true;
                }
            return false;
        }
        static readonly float[] Alturas = { 0.3f, 1f, 1.7f };
        /// <summary>¿Lo enseña alguna cámara de las siete suyas?</summary>
        public bool Localizable(Vector3 pie) => LoVe(suyas, pie);
        public bool AlgunaCamaraLoVe(Vector3 pie) => LoVe(todas, pie);
        public bool VetadaLoVe(Vector3 pie) => LoVe(vetadas, pie);

        /// <summary>La celda libre más cercana a un punto (-1 si no hay a menos de max metros).</summary>
        public int Cerca(Vector3 p, float max)
        {
            int c = Celda(p); if (c < 0) return -1; if (Libre(c)) return c;
            int R = Mathf.CeilToInt(max / Paso), x = c % W, z = c / W, best = -1; float bd = max * max;
            for (int dz = -R; dz <= R; dz++) for (int dx = -R; dx <= R; dx++)
                {
                    int X = x + dx, Z = z + dz; if (X < 0 || Z < 0 || X >= W || Z >= H || !Libre(I(X, Z))) continue;
                    float d = (dx * dx + dz * dz) * Paso * Paso; if (d < bd) { bd = d; best = I(X, Z); }
                }
            return best;
        }

        bool Pasa(int a, int b) => Libre(b) && Mathf.Abs(suelo[a] - suelo[b]) <= Escalon;

        /// <summary>Distancia andando desde un punto a todas las celdas.</summary>
        public float[] Distancias(int from, int[] prev = null, int hasta = -1)
        {
            var d = new float[W * H]; for (int i = 0; i < d.Length; i++) d[i] = float.PositiveInfinity;
            if (!Libre(from)) return d;
            var q = new List<(float k, int c)> { (0f, from) }; d[from] = 0f; if (prev != null) prev[from] = -1;
            while (q.Count > 0)
            {
                var (k, c) = Pop(q); if (k > d[c]) continue; if (c == hasta) break;
                int x = c % W, z = c / W;
                for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue; int X = x + dx, Z = z + dz; if (X < 0 || Z < 0 || X >= W || Z >= H) continue;
                        int e = I(X, Z); if (!Pasa(c, e)) continue;
                        if (dx != 0 && dz != 0 && (!Libre(I(X, z)) || !Libre(I(x, Z)))) continue;
                        float nk = k + (dx != 0 && dz != 0 ? 1.4142f : 1f) * Paso * (1f + coste[e]);
                        if (nk < d[e]) { d[e] = nk; if (prev != null) prev[e] = c; Push(q, (nk, e)); }
                    }
            }
            return d;
        }
        static void Push(List<(float k, int c)> h, (float k, int c) v) { h.Add(v); int i = h.Count - 1; while (i > 0) { int p = (i - 1) / 2; if (h[p].k <= h[i].k) break; (h[p], h[i]) = (h[i], h[p]); i = p; } }
        static (float k, int c) Pop(List<(float k, int c)> h)
        {
            var r = h[0]; int n = h.Count - 1; h[0] = h[n]; h.RemoveAt(n); int i = 0;
            while (true) { int l = 2 * i + 1, m = i; if (l < n && h[l].k < h[m].k) m = l; if (l + 1 < n && h[l + 1].k < h[m].k) m = l + 1; if (m == i) break; (h[m], h[i]) = (h[i], h[m]); i = m; }
            return r;
        }

        /// <summary>Camino andando de un punto a otro (null si no hay): solo por celdas libres, con las esquinas redondeadas.</summary>
        public List<Vector3> Camino(Vector3 a, Vector3 b)
        {
            int from = Cerca(a, 1.2f), to = Cerca(b, 0.6f); if (from < 0 || to < 0) return null;
            var prev = new int[W * H]; var d = Distancias(from, prev, to); if (float.IsInfinity(d[to])) return null;
            var c = new List<int>(); for (int i = to; i >= 0; i = prev[i]) c.Add(i); c.Reverse();
            // se quitan los puntos que sobran: de cada uno, al más lejano al que se llega en línea recta por el mismo ancho de paso
            var r = new List<Vector3> { a }; int k = 0;
            while (k < c.Count - 1) { int j = Mathf.Min(c.Count - 1, k + 25); while (j > k + 1 && !Recto(c[k], c[j])) j--; k = j; r.Add(Pos(c[k])); }
            for (int v = 0; v < 2; v++)
            {
                var s = new List<Vector3> { r[0] };
                for (int i = 0; i < r.Count - 1; i++) { Vector3 p = Vector3.Lerp(r[i], r[i + 1], 0.25f), q = Vector3.Lerp(r[i], r[i + 1], 0.75f); if (i > 0) s.Add(p); if (i < r.Count - 2) s.Add(q); }
                s.Add(r[r.Count - 1]); r = s;
            }
            return r;
        }
        bool Recto(int a, int b)
        {
            Vector3 p = Pos(a), q = Pos(b); float l = StationFind.Flat(q - p).magnitude, tope = Mathf.Max(coste[a], coste[b]) + 0.75f; int n = Mathf.CeilToInt(l / 0.1f), ant = a;
            for (int i = 1; i <= n; i++) { int c = Celda(Vector3.Lerp(p, q, i / (float)n)); if (!Libre(c) || coste[c] > tope || Mathf.Abs(suelo[c] - suelo[ant]) > Escalon) return false; ant = c; }
            return true;
        }

        /// <summary>Altura del suelo en un punto, suavizada entre celdas. Lo que esté a más de un escalón de 'def' (una mesa) no cuenta.</summary>
        public float Suelo(Vector3 p, float def)
        {
            float s = 0f, w = 0f; int c = Celda(p); if (c < 0) return def;
            int x = c % W, z = c / W;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++)
                { int X = x + dx, Z = z + dz; if (X < 0 || Z < 0 || X >= W || Z >= H || float.IsNaN(suelo[I(X, Z)]) || Mathf.Abs(suelo[I(X, Z)] - def) > 0.3f) continue; float k = 1f / (0.01f + StationFind.Flat(Pos(I(X, Z)) - p).sqrMagnitude); s += suelo[I(X, Z)] * k; w += k; }
            return w > 0f ? s / w : def;
        }

        /// <summary>Punto del que sale la primera vez: no lo ve ninguna cámara y queda lo más cerca posible de la sala.</summary>
        public Vector3? Escondido(Vector3 sitio)
        {
            int c = Cerca(sitio, 0.6f); if (c < 0) return null;
            var d = Distancias(c); int best = -1;
            var orden = new List<int>(); for (int i = 0; i < d.Length; i++) if (!float.IsInfinity(d[i]) && coste[i] < 2.2f + Oculta) orden.Add(i);
            orden.Sort((x, y) => d[x].CompareTo(d[y]));
            foreach (int i in orden) if (!LoVe(todas, Pos(i))) { best = i; break; }
            return best >= 0 ? Pos(best) : (Vector3?)null;
        }

        /// <summary>Solo pruebas: el plano que ha entendido, en imagen (blanco libre, rojo vetado, negro pared).</summary>
        public Texture2D Plano(IEnumerable<Vector3> marcas, IEnumerable<Vector3> rastro, int zona = 0)
        {
            var t = new Texture2D(W, H, TextureFormat.RGB24, false); var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = clase[i] == 1 && zona > 0 && isla[i] != zona ? new Color32(120, 120, 90, 255) : clase[i] == 1 ? new Color32(225, 225, 225, 255) : clase[i] == 2 ? new Color32(200, 70, 60, 255) : new Color32(20, 20, 24, 255);
            foreach (var p in rastro) { int c = Celda(p); if (c >= 0) px[c] = new Color32(40, 110, 230, 255); }
            foreach (var p in marcas) { int c = Celda(p); if (c >= 0) for (int k = 0; k < 9; k++) { int e = c + (k % 3 - 1) + (k / 3 - 1) * W; if (e >= 0 && e < px.Length) px[e] = new Color32(20, 170, 60, 255); } }
            t.SetPixels32(px); t.Apply(); return t;
        }
    }
}
