// BOSS 1 — "EN DIRECTO" (noche 5). Port de src/game/boss/OnAirBoss.ts (+ data/onAirCode.ts).
// Cada ~35 s el Locutor sale en antena: el cartel ON AIR se enciende, secuestra todas las cámaras menos la CAM 1A
// y emite en una frecuencia nueva que SOLO se ve en el estudio. Sintonizada, la emisión dicta (voz sintética tipo
// Loquendo) un código de audiencia aleatorio de 4 cifras. Hay que teclearlo en el panel numérico de la CAM 1A antes de
// que acabe el segmento. Tres fallos de audiencia = el Locutor viene a buscarte. Kilo y el Coro siguen activos.
// La parte visual (cartel, frecuencia en la CAM 1A, teclado, HUD) está en OnAirBossUI.cs.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    /// <summary>Datos de data/onAirCode.ts: voces del dictado (Resources/Audio/voice/code_*).</summary>
    public static class OnAirCode
    {
        public static readonly string[] DigitWords = { "cero", "uno", "dos", "tres", "cuatro", "cinco", "seis", "siete", "ocho", "nueve" };
        public const string IntroId = "code_intro";   // «Código de audiencia.»
        public const string RepeatId = "code_repeat"; // «Repito.»
        public static string DigitId(int d) { return "code_" + d; }
        /// <summary>Cifras del código de cada directo.</summary>
        public const int CodeLength = 4;
    }

    public class OnAirBoss : NightBoss
    {
        public const float SegmentTime = 40f;
        public const int MaxStrikes = 3;
        /// <summary>Segundos que se pierden al teclear un código erróneo.</summary>
        public const float WrongPenalty = 5f;
        const float DigitGap = 0.45f;
        const float RepeatGap = 2.2f;
        const float FirstDelay = 24f;
        /// <summary>Cámara que queda libre durante el directo.</summary>
        public const string LiveCam = "1A";

        public static readonly string[] Keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };

        public override string Kind { get { return NightConfig.BossOnAir; } }

        // ------------------------------------------------------------------ Estado
        public int Strikes { get; private set; }
        public bool Live { get { return _live; } }
        public float Freq { get; private set; }
        public float EndsAt { get; private set; }
        public string Entered { get; private set; }
        public float TimeLeft { get { return _live ? Mathf.Max(0f, EndsAt - Time.time) : 0f; } }
        /// <summary>Solo pruebas: el código del directo en curso.</summary>
        public string DebugCode { get { return _code; } }
        /// <summary>Pasos del dictado reproducidos desde la última sintonía (0 = aún no ha empezado; 10 = una vuelta entera).</summary>
        public int DictationIndex { get { return _dictIndex; } }
        public int Segments { get; private set; }
        public int Successes { get; private set; }

        /// <summary>Destello de la pantallita del código (true = CORRECTO) hasta FlashUntil.</summary>
        public bool FlashOk { get; private set; }
        public float FlashUntil { get; private set; }

        /// <summary>Tuned: la radio está en la frecuencia del directo.</summary>
        public bool Tuned { get { RadioController r = Radio; return _live && r != null && r.IsTunedToBoss(SignalKey); } }

        /// <summary>Clave de la señal en RadioController.SetBossSignal.</summary>
        public const string SignalKey = "onair";

        bool _live;
        string _code = "";
        float _nextBeginAt = -1f;

        // Dictado.
        int _dictIndex;
        float _dictNextAt;
        AudioSource _voice;
        AudioClip _voiceClip;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        OnAirBossUI _ui;

        protected override void OnCreated()
        {
            // Precarga (loadVoice en la web).
            Clip(OnAirCode.IntroId);
            Clip(OnAirCode.RepeatId);
            for (int i = 0; i < 10; i++) Clip(OnAirCode.DigitId(i));
            _ui = gameObject.AddComponent<OnAirBossUI>();
            _ui.boss = this;
            Entered = "";
        }

        protected override void OnDestroy()
        {
            CctvController.DigitKeysCaptured = false;
            base.OnDestroy();
        }

        AudioClip Clip(string id)
        {
            AudioClip c;
            if (_clips.TryGetValue(id, out c)) return c;
            c = Night.Clip("voice/" + id);
            if (c == null) Debug.LogWarning("[OnAir] Falta Resources/Audio/voice/" + id);
            _clips[id] = c;
            return c;
        }

        // ------------------------------------------------------------------ Ciclo de vida
        public override void OnNightStarted() { Schedule(FirstDelay); }
        public override void OnNightEnded() { EndSegment(false, true); _nextBeginAt = -1f; }
        public override void OnOutage() { EndSegment(false, true); _nextBeginAt = -1f; }

        void Schedule(float delay) { _nextBeginAt = Time.time + delay; }

        /// <summary>Solo pruebas: empieza un directo ya.</summary>
        public void DebugBegin() { if (!_live) Begin(); }
        /// <summary>Solo pruebas: el segmento se acaba en este frame (cuenta como fallo).</summary>
        public void DebugExpire() { if (_live) EndsAt = Time.time; }

        void Begin()
        {
            _nextBeginAt = -1f;
            if (!Playing) return;
            // Frecuencia libre: a más de 60 kHz de todas las señales del dial.
            float freq = 1000f;
            RadioController radio = Radio;
            for (int i = 0; i < 100; i++)
            {
                freq = 600f + Random.Range(0, 105) * 10f;
                bool ok = true;
                if (radio != null)
                    foreach (KeyValuePair<CharId, float> s in radio.Stations)
                        if (Mathf.Abs(s.Value - freq) <= 60f) { ok = false; break; }
                if (ok) break;
            }
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < OnAirCode.CodeLength; i++) sb.Append(Random.Range(0, 10));
            _code = sb.ToString();
            Freq = freq;
            EndsAt = Time.time + SegmentTime;
            Entered = "";
            _live = true;
            Segments++;
            ResetDictation();
            // setBossSignal('onair', freq, 'EN DIRECTO', 120): la radio la pinta, la sintoniza y la reserva.
            if (Radio != null) Radio.SetBossSignal(SignalKey, Freq, "EN DIRECTO", 120f);

            AISystem ai = AI;
            if (ai != null)
            {
                ai.ForceRoom(CharId.Locutor, NightData.Estudio);
                ai.SetSuspended(CharId.Locutor, true);
            }
            Sfx("glitch", 0.8f);
            Sfx("incoming", 0.9f);
            Toast("● ¡EN DIRECTO! La frecuencia está en la CAM 1A.", 5f);
        }

        void Update()
        {
            if (!_live)
            {
                CctvController.DigitKeysCaptured = false;
                if (_nextBeginAt > 0f && Time.time >= _nextBeginAt) Begin();
                return;
            }
            if (!Playing) { EndSegment(false, true); return; }

            // Cámaras secuestradas salvo la CAM 1A (CameraSystem.hijackedExcept): sin imagen y, por tanto,
            // WatchedRoom = null (Kilo no se congela y el Coro se impacienta).
            CctvController cctv = Cctv;
            bool onLiveCam = cctv != null && cctv.Current.id == LiveCam;
            if (cctv != null && !onLiveCam && Office != null && Office.CamerasUp) cctv.Interfere(0.45f);

            UpdateDictation();

            // Teclado físico mientras se mira la CAM 1A (las cifras dejan de cambiar de cámara: [TAB] sigue funcionando).
            bool typing = onLiveCam && Office != null && Office.CamerasUp && !Office.Locked;
            CctvController.DigitKeysCaptured = typing;
            if (typing)
            {
                for (int d = 0; d <= 9; d++)
                    if (AutoShot.KeyDown(KeyCode.Alpha0 + d) || AutoShot.KeyDown(KeyCode.Keypad0 + d)) Press(d.ToString());
                if (AutoShot.KeyDown(KeyCode.Backspace) || AutoShot.KeyDown(KeyCode.Delete)) Press("C");
                if (AutoShot.KeyDown(KeyCode.Return) || AutoShot.KeyDown(KeyCode.KeypadEnter)) Press("OK");
            }

            if (_live && Time.time >= EndsAt) EndSegment(false, false);
        }

        // ------------------------------------------------------------------ Dictado por radio
        /// <summary>Secuencia: «Código de audiencia.» d d d d … «Repito.» d d d d …</summary>
        void Step(int index, out string id, out float gap)
        {
            int n = OnAirCode.CodeLength;
            int len = 2 + 2 * n;
            int i = ((index % len) + len) % len;
            if (i == 0) { id = OnAirCode.IntroId; gap = 0.6f; return; }
            if (i == n + 1) { id = OnAirCode.RepeatId; gap = 0.5f; return; }
            int k = i <= n ? i - 1 : i - n - 2;
            id = OnAirCode.DigitId(_code[k] - '0');
            gap = k == n - 1 ? RepeatGap : DigitGap;
        }

        void ResetDictation()
        {
            // La voz sale por AmbienceController.PlayVoice (fuente compartida): solo se para si sigue con nuestra frase.
            if (_voice != null && _voice.isPlaying && _voice.clip == _voiceClip) _voice.Stop();
            _voice = null;
            _voiceClip = null;
            _dictIndex = 0;
            _dictNextAt = 0f;
        }

        void UpdateDictation()
        {
            if (!Tuned)
            {
                // Al perder la sintonía el dictado vuelve a empezar desde «Código de audiencia».
                if (_dictIndex > 0 || _voice != null) ResetDictation();
                return;
            }
            if (Time.time < _dictNextAt) return;
            string id;
            float gap;
            Step(_dictIndex, out id, out gap);
            // Tras «Repito» y la segunda lectura, vuelve a «Código de audiencia».
            // Contador siempre creciente (Step hace el módulo): > 0 = el dictado ya ha empezado.
            _dictIndex++;
            AudioClip c = Clip(id);
            if (c == null)
            {
                _dictNextAt = Time.time + 0.6f + gap;
                return;
            }
            _voiceClip = c;
            _voice = AmbienceController.PlayVoice(c);
            _dictNextAt = Time.time + c.length + gap;
        }

        // ------------------------------------------------------------------ Panel numérico
        /// <summary>Pulsa una tecla del panel ('0'..'9', 'C' borra, 'OK' envía).</summary>
        public void Press(string key)
        {
            AmbienceController.PlayClick(key == "OK" ? 0.8f : 1.3f);
            if (!_live)
            {
                FlashOk = false;
                FlashUntil = Time.time + 0.6f;
                return;
            }
            if (key == "C")
            {
                if (Entered.Length > 0) Entered = Entered.Substring(0, Entered.Length - 1);
                return;
            }
            if (key == "OK")
            {
                if (Entered.Length < OnAirCode.CodeLength) return;
                if (Entered == _code)
                {
                    FlashOk = true;
                    FlashUntil = Time.time + 1.2f;
                    EndSegment(true, false);
                }
                else
                {
                    FlashOk = false;
                    FlashUntil = Time.time + 1f;
                    Entered = "";
                    EndsAt -= WrongPenalty;
                    Sfx("clang"); // AmbienceController.PlayOneShot("clang") = playClang
                    Toast("Código incorrecto. La audiencia se impacienta (−" + WrongPenalty.ToString("0") + " s).", 3f);
                }
                return;
            }
            if (Entered.Length < OnAirCode.CodeLength) Entered += key;
        }

        // ------------------------------------------------------------------ Fin de segmento
        void EndSegment(bool success, bool silent)
        {
            if (!_live) return;
            _live = false;
            ResetDictation();
            if (Radio != null) Radio.SetBossSignal(SignalKey, null);
            CctvController.DigitKeysCaptured = false;
            AISystem ai = AI;
            if (ai != null) ai.SetSuspended(CharId.Locutor, false);
            if (silent) return;

            if (success)
            {
                Successes++;
                AmbienceController.PlayVoice(Night.Clip("voice/n5_acierto"));
                Toast("«¡Correcto! Qué oído. Le viene de familia.»", 5f);
            }
            else
            {
                Strikes++;
                Sfx("sting", 0.9f);
                if (Strikes >= MaxStrikes)
                {
                    if (Director != null) Director.Kill(CharId.Locutor, "boss");
                    return;
                }
                AmbienceController.PlayVoice(Night.Clip("voice/n5_fallo"));
                Toast("«Oh. ¿Lo oyen? Es el ruido de una butaca al quedarse vacía. No lo soporto.» Fallo " + Strikes + "/" + MaxStrikes, 6f);
            }
            Schedule(30f + Random.value * 12f);
        }
    }
}
