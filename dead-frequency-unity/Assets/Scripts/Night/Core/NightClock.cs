// Reloj de la noche (port de src/game/night/NightController.ts + hourDuration de types.ts).
// Cada hora dura realSecondsPerHour * multiplicador (noche 1: 45 s, multiplicadores 0.8..1.4).
// 12 AM -> 6 AM; dispara HourChanged(1..6) y, al llegar a las 6, Won.
using System;
using UnityEngine;

namespace DeadFrequency
{
    public class NightClock : MonoBehaviour, INightClock
    {
        private NightConfig _config;
        private int _nightNumber;
        private int _hourIndex;       // horas completadas desde el inicio (0 = 12 AM)
        private float _elapsedInHour; // segundos reales dentro de la hora actual
        private bool _running;

        public int NightNumber { get { return _nightNumber; } }

        /// <summary>Hora actual 0..6 (0 = 12 AM), fraccional.</summary>
        public float Hour
        {
            get
            {
                if (_config == null) return 0f;
                if (_hourIndex >= _config.EndHour - _config.StartHour) return _config.EndHour;
                float dur = _config.HourDuration(_hourIndex);
                return _config.StartHour + _hourIndex + Mathf.Clamp01(_elapsedInHour / dur);
            }
        }

        /// <summary>Hora entera mostrada en el HUD (0 = 12 AM).</summary>
        public int HourInt { get { return _config == null ? 0 : _config.StartHour + _hourIndex; } }

        public bool Running { get { return _running; } }
        public NightConfig Config { get { return _config; } }

        public event Action<int> HourChanged;
        public event Action Won;

        private void Awake()
        {
            Night.Clock = this;
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(Night.Clock, this)) Night.Clock = null;
        }

        /// <summary>Arranca la noche n (datos de NightData).</summary>
        public void Begin(int night)
        {
            Begin(NightData.GetNight(night));
            _nightNumber = night;
        }

        /// <summary>Fija la noche sin arrancar el reloj (fase 'intro': el HUD ya puede mostrar "Noche N", 12 AM).</summary>
        public void Prepare(NightConfig config)
        {
            _config = config;
            _nightNumber = config.NightNumber;
            _hourIndex = 0;
            _elapsedInHour = 0f;
            _running = false;
        }

        public void Begin(NightConfig config)
        {
            _config = config;
            _nightNumber = config.NightNumber;
            _hourIndex = 0;
            _elapsedInHour = 0f;
            _running = true;
        }

        public void Stop()
        {
            _running = false;
        }

        /// <summary>Debug: salta a la siguiente hora.</summary>
        public void SkipHour()
        {
            if (!_running) return;
            _elapsedInHour = 0f;
            AdvanceHour();
        }

        private void Update()
        {
            if (!_running || _config == null) return;
            _elapsedInHour += Time.deltaTime;
            // Bucle por si un frame muy largo cruza más de una hora.
            while (_running && _elapsedInHour >= _config.HourDuration(_hourIndex))
            {
                _elapsedInHour -= _config.HourDuration(_hourIndex);
                AdvanceHour();
            }
        }

        private void AdvanceHour()
        {
            _hourIndex++;
            int hour = _config.StartHour + _hourIndex;
            bool won = hour >= _config.EndHour;
            if (won) _running = false;
            if (HourChanged != null) HourChanged(hour);
            if (won && Won != null) Won();
        }
    }
}
