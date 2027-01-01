// Probador (29-12-2026): juega y explora él solo, con ratón y teclas virtuales (DFInput.cs), en busca de fallos.
//   -dfprobador <carpeta> -dfplan mapa            recorre andando toda la estación: atascos, caídas, cámara dentro de cosas,
//                                                 objetos que se atraviesan, agujeros al vacío, materiales rotos, tirones y fotos.
//   -dfprobador <carpeta> -dfplan sotano          lo mismo en el sótano, sin El Oyente.
//   -dfprobador <carpeta> -dfplan sotano_vivo     el sótano con El Oyente cazando.
//   -dfprobador <carpeta> -dfplan noche3|6|7|8|9  la noche entera a clics, desde que se entra andando hasta ganar (ProbadorNoches).
//   -dfprobador <carpeta> -dfplan monitor         abre y cierra las cámaras de la oficina con clics de verdad (ProbadorOficina).
//   -dfprobador <carpeta> -dfplan llegada         del final de la intro a la oficina, andando (ProbadorOficina).
//   -dfprobador <carpeta> -dfplan intro           partida nueva: la película entera (con sus clics) y la llegada andando.
//   -dfprobador <carpeta> -dfplan ordenes         obedece lo que se escriba en <carpeta>/orden.txt (contesta en respuesta.txt).
//   -dfrapido N                                   velocidad del juego (1 = normal).
// No guarda partida ni ajustes. Escribe <carpeta>/estado.txt (PASS/FAIL como las demás pruebas) y hallazgos.txt.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public partial class Probador : MonoBehaviour
    {
        // ------------------------------------------------------------------ Arranque
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (!Input.Virtual || FindAnyObjectByType<Probador>() != null) return;
            var a = Environment.GetCommandLineArgs();
            string Arg(string n, string def) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : def; }
            var go = new GameObject("Probador");
            DontDestroyOnLoad(go);
            var p = go.AddComponent<Probador>();
            p.dir = Arg("-dfprobador", "probador");
            p.plan = Arg("-dfplan", "ordenes").ToLowerInvariant();
            p.fast = float.Parse(Arg("-dfrapido", "1"), CultureInfo.InvariantCulture);
            Directory.CreateDirectory(p.dir);
            Application.logMessageReceived += p.OnLog;
            p.StartCoroutine(p.Guard(p.Main()));
        }

        string dir, plan;
        float fast = 1f;
        int pass, fail, errors, shots;
        readonly StringBuilder checks = new StringBuilder(), errorText = new StringBuilder();
        readonly List<string> finds = new List<string>();
        readonly HashSet<string> findKeys = new HashSet<string>();

        void OnLog(string msg, string stack, LogType t)
        {
            if (t != LogType.Exception && t != LogType.Error && t != LogType.Assert) return;
            errors++;
            if (errors <= 20) errorText.AppendLine(t + ": " + msg + "\n" + stack);
        }

        void Check(string what, bool ok) { if (ok) pass++; else fail++; checks.AppendLine((ok ? "PASS  " : "FAIL  ") + what); Debug.Log("[Probador] " + (ok ? "PASS " : "FAIL ") + what); }

        /// <summary>Apunta un hallazgo (una sola vez por tipo y sitio).</summary>
        void Find(string type, string text, Vector3 at, float merge = 1.5f)
        {
            string key = type + Mathf.RoundToInt(at.x / merge) + "_" + Mathf.RoundToInt(at.z / merge) + (merge < 0.01f ? text : "");
            if (!findKeys.Add(key)) return;
            string line = $"{type}\t({at.x.ToString("F2", CultureInfo.InvariantCulture)}; {at.y.ToString("F2", CultureInfo.InvariantCulture)}; {at.z.ToString("F2", CultureInfo.InvariantCulture)})\t{text}";
            finds.Add(line);
            Debug.Log("[Probador] " + line);
        }

        int CountFinds(string type) { int n = 0; foreach (var f in finds) if (f.StartsWith(type + "\t")) n++; return n; }

        /// <summary>Ejecuta la prueba y, si algo revienta dentro, lo apunta como fallo en vez de quedarse colgado.</summary>
        IEnumerator Guard(IEnumerator e)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(e);
            while (stack.Count > 0)
            {
                object cur = null; bool more;
                try { more = stack.Peek().MoveNext(); if (more) cur = stack.Peek().Current; }
                catch (Exception ex) { Check("el probador no se rompe (" + ex.GetType().Name + ": " + ex.Message + " " + ex.StackTrace + ")", false); break; }
                if (!more) { stack.Pop(); continue; }
                if (cur is IEnumerator inner) { stack.Push(inner); continue; }
                yield return cur;
            }
            Finish();
        }

        void Finish()
        {
            Input.VReset();
            var sb = new StringBuilder();
            sb.AppendLine("modo=probador " + plan);
            sb.AppendLine($"pruebas: {pass} PASS, {fail} FAIL");
            sb.Append(checks);
            sb.AppendLine($"hallazgos: {finds.Count}");
            sb.AppendLine($"errores/excepciones en el log: {errors}");
            sb.Append(errorText);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString());
            finds.Sort(StringComparer.Ordinal);
            File.WriteAllLines(Path.Combine(dir, "hallazgos.txt"), finds);
            Application.Quit();
        }

        IEnumerator Main()
        {
            yield return null;
            if (plan == "mapa") { yield return Load(Flow.WalkScene); yield return Explore(false); }
            else if (plan == "sotano") { yield return Load(Flow.CellarScene); yield return Explore(true); }
            else if (plan == "sotano_vivo") { yield return Load(Flow.CellarScene); yield return CellarAlive(); }
            else if (plan == "monitor") yield return MonitorClicks();
            else if (plan == "llegada") yield return ArrivalWalk(false);
            else if (plan == "intro") yield return ArrivalWalk(true);
            else if (plan == "marcha") yield return MeasureGait();
            else if (plan.StartsWith("noche")) yield return PlayNight(int.Parse(plan.Substring(5)));
            else yield return Orders();
        }

        IEnumerator Load(string scene)
        {
            SceneManager.LoadScene(scene);
            yield return null; yield return null;
            yield return WaitReal(2f);
            walker = FindAnyObjectByType<FirstPersonWalker>();
            Check("la escena " + scene + " tiene jugador", walker != null);
        }

        static IEnumerator WaitReal(float s) { float t = Time.realtimeSinceStartup + s; while (Time.realtimeSinceStartup < t) yield return null; }
        static IEnumerator WaitGame(float s) { float t = Time.time + s; while (Time.time < t) yield return null; }

        void LateUpdate()
        {
            // Nunca se queda con el ratón del PC, aunque el juego quiera bloquearlo.
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        // ------------------------------------------------------------------ Ratón virtual
        /// <summary>Punto del lienzo de GuiKit (1280×720, origen arriba) → píxeles de pantalla.</summary>
        static Vector3 ToScreen(Vector2 v) { float s = GuiKit.Scale; Vector2 o = GuiKit.Offset; return new Vector3(v.x * s + o.x, Screen.height - (v.y * s + o.y), 0f); }
        static void Mouse(Vector2 v) => Input.VMouse(ToScreen(v));

        IEnumerator Click(Vector2 v, int button = 0) { Mouse(v); yield return ClickHere(button); }
        IEnumerator ClickHere(int button = 0)
        {
            yield return null; yield return null;
            Input.VButton(button, true);
            yield return null; yield return null;
            Input.VButton(button, false);
            yield return null; yield return null;
        }

        /// <summary>Punto del mundo → píxel; false si queda detrás o fuera de la pantalla.</summary>
        static bool OnScreen(Camera c, Vector3 world, out Vector3 px)
        {
            px = c.WorldToScreenPoint(world);
            return px.z > 0f && px.x > 0f && px.y > 0f && px.x < Screen.width && px.y < Screen.height;
        }

        // ------------------------------------------------------------------ Mirar dentro de las piezas del juego (campos privados)
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static object Raw(object o, string n, params object[] args)
        {
            for (Type t = o as Type ?? o.GetType(); t != null; t = t.BaseType)
            {
                object self = o is Type ? null : o;
                var f = t.GetField(n, Any); if (f != null) return f.GetValue(self);
                var p = t.GetProperty(n, Any); if (p != null) return p.GetValue(self);
                var m = t.GetMethod(n, Any); if (m != null) return m.Invoke(self, args);
            }
            throw new MissingMemberException((o as Type ?? o.GetType()).Name + "." + n);
        }
        static T Get<T>(object o, string n, params object[] args) => (T)Raw(o, n, args);
        static string Str(object o, string n) => Raw(o, n)?.ToString();

        // ------------------------------------------------------------------ Fotos
        IEnumerator Photo(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = DFFpsLog.ShotTex();
            File.WriteAllBytes(Path.Combine(dir, name + ".jpg"), t.EncodeToJPG(88));
            Destroy(t); shots++;
        }

        // ------------------------------------------------------------------ Andar
        FirstPersonWalker walker;
        const float Cell = 0.2f, Radius = 0.25f;
        struct Spot { public float y; public bool low; }   // low: solo se cabe agachado
        readonly Dictionary<Vector2Int, Spot> grid = new Dictionary<Vector2Int, Spot>();
        static readonly Vector2Int[] Dir8 = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1), new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
        static Vector2Int CellOf(Vector3 p) => new Vector2Int(Mathf.RoundToInt(p.x / Cell), Mathf.RoundToInt(p.z / Cell));
        Vector3 PosOf(Vector2Int c) => new Vector3(c.x * Cell, grid.TryGetValue(c, out var s) ? s.y : 0f, c.y * Cell);
        static readonly Collider[] hitBuf = new Collider[32];

        bool Mine(Collider c) => walker != null && c.transform.IsChildOf(walker.transform);

        bool Free(Vector3 floor, float height)
        {
            int n = Physics.OverlapCapsuleNonAlloc(floor + Vector3.up * (Radius + 0.24f), floor + Vector3.up * (height - Radius), Radius, hitBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(hitBuf[i])) return false;
            return true;
        }

        bool Ground(Vector2Int c, float fromY, out Spot s)
        {
            s = default;
            var from = new Vector3(c.x * Cell, fromY + 0.9f, c.y * Cell);
            var hits = Physics.RaycastAll(from, Vector3.down, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits) if (!Mine(h.collider) && h.point.y > best) best = h.point.y;
            if (float.IsNegativeInfinity(best) || Mathf.Abs(best - fromY) > 0.26f) return false;
            var p = new Vector3(from.x, best, from.z);
            if (Free(p, 1.6f)) { s = new Spot { y = best }; return true; }
            if (Free(p, 1.15f)) { s = new Spot { y = best, low = true }; return true; }
            return false;
        }

        /// <summary>Rellena desde los pies del jugador todo el suelo al que se puede llegar andando (o agachado).</summary>
        void BuildGrid(Vector3 start)
        {
            grid.Clear();
            Physics.SyncTransforms();
            var q = new Queue<Vector2Int>();
            Vector2Int o = CellOf(start);
            for (int r = 0; r <= 3 && q.Count == 0; r++)
                for (int x = -r; x <= r && q.Count == 0; x++)
                    for (int z = -r; z <= r && q.Count == 0; z++)
                        if (Ground(o + new Vector2Int(x, z), start.y, out var s)) { grid[o + new Vector2Int(x, z)] = s; q.Enqueue(o + new Vector2Int(x, z)); }
            while (q.Count > 0 && grid.Count < 60000)
            {
                var c = q.Dequeue(); float y = grid[c].y;
                for (int k = 0; k < 4; k++)
                {
                    var n = c + Dir8[k];
                    if (grid.ContainsKey(n) || !Ground(n, y, out var s)) continue;
                    grid[n] = s; q.Enqueue(n);
                }
            }
        }

        /// <summary>Camino por la rejilla; lo más cerca posible de b si b no es pisable.</summary>
        List<Vector2Int> PathTo(Vector3 a, Vector3 b, float reach = 0.7f)
        {
            Vector2Int s = NearestCell(a), t = CellOf(b);
            var from = new Dictionary<Vector2Int, Vector2Int> { [s] = s };
            var q = new Queue<Vector2Int>(); q.Enqueue(s);
            Vector2Int best = s; float bd = float.MaxValue;
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                float d = (c - t).sqrMagnitude;
                if (d < bd) { bd = d; best = c; if (d == 0) break; }
                for (int k = 0; k < 8; k++)
                {
                    var n = c + Dir8[k];
                    if (from.ContainsKey(n) || !grid.ContainsKey(n)) continue;
                    if (k >= 4 && (!grid.ContainsKey(new Vector2Int(n.x, c.y)) || !grid.ContainsKey(new Vector2Int(c.x, n.y)))) continue;
                    from[n] = c; q.Enqueue(n);
                }
            }
            if (Mathf.Sqrt(bd) * Cell > reach) return null;
            var path = new List<Vector2Int>();
            for (var c = best; ; c = from[c]) { path.Add(c); if (from[c] == c) break; }
            path.Reverse();
            return path;
        }

        Vector2Int NearestCell(Vector3 p)
        {
            Vector2Int c = CellOf(p), best = c; float bd = float.MaxValue;
            for (int x = -4; x <= 4; x++) for (int z = -4; z <= 4; z++)
                { var n = c + new Vector2Int(x, z); if (!grid.ContainsKey(n)) continue; float d = (PosOf(n) - p).sqrMagnitude; if (d < bd) { bd = d; best = n; } }
            return best;
        }

        bool StraightFree(Vector2Int a, Vector2Int b)
        {
            int n = Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) * 2;
            for (int i = 1; i <= n; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)n);
                if (!grid.ContainsKey(new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y)))) return false;
            }
            return true;
        }

        static void Steer(float fwd, float side) { Input.VAxis("Vertical", fwd); Input.VAxis("Horizontal", side); }
        void Look(float yawDegS, float pitchDegS)
        {
            float k = Time.deltaTime / Mathf.Max(0.01f, walker.mouseSensitivity);
            Input.VAxis("Mouse X", yawDegS * k); Input.VAxis("Mouse Y", pitchDegS * k);
        }

        float walked;                 // metros andados
        int stuckCount, teleports;
        Func<bool> abortWalk;         // para dejar de andar a medias (la noche empieza, El Oyente llega...)
        Vector3 lastSafe;

        void Teleport(Vector3 p)
        {
            var cc = walker.GetComponent<CharacterController>();
            cc.enabled = false; walker.transform.position = p + Vector3.up * 0.03f; cc.enabled = true;
        }

        /// <summary>Va andando hasta b. Si se atasca lo apunta, prueba a rodear y, a la tercera, salta al siguiente tramo.</summary>
        IEnumerator WalkTo(Vector3 b, bool run, float stop = 0.25f)
        {
            var path = PathTo(walker.transform.position, b);
            if (path == null) { Find("SIN CAMINO", "no se puede llegar andando", b, 0.5f); yield break; }
            int i = 0, tries = 0;
            Vector3 mark = walker.transform.position, last = mark; float markT = Time.time;
            lastSafe = PosOf(path[0]);
            while (i < path.Count - 1 && walker != null && walker.enabled)
            {
                if (abortWalk != null && abortWalk()) break;
                Vector3 me = walker.transform.position;
                walked += StationFind.Flat(me - last).magnitude; last = me;
                // avanzar por el camino y apuntar al punto más lejano con paso libre
                for (int j = i + 1; j < path.Count && j <= i + 6; j++) if (StationFind.Flat(PosOf(path[j]) - me).magnitude < 0.3f) i = j;
                if (StationFind.Flat(PosOf(path[path.Count - 1]) - me).magnitude < stop) break;
                int aim = Mathf.Min(i + 1, path.Count - 1);
                for (int j = Mathf.Min(i + 9, path.Count - 1); j > aim; j--) if (StraightFree(path[i], path[j])) { aim = j; break; }
                Vector3 to = StationFind.Flat(PosOf(path[aim]) - me);
                float err = Vector3.SignedAngle(StationFind.Flat(walker.transform.forward), to, Vector3.up);
                Look(Mathf.Clamp(err * 7f, -300f, 300f), 0f);
                bool low = false;   // agacharse un poco antes de la boca y levantarse un poco después
                for (int j = Mathf.Max(0, i - 4); j <= Mathf.Min(path.Count - 1, Mathf.Max(aim, i + 4)); j++) if (grid.TryGetValue(path[j], out var s0) && s0.low) { low = true; break; }
                Input.VKey(KeyCode.C, low);
                Input.VKey(KeyCode.LeftShift, run && !low && Mathf.Abs(err) < 40f);
                Steer(Mathf.Abs(err) < 50f ? 1f : 0.15f, 0f);
                WatchStep(low);
                // (un tirón largo no cuenta como atasco: sin fotogramas no se puede andar)
                if (Time.unscaledDeltaTime > 0.1f) markT += Time.deltaTime;
                if (StationFind.Flat(me - mark).magnitude > 0.25f) { mark = me; markT = Time.time; }
                else if (Time.time - markT > 1.4f)
                {
                    stuckCount++;
                    Vector3 dir = to.normalized; var cc = walker.GetComponent<CharacterController>();
                    string delante = Physics.CapsuleCast(me + Vector3.up * (cc.radius + 0.02f), me + Vector3.up * (cc.height - cc.radius), cc.radius * 0.95f, dir, out var tope, 0.4f, ~0, QueryTriggerInteraction.Ignore) ? tope.collider.name + " a " + tope.distance.ToString("F2") : "nada";
                    Find("ATASCO", $"choca con {Blockers(me)} · delante: {delante} · va a {PosOf(path[aim]):F2} (paso {i}/{path.Count}, objetivo {aim}) · giro pendiente {err:F0}° · altura {cc.height:F2} · velocidad {cc.velocity.magnitude:F2}", me, 0.8f);
                    if (++tries < 3)
                    {   // un paso atrás y a un lado, como haría cualquiera
                        float t = Time.time + 0.5f;
                        while (Time.time < t) { Look(0f, 0f); Steer(-1f, tries % 2 == 0 ? 1f : -1f); yield return null; }
                    }
                    else { tries = 0; i = Mathf.Min(i + 5, path.Count - 1); Teleport(PosOf(path[i])); teleports++; last = walker.transform.position; }
                    mark = walker.transform.position; markT = Time.time;
                }
                yield return null;
            }
            Steer(0f, 0f); Input.VKey(KeyCode.LeftShift, false);
            if (walker != null) Look(0f, 0f);
        }

        string Blockers(Vector3 feet)
        {
            var names = new List<string>();
            int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * 0.35f, feet + Vector3.up * 1.35f, 0.34f, hitBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(hitBuf[i])) names.Add(hitBuf[i].name);
            return names.Count > 0 ? string.Join(", ", names) : "nada visible";
        }

        // ------------------------------------------------------------------ Vigilancia mientras anda
        float nextWatch, slowest;
        int slowFrames;
        void WatchStep(bool low)
        {
            float ms = Time.unscaledDeltaTime * 1000f;
            if (ms > slowest) slowest = ms;
            Vector3 me = walker.transform.position;
            if (ms > 120f) { slowFrames++; Find("TIRÓN", ms.ToString("F0") + " ms", me, 2f); }
            if (Time.time < nextWatch) return;
            nextWatch = Time.time + 0.2f;
            var here = CellOf(me);
            if (grid.TryGetValue(here, out var s))
            {
                if (me.y < s.y - 0.8f) { Find("CAÍDA", "el jugador cae por debajo del suelo (y=" + me.y.ToString("F2") + ")", me); Teleport(lastSafe); }
                else lastSafe = PosOf(here);
            }
            Vector3 eye = walker.Cam.transform.position;
            int n = Physics.OverlapSphereNonAlloc(eye, 0.04f, hitBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(hitBuf[i])) Find("CÁMARA DENTRO", hitBuf[i].name + (low ? " (agachado)" : ""), eye, 1f);
        }

        // ------------------------------------------------------------------ Repaso de la escena
        void ScanScene()
        {
            var bodies = new List<Bounds>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || (walker != null && r.transform.IsChildOf(walker.transform))) continue;
                foreach (var m in r.sharedMaterials)
                    if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name.Contains("InternalError"))
                        Find("MATERIAL ROTO", r.name + (m == null ? " (sin material)" : " (" + m.name + ")"), r.bounds.center, 0.001f);
                if (!(r is MeshRenderer)) continue;
                Bounds b = r.bounds;
                if (r.GetComponentInParent<Collider>() != null || r.GetComponentInChildren<Collider>() != null) continue;
                if (b.size.y < 0.25f || Mathf.Min(b.size.x, b.size.z) < 0.12f || Mathf.Max(b.size.x, b.size.z) > 6f) continue;
                int cells = 0;
                for (float x = b.min.x; x <= b.max.x; x += Cell) for (float z = b.min.z; z <= b.max.z; z += Cell)
                    if (grid.TryGetValue(CellOf(new Vector3(x, 0f, z)), out var s) && b.min.y < s.y + 1.1f && b.max.y > s.y + 0.35f) cells++;
                if (cells >= 2) Find("SE ATRAVIESA", $"{r.name} ({b.size.x:F2}×{b.size.y:F2}×{b.size.z:F2} m, {cells} celdas pisables dentro)", b.center, 0.001f);
            }
            foreach (var c in FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (c.isTrigger || !c.enabled || Mine(c) || c is CharacterController) continue;
                var r = c.GetComponentInChildren<Renderer>() ?? c.GetComponentInParent<Renderer>();
                if (r != null && r.enabled) continue;
                Bounds b = c.bounds; bool near = false;
                for (float x = b.min.x - 0.4f; x <= b.max.x + 0.4f && !near; x += Cell) for (float z = b.min.z - 0.4f; z <= b.max.z + 0.4f && !near; z += Cell)
                    near = grid.TryGetValue(CellOf(new Vector3(x, 0f, z)), out var s) && b.max.y > s.y + 0.3f && b.min.y < s.y + 1.5f;
                if (near) Find("CHOQUE INVISIBLE", $"{c.name} ({b.size.x:F2}×{b.size.y:F2}×{b.size.z:F2} m)", b.center, 0.001f);
            }
        }

        /// <summary>Rayos en todas direcciones desde el ojo: si uno no da con nada, por ahí se ve el vacío.</summary>
        void LookForHoles(Vector3 eye)
        {
            const int N = 220; int miss = 0; Vector3 dir = Vector3.zero;
            for (int i = 0; i < N; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / N, r = Mathf.Sqrt(1f - y * y), a = i * 2.399963f;
                var d = new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                if (Physics.Raycast(eye, d, 90f, ~0, QueryTriggerInteraction.Ignore)) continue;
                miss++; dir += d;
            }
            if (miss > 0) Find("AGUJERO", $"{miss} de {N} rayos salen al vacío, hacia {dir.normalized:F2}", eye, 2f);
        }

        // ------------------------------------------------------------------ Explorar un mapa entero
        IEnumerator Explore(bool cellar)
        {
            if (walker == null) yield break;
            Sotano.OyenteMind mind = null;
            if (cellar)
            {   // sin El Oyente: aquí se mira el mapa
                mind = FindAnyObjectByType<Sotano.OyenteMind>();
                if (mind != null) mind.gameObject.SetActive(false);
            }
            BuildGrid(walker.transform.position);
            Check("hay suelo pisable (" + grid.Count + " celdas, " + (grid.Count * Cell * Cell).ToString("F0") + " m²)", grid.Count > 500);
            ScanScene();
            var stops = new List<(string name, Vector3 pos)>();
            if (cellar) { foreach (var n in Sotano.SotanoGraph.All) stops.Add((n.kind + "_" + n.name, n.Pos)); }
            else foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Spawn_")) stops.Add((t.name.Substring(6), t.position));
            stops.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
            int reach = 0;
            foreach (var s in stops) { if (PathTo(walker.transform.position, s.pos) != null) reach++; else Find("SIN CAMINO", s.name, s.pos, 0.3f); }
            Check($"se llega andando a todos los puntos ({reach}/{stops.Count})", reach == stops.Count);

            // 1) recorrido: siempre a la zona sin pisar más cercana, hasta cubrir todo el suelo
            Time.timeScale = fast;
            var todo = new HashSet<Vector2Int>(grid.Keys);
            float t0 = Time.realtimeSinceStartup;
            var bright = new List<string>();
            while (todo.Count > 0 && Time.realtimeSinceStartup - t0 < 280f)
            {
                Vector2Int? next = NearestIn(todo);
                if (next == null) break;
                Vector3 goal = PosOf(next.Value);
                yield return WalkTo(goal, true);
                LookForHoles(walker.transform.position + Vector3.up * (grid[next.Value].low ? 0.95f : 1.5f));
                todo.Remove(next.Value);
                Clear(todo, goal); Clear(todo, walker.transform.position);
            }
            Steer(0f, 0f); Time.timeScale = 1f;
            Check($"recorrido entero ({walked:F0} m andados, quedan {todo.Count} celdas)", todo.Count < grid.Count / 20);
            Check($"sin quedarse atascado ({stuckCount} veces, {teleports} sin salida)", teleports == 0);
            Check("sin caerse fuera del mapa", CountFinds("CAÍDA") == 0);
            Check("la cámara no entra en las cosas", CountFinds("CÁMARA DENTRO") == 0);
            Check("sin materiales rotos", CountFinds("MATERIAL ROTO") == 0);
            Check("sin agujeros al vacío", CountFinds("AGUJERO") == 0);
            checks.AppendLine($"tirones de más de 120 ms: {slowFrames} (el peor, {slowest:F0} ms)");

            // 2) agachado: soltar la tecla bajo un techo bajo no debe meter la cabeza en él
            if (cellar) yield return StandUpUnderLow();

            // 3) cuatro fotos por punto y su brillo
            foreach (var s in stops)
            {
                if (cellar && !s.name.StartsWith("Room")) continue;
                yield return PhotoSheet(s.name, s.pos, bright);
            }
            File.WriteAllLines(Path.Combine(dir, "brillo.txt"), bright);
        }

        Vector2Int? NearestIn(HashSet<Vector2Int> todo)
        {
            var s = NearestCell(walker.transform.position);
            var seen = new HashSet<Vector2Int> { s }; var q = new Queue<Vector2Int>(); q.Enqueue(s);
            while (q.Count > 0)
            {
                var c = q.Dequeue();
                if (todo.Contains(c)) return c;
                for (int k = 0; k < 4; k++) { var n = c + Dir8[k]; if (grid.ContainsKey(n) && seen.Add(n)) q.Enqueue(n); }
            }
            return null;
        }

        static void Clear(HashSet<Vector2Int> todo, Vector3 p)
        {
            var c = CellOf(p); const int R = 6;   // 1,2 m alrededor cuentan como vistos
            for (int x = -R; x <= R; x++) for (int z = -R; z <= R; z++) if (x * x + z * z <= R * R) todo.Remove(c + new Vector2Int(x, z));
        }

        IEnumerator StandUpUnderLow()
        {
            Vector2Int? low = null; int deep = -1;
            foreach (var kv in grid)
            {
                if (!kv.Value.low) continue;
                int d = 0; for (int k = 0; k < 8; k++) if (grid.TryGetValue(kv.Key + Dir8[k] * 2, out var s) && s.low) d++;
                if (d > deep) { deep = d; low = kv.Key; }
            }
            if (low == null) { checks.AppendLine("(no hay pasos bajos)"); yield break; }
            yield return WalkTo(PosOf(low.Value), false, 0.15f);
            yield return Photo("agachado");
            Input.VKey(KeyCode.C, false);
            yield return WaitGame(1.2f);
            float eyeY = walker.Cam.transform.position.y - walker.transform.position.y;
            bool roof = Physics.Raycast(walker.transform.position + Vector3.up * 0.5f, Vector3.up, out var h, 3f, ~0, QueryTriggerInteraction.Ignore);
            float top = roof ? h.point.y - walker.transform.position.y : 99f;
            Check($"al soltar agacharse bajo un techo de {top:F2} m, la cabeza no lo atraviesa (ojos a {eyeY:F2} m)", eyeY < top - 0.05f);
            yield return Photo("de_pie_bajo_techo");
        }

        /// <summary>Una hoja con las cuatro direcciones desde un punto, y el brillo medio de cada una.</summary>
        Light work;
        IEnumerator PhotoSheet(string name, Vector3 pos, List<string> bright)
        {
            Teleport(pos); walker.transform.rotation = Quaternion.identity;
            if (work == null)
            {   // «luz de obra»: solo para ver la sala entera en la segunda hoja
                var g = new GameObject("LuzDeObra"); g.transform.SetParent(walker.Cam.transform, false); g.transform.localPosition = new Vector3(0f, 0.35f, -0.1f);
                work = DFLight.Add(g, LightType.Point, 2.6f); work.range = 25f; work.shadows = LightShadows.None; work.enabled = false;
            }
            for (int pass2 = 0; pass2 < 2; pass2++)
            {
            work.enabled = pass2 == 1;
            int w = Screen.width / 2, h = Screen.height / 2;
            var sheet = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false);
            var row = new StringBuilder(name);
            for (int k = 0; k < 4; k++)
            {
                walker.transform.rotation = Quaternion.Euler(0f, k * 90f, 0f);
                yield return WaitGame(0.45f);
                yield return new WaitForEndOfFrame();
                var t = DFFpsLog.ShotTex(); var src = t.GetPixels32(); var dst = new Color32[w * h]; double lum = 0; int dark = 0;
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    var c = src[Mathf.Min(y * 2, t.height - 1) * t.width + Mathf.Min(x * 2, t.width - 1)];
                    dst[y * w + x] = c; float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f; lum += l; if (l < 0.03f) dark++;
                }
                sheet.SetPixels32((k % 2) * w, (1 - k / 2) * h, w, h, dst);
                row.Append($"\t{(lum / (w * h)).ToString("F3", CultureInfo.InvariantCulture)} ({100 * dark / (w * h)} % negro)");
                Destroy(t);
            }
            sheet.Apply(false);
            File.WriteAllBytes(Path.Combine(dir, (pass2 == 0 ? "sala_" : "luz_") + name + ".jpg"), sheet.EncodeToJPG(85));
            Destroy(sheet);
            if (pass2 == 0) bright.Add(row.ToString());
            }
            work.enabled = false;
        }

        // ------------------------------------------------------------------ El sótano con El Oyente
        IEnumerator CellarAlive()
        {
            var d = FindAnyObjectByType<Sotano.SotanoDirector>();
            if (walker == null || d == null || d.Mind == null) { Check("el sótano tiene director y Oyente", false); yield break; }
            var mind = d.Mind;
            mind.gameObject.SetActive(false);
            BuildGrid(walker.transform.position);
            mind.gameObject.SetActive(true);
            Time.timeScale = fast;
            var rooms = new List<Vector3>();
            foreach (var n in Sotano.SotanoGraph.All) if (n.kind == Sotano.NodeKind.Room) rooms.Add(n.Pos);
            var states = new HashSet<string>();
            int visited = 0, returns = 0; float t0 = Time.time, closest = 99f;
            Vector3 oyLast = mind.transform.position; float oyStill = 0f, oyWorst = 0f, oyDist = 0f;
            for (int lap = 0; lap < 3; lap++)
                foreach (var r in rooms)
                {
                    if (Time.time - t0 > 420f) break;
                    abortWalk = () =>
                    {
                        states.Add(mind.Now.ToString());
                        float dist = Vector3.Distance(mind.transform.position, walker.transform.position); closest = Mathf.Min(closest, dist);
                        float mv = Vector3.Distance(mind.transform.position, oyLast); oyLast = mind.transform.position; oyDist += mv;
                        oyStill = mv < 0.002f ? oyStill + Time.deltaTime : 0f; oyWorst = Mathf.Max(oyWorst, oyStill);
                        if (grid.Count > 0 && !NearGrid(mind.transform.position)) Find("OYENTE FUERA", "pisa donde no hay suelo libre, estado " + mind.Now, mind.transform.position, 1f);
                        return d.ShowingDeath;
                    };
                    yield return WalkTo(r, lap == 1);   // la segunda vuelta, corriendo: le oye seguro
                    if (!d.ShowingDeath) visited++;
                    if (d.ShowingDeath)
                    {
                        if (returns == 0) { yield return WaitGame(1.5f); yield return Photo("muerte"); }
                        yield return WaitGame(2.8f);
                        yield return ClickHere();
                        yield return WaitGame(0.5f);
                        if (!d.ShowingDeath && walker.enabled) returns++;
                        else { Check("tras cogerte, un clic te devuelve a la escalera", false); yield break; }
                    }
                }
            abortWalk = null; Time.timeScale = 1f;
            Check($"se recorren salas con él suelto ({visited} visitas)", visited > rooms.Count);
            Check($"El Oyente se mueve ({oyDist:F0} m; lo más quieto, {oyWorst:F0} s)", oyDist > 30f && oyWorst < 45f);
            Check("El Oyente siempre pisa suelo", CountFinds("OYENTE FUERA") == 0);
            Check("los estados del Oyente cambian (" + string.Join(", ", states) + ")", states.Count >= 3);
            checks.AppendLine($"te coge {d.PlayerCaughtCount} veces y vuelves {returns}; lo más cerca que pasa: {closest:F1} m");
        }

        bool NearGrid(Vector3 p) { var c = CellOf(p); for (int x = -3; x <= 3; x++) for (int z = -3; z <= 3; z++) if (grid.ContainsKey(c + new Vector2Int(x, z))) return true; return false; }

        // ------------------------------------------------------------------ Por órdenes: <carpeta>/orden.txt
        IEnumerator Orders()
        {
            string file = Path.Combine(dir, "orden.txt"), answer = Path.Combine(dir, "respuesta.txt");
            float idle = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - idle < 900f)   // un cuarto de hora sin órdenes: se cierra solo
            {
                yield return WaitReal(0.15f);
                if (!File.Exists(file)) continue;
                string[] lines;
                try { lines = File.ReadAllLines(file); File.Delete(file); } catch (IOException) { continue; }
                idle = Time.realtimeSinceStartup;
                var sb = new StringBuilder();
                foreach (var l in lines)
                {
                    if (l.Trim() == "salir") { File.WriteAllText(answer, "adiós"); yield break; }
                    yield return Order(l.Trim(), sb);
                }
                File.WriteAllText(answer, sb.ToString());
            }
        }

        IEnumerator Order(string line, StringBuilder sb)
        {
            var w = line.Split(' '); float F(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
            if (walker == null) walker = FindAnyObjectByType<FirstPersonWalker>();
            switch (w[0])
            {
                case "": yield break;
                case "escena": yield return Load(w[1]); grid.Clear(); break;
                case "noche": NightInMemory(int.Parse(w[1])); Flow.StartNight(); yield return WaitReal(4f); walker = FindAnyObjectByType<FirstPersonWalker>(); grid.Clear(); break;
                case "ir": if (grid.Count == 0) BuildGrid(walker.transform.position); yield return WalkTo(new Vector3(F(1), walker.transform.position.y, F(2)), w.Length > 3 && w[3] == "corriendo"); break;
                case "tp": Teleport(new Vector3(F(1), F(2), F(3))); grid.Clear(); break;
                case "girar": walker.transform.Rotate(0f, F(1), 0f); yield return WaitGame(0.4f); break;
                case "raton": Mouse(new Vector2(F(1), F(2))); yield return null; break;
                case "clic": yield return Click(new Vector2(F(1), F(2)), w.Length > 3 ? int.Parse(w[3]) : 0); break;
                case "arrastrar":
                    Mouse(new Vector2(F(1), F(2))); yield return null; Input.VButton(0, true); yield return null; yield return null;
                    for (int i = 1; i <= 12; i++) { Mouse(Vector2.Lerp(new Vector2(F(1), F(2)), new Vector2(F(3), F(4)), i / 12f)); yield return null; }
                    Input.VButton(0, false); yield return null; break;
                case "pulsar": Mouse(new Vector2(F(1), F(2))); yield return null; Input.VButton(0, true); yield return WaitGame(F(3)); Input.VButton(0, false); break;
                case "rueda": Input.VWheel(F(1)); yield return null; yield return null; break;
                case "tecla": { var k = (KeyCode)Enum.Parse(typeof(KeyCode), w[1]); Input.VKey(k, true); yield return WaitGame(w.Length > 2 ? F(2) : 0.1f); Input.VKey(k, false); break; }
                case "esperar": yield return WaitGame(F(1)); break;
                case "velocidad": Time.timeScale = F(1); break;
                case "foto": yield return Photo(w[1]); break;
                default: sb.AppendLine("orden desconocida: " + line); break;
            }
            sb.AppendLine($"{line} -> escena {SceneManager.GetActiveScene().name}, t={Time.time:F1}" + (walker != null ? $", jugador {walker.transform.position:F2} giro {walker.transform.eulerAngles.y:F0}, andando={walker.enabled}" : "") + $", errores {errors}, hallazgos {finds.Count}");
        }

        static void NightInMemory(int n)
        {
            Flow.Save.currentNight = n; Flow.Save.highestNight = Mathf.Max(Flow.Save.highestNight, n);   // solo en memoria: con el probador no se escribe
        }
    }
}
