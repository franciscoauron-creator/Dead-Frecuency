// Cinta policial con físicas (paseo): cada tira es una tela de 2 x (N+1) partículas (Verlet) clavada en sus dos extremos.
// El jugador la empuja con su cápsula; cuando la tira se estira de más se rasga por el punto donde la empuja, suena el
// desgarro y las dos mitades caen colgando de sus clavos, retorciéndose con la corriente de la puerta.
// La montan DFStationFixes (editor) con los extremos de las cintas pegadas que había en la estación.
using UnityEngine;

namespace DeadFrequency
{
    public class PoliceTape : MonoBehaviour
    {
        public Material material;
        public Vector3[] ends;          // pares de extremos (A, B) de cada tira
        public float width = 0.075f;
        public bool startTorn;          // ya rota y colgando (la de la entrada: Mikel entra cada noche por ahí)

        const int N = 40;               // segmentos a lo largo
        const float Step = 1f / 90f;
        const float TearAt = 1.03f;     // longitud / longitud en reposo de la tira a la que se rasga

        class Strip
        {
            public Vector3[] p, q;      // posición actual y anterior
            public bool[] pin, broken;  // broken[i]: segmento entre la columna i e i+1
            public float seg, len;
            public bool torn;
            public Mesh mesh;
            public Vector3[] verts;
        }

        Strip[] strips;
        Vector3 normal;
        float floorY, acc;
        CharacterController player;
        Vector3 lastPlayer;
        AudioClip rip;

        static int Id(int row, int j) => row * (N + 1) + j;

        void Start()
        {
            if (ends == null || ends.Length < 2) { enabled = false; return; }
            int n = ends.Length / 2;
            normal = n >= 2 ? Vector3.Cross(ends[1] - ends[0], ends[3] - ends[2]).normalized : Vector3.Cross(ends[1] - ends[0], Vector3.up).normalized;
            Vector3 mid = (ends[0] + ends[1]) * 0.5f;
            floorY = Physics.Raycast(mid, Vector3.down, out var hit, 3f) ? hit.point.y : mid.y - 1.4f;
            strips = new Strip[n];
            for (int k = 0; k < n; k++) strips[k] = Make(ends[2 * k], ends[2 * k + 1], k);
            if (startTorn)
            {
                foreach (var s in strips)
                {
                    s.broken[N / 2 + Random.Range(-6, 7)] = true;
                    s.torn = true;
                    BuildTris(s);
                }
                for (int i = 0; i < 360; i++) foreach (var s in strips) Simulate(s, Vector3.zero);   // que cuelgue ya quieta
                foreach (var s in strips) { s.mesh.vertices = s.p; s.mesh.RecalculateNormals(); s.mesh.RecalculateBounds(); }
            }
            rip = MakeRip();
            Debug.Log("[Cinta] " + strips.Length + " tiras, normal " + normal.ToString("F2"));
            var args = System.Environment.GetCommandLineArgs();
            int ai = System.Array.IndexOf(args, "-dftape");
            if (ai >= 0 && ai + 1 < args.Length && !startTorn) StartCoroutine(SelfTest(args[ai + 1]));
        }

