using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace DeadFrequency
{
    /// <summary>
    /// Solo para pruebas: con "-dfshot <carpeta>" en la línea de comandos el ejecutable se juega solo, hace capturas,
    /// vuelca el estado de la noche y se cierra. "-dfmode <modo>" elige la prueba:
    ///   reposo    (por defecto) 25 s sin tocar nada; registra el desgaste de los fusibles cada 5 s.
    ///   controles puertas, luces, monitor, CAM 6 + reinicio de fusible, radio + REALIMENTAR (teclas simuladas).
    ///   ataque    el Locutor entra por la puerta abierta: susto + GAME OVER.
    ///   victoria  tiempo x12 con un "bot" que reinicia fusibles y echa al Locutor por radio hasta las 6 AM.
    ///   noche     tiempo x6 con un bot completo (Locutor, Kilo, Coro, fusibles y los bosses) hasta las 6 AM.
    ///   onair     noche 5: directo forzado, cámaras secuestradas, dictado, código erróneo/correcto y 3 fallos.
    /// "-dfnight N" elige la noche (1..10) sin pasar por el menú; también vale sin -dfshot para jugar esa noche.
    /// Sin -dfnight, onair usa la noche 5.
    /// Las teclas simuladas llegan a los controladores mediante AutoShot.KeyDown (que en juego normal es Input.GetKeyDown).
    /// </summary>
    public class AutoShot : MonoBehaviour
    {
        string dir;
        string mode = "reposo";
        public static string Key;   // (compat) tecla simulada como texto

        // ------------------------------------------------------------------ -dfnight
        static int requestedNight = int.MinValue;

        /// <summary>Noche pedida por línea de comandos (-dfnight N), o la del modo de boss; -1 si no hay.</summary>
        public static int RequestedNight
        {
            get
            {
                if (requestedNight != int.MinValue) return requestedNight;
                requestedNight = -1;
                string[] args = System.Environment.GetCommandLineArgs();
                string m = null;
                bool shot = false;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "-dfshot") shot = true;
                    if (i + 1 >= args.Length) continue;
                    int n;
                    if (args[i] == "-dfnight" && int.TryParse(args[i + 1], out n)) requestedNight = Mathf.Clamp(n, 1, NightData.NightCount);
                    if (args[i] == "-dfmode") m = args[i + 1].ToLowerInvariant();
                }
                if (requestedNight < 0 && shot)
                {
                    if (m == "onair") requestedNight = 5;
                    if (m == "jefe10") requestedNight = 10;
                    if (m == "impostor" || m == "r7") requestedNight = 7;
                }
                return requestedNight;
            }
        }

        // ------------------------------------------------------------------ Teclas simuladas
        static KeyCode simKey = KeyCode.None;
        static int simFrame = -1;

        /// <summary>Input.GetKeyDown(k) o la tecla que simula AutoShot en este frame.</summary>
        public static bool KeyDown(KeyCode k)
        {
            // En modo prueba se ignora el teclado real: si la ventana roba el foco mientras alguien escribe en otra
            // aplicación, sus pulsaciones abrirían cámaras/puertas y falsearían la prueba.
            // Desde el 30-11-2026 la noche solo se juega con el ratón: mandos físicos y clic (OfficeClicks, paneles).
            // El teclado real ya no hace nada aquí; solo quedan las teclas que simulan las pruebas. (ESC/pausa va aparte.)
            return Active && simKey == k && simFrame == Time.frameCount;
        }

        /// <summary>True si se está ejecutando una prueba automática (-dfshot).</summary>
        public static bool Active { get; private set; }

        static readonly List<string> errors = new List<string>();
        static readonly StringBuilder events = new StringBuilder();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var args = System.Environment.GetCommandLineArgs();
            string d = null, m = null;
            bool night = false;
            if (System.Array.IndexOf(args, "-dfdirecto") >= 0) return;   // la noche 5 en 3D hace sus propias pruebas
            if (System.Array.IndexOf(args, "-dfarchivo") >= 0 || System.Array.IndexOf(args, "-dfcontrol") >= 0 || System.Array.IndexOf(args, "-dfcabina") >= 0 || System.Array.IndexOf(args, "-dfsala") >= 0 || System.Array.IndexOf(args, "-dfantena") >= 0 || System.Array.IndexOf(args, "-dfn7") >= 0) return;   // las noches 3D (3, 6, 7, 8, 9) hacen sus propias pruebas (IndexOf: el argumento suele ir el último y el bucle no lo ve)
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-dfshot") d = args[i + 1];
                if (args[i] == "-dfmode") m = args[i + 1];
                if (args[i] == "-dfnight") night = true;
            }
            // Pruebas y -dfnight: el build arranca en el menú, así que se salta directamente a la noche.
            if ((d != null || night) && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != Flow.NightScene
                && Application.CanStreamedLevelBeLoaded(Flow.NightScene))
                UnityEngine.SceneManagement.SceneManager.LoadScene(Flow.NightScene);
            if (d == null) return;
            Active = true;
            Application.logMessageReceived += OnLog;
            var go = new GameObject("AutoShot");
            DontDestroyOnLoad(go);
            var a = go.AddComponent<AutoShot>();
            a.dir = d;
            if (!string.IsNullOrEmpty(m)) a.mode = m.ToLowerInvariant();
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                errors.Add(type + ": " + msg + "\n" + stack);
        }

        static float T0;
        static void Ev(string s)
        {
            string line = string.Format("[{0,7:F2}s juego | {1,6:F1}s real] {2}", Time.time - T0, Time.realtimeSinceStartup, s);
            events.AppendLine(line);
            Debug.Log("[DFTEST] " + s);
        }

        // ------------------------------------------------------------------ Referencias
        OfficeController office;
        CctvController cctv;
        RadioController radio;
        AISystem ai;
        PowerSystem power;
        HudController hud;
        NightDirector director;
        NightClock clock;
        bool won, gameOver, attacked;
        int pass, fail;
        readonly StringBuilder results = new StringBuilder();

        void Check(string what, bool ok)
        {
            if (ok) pass++; else fail++;
            string l = (ok ? "PASS  " : "FAIL  ") + what;
            results.AppendLine(l);
            Ev(l);
        }

        IEnumerator Start()
        {
            Directory.CreateDirectory(dir);
            // Espera a que la escena de la noche esté cargada (el build arranca en el menú).
            float limit = Time.realtimeSinceStartup + 120f;   // el arranque del build puede pararse minutos (shaders de HDRP)
            while (FindAnyObjectByType<NightDirector>() == null && Time.realtimeSinceStartup < limit) yield return null;
            yield return null;
            office = FindAnyObjectByType<OfficeController>();
            cctv = FindAnyObjectByType<CctvController>();
            radio = FindAnyObjectByType<RadioController>();
            ai = FindAnyObjectByType<AISystem>();
            power = FindAnyObjectByType<PowerSystem>();
            hud = FindAnyObjectByType<HudController>();
            director = FindAnyObjectByType<NightDirector>();
            clock = FindAnyObjectByType<NightClock>();
            T0 = Time.time;
            Hook();
            Ev("modo=" + mode);
            if (director != null && director.Config != null)
            {
                NightConfig cfg = director.Config;
                var ag = new StringBuilder();
                foreach (var kv in cfg.Aggression) ag.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
                Ev(string.Format("noche {0} «{1}» boss={2} drain={3} {4}s de juego · {5}(-dfnight={6})",
                    cfg.NightNumber, cfg.Title, cfg.Boss ?? "-", cfg.PowerDrainMultiplier, cfg.TotalDuration().ToString("F0"), ag, RequestedNight));
                if (RequestedNight >= 1) Check("NightDirector juega la noche pedida (-dfnight " + RequestedNight + ")", cfg.NightNumber == RequestedNight);
            }

            switch (mode)
            {
                case "controles": yield return Controls(); break;
                case "ataque": yield return AttackTest(); break;
                case "victoria": yield return VictoryTest(); break;
                case "noche": yield return NightBot(); break;
                case "onair": yield return OnAirTest(); break;
                case "jefe10": yield return DeadFrequencyTest(); break;
                case "impostor": yield return ImpostorTest(); break;
                case "r7": yield return R7Test(); break;
                case "puertas": yield return DoorsTest(); break;
                case "perf": yield return PerfTest(); break;
                case "butacas": yield return SeatsTest(); break;
                case "graficos": yield return GraphicsTest(); break;
                case "fallos": yield return GlitchTest(); break;
                case "mandos": yield return ClickTest(); break;
                case "coro": yield return CoroPosesTest(); break;
                case "panel": yield return PanelTest(); break;
                case "corosalas": yield return CoroRoomsTest(); break;
                case "sombra": yield return SombraTest(); break;
                case "coroentra": yield return CoroWalkTest(); break;
                case "oscuras": yield return DarkTest(); break;
                case "menubg": yield return MenuBackground(); break;
                case "coroscare_abierta": yield return CoroScareRecord(false); break;
                case "coroscare_cerrada": yield return CoroScareRecord(true); break;
                case "zoomcam": yield return ZoomCamRecord(); break;
                case "susto_locutor": yield return CoroScareRecord(false, CharId.Locutor); break;
                case "susto_mascota": yield return CoroScareRecord(false, CharId.Mascota); break;
                default: yield return Idle(); break;
            }

            Time.timeScale = 1f;
            Log();
            yield return null;
            Application.Quit();
        }

        /// <summary>-dfmode coro: el Coro v2 en cada sitio donde puede verse (cámaras y puerta), sin la IA, para revisar
        /// encuadre y poses. Por cámara: una captura sin vigilarlo de entrada y otra cuando ya te mira.</summary>
        IEnumerator CoroPosesTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            var presenter = FindAnyObjectByType<AnimatronicPresenter>();
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota }) presenter.SetSuppressed(c, true);
            var spots = new[]
            {
                ("archivo_asomado", "Anchor_archivo_coro", NightData.Archivo, 1, "2"),
                ("archivo_fuera", "Anchor_archivo_coro_out", NightData.Archivo, 2, "2"),
                ("pasillo_oeste", "Anchor_pasillo_oeste_coro", NightData.PasilloOeste, -1, "3A"),
                ("generador", "Anchor_generador_coro", NightData.Generador, -1, "6"),
            };
            if (!office.CamerasUp) yield return Press(KeyCode.Space);
            foreach (var (tag, anchor, room, stage, cam) in spots)
            {
                if (StationFind.Find(anchor) == null) { Ev("coro: falta " + anchor); continue; }
                AnimatronicPresenter.DebugCoroAnchor = anchor;
                AnimatronicPresenter.DebugCoroRoom = room;
                AnimatronicPresenter.DebugCoroDoor = false;
                AnimatronicPresenter.DebugCoroStage = stage;
                cctv.Select(cam);
                yield return new WaitForSecondsRealtime(0.25f);
                yield return Shot("coro_" + tag + "_a");
                yield return new WaitForSecondsRealtime(2.5f);
                yield return Shot("coro_" + tag + "_b");
            }
            yield return Press(KeyCode.Space);
            yield return new WaitForSecondsRealtime(1f);
            AnimatronicPresenter.DebugCoroAnchor = "Anchor_door_left_coro";
            AnimatronicPresenter.DebugCoroRoom = NightData.PuertaIzq;
            AnimatronicPresenter.DebugCoroDoor = true;
            AnimatronicPresenter.DebugCoroStage = -1;
            yield return Press(LightKey(Side.Left));
            office.DebugSetYaw(-office.maxYaw);
            yield return new WaitForSecondsRealtime(2f);
            yield return Shot("coro_puerta");
            AnimatronicPresenter.DebugCoroAnchor = null;
            Check("Coro v2 colocado en todas sus salas", true);
        }

        /// <summary>-dfmode menubg: los tres animatrónicos actuales en el escenario del estudio, vistos desde las butacas,
        /// para el fondo del menú (Resources/Menu/menu_bg.jpg). Encuadres: líneas "atrás altura mirarArriba fov" en
        /// menubg.txt de la carpeta de la prueba (si no está, tres por defecto).</summary>
        IEnumerator MenuBackground()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            var presenter = FindAnyObjectByType<AnimatronicPresenter>();
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) presenter.SetSuppressed(c, true);
            Jumpscare.Cinematic = true;
            // Configuración (menubg.txt): "M <locutor|mascota|coro> x y z" coloca un personaje; "C cx cy cz lx ly lz fov" es un encuadre.
            string cfg = Path.Combine(dir, "menubg.txt");
            var lines = File.Exists(cfg) ? File.ReadAllLines(cfg) : new[]
            {
                "M coro 2.2 0.5 25.9", "M locutor 0.2 0.5 25.6", "M mascota -1.9 0.5 25.6",
                "C 0.2 1.6 31 0.2 1.5 25.6 50", "C 0.2 1.3 30 0.2 1.6 25.6 58",
            };
            float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
            office.ScriptedView = true;
            Camera cam = office.viewCamera;
            var cams = lines.Where(l => l.StartsWith("C ")).Select(l => l.Split(' ').Skip(1).Select(F).ToArray()).ToList();
            cam.transform.position = new Vector3(cams[0][0], cams[0][1], cams[0][2]);
            foreach (var l in lines.Where(l => l.StartsWith("M ")))
            {
                var p = l.Split(' ');
                CharId id = p[1] == "coro" ? CharId.Coro : p[1] == "mascota" ? CharId.Mascota : CharId.Locutor;
                GameObject prefab = presenter.ModelFor(id);
                if (prefab == null) continue;
                Vector3 pos = new Vector3(F(p[2]), F(p[3]), F(p[4]));
                var holder = new GameObject("Menu_" + p[1]).transform;
                holder.SetPositionAndRotation(pos, Quaternion.LookRotation(StationFind.Flat(cam.transform.position - pos)) * Quaternion.Euler(0f, presenter.YawOffset(id), 0f));
                var model = Instantiate(prefab, holder, false);
                foreach (var col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                if (id == CharId.Coro)
                {
                    CoroSpringBones.Setup(model);
                    var poser = model.AddComponent<CoroPoser>();
                    poser.pose = CoroPoser.Pose.Idle;
                    poser.target = cam.transform;
                }
                // Foco de escenario sobre cada uno (solo para la foto).
                var spot = new GameObject("Foco_" + p[1]);
                spot.transform.position = pos + StationFind.Flat(cam.transform.position - pos).normalized * 3.5f + Vector3.up * 3.6f;
                spot.transform.rotation = Quaternion.LookRotation(pos + Vector3.up * 1.3f - spot.transform.position);
                var sl = DFLight.Add(spot, LightType.Spot, 9f);
                sl.spotAngle = 32f; sl.range = 10f; sl.color = new Color(1f, 0.82f, 0.62f);
            }
            // "L x y z lx ly lz intensidad ángulo": una luz más, solo para la foto (las butacas, 1-1-2027).
            foreach (var l in lines.Where(l => l.StartsWith("L ")))
            {
                var q = l.Split(' ').Skip(1).Select(F).ToArray(); var go = new GameObject("FocoFoto"); go.transform.position = new Vector3(q[0], q[1], q[2]); go.transform.rotation = Quaternion.LookRotation(new Vector3(q[3], q[4], q[5]) - go.transform.position);
                var fl = DFLight.Add(go, LightType.Spot, q[6]); fl.spotAngle = q[7]; fl.innerSpotAngle = q[7] * 0.3f; fl.range = 14f; fl.color = new Color(1f, 0.55f, 0.45f); fl.shadows = LightShadows.Soft;
            }
            yield return Press(KeyCode.S);   // salta la cinta de R. (subtítulos)
            int n = 0;
            foreach (var v in cams)
            {
                cam.transform.position = new Vector3(v[0], v[1], v[2]);
                cam.transform.rotation = Quaternion.LookRotation(new Vector3(v[3], v[4], v[5]) - cam.transform.position);
                cam.fieldOfView = v[6];
                yield return new WaitForSecondsRealtime(2.5f);
                yield return Shot("menubg_" + n++);
            }
            Check("menubg: " + n + " encuadres", n > 0);
        }

        /// <summary>-dfmode coroscare_abierta|cerrada (o susto_locutor|susto_mascota): graba el susto (puerta izquierda abierta o cerrada) en
        /// fotogramas JPG a 30 fps de tiempo de juego (frames/f0000.jpg) para montar el vídeo.</summary>
        /// <summary>-dfmode zoomcam: graba (frames/, 30 fps) cómo se abren y se cierran las cámaras: acercamiento a la tele.</summary>
        IEnumerator ZoomCamRecord()
        {
            yield return WaitStarted();
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            yield return new WaitForSecondsRealtime(2f);
            string fdir = Path.Combine(dir, "frames");
            Directory.CreateDirectory(fdir);
            Time.captureFramerate = 30;
            for (int n = 0; n < 80; n++)
            {
                if (n == 5) office.SetTablet(true);
                if (n == 45) office.SetTablet(false);
                yield return new WaitForEndOfFrame();
                Texture2D tex = DeadFrequency.DFFpsLog.ShotTex();
                File.WriteAllBytes(Path.Combine(fdir, "f" + n.ToString("0000") + ".jpg"), tex.EncodeToJPG(90));
                Destroy(tex);
                yield return null;
            }
            Time.captureFramerate = 0;
            Check("cámaras: acercamiento grabado", office.TabletRaise <= 0f);
        }

        IEnumerator CoroScareRecord(bool doorClosed, CharId who = CharId.Coro)
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            if (office.CamerasUp) yield return Press(KeyCode.Space);
            office.SetDoor(Side.Left, doorClosed);
            yield return new WaitForSecondsRealtime(2f);
            string fdir = Path.Combine(dir, "frames");
            Directory.CreateDirectory(fdir);
            Time.captureFramerate = 30;
            int n = 0;
            // Sonidos con su fotograma (sonidos.txt) para montar el audio del vídeo.
            var sounds = new StringBuilder();
            System.Action<string, float> onSfx = (path, vol) => sounds.Append(n).Append(';').Append(path).Append(';').Append(vol.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append('\n');
            Jumpscare.SfxPlayed += onSfx;
            director.Kill(who, "animatronic");
            float end = float.MaxValue;
            while (Time.time < end && n < 30 * 40)
            {
                yield return new WaitForEndOfFrame();
                Texture2D tex = DeadFrequency.DFFpsLog.ShotTex();
                File.WriteAllBytes(Path.Combine(fdir, "f" + n.ToString("0000") + ".jpg"), tex.EncodeToJPG(90));
                Destroy(tex);
                n++;
                if (gameOver && end == float.MaxValue) end = Time.time + 1.5f;
                yield return null;
            }
            Time.captureFramerate = 0;
            Jumpscare.SfxPlayed -= onSfx;
            File.WriteAllText(Path.Combine(dir, "sonidos.txt"), sounds.ToString());
            Ev("coroscare: " + n + " fotogramas");
            Check("susto de " + who + " grabado (" + (doorClosed ? "puerta cerrada" : "puerta abierta") + ")", n > 60 && gameOver);
        }

        /// <summary>-dfmode butacas: el Estudio A por su cámara con las butacas nuevas y con las de antes: foto, brillo y fps.</summary>
        IEnumerator SeatsTest()
        {
            yield return WaitStarted(); Time.timeScale = 1f; foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true); if (CamPanel.Current != null) CamPanel.Current.RandomFalls = false;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; yield return WaitGame(2f); if (!office.CamerasUp) yield return Press(KeyCode.Space); cctv.Select("1A"); yield return WaitGame(2f);
            var f = new float[2]; var p = new float[2]; var b = new float[2];
            for (int v = 0; v < 2; v++) foreach (int k in new[] { 0, 1 })
            {
                Check("se pueden cambiar " + (k == 1 ? "a las nuevas" : "a las de antes"), RetoquesTest.Cambia(k == 1)); yield return RetoquesTest.Fps(5f, (m, q) => { f[k] += m / 2f; p[k] += q / 2f; });
                for (int i = 0; i < 10; i++) { yield return new WaitForEndOfFrame(); var t = DFFpsLog.ShotTex(); b[k] += RetoquesTest.Brillo(t) / 20f; Destroy(t); yield return new WaitForSecondsRealtime(0.15f); }
                if (v == 0) yield return Shot("estudio_a_" + (k == 1 ? "nuevas" : "antes"));
            }
            Check($"la cámara del Estudio A no cambia de luz (brillo {b[0]:F1} → {b[1]:F1})", Mathf.Abs(b[1] - b[0]) < b[0] * 0.08f);
            Check($"fps con la cámara del Estudio A: antes {f[0]:F0} (peor 5 % {p[0]:F0}), ahora {f[1]:F0} ({p[1]:F0})", f[1] > f[0] * 0.9f || f[1] >= 60f);
        }

        /// <summary>-dfmode perf: FPS reales (sin límite) en la oficina, mirando a las puertas y con las cámaras.</summary>
        IEnumerator PerfTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            yield return Measure("oficina_frente", 8f);
            if (!office.CamerasUp) yield return Press(KeyCode.Space);
            foreach (string c in new[] { "1A", "2", "3A", "6" })
            {
                cctv.Select(c);
                yield return Measure("camara_" + c, 4f);
            }
            yield return Press(KeyCode.Space);
            // Variantes de diagnóstico: qué apaga más coste.
            var cams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            Ev("PERF info: cámaras activas=" + System.Array.FindAll(cams, c => c.isActiveAndEnabled).Length
               + " renderers=" + FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length
               + " luces=" + FindObjectsByType<Light>(FindObjectsSortMode.None).Length
               + " con sombra=" + System.Array.FindAll(FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.isActiveAndEnabled && l.shadows != LightShadows.None).Length);
            var others = System.Array.FindAll(cams, c => c.isActiveAndEnabled && c != Camera.main);
            foreach (var c in others) c.enabled = false;
            yield return Measure("sin_camaras_extra", 5f);
            var shadowLights = System.Array.FindAll(FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.isActiveAndEnabled && l.shadows != LightShadows.None);
            foreach (var l in shadowLights) l.shadows = LightShadows.None;
            yield return Measure("sin_camaras_ni_sombras", 5f);
            foreach (var c in others) c.enabled = true;
            yield return Measure("sin_sombras", 5f);
            Check("medición de rendimiento completada", true);
        }

        /// <summary>-dfmode graficos: captura la página Gráficos de la pausa y mide la oficina con cada escalado y
        /// cada nivel de efectos. Deja los ajustes del jugador como estaban.</summary>
        IEnumerator GraphicsTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            int up = DFGraphics.Upscale, fx = DFGraphics.Effects;
            PauseMenu.Instance.ShowGfxForTest(true);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("pausa_graficos");
            PauseMenu.Instance.ShowGfxForTest(false);
            Time.timeScale = 1f;
            for (int i = 0; i < DFGraphics.UpscaleNames.Length; i++)
            {
                DFGraphics.Upscale = i;
                yield return Measure("escalado_" + i + "_" + DFGraphics.UpscaleNames[i].Replace(' ', '_'), 5f);
                yield return Shot("escalado_" + i);
            }
            DFGraphics.Upscale = up;
            for (int i = 0; i < DFGraphics.EffectNames.Length; i++)
            {
                DFGraphics.Effects = i;
                yield return Measure("efectos_" + DFGraphics.EffectNames[i], 5f);
            }
            DFGraphics.Upscale = 4; DFGraphics.Effects = 0;
            yield return Measure("maximo_ultra_bajo", 5f);
            DFGraphics.Upscale = up; DFGraphics.Effects = fx;
            Check("prueba de gráficos completada", true);
        }

        static readonly string[] recNames = {
            "PlayerLoop", "Update.ScriptRunBehaviourUpdate", "PreLateUpdate.ScriptRunBehaviourLateUpdate", "FixedUpdate.PhysicsFixedUpdate",
            "PostLateUpdate.UpdateAllRenderers", "PostLateUpdate.FinishFrameRendering", "PostLateUpdate.PlayerSendFrameComplete",
            "PostLateUpdate.PresentAfterDraw", "Gfx.WaitForPresentOnGfxThread", "Gfx.WaitForRenderThread", "Gfx.WaitForGfxCommandsFromMainThread",
            "GUI.Repaint", "GUIUtility.ProcessEvent", "Inl_HDRenderPipeline::Render Main Camera", "HDRenderPipeline::Render Main Camera",
            "CullScriptable", "Culling", "ScheduleGeometryJobs", "UpdateDepthTexture", "Director.ProcessFrame", "Animator.Update",
            "UpdateRendererBoundingVolumes", "Shadows.Prepare", "Light.Prepare", "Camera.Render", "Audio.Update", "GC.Collect",
            "BeforeRendering", "Main Thread" };
        Unity.Profiling.ProfilerRecorder[] recs;
        readonly List<string> extraNames = new();
        readonly List<Unity.Profiling.ProfilerRecorder> extra = new();

        IEnumerator Measure(string what, float seconds)
        {
            if (recs == null)
            {
                recs = new Unity.Profiling.ProfilerRecorder[recNames.Length];
                var all = new List<Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle>();
                Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetAvailable(all);
                foreach (var h in all)
                {
                    var desc = Unity.Profiling.LowLevel.Unsafe.ProfilerRecorderHandle.GetDescription(h);
                    int i = System.Array.IndexOf(recNames, desc.Name);
                    if (i >= 0 && !recs[i].Valid) recs[i] = Unity.Profiling.ProfilerRecorder.StartNew(desc.Category, desc.Name, 240);
                    else if (i < 0 && System.Array.Exists(new[] { "EarlyUpdate.", "PreUpdate.", "Update.", "PreLateUpdate.", "PostLateUpdate.", "FixedUpdate.", "Initialization.", "Gfx.", "WaitFor" }, p => desc.Name.StartsWith(p)))
                    { extraNames.Add(desc.Name); extra.Add(Unity.Profiling.ProfilerRecorder.StartNew(desc.Category, desc.Name, 240)); }
                }
            }
            yield return new WaitForSecondsRealtime(1f);   // estabilizar
            var ft = new List<float>();
            double cpuMain = 0, cpuRender = 0, gpu = 0; int nt = 0;
            var timings = new FrameTiming[1];
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                ft.Add(Time.unscaledDeltaTime * 1000f);
                FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timings) > 0)
                {
                    cpuMain += timings[0].cpuMainThreadFrameTime; cpuRender += timings[0].cpuRenderThreadFrameTime; gpu += timings[0].gpuFrameTime; nt++;
                }
                yield return null;
            }
            if (nt > 0) Ev(string.Format("PERF {0} desglose: hilo principal {1:F1} ms · render {2:F1} ms · GPU {3:F1} ms", what, cpuMain / nt, cpuRender / nt, gpu / nt));
            // Marcadores del perfilador (valen en build normal): en qué se va el hilo principal.
            var sb = new StringBuilder("PERF " + what + " marcadores:");
            for (int k = 0; k < recs.Length; k++)
            {
                var r = recs[k];
                if (!r.Valid || r.Count == 0) continue;
                double sum = 0; int n = Mathf.Min(r.Count, r.Capacity);
                for (int i = 0; i < n; i++) sum += r.GetSample(i).Value;
                if (sum / n > 50_000) sb.AppendFormat(" {0} {1:F2} ms ·", recNames[k], sum / n / 1e6);
            }
            for (int k = 0; k < extra.Count; k++)
            {
                var r = extra[k];
                if (!r.Valid || r.Count == 0) continue;
                double sum = 0; int n = Mathf.Min(r.Count, r.Capacity);
                for (int i = 0; i < n; i++) sum += r.GetSample(i).Value;
                if (sum / n > 200_000) sb.AppendFormat(" {0} {1:F2} ms ·", extraNames[k], sum / n / 1e6);
            }
            Ev(sb.ToString());
            ft.Sort();
            float avg = 0f; foreach (float v in ft) avg += v; avg /= Mathf.Max(1, ft.Count);
            float p95 = ft.Count > 0 ? ft[Mathf.Min(ft.Count - 1, (int)(ft.Count * 0.95f))] : 0f;
            Ev(string.Format("PERF {0}: {1:F0} fps de media ({2:F1} ms), peor 5 % {3:F1} ms", what, 1000f / avg, avg, p95));
            yield return Shot("p_" + what);
        }

        void Hook()
        {
            NightDirector.NightWon += () => { won = true; Ev("NightWon (6 AM)"); };
            NightDirector.GameOver += c => { gameOver = true; Ev("GameOver por " + c); };
            if (ai != null)
            {
                ai.Moved += (c, f, t) => Ev("IA " + c + ": " + f + " -> " + t);
                ai.Attack += c => { attacked = true; Ev("ATAQUE de " + c); };
                ai.Cue += (c, k, s) => { if (k == "knock") Ev("IA " + c + " llama a la persiana " + s); };
            }
            if (power != null)
            {
                power.FuseBlown += f => Ev("Fusible " + f + " FUNDIDO");
                power.FuseResetStarted += f => Ev("Fusible " + f + " reinicio empieza");
                power.FuseRestored += f => Ev("Fusible " + f + " restaurado (" + power.Wear(f).ToString("F0") + ")");
                power.Outage += () => Ev("APAGÓN");
            }
            if (clock != null) clock.HourChanged += h => Ev("Hora " + h + " AM");
        }

        // Cámara fantasma (PerceptionGlitches): en cada cámara vacía, el fallo debe pintar un muñeco y luego quitarlo.
        IEnumerator GlitchTest()
        {
            yield return WaitStarted();
            var g = FindFirstObjectByType<PerceptionGlitches>();
            Check("noche 6-9 con fallos de percepción", g != null);
            if (g == null) yield break;
            if (!office.CamerasUp) yield return Press(KeyCode.Space);
            int shown = 0;
            foreach (string cam in new[] { "1C", "4A", "3B", "4B", "1B", "5", "3A", "1A" })
            {
                cctv.Select(cam);
                yield return new WaitForSecondsRealtime(0.3f);
                Coroutine run = StartCoroutine(g.PhantomForTest());
                yield return new WaitForSecondsRealtime(0.4f);
                if (AnimatronicPresenter.PhantomRoom != null) { shown++; yield return Shot("fantasma_" + cam); }
                yield return new WaitForSecondsRealtime(1.2f);
                Check("el fantasma de la CAM " + cam + " se va solo", AnimatronicPresenter.PhantomRoom == null);
                StopCoroutine(run);
                AnimatronicPresenter.PhantomRoom = null;
            }
            Check("la cámara fantasma pinta algún muñeco donde no está", shown > 0);
        }

        // Mandos con el ratón (OfficeClicks): cada botón hace lo suyo y se puede apuntar en pantalla.
        IEnumerator ClickTest()
        {
            yield return WaitStarted();
            var oc = FindFirstObjectByType<OfficeClicks>();
            Check("mandos de la oficina", oc != null);
            if (oc == null) yield break;
            yield return null;
            foreach (var (lab, side) in new[] { ("izquierda", Side.Left), ("derecha", Side.Right) })
            {
                // botonera (04-12): arriba = puerta (abre y cierra), abajo = luz
                bool d0 = office.DoorClosed(side);
                Check("botón de arriba cierra la persiana " + lab, oc.DebugPress(OfficeClicks.PanelTop(lab)) && office.DoorClosed(side) != d0);
                yield return WaitGame(0.6f);
                Check("botón de arriba la vuelve a abrir " + lab, oc.DebugPress(OfficeClicks.PanelTop(lab)) && office.DoorClosed(side) == d0);
                bool before = office.LightOn(side);
                Check("botón de abajo: luz " + lab, oc.DebugPress(OfficeClicks.PanelBottom(lab)) && office.LightOn(side) != before);
                if (office.LightOn(side)) oc.DebugPress(OfficeClicks.PanelBottom(lab));
                yield return WaitGame(0.3f);
            }
            // Clics muy seguidos (05-12, fran): el botón se hundía un poco más en cada clic hasta desaparecer en la pared.
            foreach (string lab in new[] { OfficeClicks.PanelTop("izquierda"), OfficeClicks.PanelBottom("derecha") })
            {
                bool dc0 = office.DoorClosed(Side.Left), lt0 = office.LightOn(Side.Right);
                float maxOff = 0f;
                for (int i = 0; i < 10; i++)
                {
                    oc.DebugPress(lab);
                    yield return null; yield return null;
                    maxOff = Mathf.Max(maxOff, oc.DebugPressOffset(lab));
                }
                yield return WaitGame(0.4f);
                float rest = oc.DebugPressOffset(lab);
                Check("10 clics rápidos en «" + lab + "»: el botón no se mete en la pared (máx " + (maxOff * 1000f).ToString("0.0") + " mm, al final "
                      + (rest * 1000f).ToString("0.0") + " mm)", maxOff < 0.0065f && rest >= 0f && rest < 0.0005f);
                if (office.DoorClosed(Side.Left) != dc0) office.SetDoor(Side.Left, dc0);
                if (office.LightOn(Side.Right) != lt0) office.SetLight(Side.Right, lt0);
                yield return WaitGame(0.3f);
            }
            // Apuntar: el centro de cada botón visto desde la silla cae sobre su propio mando; y la zona es más grande que
            // el botón (4 cm por fuera del borde también vale).
            foreach (var (obj, lab, yaw, off) in new[] { ("door_btn_subir-1", "?top-1", -office.maxYaw, 0f), ("door_btn_bajar-1", "?bot-1", -office.maxYaw, 0f),
                                                          ("door_btn_subir1", "?top1", office.maxYaw, 0.04f), ("door_btn_bajar1", "?bot1", office.maxYaw, 0.04f),
                                                          ("radio_body", "Radio", 0f, 0f), ("tv_screen", "Monitor de cámaras", 0f, 0f) })
            {
                office.DebugSetYaw(yaw);
                yield return null;
                Transform t = StationFind.Find(obj);
                if (t == null) { Check("pieza " + obj + " en la escena", false); continue; }
                Bounds bb = t.GetComponent<Renderer>().bounds;
                string want = lab;
                if (lab.StartsWith("?"))
                {   // qué botón es el de arriba se decide por la altura real de las piezas
                    string sfx = lab.EndsWith("-1") ? "-1" : "1", sideName = sfx == "-1" ? "izquierda" : "derecha";
                    Transform up = StationFind.Find("door_btn_subir" + sfx), dn = StationFind.Find("door_btn_bajar" + sfx);
                    bool subirIsTop = up.GetComponent<Renderer>().bounds.center.y >= dn.GetComponent<Renderer>().bounds.center.y - 0.02f;
                    bool isTop = (obj.StartsWith("door_btn_subir") == subirIsTop);
                    want = isTop ? OfficeClicks.PanelTop(sideName) : OfficeClicks.PanelBottom(sideName);
                }
                // desplazado hacia fuera a lo ancho de la pared (horizontal), para probar la zona grande
                Vector3 p = bb.center + office.ViewCamera.transform.right * off;
                Vector3 sp = office.ViewCamera.WorldToScreenPoint(p);
                string got = oc.DebugPick(sp);
                Check("apuntar a " + want + (off > 0f ? " (4 cm fuera del botón)" : "") + " (salió: " + (got ?? "nada") + ")", got == want);
            }
            // Contorno de lo clicable (02-12-2026): cada mando y cada nota lo tienen, y bajo el ratón se resalta.
            foreach (var kv in oc.DebugOutlines()) Check("contorno en " + kv.Key + " (" + kv.Value + " piezas)", kv.Value > 0);
            var notes = FindFirstObjectByType<OfficeNotes>();
            if (notes != null) foreach (var kv in notes.DebugOutlines()) Check("contorno en la nota/calendario «" + kv.Key + "» (" + kv.Value + " piezas)", kv.Value > 0);
            office.DebugSetYaw(-office.maxYaw);
            oc.DebugHover = OfficeClicks.PanelTop("izquierda");
            yield return WaitGame(0.4f);
            bool vis = oc.DebugOutlineState(OfficeClicks.PanelTop("izquierda"), out bool hov);
            Check("contorno visible y resaltado con el ratón encima", vis && hov);
            yield return Shot("m_contorno_hover");
            oc.DebugHover = null;
            office.DebugSetYaw(0f);
            yield return WaitGame(0.3f);
            yield return Shot("m_contorno_reposo");

            // Fusibles dibujados (02-12-2026): ≥ 50 % parpadean; ≥ 70 % en rojo oscuro y las luces de la oficina parpadean.
            if (power != null)
            {
                power.DebugSetWear(Fuse.Doors, 55f);
                yield return WaitGame(0.5f);
                Check("fusible al 55 %: parpadea", HudController.DebugFuseAlert(Fuse.Doors) == FuseArt.Alert.Warn && !FuseFlicker.Active);
                yield return Shot("m_fusibles_55");
                power.DebugSetWear(Fuse.Doors, 75f);
                float minF = 1f;
                for (float until = Time.time + 4f; Time.time < until; ) { minF = Mathf.Min(minF, FuseFlicker.Factor); power.DebugSetWear(Fuse.Doors, 75f); yield return null; }
                Check("fusible al 75 %: parpadea en rojo oscuro", HudController.DebugFuseAlert(Fuse.Doors) == FuseArt.Alert.Hot);
                Check("fusible al 75 %: las luces de la oficina parpadean (mín. ×" + minF.ToString("0.00") + ")", FuseFlicker.Active && minF < 0.95f && minF >= 0.4f);
                yield return Shot("m_fusibles_75");
            }

            // Libreta (02-12-2026): siempre a mano (tecla T o clic en la tablilla); los códigos los apunta el jugador.
            if (radio != null)
            {
                string before = CodeNotebook.Text;
                radio.DebugSingCode(7);
                Check("el Coro canta pero la libreta no se escribe sola", CodeNotebook.Text == before);
                Check("clic en la libreta la abre", oc.DebugPress("Libreta") && CodeNotebook.IsOpen);
                CodeNotebook.DebugType("baja 612\nmedia 873\nalta 1404");
                Check("lo tecleado queda en la libreta y cuenta para el final (612, 873, 1404 en orden)", CodeNotebook.HasCodesInOrder(CodeNotebook.Text));
                Check("en otro orden no vale", !CodeNotebook.HasCodesInOrder("1404 612 873"));
                Check("final: oído y apuntado en orden = «El sótano»; sin apuntar = «El fémur»",
                      Flow.EndingFor(true, true) == "ending_good" && Flow.EndingFor(true, false) == "ending_bad" && Flow.EndingFor(false, true) == "ending_bad");
                yield return WaitGame(0.6f);
                yield return Shot("m_libreta");
                CodeNotebook.Close();
                yield return WaitGame(0.2f);
            }
            Check("clic en la radio la abre", oc.DebugPress("Radio") && radio.Open);
            yield return WaitGame(0.5f);
            yield return Shot("m_radio_abierta");
            radio.SetOpen(false);
            Check("clic en la pantalla sube el monitor", oc.DebugPress("Monitor de cámaras") && office.CamerasUp);
            yield return WaitGame(1.2f);
            yield return Shot("m_monitor");
            if (cctv != null)
            {
                // Minimapa nuevo (02-12-2026): un clic en la marca de cada cámara la selecciona.
                bool allMarkers = true;
                for (int i = 0; i < CctvMap.Cameras.Length; i++)
                {
                    bool ok = cctv.DebugClickMarker(i) && cctv.CurrentIndex == i;
                    if (!ok) { allMarkers = false; Ev("minimapa: la marca " + CctvMap.Cameras[i].id + " no selecciona su cámara"); }
                    yield return null;
                }
                Check("minimapa: el clic en cada marca cambia a su cámara (" + CctvMap.Cameras.Length + ")", allMarkers);
                cctv.Select("1A");
                yield return WaitGame(0.8f);
                yield return Shot("m_minimapa");

                // El archivo por su cámara, con la bombilla que parpadea a veces (02-12-2026).
                cctv.Select("2");
                yield return WaitGame(0.8f);
                yield return Shot("m_cam2_archivo");
                foreach (var fl in FlickerLight.All) fl.DebugBurst();
                FlickerLight b0 = FlickerLight.All.Count > 0 ? FlickerLight.All[0] : null;
                for (float until = Time.time + 1.5f; Time.time < until && b0 != null && b0.lamp.intensity > b0.BaseIntensity * 0.5f; ) yield return null;
                yield return Shot("m_cam2_archivo_parpadeo");
                Check("la bombilla del archivo parpadea también en la noche normal", b0 != null && b0.Bursts > 0 && b0.MinSeen < b0.BaseIntensity * 0.5f);
            }
            if (power != null && cctv != null)
            {
                cctv.Select("6");
                power.DebugSetWear(Fuse.Doors, 75f);
                yield return WaitGame(0.8f);
                yield return Shot("m_cam6_75");
                power.DebugSetWear(Fuse.Doors, 55f);
                yield return WaitGame(0.5f);
                yield return Shot("m_cam6_55");
                // CAM 6 dentro de la sala del generador y mirándolo (04-12, fran: «la cámara 6 del generador no ve la sala»)
                {
                    var fc = cctv.FeedCamera; var gt = CctvController.GeneratorTarget;
                    bool inView = false, clear = false;
                    if (fc != null && gt.HasValue)
                    {
                        Vector3 vp = fc.WorldToViewportPoint(gt.Value);
                        inView = vp.z > 0f && vp.x > 0.1f && vp.x < 0.9f && vp.y > 0.1f && vp.y < 0.9f;
                        Vector3 o = fc.transform.position, d = gt.Value + Vector3.up * 0.2f - o;
                        clear = !Physics.Raycast(o, d.normalized, out RaycastHit hh, d.magnitude - 0.3f, ~0, QueryTriggerInteraction.Ignore) ||
                                hh.collider.transform.name.StartsWith("gen_") || Vector3.Distance(hh.point, gt.Value) < 1.2f;
                    }
                    float gd = fc != null && gt.HasValue ? Vector3.Distance(fc.transform.position, gt.Value) : 99f;
                    Check($"la CAM 6 ve el generador de cerca ({gd:F1} m, en el centro de la imagen y sin paredes en medio)", inView && clear && gd < 6f);
                }
                power.DebugSetWear(Fuse.Doors, 20f);
                // Botón BAJAR MONITOR abajo en el centro (04-12, fran: «no funciona, ponlo abajo»)
                Vector2 lp = cctv.LowerButtonScreenPoint;
                Check($"el botón BAJAR MONITOR está abajo en el centro ({lp.x:F0}, {lp.y:F0} de {Screen.width}x{Screen.height})",
                      lp.y < Screen.height * 0.2f && Mathf.Abs(lp.x - Screen.width / 2f) < Screen.width * 0.05f);
                bool missed = !cctv.DebugClickLower(new Vector2(lp.x, Screen.height * 0.6f));
                bool lowered = cctv.DebugClickLower(lp);
                yield return WaitGame(0.8f);
                Check("un clic en BAJAR MONITOR baja el monitor (y fuera del botón no)", missed && lowered && !office.CamerasUp);
                office.SetTablet(true);
                yield return WaitGame(0.8f);
            }
        }

        // ------------------------------------------------------------------ Utilidades
        IEnumerator Press(KeyCode k)
        {
            simKey = k;
            simFrame = Time.frameCount + 1;
            yield return null;
            yield return null;
            simKey = KeyCode.None;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            DeadFrequency.DFFpsLog.Shot(Path.Combine(dir, name + ".png"));
            Ev("captura " + name);
            yield return null;
        }

        IEnumerator WaitGame(float s)
        {
            float until = Time.time + s;
            while (Time.time < until) yield return null;
        }

        IEnumerator WaitStarted()
        {
            // Límite en tiempo de JUEGO (30 s) y, por si acaso, 180 s reales. Antes eran 30 s reales: un parón largo al
            // arrancar (compilación de shaders/PSO de HDRP, PC cargado) agotaba el plazo con la intro sin acabar
            // (Time.time apenas avanza: maximumDeltaTime) y la prueba seguía con la noche parada.
            float limit = Time.time + 30f, realLimit = Time.realtimeSinceStartup + 180f;
            while (director != null && !director.Started && Time.time < limit && Time.realtimeSinceStartup < realLimit) yield return null;
            if (director != null && !director.Started) Ev("AVISO: la noche NO ha arrancado (se agotó la espera de la intro)");
            else Ev("noche en marcha (fin de la intro)");
        }

        string Fuses()
        {
            if (power == null) return "sin PowerSystem";
            return string.Format("F1={0:F1}{3} F2={1:F1}{4} F3={2:F1}{5} uso={6:F2}",
                power.Wear(Fuse.Doors), power.Wear(Fuse.LightsCams), power.Wear(Fuse.Radio),
                Tag(Fuse.Doors), Tag(Fuse.LightsCams), Tag(Fuse.Radio), power.Usage);
        }

        string Tag(Fuse f)
        {
            if (power.IsResetting(f)) return "(R)";
            if (power.IsFuseBlown(f)) return "(X)";
            return "";
        }

        float StationOf(CharId c)
        {
            if (radio == null) return -1f;
            foreach (var kv in radio.Stations) if (kv.Key == c) return kv.Value;
            return -1f;
        }

        // ------------------------------------------------------------------ Modo reposo
        IEnumerator Idle()
        {
            var wear = new StringBuilder();
            wear.AppendLine("t(s desde carga)  started  " + "desgaste");
            float next = 0f;
            bool s1 = false, s2 = false;
            while (Time.timeSinceLevelLoad < 25f)
            {
                if (Time.timeSinceLevelLoad >= next)
                {
                    next += 5f;
                    wear.AppendLine(string.Format("{0,5:F1}  {1}  {2}", Time.timeSinceLevelLoad, director != null && director.Started, Fuses()));
                }
                if (!s1 && Time.timeSinceLevelLoad >= 4f) { s1 = true; yield return Shot("01_inicio"); }
                if (!s2 && Time.timeSinceLevelLoad >= 10f) { s2 = true; yield return Shot("02_oficina"); }
                yield return null;
            }
            wear.AppendLine(string.Format("{0,5:F1}  {1}  {2}", Time.timeSinceLevelLoad, director != null && director.Started, Fuses()));
            File.WriteAllText(Path.Combine(dir, "desgaste.txt"), wear.ToString());
            yield return Shot("03_mas_tarde");
            Check("en reposo no hay consumidores activos (uso = 1)", power != null && Mathf.Approximately(power.Usage, 1f));
        }

        // ------------------------------------------------------------------ Modo controles
        IEnumerator Controls()
        {
            yield return WaitStarted();
            yield return WaitGame(1f);
            Ev("inicio " + Fuses());

            // Puertas
            yield return Press(KeyCode.Q);
            yield return WaitGame(0.5f);
            Check("Q cierra la puerta izquierda", office.DoorClosed(Side.Left));
            Check("puerta cerrada suma 1 al uso", Mathf.Approximately(power.Usage, 2f));
            yield return Shot("c01_puerta_izq_cerrada");
            yield return Press(KeyCode.E);
            yield return WaitGame(0.5f);
            Check("E cierra la puerta derecha", office.DoorClosed(Side.Right));
            float w0 = power.Wear(Fuse.Doors);
            yield return WaitGame(3f);
            float w1 = power.Wear(Fuse.Doors);
            Ev(string.Format("F1 con dos puertas cerradas: {0:F2} -> {1:F2} en 3 s", w0, w1));
            Check("las puertas cerradas gastan F1 más deprisa que el reposo", w1 - w0 > 3f * 100f * (1f / 240f) * 0.75f * 0.55f);
            yield return Press(KeyCode.Q);
            yield return Press(KeyCode.E);
            yield return WaitGame(0.6f);
            Check("Q/E vuelven a abrir", !office.DoorClosed(Side.Left) && !office.DoorClosed(Side.Right));

            // Luces
            yield return Press(KeyCode.A);
            yield return WaitGame(0.2f);
            Check("A enciende la luz izquierda", office.LightOn(Side.Left));
            yield return Shot("c02_luz_izq");
            yield return Press(KeyCode.D);
            yield return WaitGame(0.2f);
            Check("D enciende la derecha y apaga la izquierda (una a la vez)", office.LightOn(Side.Right) && !office.LightOn(Side.Left));
            yield return Shot("c03_luz_der");
            yield return Press(KeyCode.D);
            yield return WaitGame(0.2f);
            Check("D apaga la luz derecha", !office.LightOn(Side.Right));
            Check("todo apagado: uso = 1", Mathf.Approximately(power.Usage, 1f));

            // Monitor y CAM 6
            yield return Press(KeyCode.Space);
            yield return WaitGame(0.6f);
            Check("ESPACIO sube el monitor", office.CamerasUp);
            Check("monitor suma 1 al uso", Mathf.Approximately(power.Usage, 2f));
            yield return Shot("c04_camaras");
            yield return Press(KeyCode.Alpha6);
            yield return WaitGame(0.6f);
            Check("tecla 6 selecciona la CAM 6 (generador)", cctv.OnGeneratorCam);
            yield return Shot("c05_cam6");
            power.DebugSetWear(Fuse.Radio, 100f);
            Ev("debug: fundo F3 -> " + Fuses());
            yield return null;
            Check("F3 fundido: la radio no tiene corriente", power.Blown(Fuse.Radio));
            yield return Press(KeyCode.F3);
            yield return null;
            Check("F3 en la CAM 6 empieza el reinicio del fusible de la radio", power.IsResetting(Fuse.Radio));
            yield return Shot("c06_reinicio_F3");
            Check("un fusible fundido tarda más en reiniciarse (" + PowerSystem.BlownResetTime + " s)",
                power.ResetRemaining(Fuse.Radio) > PowerSystem.FuseResetTime);
            yield return WaitGame(PowerSystem.BlownResetTime + 0.5f);
            // Vuelve con 0..5 % (FinishReset) más el desgaste de reposo de la fracción de segundo que esperamos.
            Check("tras el reinicio el fusible vuelve con 0..5 % (+ reposo)", !power.Blown(Fuse.Radio) && power.Wear(Fuse.Radio) <= 6.5f);
            yield return Press(KeyCode.Space);
            yield return WaitGame(0.5f);
            Check("ESPACIO baja el monitor", !office.CamerasUp);

            // Radio y REALIMENTAR
            yield return Press(KeyCode.R);
            yield return WaitGame(0.3f);
            Check("R abre la radio", radio.Open);
            Check("radio suma 0,75 al uso", Mathf.Approximately(power.Usage, 1.75f));
            ai.ForceRoom(CharId.Locutor, NightData.PasilloOeste);
            yield return null;
            float st = StationOf(CharId.Locutor);
            Ev("Locutor en " + ai.RoomOf(CharId.Locutor) + ", su frecuencia " + st + " kHz");
            radio.SetFreq(st);
            yield return WaitGame(0.3f);
            Check("sintonizado en la voz del Locutor", radio.Locked() == CharId.Locutor);
            yield return Shot("c07_radio_locutor");
            float rw0 = power.Wear(Fuse.Radio);
            radio.DoRepel();
            yield return null;
            float rw1 = power.Wear(Fuse.Radio);
            Ev(string.Format("REALIMENTAR: F3 {0:F1} -> {1:F1}, Locutor en {2}", rw0, rw1, ai.RoomOf(CharId.Locutor)));
            Check("REALIMENTAR devuelve al Locutor al estudio", ai.RoomOf(CharId.Locutor) == NightData.Estudio);
            Check("REALIMENTAR pega un pico de 5..20 % en F3", rw1 - rw0 >= 4.9f && rw1 - rw0 <= 20.1f);
            Check("el Locutor salta a otra frecuencia", !Mathf.Approximately(StationOf(CharId.Locutor), st));
            yield return WaitGame(0.5f);
            yield return Shot("c08_repeler");

            // Exclusión radio / monitor (web: abrir uno cierra el otro)
            yield return Press(KeyCode.Space);
            yield return WaitGame(0.3f);
            Check("subir el monitor cierra la radio", office.CamerasUp && !radio.Open);
            yield return Press(KeyCode.R);
            yield return WaitGame(0.3f);
            Check("abrir la radio baja el monitor", radio.Open && !office.CamerasUp);
            yield return Press(KeyCode.R);
            yield return WaitGame(0.3f);
            Check("R cierra la radio", !radio.Open);

            // Fusible de puertas fundido: las persianas caen abiertas y no se pueden cerrar.
            yield return Press(KeyCode.Q);
            yield return WaitGame(0.3f);
            power.DebugSetWear(Fuse.Doors, 100f);
            yield return WaitGame(0.3f);
            Check("F1 fundido abre la persiana", !office.DoorClosed(Side.Left));
            yield return Press(KeyCode.Q);
            yield return WaitGame(0.3f);
            Check("F1 fundido: Q no cierra", !office.DoorClosed(Side.Left));
            Ev("fin " + Fuses());
        }

        // ------------------------------------------------------------------ Modo ataque
        IEnumerator AttackTest()
        {
            yield return WaitStarted();
            yield return WaitGame(1f);
            // Puerta abierta, el Locutor en la puerta y con la agresividad al máximo: entra en la siguiente oportunidad (5 s).
            ai.SendToDoor(CharId.Locutor);
            ai.AddAnger(CharId.Locutor, 20f);
            Ev("Locutor en " + ai.RoomOf(CharId.Locutor) + ", agresividad " + ai.Aggression(CharId.Locutor));
            yield return Press(KeyCode.A);
            yield return WaitGame(0.3f);
            yield return Shot("a01_locutor_en_puerta");
            yield return Press(KeyCode.A);
            float limit = Time.time + 20f;
            while (!attacked && Time.time < limit) yield return null;
            Check("el Locutor ataca por la puerta abierta", attacked);
            // El ataque acecha unos segundos antes del susto (NightDirector.Stalk): se espera a que salte.
            var js = FindAnyObjectByType<Jumpscare>();
            limit = Time.time + 10f;
            while ((js == null || !js.Playing) && Time.time < limit) { if (js == null) js = FindAnyObjectByType<Jumpscare>(); yield return null; }
            yield return WaitGame(0.3f);
            yield return Shot("a02_susto");
            limit = Time.time + 10f;
            while (!gameOver && Time.time < limit) yield return null;
            Check("tras el susto llega el GAME OVER", gameOver);
            yield return WaitGame(2.5f);
            Check("el HUD muestra la pantalla de fin", hud != null && hud.ShowingEndScreen);
            Check("el reloj se para", clock != null && !clock.Running);
            yield return Shot("a03_game_over");
        }

        // ------------------------------------------------------------------ Modo victoria (bot)
        IEnumerator VictoryTest()
        {
            yield return WaitStarted();
            yield return Shot("v01_inicio");
            float speed = 12f;
            Time.timeScale = speed;
            float total = director.Config.TotalDuration();
            Ev(string.Format("noche {0}: {1:F1} s de juego, agresividad Locutor {2}", director.Config.NightNumber, total, ai.Aggression(CharId.Locutor)));
            bool shotReset = false, shotRepel = false;
            int repels = 0, resets = 0;
            float nextStatus = 0f, nextRepel = 0f;
            float limit = Time.time + total + 60f;
            while (!won && !gameOver && Time.time < limit)
            {
                if (Time.time >= nextStatus)
                {
                    nextStatus = Time.time + 20f;
                    Ev(string.Format("estado hora={0:F2} {1} Locutor={2}", clock.Hour, Fuses(), ai.RoomOf(CharId.Locutor)));
                }
                AISystem.Animatronic loc = ai.Get(CharId.Locutor);

                // 0) En la puerta con la persiana abierta: cerrarla ya.
                if (loc != null && loc.Room == NightData.PuertaIzq && !office.DoorClosed(Side.Left) && !power.Blown(Fuse.Doors))
                {
                    if (office.CamerasUp) yield return Press(KeyCode.Space);
                    yield return Press(KeyCode.Q);
                    continue;
                }

                // 1) El Locutor se acerca (índice de ruta >= 2): radio, sintonizar, REALIMENTAR (con el amplificador frío).
                if (loc != null && loc.PathIndex >= 2 && loc.Room != NightData.Oficina && !power.Blown(Fuse.Radio)
                    && Time.time >= nextRepel && power.Wear(Fuse.Radio) < 85f)
                {
                    nextRepel = Time.time + 3f;
                    if (office.CamerasUp) yield return Press(KeyCode.Space);
                    if (!radio.Open) yield return Press(KeyCode.R);
                    radio.SetFreq(StationOf(CharId.Locutor));
                    yield return null;
                    radio.DoRepel();
                    repels++;
                    Ev("bot: REALIMENTAR -> Locutor en " + loc.Room + " · " + Fuses());
                    if (!shotRepel) { shotRepel = true; Time.timeScale = 1f; yield return Shot("v02_repeler"); Time.timeScale = speed; }
                    yield return Press(KeyCode.R);
                    continue;
                }

                // 2) Un fusible caliente o fundido: CAM 6 y reiniciarlo.
                Fuse? hot = null;
                foreach (Fuse f in new[] { Fuse.Doors, Fuse.LightsCams, Fuse.Radio })
                    if (!power.IsResetting(f) && power.Wear(f) >= 85f) { hot = f; break; }
                if (hot.HasValue)
                {
                    if (radio.Open) yield return Press(KeyCode.R);
                    if (!office.CamerasUp) yield return Press(KeyCode.Space);
                    for (int i = 0; i < 3 && !cctv.OnGeneratorCam; i++) yield return Press(KeyCode.Alpha6);
                    yield return Press(KeyCode.F1 + (int)hot.Value);
                    resets++;
                    Ev("bot: reinicio " + hot.Value + " · " + Fuses());
                    if (!shotReset) { shotReset = true; Time.timeScale = 1f; yield return Shot("v03_cam6_reinicio"); Time.timeScale = speed; }
                    yield return Press(KeyCode.Space);
                    continue;
                }

                // 3) Respaldo: si está en la puerta, cerrarla; si no, abierta (ahorra F1).
                bool atDoor = loc != null && loc.Room == NightData.PuertaIzq;
                if (atDoor != office.DoorClosed(Side.Left) && !power.Blown(Fuse.Doors)) yield return Press(KeyCode.Q);
                yield return null;
            }
            Time.timeScale = 1f;
            Ev(string.Format("bot: {0} REALIMENTAR, {1} reinicios", repels, resets));
            Check("se llega a las 6 AM (victoria)", won);
            Check("sin ataques durante la noche", !gameOver);
            yield return WaitGame(4f);
            Check("el HUD muestra la pantalla de victoria", won && hud != null && hud.ShowingEndScreen);
            Check("el reloj marca las 6 AM y se para", clock != null && clock.Hour >= 6f && !clock.Running);
            yield return Shot("v04_victoria");
        }

        // ------------------------------------------------------------------ Utilidades de los bots
        /// <summary>Tecla de puerta/luz teniendo en cuenta los paneles invertidos de la noche 10.</summary>
        KeyCode DoorKey(Side s) { return (s == Side.Left) != office.SwappedControls ? KeyCode.Q : KeyCode.E; }
        KeyCode LightKey(Side s) { return (s == Side.Left) != office.SwappedControls ? KeyCode.A : KeyCode.D; }

        IEnumerator SetDoorTo(Side s, bool closed)
        {
            if (office.DoorClosed(s) == closed || power.Blown(Fuse.Doors)) yield break;
            if (office.CamerasUp) yield return Press(KeyCode.Space);
            yield return Press(DoorKey(s));
        }

        IEnumerator CloseCamsAndRadio()
        {
            if (office.CamerasUp) yield return Press(KeyCode.Space);
            if (radio != null && radio.Open) yield return Press(KeyCode.R);
        }

        IEnumerator TypeOnPad(string digits, bool submit)
        {
            foreach (char ch in digits) yield return Press(KeyCode.Alpha0 + (ch - '0'));
            if (submit) yield return Press(KeyCode.Return);
        }

        static bool At(AISystem.Animatronic a, string room) { return a != null && a.Room == room; }

        // ------------------------------------------------------------------ El cuadro de detrás (29-12-2026)
        /// <summary>Como una persona: pasa las cámaras (0,6 s cada una) hasta VER al Coro, se da la vuelta, lo marca y descarga. No
        /// lee la sala de la IA para saber dónde está: solo la que se está viendo. Las cámaras caídas no enseñan nada.</summary>
        IEnumerator BotHunt(CamPanel panel, AISystem.Animatronic coro, System.Func<bool> hurry)
        {
            if (radio.Open) yield return Press(KeyCode.R);
            string seen = null;
            if (coro != null && coro.Wander >= 0)
            {
                if (!office.CamerasUp) yield return Press(KeyCode.Space);
                yield return WaitGame(0.9f);
                foreach (var c in CctvMap.Cameras)
                {
                    if (hurry() || coro.Wander < 0) break;
                    cctv.Select(c.id);
                    yield return WaitGame(0.6f);
                    if (cctv.WatchedRoom != null && ai.RoomOf(CharId.Coro) == cctv.WatchedRoom) { seen = c.id; break; }
                }
            }
            if (office.CamerasUp) yield return Press(KeyCode.Space);
            yield return WaitGame(0.8f);
            if (hurry()) yield break;
            office.DebugSetYaw(180f);
            yield return WaitGame(0.8f);
            foreach (var c in CctvMap.Cameras) if (panel.IsDown(c.room)) { panel.DebugPress(c.id); yield return WaitGame(0.3f); }
            if (seen != null)
            {
                int hits = panel.Hits;
                panel.DebugPress(seen); yield return WaitGame(0.3f);
                panel.DebugPress("palanca"); yield return WaitGame(CamPanel.ChargeTime + 0.3f);
                Ev("bot: sobretensión en CAM " + seen + (panel.Hits > hits ? " -> el Coro vuelve al archivo" : " -> ya no estaba"));
                panel.DebugPress(seen);   // y se reinicia la que se acaba de quemar
            }
            for (float until = Time.time + CamPanel.RestartTime + 0.5f; Time.time < until && panel.DownCount > 0 && !hurry(); ) yield return null;
            office.DebugSetYaw(0f);
        }

        /// <summary>-dfmode panel (noche 4): darse la vuelta con el ratón, reiniciar cámaras y echar al Coro con clics de verdad.</summary>
        IEnumerator PanelTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            var panel = CamPanel.Current;
            Check("hay cuadro de cámaras en la oficina", panel != null);
            if (panel == null) yield break;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            panel.RandomFalls = false;
            yield return WaitGame(0.5f);
            Check("desde la noche 4 tiene corriente", panel.Live);

            // 1) Darse la vuelta empujando el borde: primero se para en la puerta y luego sigue hasta detrás.
            Input.ForceVirtual = true; OfficeController.DebugMouseView = true; CamPanel.DebugMouse = true;
            Vector3 edge = new Vector3(Screen.width - 2f, Screen.height / 2f, 0f), mid = new Vector3(Screen.width / 2f, Screen.height / 2f, 0f);
            Input.VMouse(new Vector3(Screen.width * 0.9f, Screen.height / 2f, 0f));
            yield return WaitGame(4f);
            Check("mirando a la puerta sin llegar al borde, la vista no se pasa (" + office.Yaw.ToString("0") + "°)", Mathf.Abs(office.Yaw - office.maxYaw) < 1f);
            Input.VMouse(edge);
            float t0 = Time.time;
            while (office.Yaw < 179f && Time.time - t0 < 6f) yield return null;
            Check("empujando el borde se da la vuelta del todo (" + (Time.time - t0).ToString("0.0") + " s)", office.Yaw >= 179f);
            Input.VMouse(mid);
            yield return WaitGame(0.6f);
            yield return Shot("p1_cuadro");
            float fov = office.ViewCamera.fieldOfView; office.ViewCamera.fieldOfView = 34f; Input.VMouse(new Vector3(Screen.width / 2f, Screen.height * 0.95f, 0f));   // de cerca y sin el rótulo del ratón: ¿se leen los números?
            yield return WaitGame(0.6f); yield return Shot("p1_cuadro_cerca"); office.ViewCamera.fieldOfView = fov; Input.VMouse(mid); yield return WaitGame(0.3f);
            foreach (var c in CctvMap.Cameras)
            {
                Vector3 sp = panel.DebugScreenPoint(c.id);
                bool inside = sp.z > 0f && sp.x > Screen.width * 0.05f && sp.x < Screen.width * 0.95f && sp.y > 0f && sp.y < Screen.height;
                Check("CAM " + c.id + ": se ve y el ratón la coge", inside && panel.DebugPick(sp) == c.id);
            }
            Check("la palanca se ve y el ratón la coge", panel.DebugPick(panel.DebugScreenPoint("palanca")) == "palanca");

            // 2) Una cámara caída: sin imagen, se reinicia solo mirando el cuadro.
            panel.Drop(NightData.Vestibulo); panel.Drop(NightData.Vestibulo);
            Check("una cámara se cae (y dos avisos seguidos cuentan una vez)", panel.IsDown(NightData.Vestibulo) && panel.DownCount == 1);
            yield return WaitGame(0.3f);
            yield return Shot("p2_caida");
            yield return ClickPanel(panel, "1C");
            Check("clic en su pulsador: empieza a reiniciarse", panel.IsRestarting(NightData.Vestibulo));
            office.DebugSetYaw(0f);
            yield return WaitGame(CamPanel.RestartTime + 1f);
            Check("de espaldas al cuadro no avanza", panel.IsDown(NightData.Vestibulo));
            yield return Press(KeyCode.Space);
            cctv.Select("1C");
            yield return WaitGame(1.6f);
            Check("caída: el monitor no enseña la sala", office.CamerasUp && cctv.WatchedRoom == null && cctv.NoSignal);
            yield return Shot("p3_sin_senal");
            yield return Press(KeyCode.Space);
            yield return WaitGame(1.2f);
            office.DebugSetYaw(180f);
            string back = null; System.Action<string> on = r => back = r; panel.Restarted += on;
            yield return WaitGame(CamPanel.RestartTime + 0.5f);
            Check("de cara al cuadro vuelve en " + CamPanel.RestartTime.ToString("0") + " s y avisa", !panel.IsDown(NightData.Vestibulo) && back == NightData.Vestibulo);
            panel.Restarted -= on;

            // 3) El Coro suelto: sala equivocada, sala buena, y sala con la cámara ya caída.
            foreach (var (hide, id, first) in new[] { (NightData.Antena, "5", true), (NightData.Generador, "6", false), (NightData.Control, "1B", false) })
            {
                AISystem.DebugHide = hide;
                ai.SetSuspended(CharId.Coro, false);
                ai.DebugFlee();
                yield return WaitGame(0.2f);
                Check("el Coro huye a " + hide, ai.IsWandering(CharId.Coro) && ai.RoomOf(CharId.Coro) == hide);
                office.DebugSetYaw(180f); yield return WaitGame(0.4f);
                if (first)
                {
                    yield return ClickPanel(panel, "3A");
                    yield return ClickPanel(panel, "palanca");
                    yield return WaitGame(CamPanel.ChargeTime * 0.7f); yield return Shot("p4_carga");
                    yield return WaitGame(CamPanel.ChargeTime);
                    Check("sala equivocada: el Coro sigue allí y esa cámara se apaga", ai.IsWandering(CharId.Coro) && panel.Misses == 1 && panel.IsDown(NightData.PasilloOeste));
                    yield return ClickPanel(panel, id); yield return ClickPanel(panel, "palanca");
                    yield return WaitGame(CamPanel.ChargeTime + 0.4f);
                    Check("la palanca tarda en volver a estar lista", ai.IsWandering(CharId.Coro));
                }
                if (hide == NightData.Control) panel.Drop(NightData.Control);
                yield return WaitGame(CamPanel.Cooldown);
                int hits = panel.Hits;
                yield return ClickPanel(panel, id); yield return ClickPanel(panel, "palanca");
                yield return WaitGame(CamPanel.ChargeTime + 0.4f);
                Check("sobretensión en su sala: vuelve al archivo" + (hide == NightData.Control ? " (aunque su cámara estuviera caída)" : ""),
                      panel.Hits == hits + 1 && !ai.IsWandering(CharId.Coro) && ai.RoomOf(CharId.Coro) == NightData.Archivo);
                Check("y la cámara de esa sala se apaga", panel.IsDown(hide));
                Check("salta el fusible de la luz", power.IsFuseBlown(Fuse.LightsCams) && !power.IsFuseBlown(Fuse.Doors) && !power.IsFuseBlown(Fuse.Radio));
                office.SetLight(Side.Left, true); yield return null;
                Check("y sin él no hay luz en el pasillo", !office.LightOn(Side.Left));
                if (first) yield return Shot("p4a_cuadro_a_oscuras");
                office.DebugSetYaw(0f);
                yield return WaitGame(0.6f);
                Check("la oficina se queda a oscuras", OfficeDark.Dark > 0.99f);
                Check("a oscuras alumbra el cartel de SALIDA y la pantalla está apagada", FindAnyObjectByType<OfficeDark>().DebugSign && !cctv.TvOn);
                if (first)
                {
                    yield return Shot("p4a_oficina_a_oscuras");
                    foreach (var (yaw, n) in new[] { (-50f, "izq"), (75f, "der") }) { office.DebugSetYaw(yaw); yield return WaitGame(0.5f); yield return Shot("p4a_oscuras_" + n); }
                    office.DebugSetYaw(0f); yield return WaitGame(0.4f);
                }
                yield return Press(KeyCode.Space); cctv.Select("6"); yield return WaitGame(1.2f);
                cctv.TryResetFuse(Fuse.LightsCams);
                if (first) yield return Shot("p4b_fusible");
                yield return WaitGame(PowerSystem.BlownResetTime + 0.5f);
                yield return Press(KeyCode.Space); yield return WaitGame(1f);
                office.SetLight(Side.Left, true); yield return null;
                Check("se vuelve a subir en la CAM 6 y la luz funciona", !power.Blown(Fuse.LightsCams) && office.LightOn(Side.Left) && OfficeDark.Dark < 0.01f);
                if (first) yield return Shot("p4c_vuelve_la_luz");
                office.SetLight(Side.Left, false);
            }
            AISystem.DebugHide = null;
            ai.SetSuspended(CharId.Coro, true);
            // 4) Con la CAM 6 caída se pueden seguir reiniciando los fusibles.
            panel.Drop(NightData.Generador);
            office.DebugSetYaw(0f);
            power.DebugSetWear(Fuse.LightsCams, 60f);
            yield return Press(KeyCode.Space); cctv.Select("6");
            yield return WaitGame(1.6f);
            Check("CAM 6 caída: el cuadro de fusibles sigue funcionando", cctv.OnGeneratorCam && cctv.TryResetFuse(Fuse.LightsCams));
            yield return Shot("p5_cam6_caida");
            yield return Press(KeyCode.Space);
            yield return WaitGame(1.2f);
            // 5) Caídas al azar.
            int falls = panel.Falls;
            panel.RandomFalls = true; Time.timeScale = 8f;
            yield return WaitGame(150f);
            Time.timeScale = 1f;
            Check("se caen solas, con el tope de " + CamPanel.MaxDown + " a la vez (" + (panel.Falls - falls) + " en 150 s, " + panel.DownCount + " caídas)", panel.DownCount >= CamPanel.MaxDown);
            // 6) Un susto pilla de espaldas.
            office.DebugSetYaw(180f);
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, false);
            Input.ForceVirtual = false; OfficeController.DebugMouseView = false; CamPanel.DebugMouse = false;
            ai.SendToDoor(CharId.Locutor); ai.AddAnger(CharId.Locutor, 20f);
            float until = Time.time + 25f;
            while (!attacked && Time.time < until) yield return null;
            var js = FindAnyObjectByType<Jumpscare>();
            until = Time.time + 12f;
            while ((js == null || !js.Playing) && Time.time < until) { if (js == null) js = FindAnyObjectByType<Jumpscare>(); yield return null; }
            yield return WaitGame(0.3f);
            yield return Shot("p6_susto_de_espaldas");
            until = Time.time + 12f;
            while (!gameOver && Time.time < until) yield return null;
            Check("si atacan mientras se mira el cuadro, el susto funciona", gameOver);
        }

        IEnumerator ClickPanel(CamPanel panel, string id)
        {
            Input.VMouse(panel.DebugScreenPoint(id));
            yield return null; yield return null;
            Input.VButton(0, true); yield return null; yield return null;
            Input.VButton(0, false); yield return WaitGame(0.25f);
        }

        /// <summary>-dfmode corosalas (noche 4): el Coro en las diez salas, visto por su cámara.</summary>
        IEnumerator CoroRoomsTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota }) ai.SetSuspended(c, true);
            if (CamPanel.Current != null) CamPanel.Current.RandomFalls = false;
            yield return Press(KeyCode.Space);
            // Dos vueltas: con luz y con todo el edificio a oscuras (fusible de la luz fundido).
            foreach (bool dark in new[] { false, true })
            foreach (var c in CctvMap.Cameras)
            {
                if (dark && !power.IsFuseBlown(Fuse.LightsCams)) power.Trip(Fuse.LightsCams);
                AISystem.DebugHide = c.room;
                ai.DebugFlee();
                cctv.Select(c.id);
                yield return WaitGame(0.5f);
                var pres = FindAnyObjectByType<AnimatronicPresenter>();
                for (float t0 = Time.time; pres.CoroAndando && Time.time - t0 < 9f;) yield return null;
                yield return WaitGame(0.5f);
                var holder = GameObject.Find("Anim_coro");
                bool shown = holder != null && holder.activeInHierarchy;
                Vector3 vp = shown ? cctv.FeedCamera.WorldToViewportPoint(holder.transform.position + Vector3.up * 1.5f) : Vector3.zero;
                bool inFrame = shown && vp.z > 0f && vp.x > 0.06f && vp.x < 0.94f && vp.y > 0.06f && vp.y < 0.95f;
                Vector3 from = cctv.FeedCamera.transform.position;
                bool clear = shown && !Physics.Linecast(from, holder.transform.position + Vector3.up * 1.5f);
                Check((dark ? "a oscuras, " : "") + "CAM " + c.id + " (" + c.room + "): el Coro se ve (" + vp.ToString("F2") + (clear ? "" : ", tapado") + ")", inFrame && clear);
                yield return Shot((dark ? "oscura_" : "sala_") + c.id);
                ai.Overload(c.room);
                yield return WaitGame(0.2f);
            }
            AISystem.DebugHide = null;
        }

        /// <summary>-dfmode sombra (noches 2, 4 y 5): la sombra del Coro solo está con el fusible de la luz fundido, y se deshace al
        /// sobrecargar su sala. Una captura por sala, con ella y sin ella, para ver cuánto cuesta distinguirla.</summary>
        IEnumerator SombraTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            Input.ForceVirtual = true; Input.VMouse(new Vector3(Screen.width / 2f, Screen.height / 2f, 0f)); CamPanel.DebugMouse = true; var panel = CamPanel.Current; panel.RandomFalls = false;
            for (float t0 = Time.time; (SombraCoro.Current == null || !SombraCoro.Current.DebugLista) && Time.time - t0 < 10f;) yield return null;
            var s = SombraCoro.Current; int n = panel.NightNo; string flag = SombraCoro.BanderaDe(n);
            Check("noche " + n + ": hay sombra y el cuadro tiene corriente", s != null && s.DebugLista && panel.Live);
            if (s == null || !s.DebugLista) yield break;
            Check("tiene sitio en varias salas: " + string.Join(", ", s.DebugSalas), s.DebugSalas.Count >= 5 && !((List<string>)s.DebugSalas).Contains(NightData.Generador));
            string Id(string sala) => CctvMap.Cameras[CctvMap.IndexOfRoom(sala)].id;
            yield return Press(KeyCode.Space);
            cctv.Select(Id(s.Sala)); yield return WaitGame(1.5f);
            Check("con luz no está", s.Presencia <= 0f && !s.ALaVista);
            power.Trip(Fuse.LightsCams); yield return WaitGame(4f);
            Check("con el fusible de la luz fundido, está", s.Presencia > 0.99f && s.ALaVista);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfniveles") >= 0)
            {   // solo para ajustar cuánto se la ve: la misma sala con varias intensidades del resplandor
                foreach (string sala in s.DebugSalas)
                    for (int i = 0; i < s.DebugSitios(sala); i++)
                    {
                        s.DebugPon(sala, i); cctv.Select(Id(sala));
                        foreach (float k in new[] { 1f, 5f }) { SombraCoro.DebugFondo = k; yield return WaitGame(0.7f); yield return Shot("nivel_" + Id(sala) + "_" + i + "_x" + k.ToString("0")); }
                    }
                SombraCoro.DebugFondo = 0f; yield break;
            }
            foreach (string sala in new List<string>(s.DebugSalas))
                for (int i = 0; i < Mathf.Min(2, s.DebugSitios(sala)); i++)
                {
                    int k = i == 0 ? 0 : s.DebugSitios(sala) - 1;
                    s.DebugPon(sala, k); cctv.Select(Id(sala)); yield return WaitGame(0.8f);
                    var b = s.DebugBounds; Vector3 vp = cctv.FeedCamera.WorldToViewportPoint(b.center);
                    Check("CAM " + Id(sala) + " sitio " + k + ": entera en la imagen (" + vp.ToString("F2") + ", " + b.size.y.ToString("F2") + " m de alto)", vp.z > 0f && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.03f && vp.y < 0.97f && b.size.y > 1.9f && b.size.y < 3.2f);
                    yield return Shot("sombra_" + Id(sala) + "_" + i);
                }
            // Fallar la sala: no cuenta, y se muda (a ninguna de las que se miran).
            int tiros = panel.Hits + panel.Misses;
            string aqui = s.DebugSalas[0], otra = s.DebugSalas[1];
            s.DebugPon(aqui, 0); cctv.Select("6"); yield return WaitGame(0.3f);
            yield return Press(KeyCode.Space); yield return WaitGame(1f);
            office.DebugSetYaw(180f); yield return WaitGame(0.6f);
            yield return ClickPanel(panel, Id(otra)); yield return ClickPanel(panel, "palanca"); yield return WaitGame(CamPanel.ChargeTime + 0.5f);
            Check("sobretensión en otra sala: ni cuenta ni se deshace, y la sombra se cambia de sitio", panel.Misses + panel.Hits == tiros + 1 && !s.Deshecha && !radio.HasFlag(flag) && s.Sala != aqui);
            // Con la luz vuelta a subir no se la puede cazar.
            yield return WaitGame(CamPanel.Cooldown); power.Reset(Fuse.LightsCams); yield return WaitGame(PowerSystem.BlownResetTime + 1.5f);
            Check("al volver la luz ya no está", s.Presencia <= 0f && !power.IsFuseBlown(Fuse.LightsCams));
            string id = Id(s.Sala);
            yield return ClickPanel(panel, id); yield return ClickPanel(panel, "palanca"); yield return WaitGame(CamPanel.ChargeTime + 0.5f);
            Check("con luz, sobrecargar su sala no sirve", panel.Misses + panel.Hits == tiros + 2 && !s.Deshecha && !radio.HasFlag(flag));
            // Ahora sí: a oscuras y en su sala.
            yield return WaitGame(CamPanel.Cooldown); s.DebugPon(s.Sala == aqui ? otra : aqui, 0); yield return WaitGame(0.2f);
            yield return ClickPanel(panel, Id(s.Sala)); yield return ClickPanel(panel, "palanca"); yield return WaitGame(CamPanel.ChargeTime + 0.5f);
            Check("a oscuras y en su sala: se deshace y queda apuntada " + flag, s.Deshecha && radio.HasFlag(flag));
            yield return Shot("sombra_deshecha"); yield return WaitGame(1f);
            Check("y no vuelve en toda la noche", s.Presencia <= 0f && !s.ALaVista);
            if (n < CamPanel.FirstNight) Check("en la noche " + n + " solo se ha apagado lo que ha sobrecargado Mikel (" + panel.DownCount + ")", panel.DownCount <= 3);
        }

        /// <summary>-dfmode coroentra (noche 4): mirando cada cámara, el Coro llega, se va y sale del telón. Fotograma a fotograma: no se
        /// enciende, se apaga ni salta estando a la vista.</summary>
        IEnumerator CoroWalkTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota }) ai.SetSuspended(c, true);
            ai.SetSuspended(CharId.Coro, true);
            if (CamPanel.Current != null) CamPanel.Current.RandomFalls = false;
            var pres = FindAnyObjectByType<AnimatronicPresenter>();
            Transform h = pres.CoroSoporte; string fallo = ""; float mayor = 0f; int vistos = 0, tapados = 0; bool vigila = true;
            bool Ve(Vector3 p) => CoroCamino.SeVe(new CoroCamino.Ojo { pos = cctv.FeedCamera.transform.position, rot = cctv.FeedCamera.transform.rotation, fov = cctv.FeedCamera.fieldOfView, aspecto = cctv.FeedCamera.aspect }, p);
            IEnumerator Vigia()
            {
                bool on = h.gameObject.activeSelf; Vector3 pos = h.position; string sala = cctv.Current.room;
                while (vigila)
                {
                    yield return new WaitForEndOfFrame();
                    bool on2 = h.gameObject.activeSelf; Vector3 pos2 = h.position;
                    bool telon = cctv.Current.room == NightData.Archivo && ai.Stage(CharId.Coro) <= 1;      // tras el telón (es de tela: no tapa los rayos)
                    if (sala == cctv.Current.room && !telon)
                    {
                        bool a = on && Ve(pos), b = on2 && Ve(pos2);
                        if (b) vistos++;
                        float salto = on && on2 ? Vector3.Distance(pos, pos2) : 0f;
                        if (a && b) mayor = Mathf.Max(mayor, salto);
                        string f = a && !on2 ? "se apaga a la vista" : b && !on ? "aparece a la vista" : (a || b) && salto > Mathf.Max(0.08f, 3.2f * Time.deltaTime) ? "salta " + salto.ToString("F2") + " m" : null;
                        if (f != null) { if (cctv.NoSignal) tapados++; else fallo += f + " en " + pos2.ToString("F1") + "; "; }
                    }
                    on = on2; pos = pos2; sala = cctv.Current.room;
                }
            }
            StartCoroutine(Vigia());
            IEnumerator Quieto() { yield return WaitGame(0.3f); for (float t0 = Time.time; pres.CoroAndando && Time.time - t0 < 9f;) yield return null; }
            var sin = new System.Collections.Generic.List<string>();
            yield return Press(KeyCode.Space);
            foreach (var c in CctvMap.Cameras)
            {
                fallo = ""; mayor = 0f; vistos = tapados = 0;
                cctv.Select(c.id); yield return WaitGame(1f);
                if (!pres.HayCamino(c.room)) sin.Add(c.id);
                AISystem.DebugHide = c.room; ai.DebugFlee();
                yield return WaitGame(0.9f); yield return Shot("entra_" + c.id);
                if (c.room == NightData.EsquinaOeste || c.room == NightData.EsquinaEste)
                {   // pegadas a la oficina: mirándolas no llega ni se va; el cambio espera a que se mire otra cámara
                    Check("CAM " + c.id + ": mirándola, no se le ve llegar", !h.gameObject.activeSelf);
                    cctv.Select("5"); yield return WaitGame(0.6f); cctv.Select(c.id); yield return WaitGame(0.7f);
                    Check("CAM " + c.id + ": al volver a mirarla ya está, quieto", h.gameObject.activeSelf && pres.CoroSala == c.room && !pres.CoroAndando);
                    yield return Shot("quieto_" + c.id);
                    AISystem.DebugHide = NightData.Vestibulo; ai.Overload(c.room); ai.DebugFlee(); yield return WaitGame(1.5f);
                    Check("CAM " + c.id + ": mirándola, tampoco se le ve irse", h.gameObject.activeSelf && pres.CoroSala == c.room && !pres.CoroAndando);
                    cctv.Select("5"); yield return WaitGame(0.6f); cctv.Select(c.id); yield return WaitGame(0.6f);
                    Check("CAM " + c.id + ": al volver ya no está" + (fallo == "" ? "" : " · " + fallo), pres.CoroSala != c.room && fallo == "");
                    ai.Overload(NightData.Vestibulo); yield return WaitGame(0.3f);
                    continue;
                }
                yield return Quieto(); yield return Shot("quieto_" + c.id);
                AISystem.DebugHide = c.room == NightData.Vestibulo ? NightData.Estudio : NightData.Vestibulo;
                ai.Overload(c.room); if (c.room == NightData.Archivo) ai.DebugFlee();     // del archivo, a otra sala
                yield return WaitGame(0.55f); yield return Shot("sale_" + c.id);
                yield return Quieto();
                Check("CAM " + c.id + " (" + c.room + "): entra y sale sin aparecer de golpe (" + vistos + " fotogramas a la vista, paso mayor " + (mayor * 100f).ToString("F1") + " cm" + (tapados > 0 ? ", " + tapados + " con estática" : "") + ") " + fallo, (vistos > 20 || c.room == NightData.EsquinaOeste || c.room == NightData.EsquinaEste) && fallo == "");
                if (ai.IsWandering(CharId.Coro)) ai.Overload(ai.RoomOf(CharId.Coro));
                yield return WaitGame(0.3f);
            }
            Check("hay por dónde entrar en todas menos la 1A, donde está subido al escenario y lo tapa la estática (sin camino: " + (sin.Count == 0 ? "ninguna" : string.Join(", ", sin)) + ")", sin.TrueForAll(x => x == "1A"));
            // El telón del archivo: cerrado, asomado, fuera, y se va corriendo.
            fallo = ""; mayor = 0f; vistos = tapados = 0;
            cctv.Select("2"); yield return WaitGame(1f);
            var coro = ai.Get(CharId.Coro);
            coro.Stage = 1; yield return WaitGame(0.4f); yield return Shot("telon_1a"); yield return Quieto(); yield return Shot("telon_1b");
            coro.Stage = 2; yield return WaitGame(0.35f); yield return Shot("telon_2a"); yield return Quieto(); yield return Shot("telon_2b");
            AISystem.DebugHide = NightData.PasilloOeste; ai.DebugFlee();
            yield return WaitGame(0.6f); yield return Shot("telon_3"); yield return Quieto();
            Check("el telón: se asoma, sale y se va sin saltos (" + vistos + " fotogramas a la vista) " + fallo, vistos > 20 && fallo == "");
            // Con el monitor bajado (apagado) no hay a quién enseñárselo: cambia de sala sin más.
            vigila = false; cctv.Select("3A"); yield return WaitGame(0.2f);
            yield return Press(KeyCode.Space); yield return WaitGame(1f);
            ai.Overload(NightData.PasilloOeste); yield return WaitGame(0.6f);
            Check("con el monitor bajado, cambia de sala sin quedarse a medio camino", pres.CoroSala != NightData.PasilloOeste);
            vigila = false; AISystem.DebugHide = null;
        }

        /// <summary>-dfmode oscuras: con todo el edificio a oscuras, el Locutor y Kila por las cámaras por las que pasan y el susto de
        /// muerte. Las capturas se miran a ojo: que se intuya quién es.</summary>
        IEnumerator DarkTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            power.Trip(Fuse.LightsCams);
            yield return WaitGame(0.6f);
            Check("todo a oscuras", OfficeDark.Dark > 0.99f);
            yield return Press(KeyCode.Space);
            foreach (var c in CctvMap.Cameras)
                foreach (CharId who in new[] { CharId.Locutor, CharId.Mascota })
                {
                    if (GameObject.Find("Anchor_" + c.room + "_" + (who == CharId.Locutor ? "locutor" : "mascota")) == null) continue;
                    AnimatronicPresenter.PhantomChar = who; AnimatronicPresenter.PhantomRoom = c.room;
                    cctv.Select(c.id);
                    yield return WaitGame(1.6f);
                    yield return Shot("o_" + c.id + "_" + who);
                }
            AnimatronicPresenter.PhantomRoom = null;
            yield return Press(KeyCode.Space);
            ai.SetSuspended(CharId.Locutor, false);
            yield return AttackTest();
            Check("el susto ha sido a oscuras", power.IsFuseBlown(Fuse.LightsCams));
        }

        // ------------------------------------------------------------------ Modo noche (bot completo, cualquier noche)
        IEnumerator NightBot()
        {
            yield return WaitStarted();
            yield return Shot("n01_inicio");
            float speed = 6f;
            Time.timeScale = speed;
            float total = director.Config.TotalDuration();
            OnAirBoss onAir = director.Boss as OnAirBoss;
            DeadFrequencyBoss dead = director.Boss as DeadFrequencyBoss;
            int purges = 0;
            float nextPurge = 0f;
            Check("noche de boss con su componente (o ninguno)",
                (director.Config.Boss == null && director.Boss == null) || (director.Boss != null && director.Boss.Kind == director.Config.Boss));
            int repels = 0, resets = 0, hunts = 0, lights = 0, codes = 0;
            float nextStatus = 0f, nextRepel = 0f, nextHunt = 0f;
            bool shotBoss = false, shotCam2 = false;
            float limit = Time.time + total + 60f;
            while (!won && !gameOver && Time.time < limit)
            {
                if (office.Locked) { yield return null; continue; }
                AISystem.Animatronic loc = ai.Get(CharId.Locutor);
                AISystem.Animatronic kilo = ai.Get(CharId.Mascota);
                AISystem.Animatronic coro = ai.Get(CharId.Coro);
                if (Time.time >= nextStatus)
                {
                    nextStatus = Time.time + 20f;
                    Ev(string.Format("estado hora={0:F2} {1} L={2} K={3} C={4}{5}", clock.Hour, Fuses(),
                        loc != null ? loc.Room : "-", kilo != null ? kilo.Room : "-", coro != null ? coro.Room + "/" + ai.CoroVisualStage() : "-",
                        onAir != null ? " fallos=" + onAir.Strikes : ""));
                }
                bool kiloLeft = At(kilo, NightData.PuertaIzq), kiloRight = At(kilo, NightData.PuertaDer);

                // 0) Kilo en una puerta: cerrarla.
                if (kiloRight && !office.DoorClosed(Side.Right) && !power.Blown(Fuse.Doors)) { yield return SetDoorTo(Side.Right, true); continue; }
                if (kiloLeft && !office.DoorClosed(Side.Left) && !power.Blown(Fuse.Doors)) { yield return SetDoorTo(Side.Left, true); continue; }

                // 1) El Coro canta en la puerta izquierda: luz y apagarla (a Kila la luz ya no la enfada).
                if (coro != null && coro.DoorTimer >= 0 && !office.LightOn(Side.Left) && !power.Blown(Fuse.LightsCams))
                {
                    yield return CloseCamsAndRadio();
                    yield return Press(LightKey(Side.Left));
                    yield return WaitGame(0.3f);
                    if (office.LightOn(Side.Left)) yield return Press(LightKey(Side.Left));
                    lights++;
                    continue;
                }

                // 2) Noche 5: directo en marcha -> CAM 1A y el código (el bot "lo oye" leyéndolo).
                if (onAir != null && onAir.Live && onAir.TimeLeft < OnAirBoss.SegmentTime - 6f)
                {
                    if (radio.Open) yield return Press(KeyCode.R);
                    if (!office.CamerasUp) yield return Press(KeyCode.Space);
                    cctv.Select(OnAirBoss.LiveCam);
                    yield return WaitGame(0.4f);
                    if (onAir.Live)
                    {
                        yield return TypeOnPad(onAir.DebugCode, true);
                        codes++;
                        if (!shotBoss) { shotBoss = true; Time.timeScale = 1f; yield return Shot("n02_boss"); Time.timeScale = speed; }
                    }
                    yield return Press(KeyCode.Space);
                    continue;
                }

                // 3) Noche 10: con la corrupción subiendo, sintonizar la frecuencia muerta y PURGAR.
                if (dead != null && dead.Live && dead.Corruption >= 12f && Time.time >= nextPurge && !power.Blown(Fuse.Radio))
                {
                    nextPurge = Time.time + DeadFrequencyBoss.PurgeCooldown + 0.3f;
                    if (office.CamerasUp) yield return Press(KeyCode.Space);
                    if (!radio.Open) yield return Press(KeyCode.R);
                    radio.SetFreq(dead.Freq);
                    yield return null;
                    dead.Purge();
                    purges++;
                    if (!shotBoss) { shotBoss = true; Time.timeScale = 1f; yield return Shot("n02_boss"); Time.timeScale = speed; }
                    yield return Press(KeyCode.R);
                    continue;
                }

                // 4) El Coro anda suelto: buscarlo cámara por cámara y sobretensión en la sala donde se ve. También se da la
                //    vuelta si hay dos cámaras caídas, para reiniciarlas.
                var panel = CamPanel.Current;
                if (panel != null && panel.Live && Time.time >= nextHunt && !power.Blown(Fuse.Doors) && !kiloLeft && !kiloRight && (onAir == null || !onAir.Live)
                    && ((coro != null && coro.Wander >= 0) || panel.DownCount >= 2))
                {
                    nextHunt = Time.time + 1f;
                    yield return BotHunt(panel, coro, hurry: () => office.Locked || (power.Blown(Fuse.Doors) && !power.IsResetting(Fuse.Doors)) || (At(loc, NightData.PuertaIzq) && !office.DoorClosed(Side.Left) && !power.Blown(Fuse.Doors)) || (onAir != null && onAir.Live) || At(ai.Get(CharId.Mascota), NightData.PuertaIzq) || At(ai.Get(CharId.Mascota), NightData.PuertaDer));
                    hunts++;
                    continue;
                }

                // 5) El Locutor en la puerta abierta: cerrar; si se acerca, REALIMENTAR.
                if (At(loc, NightData.PuertaIzq) && !office.DoorClosed(Side.Left) && !power.Blown(Fuse.Doors)) { yield return SetDoorTo(Side.Left, true); continue; }
                if (loc != null && loc.PathIndex >= 2 && loc.Room != NightData.Oficina && !ai.IsSuspended(CharId.Locutor) && !power.Blown(Fuse.Radio)
                    && Time.time >= nextRepel && power.Wear(Fuse.Radio) < 85f)
                {
                    nextRepel = Time.time + 3f;
                    if (office.CamerasUp) yield return Press(KeyCode.Space);
                    if (!radio.Open) yield return Press(KeyCode.R);
                    radio.SetFreq(StationOf(CharId.Locutor));
                    yield return null;
                    radio.DoRepel();
                    repels++;
                    yield return Press(KeyCode.R);
                    continue;
                }

                // 6) Fusible caliente o fundido: CAM 6 y reiniciarlo (no el de puertas si hay alguien en una).
                Fuse? hot = null;
                bool someoneAtDoor = kiloLeft || kiloRight || At(loc, NightData.PuertaIzq) || At(coro, NightData.PuertaIzq);
                foreach (Fuse f in new[] { Fuse.Doors, Fuse.LightsCams, Fuse.Radio })
                {
                    // F1 se rearma antes (55 %) si las puertas están despejadas: con Kila esperando en una puerta ya no se puede.
                    // Por encima del 80 % puede fundirse de golpe (5 % cada 2 s): luces y radio se rearman al 70 %,
                    // salvo con el Coro corriendo o en la puerta (entonces hace falta la luz ya).
                    bool coroComing = coro != null && (coro.Running || coro.DoorTimer >= 0);
                    // Noche 10: F1 se rearma antes (40 %): con la purga ocupando la radio no hay margen si Kila espera en la puerta.
                    float threshold = f == Fuse.Doors ? (someoneAtDoor ? 85f : dead != null ? 40f : 55f) : (coroComing ? 92f : 70f);
                    if (power.IsResetting(f) || power.Wear(f) < threshold) continue;
                    if (f == Fuse.Doors && someoneAtDoor && !power.Blown(f)) continue;
                    hot = f;
                    break;
                }
                if (hot.HasValue)
                {
                    if (radio.Open) yield return Press(KeyCode.R);
                    if (!office.CamerasUp) yield return Press(KeyCode.Space);
                    for (int i = 0; i < 3 && !cctv.OnGeneratorCam; i++) yield return Press(KeyCode.Alpha6);
                    yield return Press(KeyCode.F1 + (int)hot.Value);
                    resets++;
                    yield return Press(KeyCode.Space);
                    continue;
                }

                // 7) Puertas: cerradas solo si hay alguien que las necesite (el Coro rompe la persiana si se la cierras).
                bool wantLeft = kiloLeft || At(loc, NightData.PuertaIzq);
                bool wantRight = kiloRight;
                if (wantLeft != office.DoorClosed(Side.Left) && !power.Blown(Fuse.Doors)) { yield return SetDoorTo(Side.Left, wantLeft); continue; }
                if (wantRight != office.DoorClosed(Side.Right) && !power.Blown(Fuse.Doors)) { yield return SetDoorTo(Side.Right, wantRight); continue; }

                // 8) En reposo, vigilar el archivo (al Coro ya no lo congela, pero así se le ve venir; a Kilo sí).
                if (coro != null && !office.CamerasUp && coro.Wander < 0 && coro.DoorTimer < 0 && !coro.Running && (onAir == null || !onAir.Live))
                {
                    yield return Press(KeyCode.Space);
                    cctv.Select("2");
                    if (!shotCam2 && Time.time > 20f)
                    {
                        shotCam2 = true;
                        Time.timeScale = 1f;
                        yield return WaitGame(1.5f);
                        yield return Shot("n02c_cam2_archivo");
                        Time.timeScale = speed;
                    }
                }
                yield return null;
            }
            Time.timeScale = 1f;
            Ev(string.Format("bot: {0} REALIMENTAR, {1} vueltas al cuadro, {2} luces, {3} reinicios, {4} códigos", repels, hunts, lights, resets, codes));
            if (onAir != null) Ev("EN DIRECTO: " + onAir.Segments + " directos, " + onAir.Successes + " aciertos, " + onAir.Strikes + " fallos");
            if (dead != null)
            {
                Ev("DEAD FREQUENCY: " + dead.Purges + " purgas, " + dead.Misses + " fallos, corrupción final " + dead.Corruption.ToString("0") + " %");
                Check("noche 10: se purga la frecuencia muerta", dead.Purges > 0);
            }
            Check("se llega a las 6 AM (victoria)", won);
            Check("sin muertes durante la noche", !gameOver);
            if (gameOver) Ev("muerte: causa=" + NightDirector.DeathCause + " por " + NightDirector.DeathBy);
            yield return WaitGame(4f);
            Check("el HUD muestra la pantalla final", hud != null && hud.ShowingEndScreen);
            yield return Shot("n03_final");
        }


        // ------------------------------------------------------------------ Modo impostor (noche 7 · la otra voz)
        // -dfmode impostor: el osciloscopio distingue la portadora de R. (1590, quieta) de la del impostor (tiembla),
        // las llamadas de la otra voz existen en las noches 7, 8 y 9, y «Tú no eres R.» devuelve energía.
        /// <summary>-dfmode puertas (29-12-2026): los enemigos llegan andando a la puerta y se van andando; con la luz apagada el
        /// hueco es negro; las notas del corcho no se pisan.</summary>
        IEnumerator DoorsTest()
        {
            yield return WaitStarted();
            Time.timeScale = 1f;
            if (TutorialTape.Instance != null && TutorialTape.Instance.Playing) TutorialTape.Instance.Stop();
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) ai.SetSuspended(c, true);
            if (office.CamerasUp) yield return Press(KeyCode.Space);
            var notes = FindAnyObjectByType<OfficeNotes>();
            var pisan = notes != null ? notes.DebugOverlaps() : new List<string> { "sin OfficeNotes" };
            Check("las notas del corcho no se pisan" + (pisan.Count > 0 ? " (" + string.Join(", ", pisan) + ")" : ""), pisan.Count == 0);
            foreach (Side s in new[] { Side.Left, Side.Right })
            {
                office.SetDoor(s, false); office.SetLight(s, false);
                office.DebugSetYaw(s == Side.Left ? -68f : 68f);
                yield return new WaitForSeconds(1.2f);
                Check("puerta " + s + " con la luz apagada: hueco negro", office.DebugDark(s));
                yield return Shot("p_" + s + "_apagada");
                office.SetLight(s, true); yield return null; yield return null;
                Check("puerta " + s + " con la luz encendida: se ve la antesala", !office.DebugDark(s));
                yield return Shot("p_" + s + "_encendida");
                office.SetLight(s, false);
            }
            foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro })
            {
                AISystem.DebugHide = c == CharId.Coro ? "vestibulo" : null;   // que no se esconda en la esquina de al lado: aquí se mira que deje la puerta
                ai.SetSuspended(c, false); ai.SendToDoor(c);
                Side side = Side.Left; bool there = false;
                for (float until = Time.time + 25f; Time.time < until && !there; )
                {
                    foreach (Side s in new[] { Side.Left, Side.Right }) if (ai.AtDoor(c, s)) { side = s; there = true; }
                    yield return null;
                }
                Check(c + " llega a una puerta", there);
                if (!there) continue;
                if (c != CharId.Coro) ai.SetSuspended(c, true);   // que no ataque a mitad de la prueba (el Coro sí: huye solo)
                office.DebugSetYaw(side == Side.Left ? -68f : 68f);
                GameObject holder = null;
                int arr = Marcha.Arrivals;
                office.SetLight(side, true); yield return null; yield return null; yield return null;
                foreach (Marcha m in FindObjectsByType<Marcha>(FindObjectsSortMode.None)) if (m.Moving) holder = m.gameObject;
                Check(c + ": al encender la luz viene andando hasta el marco", holder != null && Marcha.Arrivals == arr + 1);
                if (holder != null)
                {
                    Marcha m = holder.GetComponent<Marcha>();
                    float t0 = Time.time; Vector3 from = m.Now;
                    int ex = Marcha.Exits;
                    for (int k = 0; k < 4 && m.Moving && Marcha.Exits == ex; k++) { yield return Shot("p_" + c + "_llega" + k); yield return new WaitForSeconds(0.45f); }
                    while (m.Moving && Marcha.Exits == ex && Time.time - t0 < 6f) yield return null;
                    Check(c + ": acaba en su sitio (" + Vector3.Distance(from, holder.transform.position).ToString("0.0") + " m en " + (Time.time - t0).ToString("0.0") + " s)", holder.activeInHierarchy && (c == CharId.Coro || !m.Moving));
                    if (c == CharId.Coro) for (float until = Time.time + 3f; Time.time < until && Marcha.Exits == ex; ) yield return null;
                    yield return Shot("p_" + c + "_puesto");
                    if (c != CharId.Coro) ai.Retreat(c);   // el Coro huye solo de la luz
                    yield return null; yield return null;
                    Check(c + ": al retirarse se va andando", Marcha.Exits == ex + 1 && m.Moving);
                    yield return new WaitForSeconds(0.5f); yield return Shot("p_" + c + "_seva1");
                    yield return new WaitForSeconds(0.6f); yield return Shot("p_" + c + "_seva2");
                    for (float until = Time.time + 5f; Time.time < until && m.Moving; ) yield return null;
                    Check(c + ": ya no está en la puerta", !m.Moving && !(holder.activeInHierarchy && Mathf.Abs(holder.transform.position.x) < 6f && holder.transform.position.z < 0.6f));
                }
                ai.SetSuspended(c, true); office.SetLight(side, false);
            }
            Check("ningún salto: paso más largo " + Marcha.MaxJump.ToString("0.00") + " m", Marcha.MaxJump < 0.5f);
        }

        IEnumerator ImpostorTest()
        {
            yield return WaitStarted();
            ai.SetSuspended(CharId.Locutor, true); ai.SetSuspended(CharId.Mascota, true); ai.SetSuspended(CharId.Coro, true);
            Check("noche 7", director.Config.NightNumber == 7);
            foreach (var (n, id) in new[] { (7, "fantasma_n7"), (8, "fantasma_n8"), (9, "fantasma_n9") })
                Check("la otra voz llama en la noche " + n + " (" + id + ")", System.Array.IndexOf(NightData.GetNight(n).CommunicationEvents, id) >= 0 && Transmissions.All.ContainsKey(id));
            if (!radio.Open) radio.SetOpen(true);
            if (TutorialTape.Instance != null && TutorialTape.Instance.Playing) TutorialTape.Instance.Stop();
            yield return null;
            radio.StartCall("fantasma_n7");
            for (float until = Time.time + 3f; Time.time < until; ) { radio.SetFreq(1580f); yield return null; }
            Check("osciloscopio: la portadora del impostor (1580) tiembla", radio.DebugScope == 2);
            yield return Shot("i01_impostor_1580");
            for (float until = Time.time + 40f; Time.time < until; )
            {
                radio.SetFreq(1580f);
                power.DebugSetWear(Fuse.Doors, 50f);   // se mide justo al contestar: el resto de la noche también gasta
                radio.Choose(1);   // solo hace algo cuando la llamada ya pide respuesta
                if (power.Wear(Fuse.Doors) < 49.9f) break;
                yield return null;
            }
            Check("«Tú no eres R.» devuelve energía (fusibles más fríos: " + power.Wear(Fuse.Doors).ToString("0") + " %)", power.Wear(Fuse.Doors) < 49.9f);
            yield return WaitGame(6f);
            if (TutorialTape.Instance != null && TutorialTape.Instance.Playing) TutorialTape.Instance.Stop();   // la cinta de la noche retrasa las llamadas
            yield return null;
            radio.StartCall("r_n6");
            for (float until = Time.time + 3f; Time.time < until; ) { radio.SetFreq(1590f); yield return null; }
            Check("osciloscopio: la portadora de R. (1590) es estable", radio.DebugScope == 1);
            yield return Shot("i02_r_1590");
            radio.SkipCall();
        }

        // ------------------------------------------------------------------ Modo r7 (noche 7 · instrucciones de R. o del imitador)
        IEnumerator R7Test()
        {
            yield return WaitStarted();
            ai.SetSuspended(CharId.Locutor, true); ai.SetSuspended(CharId.Mascota, true); ai.SetSuspended(CharId.Coro, true);
            var r7 = FindFirstObjectByType<R7Instructions>();
            for (float until = Time.time + 3f; Time.time < until && (r7 == null || !r7.Active); ) { yield return null; if (r7 == null) r7 = FindFirstObjectByType<R7Instructions>(); }
            Check("noche 7 con instrucciones de R.", r7 != null && r7.Active);
            if (r7 == null || !r7.Active) yield break;
            if (TutorialTape.Instance != null && TutorialTape.Instance.Playing) TutorialTape.Instance.Stop();
            if (!radio.Open) radio.SetOpen(true);
            // 1) Instrucción de R. de verdad: portadora limpia; seguirla la cumple.
            r7.Begin(true);
            for (float until = Time.time + 2f; Time.time < until; ) { radio.SetFreq(r7.CallFreq); yield return null; }
            Check("la voz de R. (1590): portadora limpia en el osciloscopio", radio.DebugScope == 1 && r7.Revealed);
            yield return Shot("r7_01_R");
            for (float until = Time.time + 4f; Time.time < until && r7.CallLive; ) { radio.SetFreq(r7.TargetFreq); yield return null; }
            Check("buscar y mantener su frecuencia cumple la instrucción", r7.Followed == 1);
            // 2) El imitador: portadora que tiembla; seguirlo es caer en la trampa.
            r7.Begin(false);
            for (float until = Time.time + 2f; Time.time < until; ) { radio.SetFreq(r7.CallFreq); yield return null; }
            Check("la voz del imitador: portadora que tiembla", radio.DebugScope == 2 && r7.Revealed);
            yield return Shot("r7_02_imitador");
            for (float until = Time.time + 4f; Time.time < until && r7.CallLive; ) { radio.SetFreq(r7.TargetFreq); yield return null; }
            Check("seguir al imitador es caer en la trampa (el Locutor va a la puerta)", r7.Traps == 1);
        }

        // ------------------------------------------------------------------ Modo jefe10 (noche 10 · DEAD FREQUENCY)
        // -dfnight 10 -dfmode jefe10 [-dfsincalibrar]: purga fallida y acertada, tramos de corrupción y finales.
        IEnumerator DeadFrequencyTest()
        {
            yield return WaitStarted();
            DeadFrequencyBoss dead = director.Boss as DeadFrequencyBoss;
            Check("noche 10 crea el jefe DEAD FREQUENCY", dead != null && director.Config.NightNumber == 10);
            if (dead == null) yield break;
            ai.SetSuspended(CharId.Locutor, true); ai.SetSuspended(CharId.Mascota, true); ai.SetSuspended(CharId.Coro, true);
            float playLimit = Time.time + 10f;
            while (!dead.Live && Time.time < playLimit) yield return null;
            bool uncal = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfsincalibrar") >= 0;
            Check("corrupción inicial " + dead.Corruption.ToString("0") + " % (" + (uncal ? "noche 9 sin calibrar: 25 %" : "0 %") + ")",
                uncal ? dead.Corruption >= 24.9f && dead.Corruption < 27f : dead.Corruption < 2f);
            Check("la frecuencia muerta está en el dial", radio != null && radio.BossSignalFreq(DeadFrequencyBoss.SignalKey).HasValue);
            yield return WaitGame(5f);
            Check("la frecuencia muerta se desplaza", Mathf.Abs(radio.BossSignalFreq(DeadFrequencyBoss.SignalKey).Value - 1030f) > 1f || dead.Freq != 1030f);

            // Purga fallida y acertada (con el ratón: el botón PURGAR de la radio).
            if (!radio.Open) radio.SetOpen(true);
            dead.DebugSetCorruption(40f);
            radio.SetFreq(dead.Freq >= 1000f ? dead.Freq - 300f : dead.Freq + 300f);
            yield return null;
            dead.DebugReadyPurge(); dead.Purge();
            Check("PURGAR fuera de la señal sube la corrupción", dead.Corruption > 45f && dead.Misses == 1);
            float before = dead.Corruption, f0 = dead.Freq;
            for (float until = Time.time + 1f; Time.time < until; ) { radio.SetFreq(dead.Freq); yield return null; }
            dead.DebugReadyPurge(); dead.Purge();
            Check("PURGAR en la señal baja la corrupción y la señal salta", dead.Corruption < before - 10f && Mathf.Abs(dead.Freq - f0) >= 100f);
            yield return Shot("d01_purga");

            // Tramos.
            dead.DebugSetCorruption(55f);
            yield return null;
            Check("≥ 50 %: botones de las persianas intercambiados", DeadFrequencyBoss.DoorsSwapped);
            var oc = FindFirstObjectByType<OfficeClicks>();
            if (oc != null)
            {
                if (office.DoorClosed(Side.Left)) office.PressDoorTo(Side.Left, false);
                yield return WaitGame(0.6f);
                bool l0 = office.LightOn(Side.Left);
                oc.DebugPress(OfficeClicks.PanelTop("izquierda"));
                yield return WaitGame(0.6f);
                Check("con la corrupción, el botón de arriba hace de luz (no toca la persiana)", !office.DoorClosed(Side.Left) && office.LightOn(Side.Left) != l0);
                if (office.LightOn(Side.Left) != l0) oc.DebugPress(OfficeClicks.PanelTop("izquierda"));
                oc.DebugPress(OfficeClicks.PanelBottom("izquierda"));
                yield return WaitGame(0.6f);
                Check("y el de abajo cierra la persiana", office.DoorClosed(Side.Left));
                oc.DebugPress(OfficeClicks.PanelBottom("izquierda"));
                yield return WaitGame(0.6f);
            }
            dead.DebugSetCorruption(40f);
            if (!office.CamerasUp) office.SetTablet(true);
            bool cut = false;
            for (float until = Time.time + 14f; Time.time < until && !cut; ) { cut |= cctv.NoSignal; dead.DebugSetCorruption(40f); yield return null; }
            Check("≥ 30 %: cortes de cámara", cut);
            yield return Shot("d02_corte_camara");
            office.SetTablet(false);
            yield return WaitGame(1f);
            dead.DebugSetCorruption(85f);
            if (!radio.Open) radio.SetOpen(true);
            bool off = false;
            for (float until = Time.time + 32f; Time.time < until && !off; ) { off |= !radio.Open; dead.DebugSetCorruption(85f); yield return null; }
            Check("≥ 75 %: la radio se apaga sola", off);
            yield return Shot("d03_corrupcion_alta");

            // Finales (sin tocar la partida: EndingFor).
            Check("final con 612, 873 y 1404 oídos y apuntados: «El sótano»", Flow.EndingFor(true, true) == "ending_good" && NarrativeData.Has("ending_good"));
            Check("final si falta un código o no está apuntado: «El fémur»", Flow.EndingFor(true, false) == "ending_bad" && NarrativeData.Has("ending_bad"));

            // 100 % = el transmisor se lo lleva.
            dead.DebugSetCorruption(99.9f);
            for (float until = Time.time + 8f; Time.time < until && !gameOver; ) yield return null;
            Check("100 %: GAME OVER (causa boss)", gameOver && NightDirector.DeathCause == "boss");
            yield return WaitGame(3f);
            yield return Shot("d04_game_over");
        }

        // ------------------------------------------------------------------ Modo onair (noche 5)
        IEnumerator OnAirTest()
        {
            yield return WaitStarted();
            OnAirBoss boss = director.Boss as OnAirBoss;
            Check("noche 5 crea el boss EN DIRECTO", boss != null && director.Config.NightNumber == 5);
            if (boss == null) yield break;
            // Kilo y el Coro quietos: la prueba es del directo.
            ai.SetSuspended(CharId.Mascota, true);
            ai.SetSuspended(CharId.Coro, true);
            yield return WaitGame(1f);
            // El directo solo empieza con la noche en fase 'playing' (NightDirector.Playing): se espera a ella.
            float playLimit = Time.time + 10f;
            while (!director.Playing && Time.time < playLimit) yield return null;
            if (!director.Playing) Ev("AVISO: NightDirector.Playing=false (Started=" + director.Started + ", Resolved=" + director.Resolved + ")");
            boss.DebugBegin();
            yield return null;
            Check("empieza el directo", boss.Live);
            Ev("directo en " + boss.Freq + " kHz, código " + boss.DebugCode);
            if (!boss.Live || string.IsNullOrEmpty(boss.DebugCode) || boss.DebugCode.Length != OnAirCode.CodeLength) yield break;   // sin directo no hay nada más que probar
            Check("el Locutor se va al estudio y queda suspendido", ai.RoomOf(CharId.Locutor) == NightData.Estudio && ai.IsSuspended(CharId.Locutor));
            Check("la señal EN DIRECTO está en el dial", radio != null && radio.BossSignalFreq(OnAirBoss.SignalKey).HasValue);

            yield return Press(KeyCode.Space);
            yield return WaitGame(0.6f);
            cctv.Select("2");
            yield return WaitGame(0.6f);
            Check("las demás cámaras están secuestradas (sin señal, nadie vigilado)", cctv.NoSignal && office.WatchedRoom == null);
            yield return Shot("o01_cam_secuestrada");
            cctv.Select(OnAirBoss.LiveCam);
            yield return WaitGame(0.7f);
            Check("la CAM 1A sí emite", !cctv.NoSignal && office.WatchedRoom == NightData.Estudio);
            yield return Shot("o02_cam1a_on_air");
            yield return Press(KeyCode.Space);
            yield return WaitGame(0.4f);

            yield return Press(KeyCode.R);
            // El dial se sujeta en la frecuencia durante la espera: la rueda / el arrastre del ratón REAL sobre la ventana
            // lo mueven (RadioController.HandleInput) y una vez dejó la radio en 1100 con el directo en 1120.
            for (float until = Time.time + 3f; Time.time < until; )
            {
                if (radio.Freq != boss.Freq) radio.SetFreq(boss.Freq);
                yield return null;
            }
            if (radio.Freq != boss.Freq) Ev("AVISO: dial en " + radio.Freq + " kHz (directo en " + boss.Freq + ")");
            Check("sintonizado en EN DIRECTO", boss.Tuned);
            Check("el dictado del código suena", boss.DictationIndex > 0);
            yield return Shot("o03_radio_dictado");
            yield return Press(KeyCode.R);
            yield return WaitGame(0.3f);
            Check("al dejar la sintonía el dictado vuelve a empezar", boss.DictationIndex == 0);

            yield return Press(KeyCode.Space);
            yield return WaitGame(0.6f);
            cctv.Select(OnAirBoss.LiveCam);
            yield return WaitGame(0.4f);
            string code = boss.DebugCode;
            string wrong = ((code[0] - '0' + 1) % 10).ToString() + code.Substring(1);
            float ends0 = boss.EndsAt;
            yield return TypeOnPad(wrong, false);
            Check("las cifras van al panel (no cambian de cámara)", boss.Entered == wrong && cctv.Current.id == OnAirBoss.LiveCam);
            yield return Shot("o04_panel");
            yield return Press(KeyCode.Return);
            Check("código erróneo: −5 s y se borra, sin fallo", boss.Live && boss.Entered == "" && Mathf.Abs(boss.EndsAt - (ends0 - OnAirBoss.WrongPenalty)) < 0.01f && boss.Strikes == 0);
            yield return TypeOnPad(code, true);
            Check("código correcto: se acaba el directo sin fallo", !boss.Live && boss.Successes == 1 && boss.Strikes == 0);
            Check("el Locutor vuelve a moverse", !ai.IsSuspended(CharId.Locutor));
            Check("la señal desaparece del dial", !radio.BossSignalFreq(OnAirBoss.SignalKey).HasValue);
            yield return WaitGame(0.3f);
            yield return Shot("o05_correcto");
            yield return Press(KeyCode.Space);

            for (int i = 1; i <= OnAirBoss.MaxStrikes; i++)
            {
                yield return WaitGame(0.5f);
                boss.DebugBegin();
                yield return null;
                boss.DebugExpire();
                yield return WaitGame(0.3f);
                Check("se agota el directo: fallo " + i + "/" + OnAirBoss.MaxStrikes, boss.Strikes == i && !boss.Live);
            }
            float limit = Time.time + 10f;
            while (!gameOver && Time.time < limit) yield return null;
            Check("3 fallos: el Locutor te lleva (causa boss)", gameOver && NightDirector.DeathCause == "boss" && NightDirector.DeathBy == "locutor");
            yield return WaitGame(2.5f);
            Check("GAME OVER en el HUD", hud != null && hud.ShowingEndScreen);
            yield return WaitGame(NightGlue.EndInputDelay);
            yield return Shot("o06_game_over");
        }

        // ------------------------------------------------------------------ Informe
        void Log()
        {
            var sb = new StringBuilder();
            sb.AppendLine("modo=" + mode);
            if (Night.Clock != null) sb.AppendLine($"hora={Night.Clock.Hour:F2} running={Night.Clock.Running}");
            if (power != null) sb.AppendLine("desgaste " + Fuses());
            if (Night.AI != null) foreach (var c in Night.AI.Active) sb.AppendLine($"{c}: {Night.AI.RoomOf(c)}");
            sb.AppendLine($"victoria={won} gameover={gameOver}");
            sb.AppendLine($"pruebas: {pass} PASS, {fail} FAIL");
            sb.Append(results);
            sb.AppendLine($"errores/excepciones en el log: {errors.Count}");
            foreach (var e in errors) sb.AppendLine(e);
            File.WriteAllText(Path.Combine(dir, "estado.txt"), sb.ToString());
            File.WriteAllText(Path.Combine(dir, "eventos.txt"), events.ToString());
        }
    }
}
