// HUD de la noche (port de Hud.ts + las pantallas de NightScene.ts):
//  reloj "12 AM".."6 AM" + "Noche N", tres fusibles con su desgaste, consejos de la noche (toasts),
//  intro "12 AM · Noche 1 · Primer turno", pantalla de victoria (6 AM) y de GAME OVER, con fundidos.
// NightDirector (otro módulo) llama a ShowWin() / ShowGameOver(...). Si el reloj emite Won, se muestra sola.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class HudController : MonoBehaviour
    {
        /// <summary>Aviso global para quien quiera enterarse (p. ej. la cinta o el ambiente): true = superada.</summary>
        public static event Action<bool> NightEnded;

        const float FUSE_WARN = 75f; // desgaste 0..100 (en la web 0.75)
        const float INTRO_DURATION = 4f;

        [Header("Opciones")]
        public bool showIntro = true;
        public bool showTips = true;
        [Tooltip("Línea de teclas arriba a la izquierda, como en la web.")]
        public bool showKeys = true;
        [Tooltip("Toast + sfx/fuse_pop al fundirse un fusible (desactivar si Core/Office ya lo hacen).")]
        public bool fuseBlownToast = true;
        [Tooltip("Al terminar la noche, funde el ambiente de la oficina.")]
        public bool fadeAmbienceOnEnd = true;
        [Tooltip("Segundos de margen antes del apagón cuando los tres fusibles están fundidos (lo pone el director; <0 = no se muestra).")]
        public float blackoutIn = -1f;

        /// <summary>Títulos de las noches (nights.ts).</summary>
        static readonly string[] Titles =
        {
            "Primer turno", "La caja de música", "Tres voces", "Sin oyentes", "EN DIRECTO",
            "Retransmisión", "La otra voz", "La cinta", "Cierre de emisión", "DEAD FREQUENCY",
        };

        /// <summary>Consejos por noche (nights.ts). Solo las noches que los tienen.</summary>
        static readonly Dictionary<int, string[]> Tips = new Dictionary<int, string[]>
        {
            {
                1, new[]
                {
                    "Lleva el ratón a los bordes para mirar a las puertas. Escucha la cinta.",
                    "Al Locutor solo se le echa con la radio: haz clic en ella, busca su voz y pulsa REALIMENTAR.",
                    "Los fusibles (abajo a la izquierda) se gastan con el uso. Se pueden fundir: si pasa, reinícialos en la CAM 6.",
                }
            },
            {
                2, new[]
                {
                    "Abre la radio haciendo clic en ella. Gira el dial (rueda / flechas): cada animatrónico habla en su propia frecuencia.",
                    "Lo que dicen te da pistas de DÓNDE están. REALIMENTAR los aleja si ya están cerca, pero con ellos gasta más energía que con el Locutor.",
                    "Kila puede venir por cualquier puerta. Si está ahí, ciérrala: la luz solo te deja verla.",
                }
            },
            {
                3, new[]
                {
                    "Revisa la CAM 2 (Archivo). Cuando el Coro llegue a la puerta izquierda, enciéndele la luz (aunque esté cerrada).",
                    "Se esconderá en cualquier sala. Búscalo por las cámaras, date la vuelta del todo, marca esa cámara en el cuadro y tira de SOBRETENSIÓN antes de que rompa los cables.",
                    "No le cierres la puerta mucho rato: acabará rompiendo la persiana.",
                }
            },
            { 5, new[] { "Cuando el cartel ON AIR se encienda, mira la CAM 1A, sintoniza su frecuencia, escucha el código de 4 cifras y tecléalo en el panel de la CAM 1A." } },
        };

        static readonly string[] FuseLabel = { "PUERTAS", "LUCES", "RADIO" };

        enum Screen2 { None, Win, GameOver }

        class Toast
        {
            public string text;
            public float until;
        }

        readonly List<Toast> toasts = new List<Toast>();
        Screen2 screen = Screen2.None;
        float screenSince;
        string deathText = "";
        float introSince = -1f;
        bool tipsScheduled;
        bool clockHooked, powerHooked;
        INightClock hookedClock;
        IPower hookedPower;
        readonly List<KeyValuePair<float, string>> pendingToasts = new List<KeyValuePair<float, string>>();
        Texture2D noise;
        float noiseNext;
        CctvController cctv;

        int NightNumber => Night.Clock != null ? Night.Clock.NightNumber : 1;

        void Start()
        {
            if (showIntro) PlayIntro();
            Hook();
        }

        void OnDestroy()
        {
            if (hookedClock != null) hookedClock.Won -= OnWon;
            if (hookedPower != null) hookedPower.FuseBlown -= OnFuseBlown;
            if (noise != null) Destroy(noise);
        }

        /// <summary>Se suscribe a los eventos del reloj y de la energía en cuanto existan.</summary>
        void Hook()
        {
            if (!clockHooked && Night.Clock != null)
            {
                clockHooked = true;
                hookedClock = Night.Clock;
                hookedClock.Won += OnWon;
            }
            if (!powerHooked && Night.Power != null)
            {
                powerHooked = true;
                hookedPower = Night.Power;
                hookedPower.FuseBlown += OnFuseBlown;
            }
        }

        void OnWon()
        {
            ShowWin();
        }

        void OnFuseBlown(Fuse f)
        {
            if (!fuseBlownToast) return;
            int n = (int)f + 1;
            AmbienceController.PlayOneShot("fuse_pop", 0.9f);
            ShowToast("¡Fusible F" + n + " (" + FuseLabel[(int)f] + ") fundido! Reinícialo desde la CAM 6.", 5f);
        }

        void Update()
        {
            Hook();

            // Consejos de la noche: cuando el reloj empieza a correr (0,5 s y luego cada 7,5 s, 7 s en pantalla).
            // Sin consejos en pantalla (30-11-2026): las reglas se descubren jugando y con las cintas.
            if (false && !tipsScheduled && showTips && (Night.Clock == null || Night.Clock.Running))
            {
                tipsScheduled = true;
                string[] list;
                if (Tips.TryGetValue(NightNumber, out list))
                    for (int i = 0; i < list.Length; i++)
                        pendingToasts.Add(new KeyValuePair<float, string>(Time.time + 0.5f + i * 7.5f, list[i]));
            }
            for (int i = pendingToasts.Count - 1; i >= 0; i--)
            {
                if (Time.time >= pendingToasts[i].Key)
                {
                    if (screen == Screen2.None) ShowToast(pendingToasts[i].Value, 7f);
                    pendingToasts.RemoveAt(i);
                }
            }
            toasts.RemoveAll(t => Time.time > t.until);
        }

        // ------------------------------------------------------------------ API pública

        /// <summary>Mensaje centrado arriba (máx. 3 a la vez).</summary>
        public void ShowToast(string text, float seconds)
        {
            toasts.Add(new Toast { text = text, until = Time.time + seconds });
            if (toasts.Count > 3) toasts.RemoveAt(0);
        }

        /// <summary>Pantalla negra "12 AM · Noche N · título" que se desvanece (4 s).</summary>
        public void PlayIntro()
        {
            introSince = Time.time;
        }

        /// <summary>Victoria: fundido a negro, el 5 sube y entra el 6 AM, campanas y "Noche N superada".</summary>
        public void ShowWin()
        {
            if (screen != Screen2.None) return;
            screen = Screen2.Win;
            screenSince = Time.time;
            toasts.Clear();
            pendingToasts.Clear();
            AmbienceController.PlayOneShot("chime", 0.9f);
            EndNight(true);
        }

        /// <summary>
        /// GAME OVER (llamar tras el susto). `who`: nombre de CharId ("Locutor", "Mascota", "Coro") o causa del juego
        /// web ("animatronic", "powerOutage", "boss", "failedCommunication"). Null/vacío = "TE ENCONTRARON".
        /// </summary>
        public void ShowGameOver(string who)
        {
            if (screen != Screen2.None) return;
            screen = Screen2.GameOver;
            screenSince = Time.time;
            toasts.Clear();
            pendingToasts.Clear();
            deathText = DeathText(who);
            deathWho = who;
            // Ráfaga de estática (AudioEngine.playStatic(2.5, 0.35)).
            AmbienceController amb = AmbienceController.Instance;
            if (amb != null)
            {
                AudioSource st = amb.StartLoop("loop/static", 0.35f, 0.05f);
                if (st != null) amb.StopLoop(st, 2.5f);
            }
            EndNight(false);
        }

        public void ShowGameOver(CharId who)
        {
            ShowGameOver(who.ToString());
        }

        public bool ShowingEndScreen => screen != Screen2.None;

        static string DeathText(string who)
        {
            if (string.IsNullOrEmpty(who)) return "TE ENCONTRARON";
            switch (who.ToLowerInvariant())
            {
                case "poweroutage":
                case "power":
                case "outage":
                    return "SIN ENERGÍA";
                case "boss":
                    return "FIN DE LA EMISIÓN";
                case "failedcommunication":
                    return "NADIE RESPONDIÓ";
                case "locutor":
                    return "TE ENCONTRÓ EL LOCUTOR";
                case "mascota":
                    return "TE ENCONTRÓ KILA";
                case "coro":
                    return "TE ENCONTRÓ EL CORO";
                default:
                    return "TE ENCONTRARON";
            }
        }

        void EndNight(bool survived)
        {
            if (fadeAmbienceOnEnd && AmbienceController.Instance != null) AmbienceController.Instance.FadeOutAll(1.5f);
            var radio = Night.Radio as RadioController;
            if (radio != null) radio.SetOpen(false);
            foreach (var tape in FindObjectsByType<TutorialTape>(FindObjectsSortMode.None)) tape.Stop();
            if (NightEnded != null) NightEnded(survived);
        }

        // ------------------------------------------------------------------ Dibujo

        void OnGUI()
        {
            GuiKit.BeginVirtual();
            // Encima de la radio y la cinta.
            GUI.depth = -10;
            float t = Time.time;

            if (screen == Screen2.None)
            {
                if (Jumpscare.Cinematic) return;   // susto: pantalla limpia, como una cinemática
                DrawClock();
                DrawFuses(t);
                DrawKeys();
                DrawToasts(t);
                DrawIntro();
            }
            else if (screen == Screen2.Win) DrawWin(t - screenSince);
            else DrawGameOver(t - screenSince);
        }

        static string FormatHour(int hour)
        {
            int h = ((hour % 24) + 24) % 24;
            int display = h % 12 == 0 ? 12 : h % 12;
            return display + (h < 12 ? " AM" : " PM");
        }

        void DrawClock()
        {
            int hour = Night.Clock != null ? Mathf.FloorToInt(Night.Clock.Hour) : 0;
            hour = Mathf.Clamp(hour, 0, 6);
            // Arriba a la derecha (anclado al borde real de la pantalla). Es el único reloj: las cámaras ya no pintan el suyo.
            float right = GuiKit.Right - 36f;
            float top = GuiKit.Top;
            GuiKit.Text(FormatHour(hour), right, top + 64, 44, GuiKit.Hex("#e9e6d6"), 2, true);
            GuiKit.Text("Noche " + NightNumber, right, top + 94, 22, GuiKit.Hex("#a9a693"), 2);
        }

        static bool CamerasUp => Night.Office != null && Night.Office.CamerasUp;

        /// <summary>Solo pruebas: estado de dibujo del fusible (Warn = parpadea, Hot = parpadea en rojo oscuro).</summary>
        public static FuseArt.Alert DebugFuseAlert(Fuse f)
        {
            IPower p = Night.Power;
            PowerSystem ps = p as PowerSystem;
            if (p == null) return FuseArt.Alert.None;
            bool resetting = ps != null && ps.IsResetting(f) && !ps.IsOutage;
            return FuseArt.State(Mathf.Clamp(p.Wear(f), 0f, 100f) / 100f, !resetting && p.Blown(f), resetting);
        }

        /// <summary>Tres fusibles de cartucho dibujados en blanco y negro (FuseArt): el desgaste se ve en el filamento y el
        /// vidrio; ≥ 50 % parpadean, ≥ 70 % parpadean en rojo oscuro. Solo la etiqueta del circuito, sin cifras.</summary>
        void DrawFuses(float t)
        {
            IPower p = Night.Power;
            PowerSystem ps = p as PowerSystem;
            // Abajo a la izquierda, pegados al borde: cada bloque ocupa (x-4, y-4, 104, 54).
            float y = GuiKit.FusesTop + 4f;
            for (int i = 0; i < 3; i++)
            {
                Fuse f = (Fuse)i;
                float wear = p != null ? Mathf.Clamp(p.Wear(f), 0f, 100f) : 0f;
                bool resetting = ps != null && ps.IsResetting(f) && !ps.IsOutage;
                bool blown = !resetting && p != null && p.Blown(f);
                float k = resetting ? Mathf.Clamp01(ps.ResetProgress(f)) : 0f;
                float x = GuiKit.Left + GuiKit.Margin + 4f + i * 108f;
                FuseArt.Draw(new Rect(x, y + 2f, 96f, 24f), wear / 100f, blown, resetting, k, t);
                Color lc = FuseArt.InkFor(FuseArt.State(wear / 100f, blown, resetting), t);
                if (blown) lc = new Color(0.5f, 0.5f, 0.48f, 1f);
                GuiKit.Text(FuseLabel[i], x + 48, y + 44, 11, new Color(lc.r, lc.g, lc.b, 0.85f), 1, false);
            }
        }

        /// <summary>Ayuda de teclas de la oficina (arriba a la izquierda). En las cámaras no se pinta: allí va el rótulo
        /// de la cámara y su propia línea de teclas (CctvController).</summary>
        void DrawKeys()
        {
            return;   // sin ayuda de teclas en pantalla (30-11-2026)
            Color k = GuiKit.Hex("#6d6a5d");
            float x = GuiKit.Left + 36f;
            float top = GuiKit.Top;
            GuiKit.Text("Clic en la pantalla: cámaras · clic en la radio · botonera: arriba puerta, abajo luz", x, top + 40, 14, k);
            GuiKit.Text("Los fusibles se reinician desde la CAM 6 (generador)", x, top + 62, 14, k);
        }

        const float TOAST_MAX_W = 760f;  // deja libres la ayuda de teclas (izq.) y el reloj (der.)
        const int TOAST_SIZE = 18;

        /// <summary>Aviso de apagón + consejos, apilados en el centro arriba. Con las cámaras arriba empiezan más abajo
        /// para no pisar el rótulo "CAM ..." y su línea de teclas.</summary>
        void DrawToasts(float t)
        {
            float cx = GuiKit.W / 2f;
            float maxW = TOAST_MAX_W;
            float top = GuiKit.Top + (CamerasUp ? 124f : 74f);

            // En la CAM 6 el cuadro de fusibles ocupa la derecha: los avisos se centran en el hueco de su izquierda.
            bool fusePanel = false;
            if (CamerasUp)
            {
                if (cctv == null) cctv = FindFirstObjectByType<CctvController>();
                if (cctv != null)
                    top = Mathf.Max(top, GuiKit.ScreenToVirtual(new Rect(0f, cctv.HeaderScreenBottom, 0f, 0f)).y + 10f);
                if (cctv != null && cctv.FusePanelShown)
                {
                    fusePanel = true;
                    float l = GuiKit.Left + 36f;
                    float r = GuiKit.ScreenToVirtual(cctv.FusePanelScreenRect).xMin - 16f;
                    if (r - l < maxW) { maxW = Mathf.Max(320f, r - l); cx = l + maxW / 2f; }
                }
            }

            if (blackoutIn >= 0f)
            {
                if (GuiKit.Blink(t, 3f))
                {
                    string warn = "¡SIN FUSIBLES! APAGÓN EN " + Mathf.CeilToInt(blackoutIn) + " s · REINICIA UNO" + (fusePanel ? "" : " (CAM 6)");
                    int ws = 24;
                    while (ws > 16 && GuiKit.TextWidth(warn, ws, true) > maxW) ws--;
                    GuiKit.Text(warn, cx, top + 24, ws, GuiKit.Hex("#ff4a30"), 1, true);
                }
                top += 40f;
            }

            for (int i = 0; i < toasts.Count; i++)
            {
                string text = toasts[i].text;
                float inner = Mathf.Min(maxW - 40f, GuiKit.TextWidth(text, TOAST_SIZE) + 4f);
                float th = GuiKit.WrappedHeight(text, inner, TOAST_SIZE);
                float boxW = inner + 40f;
                float boxH = th + 16f;
                GuiKit.DialogBox(new Rect(cx - boxW / 2f, top, boxW, boxH));
                // Wrapped: y es la "línea base" de la primera línea (el bloque empieza en y - size).
                GuiKit.Wrapped(text, cx - inner / 2f, top + 8f + TOAST_SIZE, inner, TOAST_SIZE, GuiKit.Hex("#e8e0c0"), 1f, 1);
                top += boxH + 8f;
            }
        }

        void DrawIntro()
        {
            if (introSince < 0f) return;
            float t = Time.time - introSince;
            if (t >= INTRO_DURATION) { introSince = -1f; return; }
            float fadeStart = INTRO_DURATION - 1.2f;
            float alpha = t < fadeStart ? 1f : Mathf.Max(0f, 1f - (t - fadeStart) / 1.2f);
            GuiKit.Fill(GuiKit.FullScreen, new Color(0f, 0f, 0f, alpha));
            int n = NightNumber;
            float cx = GuiKit.W / 2f, cy = GuiKit.H / 2f;
            GuiKit.Text("12 AM", cx, cy - 20, 72, GuiKit.Hex("#e9e6d6"), 1, true, false, alpha);
            GuiKit.Text("Noche " + n, cx, cy + 34, 30, GuiKit.Hex("#bdb9a5"), 1, false, false, alpha);
            // El título de la noche sale de NightData (manda el guion; la lista de aquí estaba desfasada en las noches 3 y 4).
            string title = NightData.GetNight(n) != null ? NightData.GetNight(n).Title : (n >= 1 && n <= Titles.Length ? Titles[n - 1] : "");
            bool boss = n == 5 || n == 10;
            GuiKit.Text(title, cx, cy + 72, 22, boss ? GuiKit.Hex("#d04a3a") : GuiKit.Hex("#7d7a6b"), 1, false, false, alpha);
        }

        void DrawWin(float t)
        {
            float fade = Mathf.Min(1f, t / 0.8f);
            GuiKit.Fill(GuiKit.FullScreen, new Color(0f, 0f, 0f, fade));
            // El "5" sube y desaparece, el "6" entra desde abajo.
            float roll = Mathf.Clamp01((t - 0.8f) / 1.2f);
            float cy = GuiKit.H / 2f;
            Color c = GuiKit.Hex("#e9e6d6");
            // (02-12-2026) «6 AM» centrado de verdad: se mide la cifra y «AM» y el conjunto va al centro de la pantalla.
            float dw = GuiKit.TextWidth("6", 80, true), gap = 24f, aw = GuiKit.TextWidth("AM", 80, true);
            float x0 = GuiKit.W / 2f - (dw + gap + aw) / 2f;
            float cx = x0 + dw / 2f;
            GUI.BeginGroup(new Rect(cx - 60, cy - 70, 120, 90));
            // Coordenadas locales del grupo.
            float lx = 60f, ly = 70f;
            GuiKit.Text("5", lx, ly - roll * 90f, 80, c, 1, true, false, fade);
            GuiKit.Text("6", lx, ly + 90f - roll * 90f, 80, c, 1, true, false, fade);
            GUI.EndGroup();
            GuiKit.Text("AM", x0 + dw + gap, cy, 80, c, 0, true, false, fade);
            if (t > 2.4f)
            {
                GuiKit.Text("Noche " + NightNumber + " superada", GuiKit.W / 2f, cy + 70, 24, GuiKit.Hex("#8f8c7c"), 1, false, false,
                    Mathf.Min(1f, (t - 2.4f) / 0.6f));
            }
        }

        string deathWho;

        void DrawGameOver(float s)
        {
            DrawStatic(Mathf.Min(1f, 0.6f + s * 0.4f));
            GuiKit.Fill(GuiKit.FullScreen, new Color(0f, 0f, 0f, Mathf.Min(0.7f, s * 0.35f)));
            // 04-12 (fran): pantalla de muerte con quien te mató posando y cómo defenderte.
            if (s > 0.8f && deathWho != "failedCommunication")
            {
                string who = deathWho;
                if (who == "boss") who = NightNumber >= 10 ? "senal" : "locutor";
                DeathScreen.Draw(who, s - 0.8f, NightNumber == 5 ? "directo" : NightNumber >= 10 ? "dead" : "oficina");
                return;
            }
            if (s > 0.8f)
            {
                float a = Mathf.Min(1f, (s - 0.8f) / 0.5f);
                // Resplandor rojo detrás del texto.
                Color glow = new Color(190 / 255f, 40 / 255f, 30 / 255f, 0.9f);
                GuiKit.Text(deathText, GuiKit.W / 2f + 3, GuiKit.H / 2f + 3, 64, glow, 1, true, false, a * 0.8f);
                GuiKit.Text(deathText, GuiKit.W / 2f, GuiKit.H / 2f, 64, GuiKit.Hex("#d8d2b8"), 1, true, false, a);
            }
        }

        /// <summary>Nieve de TV a pantalla completa (textura de ruido regenerada unas 20 veces por segundo).</summary>
        void DrawStatic(float alpha)
        {
            if (noise == null)
            {
                noise = new Texture2D(160, 90, TextureFormat.RGBA32, false);
                noise.filterMode = FilterMode.Point;
                noise.wrapMode = TextureWrapMode.Repeat;
            }
            if (Event.current.type == EventType.Repaint && Time.time >= noiseNext)
            {
                noiseNext = Time.time + 0.05f;
                var px = new Color32[160 * 90];
                for (int i = 0; i < px.Length; i++)
                {
                    byte v = (byte)UnityEngine.Random.Range(0, 200);
                    px[i] = new Color32(v, v, v, 255);
                }
                noise.SetPixels32(px);
                noise.Apply(false);
            }
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(GuiKit.FullScreen, noise, ScaleMode.StretchToFill);
            GUI.color = prev;
        }
    }
}
