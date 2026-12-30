using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    /// <summary>
    /// Une los tres módulos (Core, Oficina, Radio/HUD): eventos de la IA que la oficina debe aplicar,
    /// final de la noche en el HUD, cuenta atrás del apagón y sonidos de las señales de la IA.
    /// Tras la pantalla de victoria: botón CONTINUAR -> Flow.NightWon() (o recargar si la escena se abrió suelta).
    /// Tras el GAME OVER: REINTENTAR -> Flow.RetryNight() · MENÚ -> Flow.GoToMenu().
    /// </summary>
    public class NightGlue : MonoBehaviour
    {
        public OfficeController office;
        public HudController hud;
        public AISystem ai;
        public PowerSystem power;

        /// <summary>Segundos de pantalla final antes de aceptar ENTER / M (deja ver el "6 AM" o el GAME OVER).</summary>
        public const float EndInputDelay = 2.5f;

        enum Ending { None, Won, Lost }
        Ending ending = Ending.None;
        float endedAt;
        bool leaving;

        void Start()
        {
            if (office == null) office = FindAnyObjectByType<OfficeController>();
            if (hud == null) hud = FindAnyObjectByType<HudController>();
            if (ai == null) ai = FindAnyObjectByType<AISystem>();
            if (power == null) power = FindAnyObjectByType<PowerSystem>();
            if (ai != null)
            {
                ai.DoorJammed += OnJammed;
                ai.ForceLightOff += OnLightOff;
                ai.ShutterBroken += OnShutterBroken;
                ai.Cue += OnCue;
                ai.Sabotage += OnSabotage;
            }
            if (power != null) { power.Outage += OnOutage; power.FuseBlown += OnFuseBlown; }
            NightDirector.GameOver += OnGameOver;
            NightDirector.NightWon += OnNightWon;
        }

        void OnDestroy()
        {
            if (ai != null)
            {
                ai.DoorJammed -= OnJammed;
                ai.ForceLightOff -= OnLightOff;
                ai.ShutterBroken -= OnShutterBroken;
                ai.Cue -= OnCue;
                ai.Sabotage -= OnSabotage;
            }
            if (power != null) { power.Outage -= OnOutage; power.FuseBlown -= OnFuseBlown; }
            NightDirector.GameOver -= OnGameOver;
            NightDirector.NightWon -= OnNightWon;
        }

        void Update()
        {
            if (hud != null && power != null) hud.blackoutIn = power.BlackoutIn;

            UpdateStory();

            // (Los "stings" al encender la luz con alguien en la puerta los pone AmbienceController.)
            UpdateEndInput();

            // (02-12-2026) Sin pista del cuadro de fusibles al mirar la CAM 6: nombraba teclas y la noche se juega solo con
            // el ratón y sin textos de ayuda; la cinta tutorial ya explica que se reinician con clic en la CAM 6.
        }

        // ------------------------------------------------------------------ Final de la noche
        bool EndScreenShown
        {
            get { return hud != null ? hud.ShowingEndScreen : (Night.Clock == null || !Night.Clock.Running); }
        }

        bool AcceptsEndInput
        {
            get { return !leaving && ending != Ending.None && EndScreenShown && Time.time - endedAt >= EndInputDelay; }
        }

        void UpdateEndInput()
        {
            if (!AcceptsEndInput) return;
            // Botones con clic (la noche se juega con el ratón); las teclas solo las simulan las pruebas.
            bool click = !PauseMenu.Paused && Input.GetMouseButtonDown(0);
            Vector2 mouse = GuiKit.Mouse;
            bool enter = AutoShot.KeyDown(KeyCode.Return) || AutoShot.KeyDown(KeyCode.KeypadEnter) || (click && MainButton.Contains(mouse));
            bool menu = AutoShot.KeyDown(KeyCode.M) || (click && ShowMenuButton && MenuButton.Contains(mouse));
            if (ending == Ending.Won && enter)
            {
                leaving = true;
                if (Flow.Active) Flow.NightWon();
                else ReloadScene();
            }
            else if (ending == Ending.Lost && enter)
            {
                leaving = true;
                // Sin flujo (escena abierta suelta o -dfnight) se repite esta misma escena y noche.
                if (Flow.Active) Flow.RetryNight();
                else ReloadScene();
            }
            else if (ending == Ending.Lost && menu && CanGoToMenu())
            {
                leaving = true;
                Flow.GoToMenu();
            }
        }

        static bool CanGoToMenu()
        {
            return Flow.Active || Application.CanStreamedLevelBeLoaded(Flow.MenuScene);
        }

        static void ReloadScene()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnNightWon()
        {
            if (ending != Ending.None) return;
            ending = Ending.Won;
            endedAt = Time.time;
        }

        void OnGameOver(CharId c)
        {
            if (ending == Ending.None)
            {
                ending = Ending.Lost;
                endedAt = Time.time;
            }
            if (hud == null) return;
            // Texto de la web por causa: animatronic -> "TE ENCONTRARON", powerOutage -> "SIN ENERGÍA", boss -> "FIN DE LA EMISIÓN".
            string cause = NightDirector.DeathCause;
            hud.ShowGameOver(string.IsNullOrEmpty(cause) || cause == "animatronic" ? c.ToString() : cause);
        }

        bool ShowMenuButton => ending == Ending.Lost && CanGoToMenu();
        Rect MainButton => new Rect(GuiKit.W / 2f - 150f - (ShowMenuButton ? 95f : 0f), GuiKit.Bottom - 84f, 300f, 46f);
        Rect MenuButton => new Rect(MainButton.xMax + 20f, GuiKit.Bottom - 84f, 170f, 46f);

        /// <summary>Botones de la pantalla final (encima del HUD).</summary>
        void OnGUI()
        {
            GUI.depth = -11;
            if (!AcceptsEndInput || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            DrawButton(MainButton, ending == Ending.Won ? "CONTINUAR" : "REINTENTAR LA NOCHE");
            if (ShowMenuButton) DrawButton(MenuButton, "MENÚ");
        }

        static void DrawButton(Rect r, string text)
        {
            GuiKit.MinimalButton(r, text, 17, r.Contains(GuiKit.Mouse));   // botón minimalista (02-12-2026)
        }

        // ------------------------------------------------------------------ Momentos de la historia (29-12-2026)
        CctvController cctv;
        AudioSource kilaBox;
        float kilaStill, nextHum;
        bool kilaSaid, fuseShown;

        void UpdateStory()
        {
            bool on = ending == Ending.None && ai != null && office != null && Night.Clock != null && Night.Clock.Running && !PauseMenu.Paused;
            UpdateMusicBox(on);
            if (!on) return;
            int night = RadioController.CurrentNightNumber();
            // Noche 2: la primera vez que Kila se queda quieta porque la miras.
            if (night == 2 && !kilaSaid)
            {
                string seen = office.CamerasUp ? office.WatchedRoom : null;
                kilaStill = !string.IsNullOrEmpty(seen) && ai.RoomOf(CharId.Mascota) == seen ? kilaStill + Time.deltaTime : 0f;
                var tape = TutorialTape.Instance;
                if (kilaStill > 2f && (tape == null || !tape.Playing))
                {
                    kilaSaid = true;
                    AmbienceController.PlayVoice(Night.Clip("voice/n2_mikel"));
                    if (hud != null) hud.ShowToast("Mikel: «Un, dos, tres… al escondite inglés.»", 5f);
                }
            }
            // Noche 1: mientras el Locutor está en la puerta, la radio zumba.
            if (night == 1 && Time.time >= nextHum && (ai.AtDoor(CharId.Locutor, Side.Left) || ai.AtDoor(CharId.Locutor, Side.Right)))
            {
                nextHum = Time.time + 2.5f;
                AmbienceController.PlayOneShot("feedback", 0.18f, 0.6f, 0.35f);
            }
        }

        /// <summary>La cajita de música de Kila, en su puerta: suena con la puerta abierta y calla al cerrarla.</summary>
        void UpdateMusicBox(bool on)
        {
            bool left = on && ai.AtDoor(CharId.Mascota, Side.Left), right = on && ai.AtDoor(CharId.Mascota, Side.Right);
            bool play = (left && !office.DoorClosed(Side.Left)) || (right && !office.DoorClosed(Side.Right));
            if (kilaBox == null)
            {
                if (!play) return;
                kilaBox = StationFind.MakeSource(gameObject, 0f, true);
                kilaBox.clip = Night.Clip("loop/musicbox");
                kilaBox.volume = 0f;
            }
            if (play) { kilaBox.panStereo = left ? -0.85f : 0.85f; if (!kilaBox.isPlaying) kilaBox.Play(); }
            kilaBox.volume = Mathf.MoveTowards(kilaBox.volume, play ? 0.55f * GameSettings.Music : 0f, Time.deltaTime * 1.5f);
            if (!play && kilaBox.isPlaying && kilaBox.volume <= 0f) kilaBox.Stop();
        }

        /// <summary>El primer fusible que se funde en la partida deja la pantalla en la CAM 6, donde está el cuadro.</summary>
        void OnFuseBlown(Fuse f)
        {
            if (fuseShown || AutoShot.Active || !Flow.Active || Flow.HasFlag("fusible_visto")) return;
            fuseShown = true;
            Flow.SetFlag("fusible_visto");
            if (cctv == null) cctv = FindAnyObjectByType<CctvController>();
            if (cctv != null) cctv.Select("6");
        }

        // ------------------------------------------------------------------ IA -> oficina

        void OnJammed(Side s) { if (office != null) { office.SetDoor(s, false); office.SetJammed(s, true); } }
        void OnLightOff(Side s) { if (office != null) office.SetLight(s, false); }
        void OnShutterBroken(Side s) { if (office != null) { office.SetDoor(s, false); office.SetJammed(s, true); } }
        void OnOutage() { if (office != null) office.PowerFailure(); }

        void OnSabotage(CharId c, bool on)
        {
            if (on && hud != null) hud.ShowToast("Algo arranca los cables en alguna sala... y canta.", 5f);
        }

        /// <summary>Sonidos de la IA con los mismos paneos/volúmenes que AISystem.ts (SIDE_PAN = ±0,85).
        /// "giggle", "chant" y "gregorian_*" los pone AmbienceController.</summary>
        void OnCue(CharId c, string kind, Side side)
        {
            float pan = side == Side.Left ? -0.85f : 0.85f;
            switch (kind)
            {
                case "knock": AmbienceController.PlayKnock(pan); break;
                case "bang": AmbienceController.PlayBang(pan); break;
                case "footsteps_far": AmbienceController.PlayFootsteps(pan * 0.55f, 0.3f); break;
                case "footsteps_near": AmbienceController.PlayFootsteps(pan, 0.55f, 2); break;
                case "footsteps_leave": AmbienceController.PlayFootsteps(pan * 0.7f, 0.3f, 4); break;
                case "footsteps_run": AmbienceController.PlayFootsteps(pan * 0.8f, 0.7f, 6); break;
                case "clang":   // se oye por el lado de la sala donde está (la puerta izquierda da al ala oeste)
                    string at = ai != null ? ai.RoomOf(c) : null;
                    float lado = at == null ? 0f : at.EndsWith("oeste") || at == NightData.Control ? -0.6f : at.EndsWith("este") || at == NightData.Vestibulo || at == NightData.Antena ? 0.6f : 0f;
                    AmbienceController.PlayClang(lado + Random.Range(-0.15f, 0.15f)); break;
            }
        }
    }
}
