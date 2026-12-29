// Menú de pausa global (port de la pausa de src/game/Game.ts).
// - ESC o pulsación corta de P: pausa / reanuda (solo en escenas pausables: Noche y Paseo).
// - P mantenida 3 s: abre el paseo por la estación (como en la web, en pruebas).
// - En pausa: sliders Volumen general / Música / Voces, botones CONTINUAR [ESC], GRÁFICOS [G] (página aparte,
//   DFGraphics) y MENÚ [M]; M vuelve al menú.
// Pausar = Time.timeScale 0 + AudioListener.pause. Los scripts que lean teclado en Update (que sigue corriendo
// con timeScale 0) deberían ignorar la entrada mientras PauseMenu.Paused sea true.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class PauseMenu : MonoBehaviour
    {
        const float WalkHold = 3f;
        static readonly string[] Keys = { "master", "music", "voices", "brightness", "fullscreen" };
        static readonly string[] Labels = { "Volumen general", "Música", "Voces", "Brillo", "Pantalla completa" };

        public static PauseMenu Instance { get; private set; }
        /// <summary>True mientras el juego está en pausa.</summary>
        public static bool Paused { get; private set; }

        float pHeld;
        bool walkOpened;
        int sel;
        float prevTimeScale = 1f;
        CursorLockMode prevLock;
        bool prevVisible;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("[PauseMenu]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<PauseMenu>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        static bool Pausable
        {
            get
            {
                string n = SceneManager.GetActiveScene().name;
                return n == Flow.NightScene || n == Flow.WalkScene || n == Flow.CellarScene;
            }
        }

        /// <summary>Al cambiar de escena nunca se queda en pausa (changeScene de la web).</summary>
        void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (m != LoadSceneMode.Single) return;
            if (Paused)
            {
                Paused = false;
                AudioListener.pause = false;
                Time.timeScale = 1f;
            }
            pHeld = 0f;
        }

        /// <summary>Solo pruebas (-dfmode graficos): muestra la página Gráficos sin pausar el juego.</summary>
        internal void ShowGfxForTest(bool on) { Paused = on; gfx = on; }

        public void SetPaused(bool value)
        {
            value = value && Pausable && !AutoShot.Active;   // las pruebas automáticas nunca se pausan
            if (value == Paused) return;
            Paused = value;
            gfx = false;
            if (value)
            {
                prevTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                prevLock = Cursor.lockState;
                prevVisible = Cursor.visible;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                Time.timeScale = prevTimeScale;
                AudioListener.pause = false;
                Cursor.lockState = prevLock;
                Cursor.visible = prevVisible;
            }
        }

        // Cambiar de ventana pausa la noche: no se puede morir sin estar mirando.
        void OnApplicationFocus(bool focus) { if (!focus && !DFTestMute.Active) SetPaused(true); }   // 29-12: en las pruebas no, que otra ventana las paraba
        void OnApplicationPause(bool pause) { if (pause && !DFTestMute.Active) SetPaused(true); }

        static bool Pressed(params KeyCode[] keys)
        {
            foreach (var k in keys) if (Input.GetKeyDown(k)) return true;
            return false;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (Paused && Input.GetKeyDown(KeyCode.M))
            {
                GoToMenu();
                return;
            }

            // P: pulsación corta = pausa; mantenida 3 s = paseo por la estación (en pruebas).
            if (Input.GetKey(KeyCode.P))
            {
                pHeld += dt;
                if (pHeld >= WalkHold && !walkOpened)
                {
                    walkOpened = true;
                    OpenWalk();
                    return;
                }
            }
            else
            {
                if (pHeld > 0f && !walkOpened && pHeld < WalkHold) SetPaused(!Paused);
                pHeld = 0f;
                walkOpened = false;
            }

            if (Input.GetKeyDown(KeyCode.Escape) && Paused && gfx) gfx = false;   // ESC en Gráficos vuelve a la pausa
            else if (Input.GetKeyDown(KeyCode.Escape)) SetPaused(!Paused);
            else if (Paused) UpdateMenu();
        }

        void LateUpdate()
        {
            // Que ningún script de la escena (p. ej. el paseo al hacer clic) vuelva a capturar el ratón en pausa.
            if (Paused && (Cursor.lockState != CursorLockMode.None || !Cursor.visible))
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        void GoToMenu()
        {
            Paused = false;
            AudioListener.pause = false;
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Flow.GoToMenu();
        }

        void OpenWalk()
        {
            if (!Application.CanStreamedLevelBeLoaded(Flow.WalkScene))
            {
                Debug.LogWarning("[PauseMenu] La escena '" + Flow.WalkScene + "' no está en Build Settings.");
                return;
            }
            if (Paused) SetPaused(false);
            Time.timeScale = 1f;
            SceneManager.LoadScene(Flow.WalkScene);
        }

        // ------------------------------------------------------------------ Menú (lienzo virtual 1280x720)
        static Rect Slider(int i) => new Rect(GuiKit.W / 2 - 40, GuiKit.H / 2 - 120 + i * 50, 320, 24);
        static Rect Button(int i) => new Rect(GuiKit.W / 2 - 375 + i * 260, GuiKit.H / 2 + 140, 230, 40);
        static bool Inside(Vector2 p, Rect r, float m = 0) => p.x >= r.x - m && p.x <= r.xMax + m && p.y >= r.y - m && p.y <= r.yMax + m;

        // ---- Página «Gráficos»: filas con ◀ valor ▶ (←→ o clic en las flechas).
        static readonly string[] GfxLabels = { "Escalado (DLSS)", "Límite de FPS", "Efectos", "Sincronía vertical" };
        bool gfx;
        int gsel;
        static Rect GfxRow(int i) => new Rect(GuiKit.W / 2 - 20, GuiKit.H / 2 - 100 + i * 56, 300, 34);
        static Rect GfxBack => new Rect(GuiKit.W / 2 - 115, GuiKit.H / 2 + 140, 230, 40);

        static string GfxValue(int i) => i == 0 ? DFGraphics.UpscaleNames[DFGraphics.Upscale]
            : i == 1 ? (DFGraphics.FpsValues[DFGraphics.FpsIndex] < 0 ? "Sin límite" : DFGraphics.FpsValues[DFGraphics.FpsIndex] + " fps")
            : i == 2 ? DFGraphics.EffectNames[DFGraphics.Effects] : (DFGraphics.VSync ? "Sí" : "No");

        static void GfxStep(int i, int d)
        {
            if (i == 0) DFGraphics.Upscale = Mathf.Clamp(DFGraphics.Upscale + d, 0, DFGraphics.UpscaleNames.Length - 1);
            else if (i == 1) DFGraphics.FpsIndex = Mathf.Clamp(DFGraphics.FpsIndex + d, 0, DFGraphics.FpsValues.Length - 1);
            else if (i == 2) DFGraphics.Effects = Mathf.Clamp(DFGraphics.Effects + d, 0, DFGraphics.EffectNames.Length - 1);
            else DFGraphics.VSync = !DFGraphics.VSync;
        }

        void UpdateGfx()
        {
            if (Pressed(KeyCode.UpArrow, KeyCode.W)) gsel = Mathf.Max(0, gsel - 1);
            if (Pressed(KeyCode.DownArrow, KeyCode.S)) gsel = Mathf.Min(GfxLabels.Length - 1, gsel + 1);
            if (Pressed(KeyCode.LeftArrow, KeyCode.A)) GfxStep(gsel, -1);
            if (Pressed(KeyCode.RightArrow, KeyCode.D, KeyCode.Return, KeyCode.KeypadEnter)) GfxStep(gsel, 1);
            if (!Input.GetMouseButtonDown(0)) return;
            Vector2 mouse = GuiKit.Mouse;
            if (Inside(mouse, GfxBack)) { gfx = false; return; }
            for (int i = 0; i < GfxLabels.Length; i++)
            {
                var r = GfxRow(i);
                if (!Inside(mouse, r, 6)) continue;
                gsel = i;
                GfxStep(i, mouse.x < r.center.x ? -1 : 1);
            }
        }

        void DrawGfx(Color fg)
        {
            GuiKit.Text("GRÁFICOS", GuiKit.W / 2, GuiKit.H / 2 - 170, 48, fg, 1, true);
            var dim = new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.4f);
            for (int i = 0; i < GfxLabels.Length; i++)
            {
                var r = GfxRow(i);
                bool s = i == gsel;
                GuiKit.Text((s ? "▶ " : "") + GfxLabels[i], r.x - 24, r.y + 23, 20, s ? fg : GuiKit.Hex("#8f8c7c"), 2);
                GuiKit.Fill(r, new Color(233 / 255f, 230 / 255f, 214 / 255f, s ? 0.16f : 0.08f));
                GuiKit.Stroke(r, s ? GuiKit.Hex("#d8b040") : dim, 1.5f);
                GuiKit.Text("◀", r.x + 16, r.y + 23, 18, fg, 1);
                GuiKit.Text("▶", r.xMax - 16, r.y + 23, 18, fg, 1);
                GuiKit.Text(GfxValue(i), r.center.x, r.y + 23, 18, fg, 1);
            }
            GuiKit.Stroke(GfxBack, new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.6f), 1);
            GuiKit.Text("VOLVER  [ESC]", GfxBack.center.x, GfxBack.y + 27, 18, fg, 1);
            GuiKit.Text("DLSS: menos resolución interna y la tarjeta reescala · Efectos Bajo/Medio quitan niebla, reflejos y sombras finas",
                GuiKit.W / 2, GuiKit.H / 2 + 216, 14, GuiKit.Hex("#6d6a5d"), 1);
        }

        void UpdateMenu()
        {
            if (gfx) { UpdateGfx(); return; }
            if (Pressed(KeyCode.G)) { gfx = true; return; }
            if (Pressed(KeyCode.UpArrow, KeyCode.W)) sel = Mathf.Max(0, sel - 1);
            if (Pressed(KeyCode.DownArrow, KeyCode.S)) sel = Mathf.Min(Keys.Length - 1, sel + 1);
            string key = Keys[sel];
            if (GameSettings.IsToggle(key))
            {
                if (Pressed(KeyCode.LeftArrow, KeyCode.A, KeyCode.RightArrow, KeyCode.D, KeyCode.Return, KeyCode.KeypadEnter)) GameSettings.Toggle(key);
            }
            else
            {
                if (Pressed(KeyCode.LeftArrow, KeyCode.A)) GameSettings.Set(key, GameSettings.Get(key) - 0.05f);
                if (Pressed(KeyCode.RightArrow, KeyCode.D)) GameSettings.Set(key, GameSettings.Get(key) + 0.05f);
            }

            Vector2 mouse = GuiKit.Mouse;
            for (int i = 0; i < Keys.Length; i++)
            {
                var r = Slider(i);
                if (Inside(mouse, r, 10))
                {
                    sel = i;
                    if (GameSettings.IsToggle(Keys[i])) { if (Input.GetMouseButtonDown(0)) GameSettings.Toggle(Keys[i]); }
                    else if (Input.GetMouseButton(0)) GameSettings.Set(Keys[i], (mouse.x - r.x) / r.width);
                }
            }
            if (Input.GetMouseButtonDown(0))
            {
                if (Inside(mouse, Button(0))) { SetPaused(false); return; }
                if (Inside(mouse, Button(1))) { gfx = true; return; }
                if (Inside(mouse, Button(2))) { GoToMenu(); return; }
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            bool showHold = pHeld > 0.4f && !walkOpened;
            if (!Paused && !showHold) return;
            GUI.depth = -1000; // por encima del HUD de la noche
            GuiKit.BeginVirtual();
            var fg = GuiKit.Hex("#e9e6d6");

            if (Paused && gfx)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, 0.78f));
                DrawGfx(fg);
            }
            else if (Paused)
            {
                GuiKit.Fill(GuiKit.FullScreen, new Color(0, 0, 0, 0.78f));
                GuiKit.Text("PAUSA", GuiKit.W / 2, GuiKit.H / 2 - 170, 56, fg, 1, true);
                for (int i = 0; i < Keys.Length; i++)
                {
                    var r = Slider(i);
                    float v = GameSettings.Get(Keys[i]);
                    bool s = i == sel;
                    GuiKit.Text((s ? "▶ " : "") + Labels[i], r.x - 24, r.y + 19, 20, s ? fg : GuiKit.Hex("#8f8c7c"), 2);
                    if (GameSettings.IsToggle(Keys[i]))
                    {
                        var sw = new Rect(r.x, r.y, 120, r.height);
                        GuiKit.Fill(sw, v > 0.5f ? (s ? GuiKit.Hex("#d8b040") : GuiKit.Hex("#8a7430")) : new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.12f));
                        GuiKit.Stroke(sw, s ? fg : new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.4f), 1.5f);
                        GuiKit.Text(v > 0.5f ? "SÍ" : "NO", sw.x + sw.width / 2, r.y + 19, 18, v > 0.5f ? GuiKit.Hex("#1a1608") : fg, 1);
                        continue;
                    }
                    GuiKit.Fill(r, new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.12f));
                    GuiKit.Fill(new Rect(r.x, r.y, r.width * v, r.height), s ? GuiKit.Hex("#d8b040") : GuiKit.Hex("#8a7430"));
                    GuiKit.Stroke(r, s ? fg : new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.4f), 1.5f);
                    GuiKit.Text(Mathf.RoundToInt(v * 100) + "%", r.xMax + 16, r.y + 19, 18, fg);
                }
                string[] labels = { "CONTINUAR  [ESC]", "GRÁFICOS  [G]", "MENÚ  [M]" };
                for (int i = 0; i < 3; i++)
                {
                    var b = Button(i);
                    GuiKit.Stroke(b, new Color(233 / 255f, 230 / 255f, 214 / 255f, 0.6f), 1);
                    GuiKit.Text(labels[i], b.x + b.width / 2, b.y + 27, 18, fg, 1);
                }
                GuiKit.Text("↑↓ elegir · ←→ ajustar · al volver al menú se pierde la noche en curso", GuiKit.W / 2, GuiKit.H / 2 + 216, 14,
                    GuiKit.Hex("#6d6a5d"), 1);
            }

            if (showHold)
            {
                float p = Mathf.Min(1f, pHeld / WalkHold);
                GuiKit.Fill(new Rect(GuiKit.W / 2 - 160, 20, 320, 46), new Color(0, 0, 0, 0.7f));
                GuiKit.Fill(new Rect(GuiKit.W / 2 - 150, 52, 300 * p, 6), GuiKit.Hex("#d8b040"));
                GuiKit.Text("Mantén P · PASEO POR LA ESTACIÓN", GuiKit.W / 2, 44, 15, fg, 1);
            }
            GUI.matrix = Matrix4x4.identity;
        }
    }
}
