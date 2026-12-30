// Cuadro de cámaras (29-12-2026, fran): está en la pared de DETRÁS de la silla. Para usarlo hay que darse la vuelta del todo y
// dejar de ver las puertas.
//  · Desde la noche 4 las cámaras se caen de vez en cuando (se oye un chasquido y su pantalla se queda en estática). Cada una
//    tiene un pulsador con su piloto: verde = da imagen, rojo que parpadea = caída, ámbar = arrancando. Al pulsar el de una
//    caída vuelve en RestartTime s, pero solo mientras se está de cara al cuadro.
//  · El Coro, cuando la luz lo echa de la puerta, se mete en cualquier sala (AISystem.StartWander). Se le busca con las
//    cámaras, se marca aquí la sala y se tira de la palanca SOBRETENSIÓN: si está allí, vuelve a su cabina (AISystem.Overload).
//    La descarga apaga siempre la cámara de esa sala y hace saltar el fusible de la luz (fran), haya acertado o no.
// API para otros sistemas (p. ej. un personaje que apague cámaras): Current, IsDown, Drop, DownCount, Restarted, RandomFalls.
// Solo ratón. Lo crea OfficeController.
// En el paseo (escena Paseo) no hay OfficeController: el mismo cuadro se crea aquí solo como decorado (30-12-2026, fran), en el
// mismo sitio que en la noche. Ahí no se puede usar, no hace ruido y Current sigue siendo null.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class CamPanel : MonoBehaviour
    {
        /// <summary>Lo llama OfficeController al arrancar.</summary>
        public static void Ensure()
        {
            if (Current != null) return;
            new GameObject("CamPanel").AddComponent<CamPanel>();
        }

        // ------------------------------------------------------------------ Paseo
        bool decor;
        Camera walkCam;
        /// <summary>Solo pruebas: el cuadro de decorado del paseo (null si no hay) y su sitio.</summary>
        internal static CamPanel Decorado { get; private set; }
        internal Transform DebugRoot => root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnLoaded; SceneManager.sceneLoaded += OnLoaded;
            EnsureWalk();
            PanelPaseoTest.Boot();
        }

        static void OnLoaded(Scene s, LoadSceneMode m) => EnsureWalk();

        static void EnsureWalk()
        {
            if (Decorado == null && SceneManager.GetActiveScene().name == Flow.WalkScene) new GameObject("CamPanel_paseo").AddComponent<CamPanel>();
        }

        void UpdateDecor()
        {
            if (!built)
            {
                // El mismo puesto que en la noche (OfficeController.SetupView).
                Transform seat = StationFind.Find("OfficeCam"), mon = StationFind.Find("Monitor");
                if (seat == null || mon == null) { Debug.LogWarning("[Office] Paseo sin oficina: no pongo el cuadro."); enabled = false; return; }
                Vector3 toMon = StationFind.Flat(mon.position - seat.position), dir = StationFind.Flat(StationFind.BestAxis(seat, toMon, true));
                Build(seat.position, (dir.sqrMagnitude < 0.05f ? toMon : dir).normalized);
                bool power = Flow.CurrentNight >= FirstNight;   // como en la noche: antes de la 4 no tiene corriente
                foreach (var u in units) { Emit(u.lamp, power ? new Color(0.12f, 0.8f, 0.22f) * 0.55f : Color.black); Emit(u.frame, Color.black); }
                Emit(leverLamp, Color.black);
                leverPivot.localRotation = Quaternion.Euler(32f, 0f, 0f);
            }
            if (walkCam == null) walkCam = Camera.main;
            bool near = walkCam != null && (walkCam.transform.position - root.position).sqrMagnitude < 36f;
            if (glow.enabled != near) glow.enabled = near;
        }

        // ------------------------------------------------------------------ Reglas
        public const int FirstNight = 4, MaxDown = 2;
        public const float RestartTime = 5f, ChargeTime = 1.5f, Cooldown = 8f;
        const float FaceYaw = 110f;            // a partir de aquí se está de cara al cuadro
        const float FallMin = 45f, FallMax = 75f;

        /// <summary>El cuadro de la oficina actual (null fuera de la oficina).</summary>
        public static CamPanel Current { get; private set; }
        /// <summary>Una cámara ha terminado de reiniciarse (sala).</summary>
        public event Action<string> Restarted;
        /// <summary>false = esta noche no se caen solas (las tira otro).</summary>
        public bool RandomFalls = true;
        /// <summary>Cámara marcada en el cuadro (null = ninguna).</summary>
        public string Selected { get; private set; }
        public int Hits { get; private set; }
        public int Misses { get; private set; }
        public int Falls { get; private set; }

        class Unit
        {
            public string id, room, name;
            public bool down, restarting;
            public float progress;
            public Transform button; public Vector3 home; public float pressedAt = -9f;
            public Renderer lamp, frame, body;
            public DFOutline.Handle outline;
        }

        readonly List<Unit> units = new List<Unit>();
        Unit lever;                            // la palanca reutiliza Unit para el clic y el contorno
        Transform leverPivot; Renderer leverLamp; Light glow;
        float leverT, charge = -1f, readyAt, nextFall = -1f, flash;
        bool built;
        OfficeController office; RadioController radio; HudController hud;
        AudioSource src, hum;
        Unit hovered;
        Transform root;
        Material dark, metal, lampBase;

        public int NightNo => NightDirector.Instance != null && NightDirector.Instance.Config != null ? NightDirector.Instance.Config.NightNumber : 0;
        /// <summary>¿Tiene corriente? (desde la noche 4, jugando y sin apagón)</summary>
        public bool Live
        {
            get
            {
                var p = Night.Power as PowerSystem;
                return built && NightNo >= FirstNight && Night.Clock != null && Night.Clock.Running && (p == null || !p.IsOutage);
            }
        }

        public bool Facing => office != null && !office.CamerasUp && Mathf.Abs(office.Yaw) > FaceYaw;
        public int DownCount { get { int n = 0; foreach (var u in units) if (u.down) n++; return n; } }

        Unit Find(string room) { foreach (var u in units) if (u.room == room) return u; return null; }
        public bool IsDown(string room) { var u = Find(room); return u != null && u.down; }
        public bool IsRestarting(string room) { var u = Find(room); return u != null && u.restarting; }

        /// <summary>Tira una cámara (no hace nada si ya está caída).</summary>
        public void Drop(string room)
        {
            var u = Find(room);
            if (u == null || u.down) return;
            u.down = true; u.restarting = false; u.progress = 0f;
            Falls++;
            Play("sfx/toggle_0", 0.7f, 0.7f);
            AmbienceController.PlayOneShot("glitch_2", 0.45f, 0.8f);
        }

        void Awake()
        {
            decor = SceneManager.GetActiveScene().name == Flow.WalkScene;
            foreach (var c in CctvMap.Cameras) units.Add(new Unit { id = c.id, room = c.room, name = c.name });
            if (decor) { Decorado = this; return; }
            Current = this;
            src = StationFind.MakeSource(gameObject, 0f, false);
            hum = StationFind.MakeSource(gameObject, 0f, true);
            hum.clip = Night.Clip("loop/buzz"); hum.volume = 0f;
        }

        void OnDestroy()
        {
            if (Decorado == this) Decorado = null;
            if (Current == this) Current = null;
            if (!decor) AISystem.AvoidHide = null;
        }

        void Play(string clip, float vol, float pitch = 1f)
        {
            src.pitch = pitch;
            StationFind.PlayOneShot(src, Night.Clip(clip), vol);
        }

        // ------------------------------------------------------------------ Bucle
        void Update()
        {
            if (decor) { UpdateDecor(); return; }
            if (office == null) office = Night.Office as OfficeController;
            if (radio == null) radio = Night.Radio as RadioController;
            if (office == null || office.ViewCamera == null) return;
            if (!built) Build(office.EyePos, office.BaseForward);
            // Noche 5: en el directo hace falta la CAM 1A; ahí no se esconde el Coro ni se cae sola.
            AISystem.AvoidHide = NightNo == 5 ? NightData.Estudio : null;

            float dt = Time.deltaTime;
            bool live = Live;
            if (live) { TickFalls(); TickRestarts(dt); TickLever(dt); }
            else charge = -1f;
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);

            hovered = CanInteract() ? Pick(Input.mousePosition) : null;
            if (hovered != null && !PauseMenu.Paused && Input.GetMouseButtonDown(0)) Press(hovered);
            Paint(live);
        }

        void TickFalls()
        {
            if (nextFall < 0f) nextFall = Time.time + NextGap() * 0.7f;
            if (!RandomFalls || Time.time < nextFall) return;
            var boss = NightDirector.Instance != null ? NightDirector.Instance.Boss as OnAirBoss : null;
            if (DownCount >= MaxDown || (boss != null && boss.Live)) { nextFall = Time.time + 6f; return; }
            nextFall = Time.time + NextGap();
            var ok = units.FindAll(u => !u.down && u.room != NightData.Generador && u.room != AISystem.AvoidHide);
            if (ok.Count > 0) Drop(ok[UnityEngine.Random.Range(0, ok.Count)].room);
        }

        float NextGap() => UnityEngine.Random.Range(FallMin, FallMax) * (NightNo == 10 ? 1.6f : 1f);

        void TickRestarts(float dt)
        {
            bool any = false, facing = Facing;
            foreach (var u in units)
            {
                if (!u.restarting) continue;
                any = true;
                if (!facing) continue;
                u.progress += dt / RestartTime;
                if (u.progress < 1f) continue;
                u.down = u.restarting = false; u.progress = 0f;
                Play("sfx/toggle_1", 0.8f);
                if (Restarted != null) Restarted(u.room);
            }
            bool on = (any && facing) || charge >= 0f;
            if (hum.clip == null) return;
            hum.volume = Mathf.MoveTowards(hum.volume, on ? (charge >= 0f ? 0.5f : 0.16f) : 0f, dt * 1.5f);
            hum.pitch = charge >= 0f ? 1f + charge / ChargeTime : 1f;
            if (hum.volume > 0f && !hum.isPlaying) hum.Play(); else if (hum.volume <= 0f && hum.isPlaying) hum.Stop();
        }

        void TickLever(float dt)
        {
            if (charge < 0f) return;
            charge += dt;
            if (charge < ChargeTime) return;
            charge = -1f; readyAt = Time.time + Cooldown; flash = 1f;
            Discharge(Selected);
        }

        /// <summary>La descarga: suena en la sala marcada, apaga su cámara y, si el Coro está allí, lo devuelve a su cabina.</summary>
        void Discharge(string room)
        {
            var sys = Night.AI as AISystem;
            Play("sfx/bang_1", 0.55f, 1.2f);
            AmbienceController.PlayOneShot("fuse_pop", 0.8f, 0.7f);
            bool hit = sys != null && sys.Overload(room);
            Drop(room);
            var power = Night.Power as PowerSystem;
            if (power != null) power.Trip(Fuse.LightsCams);   // hay que volver a subirlo en la CAM 6
            if (hit)
            {
                Hits++;
                AmbienceController.PlayOneShot("coro_canto", 0.7f, 1.35f);
                Toast("Tres voces gritan a la vez. Luego, pasos hacia el archivo.");
                if (radio != null) radio.SingCoroCode();
            }
            else Misses++;
            Debug.Log("[DF] Sobretensión en " + room + (hit ? ": el Coro vuelve a su cabina" : ": allí no había nadie"));
        }

        void Toast(string s)
        {
            if (hud == null) hud = FindAnyObjectByType<HudController>();
            if (hud != null) hud.ShowToast(s, 5f);
        }

        void Press(Unit u)
        {
            u.pressedAt = Time.time;
            if (u == lever)
            {
                Play("sfx/toggle_0", 0.8f, 0.8f);
                if (Live && charge < 0f && Selected != null && Time.time >= readyAt) charge = 0f;
                return;
            }
            Play("sfx/toggle_1", 0.6f, 1.1f);
            if (!Live || charge >= 0f) return;   // sin corriente, o con la descarga ya en marcha: la sala no cambia
            Selected = u.room;
            if (u.down) u.restarting = true;
        }

        // ------------------------------------------------------------------ Ratón
        /// <summary>Solo pruebas (AutoShot): deja que el ratón virtual use el cuadro.</summary>
        public static bool DebugMouse;

        bool CanInteract()
        {
            if (AutoShot.Active && !DebugMouse) return false;
            if (office.Locked || office.IsDisabled || office.CamerasUp || office.TabletRaise > 0.02f || Mathf.Abs(office.Yaw) < 90f) return false;
            if (Jumpscare.Cinematic || CodeNotebook.IsOpen || (radio != null && radio.PointerOverPanel)) return false;
            if (hud == null) hud = FindAnyObjectByType<HudController>();
            return hud == null || !hud.ShowingEndScreen;
        }

        Unit Pick(Vector3 mp)
        {
            if (mp.x < 0 || mp.y < 0 || mp.x > Screen.width || mp.y > Screen.height || root == null) return null;
            // el cuadro es plano: se corta el rayo con su plano y se mira en qué casilla cae
            Ray ray = office.ViewCamera.ScreenPointToRay(mp);
            if (!new Plane(-root.forward, root.position).Raycast(ray, out float d)) return null;
            Vector3 l = root.InverseTransformPoint(ray.GetPoint(d));
            if (Mathf.Abs(l.x - LeverX) < 0.13f && Mathf.Abs(l.y) < H / 2f) return lever;
            for (int i = 0; i < units.Count; i++)
            {
                Vector2 c = Slot(i);
                if (Mathf.Abs(l.x - c.x) < DX / 2f && Mathf.Abs(l.y - c.y) < DY / 2f) return units[i];
            }
            return null;
        }

        /// <summary>Solo pruebas: punto de pantalla de un pulsador («1A»...) o de la palanca («palanca»).</summary>
        public Vector3 DebugScreenPoint(string id)
        {
            int i = units.FindIndex(u => u.id == id);
            Vector2 c = i >= 0 ? Slot(i) : new Vector2(LeverX, 0f);
            return office.ViewCamera.WorldToScreenPoint(root.TransformPoint(new Vector3(c.x, c.y, 0f)));
        }
        public string DebugPick(Vector3 screen) { var u = Pick(screen); return u == null ? null : u == lever ? "palanca" : u.id; }
        public bool DebugBuilt => built;
        /// <summary>Solo pruebas: pulsa por su nombre («1A», «palanca») sin ratón.</summary>
        public void DebugPress(string id) { var u = id == "palanca" ? lever : units.Find(x => x.id == id); if (u != null) Press(u); }

        // ------------------------------------------------------------------ Aspecto
        const float W = 1.24f, H = 0.62f, DX = 0.175f, DY = 0.255f, LeverX = 0.465f;
        static Vector2 Slot(int i) => new Vector2(-0.495f + (i % 5) * DX, 0.115f - (i / 5) * DY);

        Material Mat(Color c, float metallic, float smooth)
        {
            var b = StationFind.LitBase();
            if (b == null) return null;
            var m = new Material(b);
            foreach (string t in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" }) if (m.HasProperty(t)) m.SetTexture(t, null);
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            return m;
        }

        Renderer Part(string name, PrimitiveType type, Vector3 pos, Vector3 size, Material m, Transform parent = null)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent != null ? parent : root, false);
            g.transform.localPosition = pos;
            if (type == PrimitiveType.Cylinder) g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            g.transform.localScale = size;
            var r = g.GetComponent<Renderer>();
            if (m != null) r.sharedMaterial = m;
            return r;
        }

        void Build(Vector3 eye, Vector3 forward)
        {
            built = true;
            // Pared de detrás: lo primero que hay a la espalda de la silla, a la altura de los ojos.
            Vector3 back = -StationFind.Flat(forward).normalized;
            Vector3 at = eye + back * 1.95f; Vector3 n = -back;
            // En el paseo el jugador empieza justo detrás de la silla: su cuerpo no cuenta (el cuadro se quedaba pegado a él, en mitad de la oficina).
            RaycastHit hit = default; float near = float.PositiveInfinity;
            foreach (var h in Physics.RaycastAll(eye, back, 5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.distance < near && !(h.collider is CharacterController)) { near = h.distance; hit = h; }
            if (hit.collider != null) { at = hit.point; n = StationFind.Flat(hit.normal).normalized; }
            if (n.sqrMagnitude < 0.5f) n = -back;
            root = new GameObject("cuadro_camaras").transform;
            root.SetParent(transform, false);
            var q = Quaternion.LookRotation(-n);
            root.SetPositionAndRotation(at + n * 0.05f + q * new Vector3(-0.16f, 0f, 0f), q);   // +Z = hacia la pared; +X = derecha de quien lo mira
            Debug.Log("[Office] Cuadro de cámaras en " + root.position.ToString("F2") + " (a " + Vector3.Distance(eye, root.position).ToString("F2") + " m, sobre " + (hit.collider != null ? hit.collider.name : "nada") + ")");

            dark = Mat(new Color(0.15f, 0.17f, 0.155f), 0.2f, 0.35f);
            metal = Mat(new Color(0.45f, 0.45f, 0.42f), 0.9f, 0.5f);
            lampBase = Mat(new Color(0.05f, 0.05f, 0.05f), 0f, 0.7f);
            var plate = Mat(new Color(0.30f, 0.36f, 0.31f), 0.2f, 0.4f);
            var cream = Mat(new Color(0.72f, 0.69f, 0.58f), 0f, 0.4f);
            var red = Mat(new Color(0.45f, 0.05f, 0.04f), 0.1f, 0.5f);

            Part("cuadro_marco", PrimitiveType.Cube, new Vector3(0f, 0f, 0.025f), new Vector3(W + 0.05f, H + 0.05f, 0.05f), dark);
            Part("cuadro_chapa", PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(W, H, 0.02f), plate);
            foreach (float x in new[] { -1f, 1f }) foreach (float y in new[] { -1f, 1f })
                Part("cuadro_tornillo", PrimitiveType.Cylinder, new Vector3(x * (W / 2f - 0.025f), y * (H / 2f - 0.025f), -0.012f), new Vector3(0.018f, 0.004f, 0.018f), metal);

            for (int i = 0; i < units.Count; i++)
            {
                var u = units[i]; Vector2 c = Slot(i);
                u.frame = Part("cuadro_hueco_" + u.id, PrimitiveType.Cube, new Vector3(c.x, c.y, -0.011f), new Vector3(DX - 0.02f, DY - 0.02f, 0.006f), new Material(dark));
                u.lamp = Part("cuadro_piloto_" + u.id, PrimitiveType.Cylinder, new Vector3(c.x, c.y + 0.075f, -0.02f), new Vector3(0.032f, 0.008f, 0.032f), new Material(lampBase));
                u.body = Part("cuadro_pulsador_" + u.id, PrimitiveType.Cube, new Vector3(c.x, c.y - 0.005f, -0.028f), new Vector3(0.07f, 0.07f, 0.03f), cream);
                u.button = u.body.transform; u.home = u.button.localPosition;
                Label(u.id, new Vector2(c.x, c.y - 0.082f), 0.056f);
                u.outline = DFOutline.Add(new[] { u.body });
            }

            lever = new Unit { id = "palanca", name = "Sobretensión" };
            Part("cuadro_palanca_base", PrimitiveType.Cube, new Vector3(LeverX, 0f, -0.012f), new Vector3(0.23f, H - 0.06f, 0.008f), new Material(dark));
            Part("cuadro_palanca_ranura", PrimitiveType.Cube, new Vector3(LeverX, -0.01f, -0.018f), new Vector3(0.03f, 0.26f, 0.006f), metal);
            leverLamp = Part("cuadro_palanca_piloto", PrimitiveType.Cylinder, new Vector3(LeverX, 0.19f, -0.022f), new Vector3(0.05f, 0.01f, 0.05f), new Material(lampBase));
            leverPivot = new GameObject("cuadro_palanca").transform;
            leverPivot.SetParent(root, false); leverPivot.localPosition = new Vector3(LeverX, -0.01f, -0.02f);
            var arm = Part("cuadro_palanca_brazo", PrimitiveType.Cube, new Vector3(0f, 0f, -0.07f), new Vector3(0.018f, 0.018f, 0.14f), metal, leverPivot);
            var grip = Part("cuadro_palanca_puno", PrimitiveType.Cube, new Vector3(0f, 0f, -0.15f), new Vector3(0.13f, 0.036f, 0.036f), red, leverPivot);
            Label("SOBRETENSIÓN", new Vector2(LeverX, -0.235f), 0.034f);
            lever.outline = DFOutline.Add(new[] { arm, grip });

            var lg = new GameObject("cuadro_luz");
            lg.transform.SetParent(root, false); lg.transform.localPosition = new Vector3(0f, 0.32f, -0.75f);
            glow = DFLight.Add(lg, LightType.Point, 0.75f);
            glow.range = 2.2f; glow.color = new Color(1f, 0.86f, 0.62f); glow.shadows = LightShadows.None;
        }

        void Paint(bool live)
        {
            if (root == null) return;
            bool seen = Mathf.Abs(office.Yaw) > 60f && !office.CamerasUp;
            bool lit = seen && live && OfficeDark.Dark < 0.5f;   // sin el fusible de la luz solo quedan los pilotos
            if (glow.enabled != lit) glow.enabled = lit;
            bool canUse = CanInteractLook();
            float t = Time.time;
            foreach (var u in units)
            {
                u.button.localPosition = u.home + Vector3.forward * (t - u.pressedAt < 0.15f ? 0.012f : u.room == Selected && live ? 0.008f : 0f);
                Color c = !live ? Color.black
                    : u.restarting ? new Color(1f, 0.55f, 0.08f) * (Mathf.Repeat(t, 0.5f - 0.35f * u.progress) < 0.12f ? 0.15f : 1f)
                    : u.down ? new Color(1f, 0.06f, 0.03f) * (Mathf.Repeat(t, 0.9f) < 0.5f ? 1f : 0.05f)
                    : new Color(0.12f, 0.8f, 0.22f) * 0.55f;
                Emit(u.lamp, c * (1f - flash));
                Emit(u.frame, u.room == Selected && live ? new Color(0.9f, 0.82f, 0.55f) * 0.22f : Color.black);
                if (u.outline != null) u.outline.Set(canUse, canUse && u == hovered);
            }
            bool ready = live && Selected != null && t >= readyAt;
            Emit(leverLamp, charge >= 0f ? new Color(1f, 0.5f, 0.1f) * (0.3f + 0.7f * charge / ChargeTime) : ready ? new Color(1f, 0.08f, 0.04f) * 0.8f : Color.black);
            float to = charge >= 0f || t - lever.pressedAt < 0.2f ? 1f : 0f;
            leverT = Mathf.MoveTowards(leverT, to, Time.deltaTime * (to > leverT ? 6f : 2f));
            leverPivot.localRotation = Quaternion.Euler(Mathf.Lerp(32f, -32f, leverT), 0f, 0f);
            if (lever.outline != null) lever.outline.Set(canUse, canUse && lever == hovered);
        }

        bool CanInteractLook() => !office.Locked && !office.IsDisabled && !office.CamerasUp && Mathf.Abs(office.Yaw) > 60f && !Jumpscare.Cinematic && (hud == null || !hud.ShowingEndScreen);

        static void Emit(Renderer r, Color c)
        {
            if (r != null && r.sharedMaterial != null) r.sharedMaterial.SetColor("_EmissiveColor", c * DFLight.EmissionNits(1f));
        }

        // Rótulos: letras de 5x7 puntos sobre una textura pequeña por rótulo (sin fuentes ni recursos nuevos).
        static readonly Dictionary<char, string> Glyph = new Dictionary<char, string>
        {
            { '1', "00100 01100 00100 00100 00100 00100 01110" }, { '2', "01110 10001 00001 00110 01000 10000 11111" },
            { '3', "11110 00001 00001 01110 00001 00001 11110" }, { '4', "00010 00110 01010 10010 11111 00010 00010" },
            { '5', "11111 10000 11110 00001 00001 10001 01110" }, { '6', "00110 01000 10000 11110 10001 10001 01110" },
            { 'A', "01110 10001 10001 11111 10001 10001 10001" }, { 'B', "11110 10001 10001 11110 10001 10001 11110" },
            { 'C', "01110 10001 10000 10000 10000 10001 01110" }, { 'S', "01111 10000 10000 01110 00001 00001 11110" },
            { 'O', "01110 10001 10001 10001 10001 10001 01110" }, { 'R', "11110 10001 10001 11110 10100 10010 10001" },
            { 'E', "11111 10000 10000 11110 10000 10000 11111" }, { 'T', "11111 00100 00100 00100 00100 00100 00100" },
            { 'N', "10001 11001 10101 10011 10001 10001 10001" }, { 'I', "01110 00100 00100 00100 00100 00100 01110" },
        };

        /// <summary>Rótulo sobre una chapita crema: texto en una textura pequeña (la Ó lleva su tilde encima).</summary>
        void Label(string text, Vector2 at, float height)
        {
            const int S = 6;                                  // píxeles por punto
            int cw = 6, rows = 12, cols = text.Length * cw + 3;
            var tex = new Texture2D(cols * S, rows * S, TextureFormat.RGBA32, true) { name = "rotulo_" + text, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
            var px = new Color32[tex.width * tex.height];
            var bg = new Color32(196, 188, 158, 255); var ink = new Color32(24, 22, 18, 255);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            void Dot(int x, int y)                            // y desde arriba
            {
                for (int a = 0; a < S; a++) for (int b = 0; b < S; b++) px[(tex.height - 1 - (y * S + b)) * tex.width + x * S + a] = ink;
            }
            for (int k = 0; k < text.Length; k++)
            {
                char ch = text[k]; int x0 = 2 + k * cw;
                if (ch == 'Ó') { ch = 'O'; Dot(x0 + 3, 0); Dot(x0 + 2, 1); }
                if (!Glyph.TryGetValue(ch, out string g)) continue;
                for (int y = 0; y < 7; y++) for (int x = 0; x < 5; x++) if (g[y * 6 + x] == '1') Dot(x0 + x, y + 3);
            }
            tex.SetPixels32(px); tex.Apply(true);
            var m = Mat(Color.white, 0f, 0.3f);
            if (m == null) return;
            m.SetTexture("_BaseColorMap", tex);
            m.SetTextureScale("_BaseColorMap", Vector2.one); m.SetTextureOffset("_BaseColorMap", Vector2.zero);
            float w = height * cols / rows;
            var r = Part("cuadro_rotulo_" + text, PrimitiveType.Quad, new Vector3(at.x, at.y, -0.0165f), new Vector3(w, height, 1f), m);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void OnGUI()
        {
            if (hovered == null || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            GUI.depth = -20;
            Vector2 m = GuiKit.Mouse;
            string label = (hovered == lever ? hovered.name : "CAM " + hovered.id + " · " + hovered.name) + "  (clic)";
            float tw = GuiKit.TextWidth(label, 16) + 20f;
            var r = new Rect(Mathf.Min(m.x + 16f, GuiKit.Right - tw - 4f), m.y + 12f, tw, 28f);
            GuiKit.Fill(r, new Color(0.03f, 0.03f, 0.02f, 0.82f));
            GuiKit.Text(label, r.x + 10f, r.y + 20f, 16, GuiKit.Hex("#e8e0c0"), 0, false, false);
        }
    }
}
