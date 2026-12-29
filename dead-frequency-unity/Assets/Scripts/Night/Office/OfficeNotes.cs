// Notas de la oficina (port de data/officeNotes.ts + OfficeOverlay.drawNotes/drawCalendar + hotspots de NightScene.ts).
//  - La nota de bienvenida de R. (nodo "note" de la estación).
//  - Las notas y recortes que van apareciendo en el corcho (nodo "corkboard"): una cada pocas noches, y se quedan.
//    Se crean como papelitos 3D sobre el corcho, con la tinta dibujada a mano (textura procedural).
//  - El calendario de la pared (nodo "calendar"): noviembre de 1991, días pasados tachados y el de hoy rodeado.
// Clic sobre una nota / el calendario (con la vista de la oficina, sin cámaras) = se lee en un recuadro abajo.
// Si la noche trae nota nueva, aviso «Hay una nota nueva clavada en el corcho.» después de los consejos.
// Se añade solo a cualquier escena con OfficeController (no hace falta tocar la escena ni el editor).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class OfficeNotes : MonoBehaviour
    {
        public sealed class Note
        {
            public string Id;
            public int Night;
            /// <summary>Centro, tamaño y giro del papel en el panorama web (corcho: x 1188..1376, y 154..294).
            /// Ya están clavadas en la estación: la nota de R. (1202..1248 × 169..230), el recorte (1327..1362 × 169..218) y la
            /// tarjeta (1323..1354 × 258..281). Las demás van en los huecos, sin pisarse (29-12; lo comprueba DebugOverlaps).</summary>
            public float X, Y, W, H, Rot;
            public bool Clipping;
            public string Text;
        }

        public const string WelcomeText =
            "NORMAS DE LA OFICINA · 1981 (hoja plastificada)\n1. El termo es de Prieto.\n2. El último apaga la luz.\n3. Si alguien pregunta por mí, no estoy.\n— R.\n(Debajo, a lápiz y con otra letra: «Hola, Mikel. Estás en tu casa.»)";

        public static readonly Note[] Notes =
        {
            new Note
            {
                Id = "n2", Night = 2, X = 1213, Y = 264, W = 42, H = 48, Rot = 0.04f,
                Text = "PROGRAMA INFANTIL · septiembre de 1981\n" +
                       "18:00 merienda. 18:30 cuentos. 19:45 canción de despedida, con Irene.\n(Alguien ha rodeado la última línea.)",
            },
            new Note
            {
                Id = "n3", Night = 3, X = 1300, Y = 262, W = 36, H = 48, Rot = -0.05f, Clipping = true,
                Text = "RECORTE · El Diario del Valle, noviembre de 1981\n" +
                       "SAN MARTÍN DEL VALLE. Sin noticias de Irene, la joven que cantaba en Radio Kilohercio. " +
                       "Su madre asegura que llamó esa misma noche, «con una voz muy rara», y colgó sin despedirse.\n(Alguien ha rodeado «una voz muy rara» con bolígrafo.)",
            },
            new Note
            {
                Id = "n5", Night = 5, X = 1288, Y = 194, W = 56, H = 44, Rot = -0.06f,
                Text = "ENTRADA · «LA HORA KILOHERCIO» · 13 de noviembre de 1983\n" +
                       "Fila 4, butaca 7. Sin cortar.\nAl dorso: «Se ruega al público que permanezca sentado hasta el final.»",
            },
            new Note
            {
                Id = "n7", Night = 7, X = 1347, Y = 238, W = 38, H = 30, Rot = 0.03f,
                Text = "LISTA DE PERSONAL · 1982 (fotocopia)\n" +
                       "Tres nombres tachados con la misma tinta. Al lado de cada uno, la misma fecha: 22 de septiembre de 1981.\n" +
                       "En el margen: «Firmaron porque se lo pedí yo.» — R.",
            },
            new Note
            {
                Id = "n9", Night = 9, X = 1257, Y = 260, W = 34, H = 42, Rot = 0.05f,
                Text = "ORDEN DE DERRIBO · Finca Kilohercio\n" +
                       "Viernes 22 de noviembre, a primera hora. Se comprobará que el edificio está vacío.\n(«Vacío» está tachado.)",
            },
        };

        public static List<Note> NotesForNight(int night)
        {
            var l = new List<Note>();
            foreach (var n in Notes) if (n.Night <= night) l.Add(n);
            return l;
        }

        /// <summary>Día de noviembre de 1991 de cada noche: la oferta sale el martes 12; la noche 1 es el 13 (ocho años
        /// justos del directo de 1983) y las noches 1-10 van del 13 al 22 (la 5, el directo, cae en domingo 17).</summary>
        public static int NightDay(int night)
        {
            int n = Mathf.Clamp(night, 1, 10);
            return n + 12;
        }

        // ------------------------------------------------------------------ Arranque automático

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnsureInScene();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) { EnsureInScene(); }

        static void EnsureInScene()
        {
            if (FindAnyObjectByType<OfficeController>() == null) return;
            if (FindAnyObjectByType<OfficeNotes>() != null) return;
            new GameObject("OfficeNotes").AddComponent<OfficeNotes>();
        }

        // ------------------------------------------------------------------ Estado

        [Tooltip("Distancia máxima (m) para poder leer algo con el ratón.")]
        public float maxDistance = 8f;

        enum TargetKind { Welcome, Note, Calendar }

        class Target
        {
            public TargetKind kind;
            public Note note;
            public Renderer[] renderers;
            public string label;
            public DFOutline.Handle outline;   // contorno de lo clicable (02-12-2026)
        }

        /// <summary>Solo pruebas: piezas con contorno de cada nota / calendario.</summary>
        public List<KeyValuePair<string, int>> DebugOutlines()
        {
            var l = new List<KeyValuePair<string, int>>();
            foreach (Target t in targets) l.Add(new KeyValuePair<string, int>(t.label, t.outline != null ? t.outline.Parts : 0));
            return l;
        }

        /// <summary>Solo pruebas: monta todas las notas (las de la noche 10) y devuelve las parejas de papeles del corcho que se pisan.</summary>
        public List<string> DebugOverlaps()
        {
            Transform board = StationFind.Find("corkboard");
            var l = new List<string>();
            if (board == null) { l.Add("no hay corcho"); return l; }
            foreach (Target t in targets) if (t.kind == TargetKind.Note) foreach (Renderer r in t.renderers) if (r != null) r.gameObject.SetActive(false);
            targets.RemoveAll(t => t.kind == TargetKind.Note);
            night = 10; BuildCorkNotes(board);
            var papers = new List<Renderer>();
            foreach (string n in new[] { "note", "cork_clipping", "cork_card" }) { Transform t = StationFind.Find(n); Renderer r = t != null ? t.GetComponent<Renderer>() : null; if (r != null) papers.Add(r); }
            foreach (Target t in targets) if (t.kind == TargetKind.Note) papers.Add(t.renderers[0]);
            Bounds edge = board.GetComponentInChildren<Renderer>().bounds;
            for (int i = 0; i < papers.Count; i++)
            {
                Bounds a = papers[i].bounds;
                if (a.min.x < edge.min.x || a.max.x > edge.max.x || a.min.y < edge.min.y || a.max.y > edge.max.y) l.Add(papers[i].name + " se sale");
                for (int j = i + 1; j < papers.Count; j++)
                {
                    Bounds b = papers[j].bounds;
                    if (a.min.x < b.max.x && b.min.x < a.max.x && a.min.y < b.max.y && b.min.y < a.max.y) l.Add(papers[i].name + " × " + papers[j].name);
                }
            }
            return l;
        }

        void UpdateOutlines()
        {
            bool show = office.ViewCamera != null && !office.Locked && !office.IsDisabled && !office.CamerasUp && !Jumpscare.Cinematic && message == null;
            if (show) { var hud = FindAnyHud(); if (hud != null && hud.ShowingEndScreen) show = false; }
            foreach (Target t in targets)
                if (t.outline != null) t.outline.Set(show, show && t == hovered);
        }

        readonly List<Target> targets = new List<Target>();
        readonly List<Object> created = new List<Object>();
        OfficeController office;
        int night;
        bool built;
        Target hovered;

        // Mensaje en pantalla (NightScene.showMessage).
        string message;
        bool messageCalendar;
        float messageUntil;
        float messageOpenedAt;

        bool toastScheduled;
        float playTime;

        void OnDestroy()
        {
            foreach (Object o in created) if (o != null) Destroy(o);
        }

        void Update()
        {
            if (office == null) office = Night.Office as OfficeController;
            if (office == null) return;
            if (!built) Build();

            UpdateToast();

            if (message != null && Time.time > messageUntil) message = null;

            bool usable = CanInteract();
            hovered = usable && message == null ? Pick() : null;
            UpdateOutlines();

            if (PauseMenu.Paused || !Input.GetMouseButtonDown(0)) return;
            if (message != null)
            {
                // Clic en cualquier sitio cierra el recuadro (no el mismo clic que lo abrió).
                if (Time.time > messageOpenedAt + 0.05f) message = null;
                return;
            }
            if (hovered == null) return;
            AmbienceController.PlayClick(0.95f);
            switch (hovered.kind)
            {
                case TargetKind.Welcome: Show(WelcomeText, 10f, false); break;
                case TargetKind.Note: Show(hovered.note.Text, 14f, false); break;
                case TargetKind.Calendar: Show(null, 10f, true); break;
            }
        }

        void Show(string text, float seconds, bool calendar)
        {
            message = calendar ? "" : text;
            messageCalendar = calendar;
            messageUntil = Time.time + seconds;
            messageOpenedAt = Time.time;
        }

        bool CanInteract()
        {
            if (AutoShot.Active) return false;
            if (office.Locked || office.IsDisabled || office.CamerasUp || office.TabletRaise > 0.02f || CodeNotebook.IsOpen) return false;
            var radio = Night.Radio as RadioController;
            if (radio != null && radio.PointerOverPanel) return false;
            var hud = FindAnyHud();
            if (hud != null && hud.ShowingEndScreen) return false;
            return office.ViewCamera != null;
        }

        HudController hudCache;
        HudController FindAnyHud()
        {
            if (hudCache == null) hudCache = FindAnyObjectByType<HudController>();
            return hudCache;
        }

        Target Pick()
        {
            Camera cam = office.ViewCamera;
            Vector3 mp = Input.mousePosition;
            if (mp.x < 0 || mp.y < 0 || mp.x > Screen.width || mp.y > Screen.height) return null;
            Ray ray = cam.ScreenPointToRay(mp);
            Target best = null;
            float bestD = maxDistance;
            foreach (Target t in targets)
            {
                foreach (Renderer r in t.renderers)
                {
                    if (r == null || !r.enabled) continue;
                    float d;
                    if (r.bounds.IntersectRay(ray, out d) && d < bestD)
                    {
                        // Las notas del corcho ganan al propio corcho/calendario si se solapan.
                        bestD = d - (t.kind == TargetKind.Note ? 0.05f : 0f);
                        best = t;
                    }
                }
            }
            return best;
        }

        // ------------------------------------------------------------------ Montaje

        void Build()
        {
            built = true;
            night = RadioController.CurrentNightNumber();

            Transform welcome = StationFind.Find("note");
            if (welcome != null) AddTarget(TargetKind.Welcome, null, welcome, "Nota");

            Transform cal = StationFind.Find("calendar");
            if (cal != null) AddTarget(TargetKind.Calendar, null, cal, "Calendario");

            Transform board = StationFind.Find("corkboard");
            if (board != null) BuildCorkNotes(board);
        }

        void AddTarget(TargetKind kind, Note note, Transform t, string label)
        {
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            targets.Add(new Target { kind = kind, note = note, renderers = rs, label = label, outline = DFOutline.Add(rs) });
        }

        /// <summary>Plano del corcho: centro, normal (hacia el guarda), arriba y derecha (vistos desde la silla).</summary>
        bool BoardFrame(Transform board, out Vector3 center, out Vector3 normal, out Vector3 up, out Vector3 right,
            out float width, out float height, out float thickness)
        {
            center = normal = up = right = Vector3.zero;
            width = height = thickness = 0f;
            MeshFilter mf = board.GetComponentInChildren<MeshFilter>();
            Renderer rend = board.GetComponentInChildren<Renderer>();
            if (rend == null) return false;
            Vector3 eye = office.EyePosition;
            if (mf != null && mf.sharedMesh != null)
            {
                Transform t = mf.transform;
                Bounds lb = mf.sharedMesh.bounds;
                Vector3 s = t.lossyScale;
                Vector3 size = new Vector3(Mathf.Abs(lb.size.x * s.x), Mathf.Abs(lb.size.y * s.y), Mathf.Abs(lb.size.z * s.z));
                Vector3[] axes = { t.right, t.up, t.forward };
                float[] ext = { size.x, size.y, size.z };
                int k = 0;
                for (int i = 1; i < 3; i++) if (ext[i] < ext[k]) k = i;
                center = t.TransformPoint(lb.center);
                normal = axes[k].normalized;
                thickness = ext[k];
                int a = (k + 1) % 3, b = (k + 2) % 3;
                int ui = Mathf.Abs(Vector3.Dot(axes[a].normalized, Vector3.up)) >= Mathf.Abs(Vector3.Dot(axes[b].normalized, Vector3.up)) ? a : b;
                int si = ui == a ? b : a;
                up = axes[ui].normalized;
                if (Vector3.Dot(up, Vector3.up) < 0f) up = -up;
                height = ext[ui];
                width = ext[si];
            }
            else
            {
                Bounds wb = rend.bounds;
                center = wb.center;
                Vector3 e = wb.size;
                if (e.x <= e.z) { normal = Vector3.right; thickness = e.x; width = e.z; }
                else { normal = Vector3.forward; thickness = e.z; width = e.x; }
                height = e.y;
                up = Vector3.up;
            }
            if (Vector3.Dot(normal, eye - center) < 0f) normal = -normal;
            // Derecha vista desde delante: forward del espectador = -normal.
            right = Vector3.Cross(up, -normal).normalized;
            return width > 0.01f && height > 0.01f;
        }

        void BuildCorkNotes(Transform board)
        {
            List<Note> list = NotesForNight(night);
            if (list.Count == 0) return;
            Vector3 c, n, up, right;
            float bw, bh, th;
            if (!BoardFrame(board, out c, out n, out up, out right, out bw, out bh, out th)) return;

            // Corcho del panorama web: x 1188..1376 (188 px), y 154..294 (140 px).
            const float X0 = 1188f, Y0 = 154f, PW = 188f, PH = 140f;
            float sx = bw / PW, sy = bh / PH;
            Shader sh = Shader.Find("HDRP/Lit");
            if (sh == null) sh = Shader.Find("Legacy Shaders/Diffuse");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            if (sh == null) return;

            int i = 0;
            foreach (Note note in list)
            {
                float u = (note.X - X0) / PW - 0.5f;
                float v = 0.5f - (note.Y - Y0) / PH;
                Vector3 pos = c + right * (u * bw) + up * (v * bh) + n * (th * 0.5f + 0.004f + i * 0.0008f);
                i++;

                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "CorkNote_" + note.Id;
                Collider col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                go.transform.SetParent(transform, true);
                go.transform.position = pos;
                // El quad se ve por su cara -Z: forward = -normal lo deja mirando al guarda.
                go.transform.rotation = Quaternion.LookRotation(-n, up) * Quaternion.AngleAxis(note.Rot * Mathf.Rad2Deg, Vector3.forward);
                go.transform.localScale = new Vector3(note.W * sx, note.H * sy, 1f);

                Texture2D tex = PaperTexture(note, note.Night == night);
                var mat = new Material(sh) { mainTexture = tex };
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                created.Add(go);
                created.Add(mat);
                created.Add(tex);

                string label = note.Night == night ? "Nota nueva" : note.Clipping ? "Recorte" : "Nota";
                targets.Add(new Target { kind = TargetKind.Note, note = note, renderers = new Renderer[] { mr }, label = label, outline = DFOutline.Add(new Renderer[] { mr }) });
            }
        }

        /// <summary>Papel con garabatos de tinta (OfficeOverlay.drawNotes), 6 px por píxel del panorama.</summary>
        static Texture2D PaperTexture(Note n, bool fresh)
        {
            const int K = 6;
            int w = Mathf.Max(8, Mathf.RoundToInt(n.W * K)), h = Mathf.Max(8, Mathf.RoundToInt(n.H * K));
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "note_" + n.Id };
            Color paper = n.Clipping ? GuiKit.Hex("#b7b2a2") : fresh ? GuiKit.Hex("#d9d3bf") : GuiKit.Hex("#c9c3ae");
            var px = new Color[w * h];
            for (int i = 0; i < px.Length; i++) px[i] = paper;
            int lines = Mathf.FloorToInt((n.H - 12f) / 5f);
            for (int i = 0; i < lines; i++)
            {
                float y = 9f + i * 5f; // desde arriba, en px del panorama
                float len = (n.W - 10f) * (0.55f + 0.45f * Mathf.Abs(Mathf.Sin(i * 2.7f + n.X)));
                Color ink;
                float thick, lineLen;
                if (n.Clipping)
                {
                    ink = i == 0 ? new Color(0.08f, 0.08f, 0.08f, 0.85f) : new Color(0.16f, 0.16f, 0.16f, 0.45f);
                    thick = i == 0 ? 3f : 1.4f;
                    lineLen = i == 0 ? n.W - 10f : len;
                }
                else
                {
                    ink = new Color(25 / 255f, 30 / 255f, 90 / 255f, 0.6f);
                    thick = 1.3f;
                    lineLen = len;
                }
                Blend(px, w, h, Mathf.RoundToInt(5f * K), Mathf.RoundToInt(y * K), Mathf.RoundToInt(lineLen * K), Mathf.Max(1, Mathf.RoundToInt(thick * K)), ink);
            }
            // Chincheta roja arriba en el centro.
            int cx = w / 2, cy = Mathf.RoundToInt(3f * K), rad = Mathf.RoundToInt(2.2f * K);
            Color pin = GuiKit.Hex("#a01a12");
            for (int y = -rad; y <= rad; y++)
                for (int x = -rad; x <= rad; x++)
                    if (x * x + y * y <= rad * rad) Blend(px, w, h, cx + x, cy + y, 1, 1, pin);
            tex.SetPixels(px);
            tex.Apply(true);
            return tex;
        }

        /// <summary>Rectángulo (x, y desde arriba) mezclado sobre el papel.</summary>
        static void Blend(Color[] px, int w, int h, int x0, int yTop, int rw, int rh, Color c)
        {
            for (int y = yTop; y < yTop + rh; y++)
            {
                int row = h - 1 - y;
                if (row < 0 || row >= h) continue;
                for (int x = x0; x < x0 + rw; x++)
                {
                    if (x < 0 || x >= w) continue;
                    int i = row * w + x;
                    px[i] = Color.Lerp(px[i], new Color(c.r, c.g, c.b, 1f), c.a);
                }
            }
        }

        // ------------------------------------------------------------------ Aviso de nota nueva

        static readonly Dictionary<int, int> DefaultTipCount = new Dictionary<int, int> { { 1, 3 }, { 2, 3 }, { 3, 3 }, { 5, 1 }, { 10, 1 } };

        void UpdateToast()
        {
            if (toastScheduled) return;
            INightClock clock = Night.Clock;
            if (clock == null || !clock.Running) return;
            playTime += Time.deltaTime;
            bool fresh = false;
            foreach (Note n in Notes) if (n.Night == night) fresh = true;
            if (!fresh) { toastScheduled = true; return; }
            int tips;
            var nc = clock as NightClock;
            if (nc != null && nc.Config != null && nc.Config.NightNumber == night && nc.Config.Tips != null) tips = nc.Config.Tips.Length;
            else if (!DefaultTipCount.TryGetValue(night, out tips)) tips = 0;
            if (playTime < 0.5f + tips * 7.5f) return;
            toastScheduled = true;
            var hud = FindAnyHud();
            if (hud != null && !hud.ShowingEndScreen) hud.ShowToast("Hay una nota nueva clavada en el corcho.", 6f);
        }

        // ------------------------------------------------------------------ Dibujo

        void OnGUI()
        {
            if (hovered == null && message == null) return;
            GuiKit.BeginVirtual();
            GUI.depth = -20;

            if (message != null)
            {
                if (messageCalendar) DrawCalendar();
                else DrawMessage(message);
                return;
            }

            // Etiqueta junto al cursor (como el hotspot de la web).
            Vector2 m = GuiKit.Mouse;
            string label = hovered.label + "  (clic para leer)";
            float tw = GuiKit.TextWidth(label, 16) + 20f;
            var r = new Rect(m.x + 16f, m.y + 12f, tw, 28f);
            GuiKit.Fill(r, new Color(0.03f, 0.03f, 0.02f, 0.82f));
            GuiKit.Text(label, r.x + 10f, r.y + 20f, 16, GuiKit.Hex("#e8e0c0"), 0, false, false);
        }

        static Rect MessageRect()
        {
            const float w = 780f, h = 250f;
            return new Rect((GuiKit.W - w) / 2f, GuiKit.H - h - 70f, w, h);
        }

        static void DrawMessage(string text)
        {
            Rect r = MessageRect();
            GuiKit.Fill(r, new Color(10 / 255f, 10 / 255f, 8 / 255f, 0.92f));
            GuiKit.Stroke(r, new Color(200 / 255f, 190 / 255f, 150 / 255f, 0.35f), 1f);
            GuiKit.Wrapped(text, r.x + 24f, r.y + 34f, r.width - 48f, 18, GuiKit.Hex("#d9d4bd"));
            GuiKit.Text("(clic para cerrar)", r.xMax - 16f, r.yMax - 10f, 14, GuiKit.Hex("#6d6a5d"), 2, false, false);
        }

        /// <summary>Calendario de noviembre de 1991 (el 1 fue viernes): pasados tachados, hoy rodeado; el 13 en rojo.</summary>
        void DrawCalendar()
        {
            const float w = 520f, h = 330f;
            var r = new Rect((GuiKit.W - w) / 2f, GuiKit.H - h - 70f, w, h);
            GuiKit.Fill(r, GuiKit.Hex("#e4dcc4", 0.97f));
            GuiKit.Stroke(r, GuiKit.Hex("#5a4a30"), 2f);
            GuiKit.Fill(new Rect(r.x, r.y, r.width, 46f), GuiKit.Hex("#8a1c14"));
            GuiKit.Text("NOVIEMBRE 1991",r.x + w / 2f, r.y + 32f, 22, GuiKit.Hex("#f4ead0"), 1, true, false);

            string[] heads = { "LUN", "MAR", "MIÉ", "JUE", "VIE", "SÁB", "DOM" };
            float gx = r.x + 20f, gy = r.y + 60f, cw = (w - 40f) / 7f, ch = 40f;
            Color ink = GuiKit.Hex("#2a2418");
            for (int i = 0; i < 7; i++) GuiKit.Text(heads[i], gx + cw * i + cw / 2f, gy + 14f, 13, i == 6 ? GuiKit.Hex("#8a1c14") : ink, 1, true, false);

            int today = NightDay(night);
            Color marker = new Color(25 / 255f, 20 / 255f, 60 / 255f, 0.9f);
            for (int d = 1; d <= 30; d++)
            {
                // 1 de noviembre de 1991 = viernes -> columna 4 (semana empezando en lunes).
                int idx = d + 3;
                int col = idx % 7, row = idx / 7;
                float cx = gx + cw * col + cw / 2f, cy = gy + 24f + row * ch + ch / 2f;
                GuiKit.Text(d.ToString(), cx, cy + 7f, 18, col == 6 || d == 13 ? GuiKit.Hex("#8a1c14") : ink, 1, false, false);
                if (d < today) GuiKit.Text("✕", cx, cy + 12f, 34, marker, 1, false, false);
                else if (d == today) GuiKit.Text("◯", cx, cy + 13f, 40, marker, 1, false, false);
            }
            GuiKit.Text("(clic para cerrar)", r.xMax - 12f, r.yMax - 8f, 13, GuiKit.Hex("#6d6a5d"), 2, false, false);
        }
    }
}
