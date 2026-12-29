// Director de la noche (equivale a NightController + el cableado de NightScene en la web).
// En Start arranca reloj, energía e IA con los datos de NightData; decide victoria (6 AM) y derrota (ataque o apagón).
// Qué noche se juega: -dfnight N (pruebas) > Flow.CurrentNight (si el juego va por el flujo del menú) > nightNumber.
// En las noches de boss (5 y 10) añade su componente (Bosses/OnAirBoss).
using System;
using System.Collections;
using UnityEngine;

namespace DeadFrequency
{
    public class NightDirector : MonoBehaviour
    {
        [Tooltip("Noche que se juega si la escena se abre suelta (sin menú ni -dfnight).")]
        public int nightNumber = 1;

        /// <summary>Fin de noche por muerte (quién te ha matado). Se lanza después del susto.</summary>
        public static event Action<CharId> GameOver;
        /// <summary>Has llegado a las 6 AM.</summary>
        public static event Action NightWon;
        /// <summary>Fases del apagón para Office/HUD: "dark" -> "music" -> "silence" (luego Kilo ataca).</summary>
        public static event Action<string> OutageStage;

        /// <summary>Causa de la última muerte (DeathCause de la web): "animatronic", "powerOutage" o "boss".</summary>
        public static string DeathCause { get; private set; }
        /// <summary>Quién mató ("locutor", "mascota", "coro").</summary>
        public static string DeathBy { get; private set; }

        /// <summary>El director de la escena actual (null fuera de la noche).</summary>
        public static NightDirector Instance { get; private set; }

        /// <summary>Duración de la fase 'intro' (NightScene: introDuration 4). Como en la web, es fija en todas las
        /// noches: el introDuration de NightData solo alargaba el fundido del rótulo, no la fase.</summary>
        public const float DefaultIntro = 4f;

        private NightClock _clock;
        private PowerSystem _power;
        private AISystem _ai;
        private bool _resolved;
        private NightConfig _config;
        private NightBoss _boss;

        public NightConfig Config { get { return _config; } }
        // Mientras acecha (Stalk) la muerte ya está decidida, pero hacia fuera todo sigue igual: nada delata el ataque.
        public bool Resolved { get { return _resolved && !_stalking; } }
        private bool _stalking;
        /// <summary>El boss de la noche (null en noches normales).</summary>
        public NightBoss Boss { get { return _boss; } }

        /// <summary>True cuando ha acabado la intro y la noche está en marcha (fase 'playing' de la web).</summary>
        public bool Started { get; private set; }
        /// <summary>Fase 'playing' y sin apagón: lo que comprueban los bosses antes de actuar.</summary>
        public bool Playing { get { return Started && (!_resolved || _stalking) && _power != null && !_power.IsOutage; } }
        /// <summary>Momento (Time.time) en que empezó la fase 'playing'.</summary>
        public float StartedAt { get; private set; }


        private void Awake()
        {
            Instance = this;
            DeathCause = null;
            DeathBy = null;
        }

        private void ResolveModules()
        {
            // En Start todos los Awake ya han corrido, así que Night.* ya está registrado si los módulos están en la escena.
            // Si no, los creamos aquí (AddComponent ejecuta su Awake y se registran).
            _clock = Night.Clock as NightClock;
            if (_clock == null) _clock = GetComponent<NightClock>();
            if (_clock == null) _clock = gameObject.AddComponent<NightClock>();

            _power = Night.Power as PowerSystem;
            if (_power == null) _power = GetComponent<PowerSystem>();
            if (_power == null) _power = gameObject.AddComponent<PowerSystem>();

            _ai = Night.AI as AISystem;
            if (_ai == null) _ai = GetComponent<AISystem>();
            if (_ai == null) _ai = gameObject.AddComponent<AISystem>();
        }

        /// <summary>Noche a jugar: -dfnight N > Flow.CurrentNight (si Flow.Active) > el campo del inspector.</summary>
        private int ChooseNight()
        {
            int forced = AutoShot.RequestedNight;
            if (forced >= 1) return forced;
            if (Flow.Active) return Flow.CurrentNight;
            return nightNumber;
        }

        private void Start()
        {
            ResolveModules();
            nightNumber = Mathf.Clamp(ChooseNight(), 1, NightData.NightCount);
            _config = NightData.GetNight(nightNumber);
            _resolved = false;
            _stalking = false;

            _ai.Attack += OnAttack;
            _clock.Won += OnWon;
            _power.Outage += OnOutage;
            // Llamadas de la radio que acaban mal (efecto 'kill' de transmissions.ts).
            RadioController.KillRequested += OnKillRequested;

            // Como NightController.start() de la web: fase 'intro' (pantalla "12 AM · Noche N", 4 s)
            // en la que ni el reloj, ni los fusibles, ni la IA corren. Luego empieza la noche.
            _clock.Prepare(_config);
            _boss = NightBoss.Create(this, _config);
            if (PerceptionGlitches.ForNight(nightNumber)) gameObject.AddComponent<PerceptionGlitches>();
            if (Operador.ForNight(nightNumber)) gameObject.AddComponent<Operador>();   // el cámara de 1983 (29-12-2026)
            StartCoroutine(BeginAfter(DefaultIntro));
        }