        /// <summary>Prueba (-dfarchivo -dftape &lt;carpeta&gt;): el jugador cruza la cinta andando; fotogramas JPG a 30 fps.</summary>
        System.Collections.IEnumerator SelfTest(string dir)
        {
            yield return new WaitForSeconds(2f);
            var cc = FindAnyObjectByType<CharacterController>();
            var cam = cc != null ? cc.GetComponentInChildren<Camera>() : null;
            if (cam == null) cam = Camera.main;
            Debug.Log("[Cinta] prueba: jugador " + (cc != null) + " cámara " + (cam != null));
            if (cc == null || cam == null) { Application.Quit(); yield break; }
            Vector3 mid = (ends[0] + ends[1]) * 0.5f, n = new Vector3(normal.x, 0f, normal.z).normalized;
            Vector3 start = mid - n * 2.2f; start.y = floorY + 0.05f;
            // Que empiece del lado del vestíbulo (el contrario al centro del estudio no se sabe: se elige el lado del jugador).
            if (Vector3.Dot(cc.transform.position - mid, n) > 0f) { n = -n; start = mid - n * 2.2f; start.y = floorY + 0.05f; }
            cc.enabled = false;
            cc.transform.SetPositionAndRotation(start, Quaternion.LookRotation(n));
            cc.enabled = true;
            // Cámara propia (la noche 3 pone su cinemática): a la altura de los ojos del jugador, con linterna.
            var eye = new GameObject("CamPruebaCinta").AddComponent<Camera>();
            eye.depth = 100; eye.fieldOfView = 70f; eye.nearClipPlane = 0.05f;
            DFRender.SetupPlayerCamera(eye);
            var fl = DFLight.Add(new GameObject("Linterna"), LightType.Spot, 2.5f);
            fl.transform.SetParent(eye.transform, false); fl.spotAngle = 60f; fl.range = 12f;
            System.IO.Directory.CreateDirectory(dir);
            Time.captureFramerate = 30;
            for (int f = 0; f < 150; f++)
            {
                if (f >= 15 && f < 120) cc.Move(n * (1.4f / 30f) + Vector3.down * 0.05f);
                eye.transform.SetPositionAndRotation(cc.transform.position + Vector3.up * 1.6f, Quaternion.LookRotation(n) * Quaternion.Euler(10f, 0f, 0f));
                yield return new WaitForEndOfFrame();
                var tex = DeadFrequency.DFFpsLog.ShotTex();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, $"f{f:0000}.jpg"), tex.EncodeToJPG(85));
                Destroy(tex);
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "estado.txt"),
                "rasgadas: " + System.Array.FindAll(strips, s => s.torn).Length + "/" + strips.Length);
            Application.Quit();
        }

        Strip Make(Vector3 a, Vector3 b, int k)
        {
            var s = new Strip { p = new Vector3[2 * (N + 1)], q = new Vector3[2 * (N + 1)], pin = new bool[2 * (N + 1)], broken = new bool[N] };
            Vector3 dir = (b - a).normalized, side = Vector3.Cross(dir, normal).normalized * (width * 0.5f);
            // Las dos tiras del aspa se cruzan: la segunda, 1 cm por delante.
            Vector3 off = normal * (0.01f * k);
            for (int row = 0; row < 2; row++)
                for (int j = 0; j <= N; j++)
                {
                    float t = (float)j / N;
                    Vector3 pt = Vector3.Lerp(a, b, t) + off + (row == 0 ? -side : side) + Vector3.down * (Mathf.Sin(t * Mathf.PI) * 0.012f);
                    s.p[Id(row, j)] = s.q[Id(row, j)] = pt;
                    s.pin[Id(row, j)] = j == 0 || j == N;
                }
            s.seg = Vector3.Distance(a, b) / N;
            s.len = s.seg * N;
            var go = new GameObject("Tira" + k);
            go.transform.SetParent(transform, false);
            s.mesh = new Mesh { name = "CintaPolicial" };
            s.mesh.MarkDynamic();
            s.verts = new Vector3[2 * (N + 1)];
            var uv = new Vector2[2 * (N + 1)];
            for (int row = 0; row < 2; row++) for (int j = 0; j <= N; j++) uv[Id(row, j)] = new Vector2((float)j / N, row);
            s.mesh.vertices = s.p;
            s.mesh.uv = uv;
            BuildTris(s);
            go.AddComponent<MeshFilter>().sharedMesh = s.mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return s;
        }

        static void BuildTris(Strip s)
        {
            var tris = new System.Collections.Generic.List<int>();
            for (int j = 0; j < N; j++)
            {
                if (s.broken[j]) continue;
                int a = Id(0, j), b = Id(0, j + 1), c = Id(1, j), d = Id(1, j + 1);
                tris.AddRange(new[] { a, c, b, b, c, d });
            }
            s.mesh.SetTriangles(tris, 0);
        }

        void Update()
        {
            if (strips == null) return;
            if (player == null)
            {
                var cc = FindAnyObjectByType<CharacterController>();
            var cam = cc != null ? cc.GetComponentInChildren<Camera>() : null;
            if (cam == null) cam = Camera.main;
                if (cam != null) player = cam.GetComponentInParent<CharacterController>();
                if (player != null) lastPlayer = player.transform.position;
            }
            // Lejos del jugador y entera: no hace falta simular.
            bool near = player != null && Vector3.Distance(player.transform.position, ends[0]) < 6f;
            bool anyTorn = System.Array.Exists(strips, s => s.torn);
            if (!near && !anyTorn) return;
            acc = Mathf.Min(acc + Time.deltaTime, Step * 4);
            Vector3 pv = player != null ? (player.transform.position - lastPlayer) / Mathf.Max(Time.deltaTime, 1e-4f) : Vector3.zero;
            if (player != null) lastPlayer = player.transform.position;
            while (acc >= Step)
            {
                acc -= Step;
                foreach (var s in strips) Simulate(s, pv);
            }
            foreach (var s in strips)
            {
                s.mesh.vertices = s.p;
                s.mesh.RecalculateNormals();
                s.mesh.RecalculateBounds();
            }
        }

        void Simulate(Strip s, Vector3 playerVel)
        {
            float t = Time.time;
            // Corriente de la puerta: suave con la cinta tensa, ráfagas cuando cuelga.
            float gust = s.torn ? 1f : 0.04f;
            for (int i = 0; i < s.p.Length; i++)
            {
                if (s.pin[i]) continue;
                int j = i % (N + 1);
                Vector3 wind = normal * ((Mathf.PerlinNoise(t * 0.9f, j * 0.13f) - 0.45f) * 2.2f * gust)
                             + Vector3.up * ((Mathf.PerlinNoise(j * 0.21f, t * 1.3f) - 0.5f) * 1.2f * gust);
                Vector3 v = (s.p[i] - s.q[i]) * (s.torn ? 0.985f : 0.97f);
                s.q[i] = s.p[i];
                s.p[i] += v + (Physics.gravity * (s.torn ? 1f : 0.05f) + wind) * Step * Step;
            }
            float diag = Mathf.Sqrt(s.seg * s.seg + width * width);
            touching = false;
            for (int it = 0; it < 10; it++)
            {
                for (int j = 0; j <= N; j++)
                {
                    Link(s, Id(0, j), Id(1, j), width, 1f);
                    if (j == N) continue;
                    if (s.broken[j]) continue;
                    Link(s, Id(0, j), Id(0, j + 1), s.seg, 1f);
                    Link(s, Id(1, j), Id(1, j + 1), s.seg, 1f);
                    Link(s, Id(0, j), Id(1, j + 1), diag, 0.6f);
                    Link(s, Id(1, j), Id(0, j + 1), diag, 0.6f);
                    // Rigidez de plástico: que se doble en curvas amplias, no en pico.
                    if (j + 2 <= N && !s.broken[j + 1])
                    {
                        Link(s, Id(0, j), Id(0, j + 2), s.seg * 2f, 0.08f);
                        Link(s, Id(1, j), Id(1, j + 2), s.seg * 2f, 0.08f);
                    }
                }
                Collide(s);
            }
            if (!s.torn && touching) TearCheck(s, playerVel);
        }

        static void Link(Strip s, int a, int b, float rest, float k)
        {
            Vector3 d = s.p[b] - s.p[a];
            float l = d.magnitude;
            if (l < 1e-6f) return;
            Vector3 c = d * ((l - rest) / l) * 0.5f * k;
            bool pa = s.pin[a], pb = s.pin[b];
            if (pa && pb) return;
            if (pa) s.p[b] -= c * 2f;
            else if (pb) s.p[a] += c * 2f;
            else { s.p[a] += c; s.p[b] -= c; }
        }

        bool touching;   // el jugador está empujando la tira (solo así se rasga)

        void Collide(Strip s)
        {
            Vector3 lo = Vector3.zero, hi = Vector3.zero;
            float rad = 0f;
            if (player != null)
            {
                Vector3 c = player.transform.TransformPoint(player.center);
                float h = Mathf.Max(player.height * 0.5f - player.radius, 0f);
                lo = c + Vector3.down * h; hi = c + Vector3.up * h;
                rad = player.radius + 0.04f;
            }
            for (int i = 0; i < s.p.Length; i++)
            {
                if (s.pin[i]) continue;
                if (s.p[i].y < floorY + 0.004f) { s.p[i].y = floorY + 0.004f; s.q[i] = Vector3.Lerp(s.q[i], s.p[i], 0.6f); }   // roce con el suelo
                if (player == null) continue;
                Vector3 axis = hi - lo;
                float u = Mathf.Clamp01(Vector3.Dot(s.p[i] - lo, axis) / Mathf.Max(axis.sqrMagnitude, 1e-6f));
                Vector3 onAxis = lo + axis * u, d = s.p[i] - onAxis;
                float dist = d.magnitude;
                if (dist < rad && dist > 1e-5f) { s.p[i] = onAxis + d / dist * rad; touching = true; }
            }
        }

        void TearCheck(Strip s, Vector3 playerVel)
        {
            float len = 0f;
            for (int j = 0; j < N; j++) len += Vector3.Distance(s.p[Id(0, j)], s.p[Id(0, j + 1)]) + Vector3.Distance(s.p[Id(1, j)], s.p[Id(1, j + 1)]);
            if (len * 0.5f < s.len * TearAt) return;
            // Se rasga por el segmento más estirado (el que empuja el jugador).
            int at = N / 2; float worst = 0f;
            for (int j = 2; j < N - 2; j++)
            {
                float l = Vector3.Distance(s.p[Id(0, j)], s.p[Id(0, j + 1)]) + Vector3.Distance(s.p[Id(1, j)], s.p[Id(1, j + 1)]);
                if (l > worst) { worst = l; at = j; }
            }
            s.broken[at] = true;
            s.torn = true;
            BuildTris(s);
            // Latigazo: los cabos sueltos salen despedidos con el empujón y la tensión liberada.
            Vector3 push = Vector3.ClampMagnitude(playerVel, 3f) * 0.7f;
            for (int j = 0; j <= N; j++)
            {
                float near = Mathf.Exp(-Mathf.Abs(j - at - 0.5f) * 0.25f);
                Vector3 back = (j <= at ? s.p[Id(0, 0)] : s.p[Id(0, N)]) - s.p[Id(0, j)];
                Vector3 kick = (push + back.normalized * 2.5f + Random.insideUnitSphere * 1.2f + Vector3.up * 0.8f) * near * Step;
                for (int row = 0; row < 2; row++) if (!s.pin[Id(row, j)]) s.q[Id(row, j)] -= kick;
            }
            Vector3 pos = (s.p[Id(0, at)] + s.p[Id(1, at + 1)]) * 0.5f;
            if (rip != null) AudioSource.PlayClipAtPoint(rip, pos, 1f);
        }

        /// <summary>Desgarro de plástico sintetizado: chasquido seco y crujidos que se espacian (≈ 0,45 s).</summary>
        static AudioClip MakeRip()
        {
            const int rate = 44100;
            int len = (int)(rate * 0.5f);
            var data = new float[len];
            var rnd = new System.Random(7);
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / rate;
                float density = Mathf.Lerp(0.5f, 0.02f, Mathf.Clamp01(t / 0.4f));   // crujidos cada vez más sueltos
                float grain = rnd.NextDouble() < density * 0.08f ? (float)(rnd.NextDouble() * 2 - 1) * 4f : 0f;
                float noise = (float)(rnd.NextDouble() * 2 - 1);
                float env = t < 0.006f ? t / 0.006f : Mathf.Exp(-(t - 0.006f) * 9f);
                float x = noise * env * 0.6f + grain * env;
                lp += (x - lp) * 0.35f;              // quita el siseo agudo
                hp = 0.97f * (hp + lp - prev);       // y el grave
                prev = lp;
                data[i] = Mathf.Clamp(hp * 0.9f, -1f, 1f);
            }
            var clip = AudioClip.Create("cinta_rasgada", len, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
