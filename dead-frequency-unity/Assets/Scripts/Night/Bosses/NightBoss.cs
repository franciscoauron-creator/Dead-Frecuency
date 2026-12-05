// Base de las mecánicas de boss (port de src/game/boss/Boss.ts). Se crea con la noche (NightDirector) y muere con ella.
// Noche 5: OnAirBoss (EN DIRECTO). La noche 10 se está rehaciendo desde cero.
// Las señales de boss no existen en RadioController: el "sintonizado" se calcula aquí con la frecuencia del dial
// (igual que RadioSystem.isTunedTo de la web: radio abierta y a ±LOCK_RANGE kHz) y la UI propia se dibuja encima.
using UnityEngine;

namespace DeadFrequency
{
    public abstract class NightBoss : MonoBehaviour
    {
        /// <summary>El boss de la noche actual (null en noches normales).</summary>
        public static NightBoss Current { get; private set; }

        protected NightDirector Director { get; private set; }
        protected NightConfig Config { get; private set; }

        /// <summary>'onAir' o 'deadFrequency'.</summary>
        public abstract string Kind { get; }

        /// <summary>Crea el boss que toque según la noche (o null).</summary>
        public static NightBoss Create(NightDirector director, NightConfig config)
        {
            if (director == null || config == null || string.IsNullOrEmpty(config.Boss)) return null;
            NightBoss b = null;
            if (config.Boss == NightConfig.BossOnAir) b = director.gameObject.AddComponent<OnAirBoss>();
            if (config.Boss == NightConfig.BossDeadFrequency) b = director.gameObject.AddComponent<DeadFrequencyBoss>();
            if (b == null)
            {
                Debug.LogWarning("[Boss] Boss desconocido: " + config.Boss);
                return null;
            }
            b.Director = director;
            b.Config = config;
            Current = b;
            b.OnCreated();
            return b;
        }

        protected virtual void OnDestroy()
        {
            if (ReferenceEquals(Current, this)) Current = null;
        }

        // ------------------------------------------------------------------ Ciclo de vida (lo llama NightDirector)
        protected virtual void OnCreated() { }
        /// <summary>Fin de la intro: empieza la fase 'playing'.</summary>
        public virtual void OnNightStarted() { }
        /// <summary>Victoria o muerte.</summary>
        public virtual void OnNightEnded() { }
        /// <summary>Apagón total (power:outage).</summary>
        public virtual void OnOutage() { }

        // ------------------------------------------------------------------ Atajos
        /// <summary>Fase 'playing' sin apagón (los bosses solo actúan entonces).</summary>
        protected bool Playing { get { return Director != null && Director.Playing; } }

        protected static OfficeController Office { get { return Night.Office as OfficeController; } }
        protected static RadioController Radio { get { return Night.Radio as RadioController; } }
        protected static AISystem AI { get { return Night.AI as AISystem; } }
        protected static PowerSystem Power { get { return Night.Power as PowerSystem; } }

        private CctvController _cctv;
        protected CctvController Cctv
        {
            get
            {
                if (_cctv == null && Office != null) _cctv = Office.GetComponent<CctvController>();
                if (_cctv == null) _cctv = FindAnyObjectByType<CctvController>();
                return _cctv;
            }
        }

        private HudController _hud;
        protected HudController Hud
        {
            get
            {
                if (_hud == null) _hud = FindAnyObjectByType<HudController>();
                return _hud;
            }
        }

        protected void Toast(string text, float seconds)
        {
            if (Hud != null) Hud.ShowToast(text, seconds);
            else Debug.Log("[Boss] " + text);
        }

        protected static void Sfx(string id, float volume = 1f, float pitch = 1f)
        {
            AmbienceController.PlayOneShot(id, volume, pitch);
        }

        /// <summary>Redondeo de setBossSignal (múltiplos de 10 kHz).</summary>
        public static float SignalFreq(float f) { return Mathf.Round(f / 10f) * 10f; }

        /// <summary>RadioSystem.isTunedTo: radio abierta y el dial a ±LOCK_RANGE de la señal.</summary>
        protected static bool TunedTo(float signalFreq)
        {
            RadioController r = Radio;
            return r != null && r.Open && Mathf.Abs(r.Freq - SignalFreq(signalFreq)) <= RadioController.LOCK_RANGE;
        }

        /// <summary>Distancia (kHz) del dial a la señal; infinito con la radio cerrada.</summary>
        protected static float DialDistance(float signalFreq)
        {
            RadioController r = Radio;
            if (r == null || !r.Open) return float.PositiveInfinity;
            return Mathf.Abs(r.Freq - SignalFreq(signalFreq));
        }

        /// <summary>Monitor subido del todo (como CameraSystem.fullyOpen).</summary>
        protected static bool CamsFullyUp
        {
            get { OfficeController o = Office; return o != null && o.CamerasUp && o.TabletRaise >= 1f; }
        }

        /// <summary>Id de la cámara seleccionada ('1A'...) o null.</summary>
        protected string CurrentCamId { get { return Cctv != null ? Cctv.Current.id : null; } }

        /// <summary>Reserva una frecuencia en el dial para que los animatrónicos no salten encima (RadioController.reservedFrequencies).</summary>
        protected static void Reserve(float f, bool on)
        {
            RadioController r = Radio;
            if (r == null) return;
            r.reservedFrequencies.RemoveAll(x => Mathf.Approximately(x, f));
            if (on) r.reservedFrequencies.Add(f);
        }

        // ------------------------------------------------------------------ Para la UI
        /// <summary>Esquina superior izquierda del HUD del boss en el lienzo virtual (debajo de la ayuda de teclas
        /// de la oficina o del rótulo de la cámara).</summary>
        public float HudTop()
        {
            float top = GuiKit.Top + 96f;
            if (Office != null && Office.CamerasUp && Cctv != null)
                top = Mathf.Max(top, GuiKit.ScreenToVirtual(new Rect(0f, Cctv.HeaderScreenBottom, 0f, 0f)).y + 14f);
            return top;
        }
    }
}
