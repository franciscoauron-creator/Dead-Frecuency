// Oficina del jugador (equivale a OfficeView + OfficeDevices + la parte de entrada de NightScene del juego web).
// Cámara sentada en "OfficeCam", giro por bordes de pantalla, persianas y luces de pasillo con sus botones físicos y tablet con clic en la pantalla (OfficeClicks). Q/E/A/D/ESPACIO solo los simulan las pruebas.
using System;
using UnityEngine;

namespace DeadFrequency
{
    [DisallowMultipleComponent]
    public class OfficeController : MonoBehaviour, IOffice
    {
        [Header("Escena (opcional: si está vacío se busca por nombre)")]
        public Transform stationRoot;
        [Tooltip("Cámara del jugador. Si está vacía se usa Camera.main o se crea una.")]
        public Camera viewCamera;
        public float fieldOfView = 72f;

        [Header("Vista (giro por bordes como en la web)")]
        public float maxYaw = 70f;
        public float maxPitch = 7f;
        [Range(0.05f, 0.45f)] public float edgeZone = 0.28f;
        [Tooltip("Grados por segundo con el ratón pegado al borde.")]
        public float maxPanSpeed = 120f;
        public float pitchSmoothing = 4f;

        [Header("Puertas blindadas")]
        public float shutterSpeed = 4.5f;
        [Tooltip("Metros que sube la persiana al abrirse (cerrada = posición exportada).")]
        public float shutterOpenRaise = 2.4f;
        public bool hideShutterWhenOpen = true;

        [Header("Luces de pasillo")]
        [Tooltip("false = pulsar para encender/apagar (como la web). true = mantener pulsado.")]
        public bool holdLights = false;
        [Tooltip("0 = usar la intensidad exportada del FBX.")]
        public float hallLightIntensity = 0f;
        public float hallLightFlicker = 0.12f;

        [Header("Tablet de cámaras")]
        public float tabletSpeed = 1.6f;   // ~0,6 s de acercamiento a la tele

        /// <summary>Boss final: los paneles controlan la puerta contraria.</summary>
        [NonSerialized] public bool SwappedControls;
        /// <summary>Bloquea toda la entrada (jumpscare, cinemáticas).</summary>
        [NonSerialized] public bool Locked;
        /// <summary>Temblor de cámara que suma el Jumpscare (grados).</summary>
        [NonSerialized] public Vector3 ShakeEuler;

        class DoorRig
        {
            public Transform pivot;
            public Vector3 closedPos;
            public Renderer[] renderers;
            public bool closed;
            public bool jammed;
            public float shutter; // 0 abierta ... 1 cerrada
            public bool shown = true;
            public AudioSource src;
        }

        class HallRig
        {
            public GameObject dark;
            public Light[] lights;
            public float[] baseIntensity;
            public bool on;
            public AudioSource src;
            public AudioSource buzz;
            public float seed;
        }

        readonly DoorRig[] doors = { new DoorRig(), new DoorRig() };
        readonly HallRig[] halls = { new HallRig(), new HallRig() };
        static readonly float[] Pan = { -0.85f, 0.85f };

        CctvController cctv;
        Jumpscare jumpscare;
        AudioSource uiSource;
        AudioSource clickSource;

        Transform eye;
        Vector3 eyePos;
        float baseYaw, basePitch;
        float yaw, pitch, targetPitch;

        bool tabletOpen;
        bool radioWasOpen;
        bool disabled;
        bool ready;

        public float TabletRaise { get; private set; }
        public Camera ViewCamera { get { return viewCamera; } }
        public Transform EyeAnchor { get { return eye; } }
        public Vector3 EyePosition { get { return eyePos; } }
        public bool IsDisabled { get { return disabled; } }
        public float Shutter(Side s) { return doors[(int)s].shutter; }

        // ------------------------------------------------------------------ IOffice

        public bool DoorClosed(Side s) { return doors[(int)s].closed; }
        public bool LightOn(Side s) { return halls[(int)s].on; }
        public bool CamerasUp { get { return tabletOpen; } }
        /// <summary>Hacia dónde mira el jugador (grados).</summary>
        public float Yaw { get { return yaw; } }
        public string WatchedRoom { get { return cctv != null ? cctv.WatchedRoom : null; } }