        private IEnumerator BeginAfter(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
            if (_resolved) yield break;
            _clock.Begin(_config);
            _power.Begin(_config);
            _ai.Begin(_config.NightNumber, _config.Aggression);
            Started = true;
            StartedAt = Time.time;
            if (_boss != null) _boss.OnNightStarted();
        }

        private void OnDestroy()
        {
            if (_ai != null) _ai.Attack -= OnAttack;
            if (_clock != null) _clock.Won -= OnWon;
            if (_power != null) _power.Outage -= OnOutage;
            RadioController.KillRequested -= OnKillRequested;
            if (ReferenceEquals(Instance, this)) Instance = null;
        }

        private void StopEverything()
        {
            _clock.Stop();
            _power.Stop();
            _ai.StopAll();
            if (_boss != null) _boss.OnNightEnded();
        }

        private void OnWon()
        {
            // Evita doble resolución (susto en el mismo frame que dan las 6 AM).
            if (_resolved) return;
            _resolved = true;
            StopEverything();
            if (NightWon != null) NightWon();
        }

        private void OnAttack(CharId c)
        {
            Kill(c, "animatronic");
        }

        private void OnKillRequested(CharId c)
        {
            // killBy solo procede en fase 'playing' (no en la intro).
            if (!Started) return;
            Kill(c, "failedCommunication");
        }

        /// <summary>Muerte con susto del animatrónico (killBy de la web). cause: "animatronic", "powerOutage", "boss".</summary>
        public void Kill(CharId c, string cause)
        {
            if (_resolved) return;
            _resolved = true;
            DeathCause = cause;
            DeathBy = c.ToString().ToLowerInvariant();
            // El ataque de un animatrónico no salta en el acto: acecha un rato y golpea cuando te mueves.
            if (cause == "animatronic" || cause == "failedCommunication") { StartCoroutine(Stalk(c)); return; }
            Strike(c);
        }

        private void Strike(CharId c)
        {
            _stalking = false;
            StopEverything();
            CloseRadio();
            IOffice office = Night.Office;
            if (office != null) office.PlayJumpscare(c, () => RaiseGameOver(c));
            else RaiseGameOver(c);
        }

        /// <summary>La muerte ya está decidida pero la noche sigue como si nada (reloj, IA, controles). Ataca al cabo de
        /// 1–6,5 s, o antes si el jugador abre/cierra las cámaras, gira la vista o toca una luz (a partir de 0,6 s).
        /// El susto entra de golpe, sin aviso.</summary>
        private IEnumerator Stalk(CharId c)
        {
            _stalking = true;
            var office = Night.Office as OfficeController;
            float until = Time.time + UnityEngine.Random.Range(1f, 6.5f), from = Time.time;
            bool cams = office != null && office.CamerasUp;
            float yaw = office != null ? office.Yaw : 0f;
            bool l0 = office != null && office.LightOn(Side.Left), r0 = office != null && office.LightOn(Side.Right);
            while (Time.time < until)
            {
                if (office != null && Time.time - from > 0.6f &&
                    (office.CamerasUp != cams || Mathf.Abs(Mathf.DeltaAngle(office.Yaw, yaw)) > 20f
                     || office.LightOn(Side.Left) != l0 || office.LightOn(Side.Right) != r0)) break;
                yield return null;
            }
            Strike(c);   // en el acto, sin cortar antes el sonido (lo pidió el usuario)
        }

        private IEnumerator GameOverAfter(float seconds, CharId reportAs)
        {
            yield return new WaitForSeconds(seconds);
            RaiseGameOver(reportAs);
        }

        private static void CloseRadio()
        {
            RadioController radio = Night.Radio as RadioController;
            if (radio != null) radio.SetOpen(false);
        }

        private static void RaiseGameOver(CharId c)
        {
            if (GameOver != null) GameOver(c);
        }

        // ------------------------------------------------------------------ Apagón (port de NightScene.startOutage)
        private void OnOutage()
        {
            if (_resolved) return;
            // La IA se para; el reloj sigue: si aguantas a oscuras hasta las 6, ganas.
            _ai.StopAll();
            if (_boss != null) _boss.OnOutage();
            StartCoroutine(OutageSequence());
        }

        private IEnumerator OutageSequence()
        {
            if (OutageStage != null) OutageStage("dark");
            // Oscuridad... la sintonía de Kilo en la puerta derecha... silencio... y luego él.
            yield return new WaitForSeconds(4f + UnityEngine.Random.value * 8f);
            if (_resolved) yield break;
            if (OutageStage != null) OutageStage("music");
            yield return new WaitForSeconds(6f + UnityEngine.Random.value * 12f);
            if (_resolved) yield break;
            if (OutageStage != null) OutageStage("silence");
            yield return new WaitForSeconds(2f + UnityEngine.Random.value * 3f);
            if (_resolved) yield break;
            Kill(CharId.Mascota, "powerOutage");
        }
    }
}
