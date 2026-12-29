// Cintas de R. de todas las noches (las transmisiones "auto" de transmissions.ts: tutorial_n1, briefing_n2..n10)
// y caja de subtítulos del altavoz de la radio.
// Las cintas suenan por el altavoz de la radio de la mesa: no hace falta abrir la radio ni sintonizar, se oyen aunque
// estés mirando las cámaras, y llevan subtítulos abajo. Con la radio cerrada, la caja también muestra la llamada en
// curso (RadioController.CallSubtitle). Cinta o llamada se pueden saltar con el botón o la tecla S (como en la web).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class TutorialTape : MonoBehaviour
    {
        const float TYPE_SPEED = 34f;

        public static TutorialTape Instance { get; private set; }

        /// <summary>Compatibilidad: la cinta de la noche 1.</summary>
        public const string TapeId = "tutorial_n1";
        public static string Caller => Transmissions.All[TapeId].Caller;
        public static string[] Lines => Transmissions.All[TapeId].Lines;

        [Tooltip("Programa sola las cintas de la noche (communicationEvents 'auto') al empezar a correr el reloj.")]
        public bool autoStart = true;
        public KeyCode skipKey = KeyCode.S;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Paneo de la voz (la radio está a la derecha de la mesa).")]
        [Range(-1f, 1f)] public float pan = 0.35f;

        /// <summary>Hay una cinta sonando.</summary>
        public bool Playing { get; private set; }

        AudioSource src, bed;   // bed: soplido y motor del casete entre frase y frase (de momento, solo la cinta de la noche 1)
        Transmission def;
        int line = -1;
        float lineUntil;
        float chars;
        bool scheduled;
        float playTime;
        bool skipHover;
        struct Pending { public Transmission def; public float at; }
        readonly List<Pending> pending = new List<Pending>();

        // Disposición calculada en OnGUI (depende del texto y de si están las cámaras o la radio); Update usa el botón.
        Rect skipBtn;
        CctvController cctv;

        const int TEXT_SIZE = 19;
        const float SKIP_W = 150f, SKIP_H = 32f;

        void Awake()
        {
            Instance = this;
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = false;
            src.spatialBlend = 0f;
            bed = gameObject.AddComponent<AudioSource>();
            bed.playOnAwake = false;
            bed.loop = true;
            bed.spatialBlend = 0f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        static bool NightPlaying()
        {
            INightClock clock = Night.Clock;
            if (clock != null && !clock.Running) return false;
            var p = Night.Power as PowerSystem;
            return p == null || !p.IsOutage;
        }

        RadioController Radio => Night.Radio as RadioController;

        bool CanSkip => Playing || (Radio != null && Radio.CanSkipCall);

        void Update()
        {
            bool playing = NightPlaying();
            if (playing)
            {
                playTime += Time.deltaTime;
                if (!scheduled && autoStart) Schedule();
                for (int i = pending.Count - 1; i >= 0; i--)
                {
                    if (playTime < pending[i].at) continue;
                    Transmission t = pending[i].def;
                    pending.RemoveAt(i);
                    PlayTransmission(t);
                }
            }

            // Si la noche termina (6 AM, muerte o apagón), la cinta se corta.
            if (Playing && !playing) { Stop(); return; }

            if (CanSkip)
            {
                skipHover = skipBtn.width > 0f && skipBtn.Contains(GuiKit.Mouse);
                if (!PauseMenu.Paused && (skipHover && Input.GetMouseButtonDown(0)))
                {
                    if (Playing) Stop();
                    else if (Radio != null) Radio.SkipCall();
                    AmbienceController.PlayClick(0.9f);
                    return;
                }
            }
            else
            {
                skipHover = false;
                skipBtn = Rect.zero;
            }

            if (!Playing) return;
            if (line >= 0) chars += TYPE_SPEED * Time.deltaTime;
            if (Time.time < lineUntil) return;
            NextLine();
        }

        /// <summary>Programa las cintas de esta noche (at = fracción de la noche).</summary>
        void Schedule()
        {
            scheduled = true;
            int night = RadioController.CurrentNightNumber();
            float total = Transmissions.NightDuration(night);
            foreach (string id in Transmissions.EventsForNight(night))
            {
                Transmission t;
                if (!Transmissions.All.TryGetValue(id, out t) || !t.Auto) continue;
                if (!string.IsNullOrEmpty(t.RequiresFlag) && !(Radio != null ? Radio.HasFlag(t.RequiresFlag) : Flow.HasFlag(t.RequiresFlag))) continue;
                pending.Add(new Pending { def = t, at = t.At * total });
            }
        }

        /// <summary>Empieza la cinta de esta noche desde el principio (compatibilidad).</summary>
        public void Play()
        {
            int night = RadioController.CurrentNightNumber();
            foreach (string id in Transmissions.EventsForNight(night))
            {
                Transmission t;
                if (Transmissions.All.TryGetValue(id, out t) && t.Auto) { scheduled = true; pending.Clear(); PlayTransmission(t); return; }
            }
        }

        /// <summary>Reproduce una cinta concreta (corta la que esté sonando).</summary>
        public void PlayTransmission(Transmission t)
        {
            if (t == null || t.Lines == null || t.Lines.Length == 0) return;
            var radio = Radio;
            if (radio != null && radio.IsDisabled) return;
            Stop();
            def = t;
            Playing = true;
            line = -1;
            lineUntil = Time.time;
            chars = 0f;
            bed.clip = t.Id == TapeId ? Night.Clip("voice/cinta_fondo") : null;
            if (bed.clip == null) return;
            bed.volume = Mathf.Clamp01(1.1f * volume * GameSettings.Voices);
            bed.panStereo = pan;
            bed.Play();
        }

        /// <summary>Corta la cinta (SALTAR, fin de la noche...).</summary>
        public void Stop()
        {
            if (src != null) src.Stop();
            if (bed != null) bed.Stop();
            Playing = false;
            line = -1;
            def = null;
        }

        void NextLine()
        {
            int next = line + 1;
            if (def == null || next >= def.Lines.Length) { Stop(); return; }
            line = next;
            chars = 0f;
            src.Stop();
            string text = def.Lines[next];
            AudioClip clip = Night.Clip("voice/" + def.Id + "_" + next);
            if (clip != null)
            {
                src.clip = clip;
                src.volume = Mathf.Clamp01(1.1f * volume * GameSettings.Voices);
                src.panStereo = pan;
                src.Play();
                lineUntil = Time.time + Mathf.Max(clip.length + 0.5f, text.Length / TYPE_SPEED + 0.8f);
            }
            else
            {
                lineUntil = Time.time + text.Length / 15f + 1.5f;
            }
        }

        void OnGUI()
        {
            string caller = null, full = null, shown = null;
            if (Playing && line >= 0 && def != null)
            {
                caller = def.Caller;
                full = def.Lines[line];
                shown = full.Substring(0, Mathf.Clamp(Mathf.FloorToInt(chars), 0, full.Length));
            }
            else if (Radio != null && Radio.CallSubtitle(out caller, out shown))
            {
                full = shown;
            }

            bool skip = CanSkip;
            if (full == null && !skip) return;
            GuiKit.BeginVirtual();

            // Centrada abajo, encima de los fusibles (ancho máx. ~55 % de la pantalla).
            float left = GuiKit.Left + GuiKit.Margin;
            float right = GuiKit.Right - GuiKit.Margin;
            float w = Mathf.Min(780f, (GuiKit.Right - GuiKit.Left) * 0.55f);
            float x = GuiKit.W / 2f - w / 2f;
            float bottom = GuiKit.FusesTop - 10f;

            // Con la radio abierta, por encima del panel de la radio.
            IRadio radio = Night.Radio;
            if (radio != null && radio.Open) bottom = Mathf.Min(bottom, RadioController.PanelTop - 10f);

            // Con las cámaras arriba, a la izquierda del minimapa (esquina inferior derecha) sin taparlo.
            IOffice office = Night.Office;
            if (office != null && office.CamerasUp)
            {
                if (cctv == null) cctv = FindFirstObjectByType<CctvController>();
                if (cctv != null) right = Mathf.Min(right, GuiKit.ScreenToVirtual(cctv.MinimapScreenRect).xMin - 16f);
            }
            if (x + w > right) x = right - w;
            if (x < left) { x = left; w = Mathf.Max(200f, right - left); }

            float y = bottom;
            if (full != null)
            {
                // Alto según la línea completa (no la parte ya escrita) para que la caja no salte mientras se escribe.
                string measure = Playing && def != null && line >= 0 ? def.Lines[line] : full;
                float th = GuiKit.WrappedHeight(measure, w - 40f, TEXT_SIZE);
                float h = 35f + th + 14f;
                y = bottom - h;

                // (02-12-2026) Caja minimalista en blanco y negro y texto centrado, como el resto de textos de pantalla completa.
                GuiKit.DialogBox(new Rect(x, y, w, h));
                GuiKit.Text(caller, x + w / 2f, y + 26, 13, new Color(0.62f, 0.62f, 0.58f, 1f), 1, true, false);
                GuiKit.Wrapped(shown, x + 20, y + 35f + TEXT_SIZE, w - 40, TEXT_SIZE, GuiKit.Ink, 1f, 1);
            }

            if (!skip) { skipBtn = Rect.zero; return; }
            // Botón SALTAR, encima de la caja a la derecha.
            skipBtn = new Rect(x + w - SKIP_W, y - SKIP_H - 6f, SKIP_W, SKIP_H);
            Rect b = skipBtn;
            GuiKit.MinimalButton(b, "SALTAR ▶▶", 15, skipHover);
        }
    }
}