        public void PlayJumpscare(CharId c, Action done)
        {
            ForceCloseTablet();
            if (jumpscare == null) jumpscare = GetComponent<Jumpscare>();
            if (jumpscare == null) jumpscare = gameObject.AddComponent<Jumpscare>();
            jumpscare.Play(c, done);
        }

        // ------------------------------------------------------------------ Ciclo de vida

        void Awake()
        {
            Night.Office = this;
            if (stationRoot != null) StationFind.Root = stationRoot;

            cctv = GetComponent<CctvController>();
            if (cctv == null) cctv = gameObject.AddComponent<CctvController>();
            jumpscare = GetComponent<Jumpscare>();
            if (jumpscare == null) jumpscare = gameObject.AddComponent<Jumpscare>();
            if (GetComponent<AnimatronicPresenter>() == null) gameObject.AddComponent<AnimatronicPresenter>();

            uiSource = StationFind.MakeSource(gameObject, 0f, false);
            clickSource = StationFind.MakeSource(gameObject, 0f, false);
            SetupCamera();
        }

        void OnDestroy()
        {
            if (ReferenceEquals(Night.Office, this)) Night.Office = null;
        }

        void Start()
        {
            SetupView();
            SetupDoor(Side.Left, "Shutter_left");
            SetupDoor(Side.Right, "Shutter_right");
            SetupHall(Side.Left, "HallLight_left", "HallFill_left");
            SetupHall(Side.Right, "HallLight_right", "HallFill_right");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (GetComponent<OfficeDark>() == null) gameObject.AddComponent<OfficeDark>();   // sin fusible de la luz, oficina a oscuras
            CamPanel.Ensure();   // cuadro de detrás: cámaras caídas y sobretensión (29-12-2026)
            ready = true;
        }

        void SetupCamera()
        {
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null)
            {
                var go = new GameObject("OfficeCamera");
                go.tag = "MainCamera";
                viewCamera = go.AddComponent<Camera>();
            }
            if (viewCamera.GetComponent<AudioListener>() == null) viewCamera.gameObject.AddComponent<AudioListener>();
            viewCamera.fieldOfView = fieldOfView;
            viewCamera.nearClipPlane = 0.03f;
            viewCamera.farClipPlane = 300f;
        }

        void SetupView()
        {
            eye = StationFind.Find("OfficeCam");
            Transform monitor = StationFind.Find("Monitor");
            eyePos = eye != null ? eye.position : transform.position;

            Vector3 dir;
            if (eye != null && monitor != null)
            {
                // El eje de mirada exportado es ambiguo: nos quedamos con el eje local que más apunta al monitor.
                Vector3 toMon = StationFind.Flat(monitor.position - eyePos);
                dir = StationFind.BestAxis(eye, toMon, true);
                if (StationFind.Flat(dir).sqrMagnitude < 0.05f) dir = toMon;
            }
            else if (eye != null)
            {
                // Sin monitor: el eje horizontal con la persiana izquierda a la izquierda y la derecha a la derecha.
                Transform l = StationFind.Find("Shutter_left"), r = StationFind.Find("Shutter_right");
                dir = eye.forward;
                if (l != null && r != null)
                {
                    Vector3 right = StationFind.Flat(r.position - l.position);
                    Vector3[] cand = { eye.forward, -eye.forward, eye.up, -eye.up, eye.right, -eye.right };
                    float best = float.NegativeInfinity;
                    foreach (Vector3 c in cand)
                    {
                        Vector3 f = StationFind.Flat(c);
                        if (f.sqrMagnitude < 0.05f) continue;
                        float s = Vector3.Dot(Vector3.Cross(Vector3.up, f.normalized), right.normalized);
                        if (s > best) { best = s; dir = c; }
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Office] No encuentro 'OfficeCam': uso la posición del objeto Office.");
                dir = transform.forward;
            }

            dir.Normalize();
            Vector3 flat = StationFind.Flat(dir);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.forward;
            baseYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            basePitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(dir.y, -1f, 1f)) * Mathf.Rad2Deg, -25f, 25f);
            ApplyView();
        }

        void SetupDoor(Side side, string name)
        {
            DoorRig d = doors[(int)side];
            d.pivot = StationFind.Find(name);
            d.src = StationFind.MakeSource(gameObject, Pan[(int)side], false);
            if (d.pivot == null)
            {
                Debug.LogWarning("[Office] No encuentro '" + name + "'.");
                return;
            }
            d.closedPos = d.pivot.position;
            d.renderers = d.pivot.GetComponentsInChildren<Renderer>(true);
            // Empieza ABIERTA.
            d.closed = false;
            d.shutter = 0f;
            ApplyShutter(d);
        }

        void SetupHall(Side side, string mainName, string fillName)
        {
            HallRig h = halls[(int)side];
            h.seed = side == Side.Left ? 3.1f : 7.7f;
            h.src = StationFind.MakeSource(gameObject, Pan[(int)side], false);
            h.buzz = StationFind.MakeSource(gameObject, Pan[(int)side], true);
            h.buzz.clip = Night.Clip("loop/buzz");
            h.buzz.volume = 0.25f;

            var list = new System.Collections.Generic.List<Light>();
            foreach (string n in new[] { mainName, fillName })
            {
                Transform t = StationFind.Find(n);
                if (t == null) continue;
                Light l = t.GetComponent<Light>();
                if (l == null) l = t.GetComponentInChildren<Light>(true);
                if (l == null)
                {
                    // El FBX no siempre trae las luces: creamos una puntual de repuesto.
                    l = DFLight.Add(t.gameObject, LightType.Point, n == mainName ? 1.6f : 0.6f);
                    l.range = n == mainName ? 7f : 4f;
                    l.color = new Color(1f, 0.86f, 0.62f);
                }
                // Las sombras las decide el montaje de la escena (DeadFrequencyLook): no se tocan aquí.
                list.Add(l);
            }
            if (list.Count == 0) Debug.LogWarning("[Office] No encuentro las luces '" + mainName + "' / '" + fillName + "'.");
            h.lights = list.ToArray();
            h.baseIntensity = new float[h.lights.Length];
            for (int i = 0; i < h.lights.Length; i++)
            {
                float b = h.lights[i].intensity;
                if (hallLightIntensity > 0f) b = hallLightIntensity * (i == 0 ? 1f : 0.4f);
                if (b <= 0f) b = 1f;
                h.baseIntensity[i] = b;
                h.lights[i].enabled = false; // empiezan APAGADAS
            }
            h.on = false;
            MakeDark(side, h);
        }

        /// <summary>29-12 (fran: «desde la oficina no se pueden ver los pasillos»): con la luz apagada, el hueco de la puerta es
        /// negro del todo. Un plano detrás del marco, que mira a la oficina (las cámaras del otro lado no lo ven).</summary>
        void MakeDark(Side side, HallRig h)
        {
            Transform m = StationFind.Find(side == Side.Left ? "HallLight_left" : "HallLight_right");
            Shader sh = Shader.Find("HDRP/Unlit"); if (sh == null) sh = Shader.Find("Unlit/Color"); if (sh == null) sh = Shader.Find("HDRP/Lit");
            if (m == null || eye == null || sh == null) return;
            float s = Mathf.Sign(m.position.x - eye.position.x);
            h.dark = GameObject.CreatePrimitive(PrimitiveType.Quad);
            h.dark.name = "OscuridadPuerta_" + side;
            Destroy(h.dark.GetComponent<Collider>());
            h.dark.transform.SetPositionAndRotation(new Vector3(s * 2.74f, 1.1f, -0.95f), Quaternion.LookRotation(Vector3.right * s));
            h.dark.transform.localScale = new Vector3(1.3f, 2.3f, 1f);
            var mat = new Material(sh) { color = Color.black };
            foreach (string p in new[] { "_UnlitColor", "_BaseColor", "_Color" }) if (mat.HasProperty(p)) mat.SetColor(p, Color.black);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0f);
            var r = h.dark.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Solo pruebas: si el hueco de esa puerta está tapado de negro.</summary>
        public bool DebugDark(Side side) { var h = halls[(int)side]; return h.dark != null && h.dark.activeInHierarchy; }

        // ------------------------------------------------------------------ Bucle

        void Update()
        {
            if (!ready) return;
            float dt = Time.deltaTime;
            ReadInput();
            // Como en la web: abrir la radio baja el monitor (y subir el monitor cierra la radio, ver SetTablet).
            IRadio radio = Night.Radio;
            bool radioOpen = radio != null && radio.Open;
            if (radioOpen && !radioWasOpen && tabletOpen) SetTablet(false);
            radioWasOpen = radioOpen;
            EnforcePower();

            for (int i = 0; i < 2; i++)
            {
                DoorRig d = doors[i];
                float target = d.closed ? 1f : 0f;
                float step = shutterSpeed * dt;
                if (!Mathf.Approximately(d.shutter, target))
                {
                    d.shutter = Mathf.Abs(target - d.shutter) <= step ? target : d.shutter + Mathf.Sign(target - d.shutter) * step;
                    ApplyShutter(d);
                }
            }

            AnimateLights();

            float tt = tabletOpen ? 1f : 0f;
            float ts = tabletSpeed * dt;
            TabletRaise = Mathf.Abs(tt - TabletRaise) <= ts ? tt : TabletRaise + Mathf.Sign(tt - TabletRaise) * ts;

            ReportLoads();
        }

        void LateUpdate()
        {
            if (!ready) return;
            UpdateView(Time.deltaTime);
        }

        void ReadInput()
        {
            if (Locked || disabled || PauseMenu.Paused) return;
            // El monitor se abre con clic en la pantalla (OfficeClicks) y se baja con clic derecho. ESPACIO solo en las pruebas.
            if (AutoShot.Active && AutoShot.KeyDown(KeyCode.Space)) SetTablet(!tabletOpen);
            if (tabletOpen && !AutoShot.Active && Input.GetMouseButtonDown(1)) SetTablet(false);
            if (tabletOpen) return;

            if (AutoShot.KeyDown(KeyCode.Q)) PressDoor(Side.Left);
            if (AutoShot.KeyDown(KeyCode.E)) PressDoor(Side.Right);

            if (!holdLights)
            {
                if (AutoShot.KeyDown(KeyCode.A)) PressLight(Side.Left);
                if (AutoShot.KeyDown(KeyCode.D)) PressLight(Side.Right);
            }
            else if (AutoShot.Active)
            {
                HoldLight(Side.Left, KeyCode.A);
                HoldLight(Side.Right, KeyCode.D);
            }
        }

        void HoldLight(Side pressed, KeyCode key)
        {
            Side s = Map(pressed);
            if (Input.GetKeyDown(key)) ToggleLightTo(s, true);
            else if (Input.GetKeyUp(key) && halls[(int)s].on) SetLight(s, false);
        }

        Side Map(Side s) { return SwappedControls ? Other(s) : s; }
        public static Side Other(Side s) { return s == Side.Left ? Side.Right : Side.Left; }

        bool FuseBlown(Fuse f)
        {
            IPower p = Night.Power;
            return p != null && p.Blown(f);
        }

        void EnforcePower()
        {
            // Fusible fundido: las persianas caen abiertas y las luces se apagan (como en la web).
            if (FuseBlown(Fuse.Doors))
            {
                SetDoor(Side.Left, false);
                SetDoor(Side.Right, false);
            }
            if (FuseBlown(Fuse.LightsCams))
            {
                SetLight(Side.Left, false);
                SetLight(Side.Right, false);
            }
        }

        void ReportLoads()
        {
            IPower p = Night.Power;
            if (p == null) return;
            p.SetLoad("door_left", Fuse.Doors, doors[0].closed);
            p.SetLoad("door_right", Fuse.Doors, doors[1].closed);
            p.SetLoad("light_left", Fuse.LightsCams, halls[0].on);
            p.SetLoad("light_right", Fuse.LightsCams, halls[1].on);
            p.SetLoad("cams", Fuse.LightsCams, tabletOpen);
        }

        // ------------------------------------------------------------------ Puertas

        /// <summary>Lo que pulsa el jugador (respeta el intercambio de controles).</summary>
        /// <summary>Botones físicos de la pared: subir (abrir) o bajar (cerrar) esa persiana.</summary>
        public void PressDoorTo(Side pressed, bool close)
        {
            Side side = Map(pressed);
            if (doors[(int)side].closed == close) { Click(0.8f); return; }
            PressDoor(pressed);
        }

        public bool DoorClosedFor(Side pressed) { return doors[(int)Map(pressed)].closed; }
        public bool LightOnFor(Side pressed) { return halls[(int)Map(pressed)].on; }

        public void PressDoor(Side pressed)
        {
            Side side = Map(pressed);
            DoorRig d = doors[(int)side];
            if (disabled || d.jammed || FuseBlown(Fuse.Doors))
            {
                Click(0.5f);
                return;
            }
            SetDoor(side, !d.closed);
        }

        public void SetDoor(Side side, bool closed)
        {
            DoorRig d = doors[(int)side];
            if (d.closed == closed) return;
            if (closed && (FuseBlown(Fuse.Doors) || disabled)) return;
            d.closed = closed;
            StationFind.PlayOneShot(d.src, Night.Clip(closed ? "sfx/door_close" : "sfx/door_open"), 0.9f);
        }

        /// <summary>Atascada: un animatrónico está dentro, o no hay energía.</summary>
        public void SetJammed(Side side, bool jammed) { doors[(int)side].jammed = jammed; }

        void ApplyShutter(DoorRig d)
        {
            if (d.pivot == null) return;
            Vector3 open = d.closedPos + Vector3.up * shutterOpenRaise;
            // Suavizado (ease in-out) para que la persiana "caiga" con peso.
            float k = d.shutter * d.shutter * (3f - 2f * d.shutter);
            d.pivot.position = Vector3.Lerp(open, d.closedPos, k);
            bool show = !hideShutterWhenOpen || d.shutter > 0.001f;
            if (show != d.shown && d.renderers != null)
            {
                foreach (Renderer r in d.renderers) if (r != null) r.enabled = show;
                d.shown = show;
            }
        }

        // ------------------------------------------------------------------ Luces

        public void PressLight(Side pressed)
        {
            Side side = Map(pressed);
            LightButtonSound(side, true);
            ToggleLightTo(side, !halls[(int)side].on);
        }

        /// <summary>El botón de la luz al hundirse y, aparte, al soltarlo (31-12, sonidos de fran). Suena lo pulse para encender o
        /// para apagar; si la luz se apaga sola, no.</summary>
        void LightButtonSound(Side side, bool down)
        {
            StationFind.PlayOneShot(halls[(int)side].src, Night.Clip(down ? "sfx/light_press" : "sfx/light_release"), 0.7f);
        }

        /// <summary>El jugador suelta el botón de la luz que tenía pulsado.</summary>
        public void ReleaseLight(Side pressed) { LightButtonSound(Map(pressed), false); }

        void ToggleLightTo(Side side, bool on)
        {
            if (on && (disabled || FuseBlown(Fuse.LightsCams)))
            {
                Click(0.5f);
                return;
            }
            SetLight(side, on);
        }

        public void SetLight(Side side, bool on)
        {
            HallRig h = halls[(int)side];
            if (h.on == on) return;
            if (on && (FuseBlown(Fuse.LightsCams) || disabled)) return;
            // Solo una luz a la vez: el cableado de la emisora no da para más.
            if (on && halls[(int)Other(side)].on) SetLight(Other(side), false);
            h.on = on;
            if (h.lights != null) foreach (Light l in h.lights) if (l != null) l.enabled = on;
            if (h.dark != null) h.dark.SetActive(!on);
            if (h.buzz != null)
            {
                if (on && h.buzz.clip != null) h.buzz.Play();
                else h.buzz.Stop();
            }
        }

        /// <summary>Fallo de percepción: la luz del pasillo parpadea sola. No cuenta como encendida (ni gasta ni la ve la IA).</summary>
        public void GhostFlash(Side side)
        {
            HallRig h = halls[(int)side];
            if (h.on || h.lights == null || FuseBlown(Fuse.LightsCams) || disabled) return;
            StartCoroutine(GhostFlashRun(h));
        }

        System.Collections.IEnumerator GhostFlashRun(HallRig h)
        {
            float[] pattern = { 0.07f, 0.12f, 0.05f, 0.25f, 0.09f, 0.22f, 0.06f, 0.3f, 0.12f, 0.18f, 0.05f, 0.35f, 0.1f, 0.15f, 0.07f };   // encendida / apagada / encendida... 2,2 s, como la grabación
            StationFind.PlayOneShot(h.src, FlickerLight.Sonido(), 0.3f);   // parpadea sola: el tubo, sin interruptor
            for (int i = 0; i < pattern.Length; i++)
            {
                if (h.on) yield break;   // el jugador la ha encendido: manda él
                if (h.dark != null) h.dark.SetActive(i % 2 != 0);
                for (int j = 0; j < h.lights.Length; j++)
                    if (h.lights[j] != null) { h.lights[j].enabled = i % 2 == 0; h.lights[j].intensity = h.baseIntensity[j] * 0.7f; }
                yield return new WaitForSeconds(pattern[i]);
            }
            if (!h.on) { foreach (Light l in h.lights) if (l != null) l.enabled = false; if (h.dark != null) h.dark.SetActive(true); }
        }

        void AnimateLights()
        {
            float t = Time.time;
            foreach (HallRig h in halls)
            {
                if (!h.on || h.lights == null) continue;
                // Parpadeo de fluorescente viejo: ruido suave + algún bajón brusco.
                float n = Mathf.PerlinNoise(t * 9f, h.seed);
                float dip = Mathf.PerlinNoise(t * 2.3f, h.seed + 11f) > 0.82f ? 0.45f : 1f;
                float k = (1f - hallLightFlicker * n) * dip;
                for (int i = 0; i < h.lights.Length; i++)
                    if (h.lights[i] != null) h.lights[i].intensity = h.baseIntensity[i] * k;
            }
        }

        // ------------------------------------------------------------------ Tablet

        public void SetTablet(bool open)
        {
            if (open && (Locked || disabled)) return;
            if (open == tabletOpen) return;
            tabletOpen = open;
            if (open)
            {
                var rc = Night.Radio as RadioController;
                if (rc != null && rc.Open) rc.SetOpen(false);
                radioWasOpen = false;
                AmbienceController.PlayKeyClick();   // el único sonido de tecla: al abrir las cámaras (03-12-2026)
            }
            AudioClip c = Night.Clip(open ? "sfx/monitor_sube" : "sfx/monitor_baja");
            if (uiSource != null) uiSource.Stop();   // si se sube y baja deprisa, el sonido anterior se corta
            if (c != null) StationFind.PlayOneShot(uiSource, c, 0.8f);
            else Click(open ? 0.7f : 0.6f);
            if (cctv != null) cctv.OnTabletChanged(open);
        }

        /// <summary>Cierre instantáneo (jumpscare, apagón).</summary>
        public void ForceCloseTablet()
        {
            SetTablet(false);
            if (uiSource != null) uiSource.Stop();   // el apagado del monitor no debe pisar el susto ni el apagón
            TabletRaise = 0f;
        }

        /// <summary>Apagón total: todo se abre y nada responde.</summary>
        public void PowerFailure()
        {
            SetLight(Side.Left, false);
            SetLight(Side.Right, false);
            SetDoor(Side.Left, false);
            SetDoor(Side.Right, false);
            ForceCloseTablet();
            disabled = true;
        }

        // ------------------------------------------------------------------ Vista

        void UpdateView(float dt)
        {
            if (!Locked && !tabletOpen && (!AutoShot.Active || DebugMouseView) && (Application.isFocused || DebugMouseView) && Screen.width > 0 && Screen.height > 0)
            {
                Vector3 m = Input.mousePosition;
                float mx = m.x / Screen.width;
                float my = m.y / Screen.height;
                if (mx >= 0f && mx <= 1f && my >= 0f && my <= 1f)
                {
                    float speed = 0f;
                    if (mx < edgeZone) speed = -Sq(1f - mx / edgeZone) * maxPanSpeed;
                    else if (mx > 1f - edgeZone) speed = Sq((mx - (1f - edgeZone)) / edgeZone) * maxPanSpeed;
                    Turn(speed * dt, mx < 0.05f || mx > 0.95f, dt);
                    targetPitch = -(my - 0.5f) * 2f * maxPitch;
                }
            }
            pitch = Mathf.Lerp(pitch, targetPitch, 1f - Mathf.Exp(-pitchSmoothing * dt));
            ApplyView();
        }

        public Vector3 EyePos { get { return eyePos; } }
        public Vector3 BaseForward { get { return Quaternion.Euler(0f, baseYaw, 0f) * Vector3.forward; } }
        /// <summary>Solo pruebas (AutoShot): la vista sigue al ratón virtual.</summary>
        public static bool DebugMouseView;

        const float FullTurn = 180f, TurnHold = 0.3f;
        float turnHeld;

        /// <summary>29-12 (fran): se puede dar la vuelta del todo. La vista se para un momento en cada puerta (maxYaw), para no
        /// pasarse al mirarla; si se sigue empujando contra el borde de la pantalla, continúa hasta la pared de detrás.</summary>
        void Turn(float delta, bool pushing, float dt)
        {
            float a = Mathf.Abs(yaw);
            float to = yaw + delta * (a > maxYaw ? 1.5f : 1f);
            if (a <= maxYaw && Mathf.Abs(to) > maxYaw)
            {
                turnHeld = pushing ? turnHeld + dt : 0f;
                if (turnHeld < TurnHold) to = Mathf.Sign(to) * maxYaw;
            }
            else turnHeld = 0f;
            yaw = Mathf.Clamp(to, -FullTurn, FullTurn);
        }

        /// <summary>El susto del Coro mueve la cámara él mismo (girarse, caer al suelo...).</summary>
        public bool ScriptedView;

        void ApplyView()
        {
            if (viewCamera == null || ScriptedView) return;
            Quaternion rot = Quaternion.Euler(basePitch + pitch + ShakeEuler.x, baseYaw + yaw + ShakeEuler.y, ShakeEuler.z);
            Vector3 pos = eyePos;
            // Al abrir las cámaras la vista se acerca a la tele de la mesa (la imagen de la CCTV entra al llenarla).
            float r = TabletRaise;
            float z = r * r * r * (r * (r * 6f - 15f) + 10f);   // smootherstep: arranca y frena sin tirones
            if (z > 0f && TvCenter(out Vector3 tv))
            {
                // En línea recta hasta quedar delante de la pantalla, a su altura y mirándola de frente (sin cabecear).
                Vector3 front = StationFind.Flat(tv - eyePos).normalized;
                Vector3 close = tv - front * TvZoomDistance;
                pos = Vector3.Lerp(eyePos, close, z);
                rot = Quaternion.Slerp(rot, Quaternion.LookRotation(front), z);
            }
            viewCamera.transform.SetPositionAndRotation(pos, rot);
        }

        const float TvZoomDistance = 0.14f;   // a esta distancia la pantalla llena la vista
        Renderer tvScreen;
        bool tvSearched;

        bool TvCenter(out Vector3 c)
        {
            if (!tvSearched)
            {
                tvSearched = true;
                Transform t = StationFind.Find("tv_screen");
                tvScreen = t != null ? t.GetComponent<Renderer>() : null;
            }
            c = tvScreen != null ? tvScreen.bounds.center : Vector3.zero;
            return tvScreen != null;
        }

        static float Sq(float v) { return v * v; }

        /// <summary>Solo pruebas (AutoShot): gira la vista (grados, negativo = izquierda).</summary>
        public void DebugSetYaw(float degrees) { yaw = Mathf.Clamp(degrees, -FullTurn, FullTurn); ApplyView(); }

        /// <summary>Clic de interruptor; usa su propia fuente porque cambia el pitch.</summary>
        void Click(float pitchMul)
        {
            AudioClip c = null;   // (03-12-2026) sin clic de tecla en puertas/luces: solo suena al abrir las cámaras
            if (clickSource == null || c == null) return;
            clickSource.pitch = Mathf.Clamp(pitchMul, 0.5f, 1.5f);
            clickSource.PlayOneShot(c, 0.6f);
        }
    }
}
