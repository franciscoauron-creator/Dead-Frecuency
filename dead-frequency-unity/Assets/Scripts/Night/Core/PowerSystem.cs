// Generador con tres fusibles (port fiel de src/game/night/PowerSystem.ts).
// Internamente el desgaste va de 0 a 1 como en la web; la interfaz IPower lo expone en 0..100.
// F1 puertas, F2 luces (+cámaras, ver nota en SetLoad), F3 radio.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class PowerSystem : MonoBehaviour, IPower
    {
        // ------------------------------------------------------------------ Constantes (idénticas a la web)
        /// <summary>Peso de cada consumidor en el "uso". La oficina consume 1 siempre.</summary>
        public const float WeightDoor = 1f;
        public const float WeightLight = 1f;
        public const float WeightCams = 1f;
        public const float WeightRadio = 0.75f;

        /// <summary>Claves de carga que entiende SetLoad (las mismas que usaba la web).</summary>
        public const string KeyDoorLeft = "door_left";
        public const string KeyDoorRight = "door_right";
        public const string KeyLightLeft = "light_left";
        public const string KeyLightRight = "light_right";
        public const string KeyCams = "cams";
        public const string KeyRadio = "radio";

        private const float Tick = 0.25f;
        /// <summary>Sin usar nada, un fusible dura unos 2 min 50 s (antes 4 min: ahora se gastan ~40 % más rápido).</summary>
        private const float BaseWear = 1f / 170f;
        /// <summary>Cada punto de uso por encima de 1 desgasta TODOS los fusibles.</summary>
        private const float GlobalWear = 1f / 280f;
        /// <summary>La carga de su propio circuito lo desgasta aún más.</summary>
        private const float CircuitWear = 1f / 120f;
        /// <summary>Gasto instantáneo: 1 "punto" equivale a esto de desgaste.</summary>
        private const float DrainToWear = 0.035f;
        /// <summary>Reinicio de un fusible que aún funciona (gastado).</summary>
        public const float FuseResetTime = 5f;
        /// <summary>Reinicio de un fusible FUNDIDO: tarda bastante más.</summary>
        public const float BlownResetTime = 9f;
        /// <summary>Por encima de este desgaste (0..1) el fusible puede fundirse de golpe.</summary>
        public const float RiskWear = 0.8f;
        /// <summary>Probabilidad de fundirse de golpe en cada comprobación por encima de RiskWear.</summary>
        public const float RiskChance = 0.05f;
        /// <summary>Cada cuánto (s) se tira el dado del fundido repentino.</summary>
        public const float RiskInterval = 2f;
        /// <summary>Con los tres fundidos, el generador aguanta esto antes del apagón.</summary>
        public const float BlackoutGrace = 6f;
        /// <summary>A partir de aquí el fusible está "caliente" (aviso ámbar), en 0..1.</summary>
        public const float FuseWarn = 0.75f;

        private sealed class FuseState
        {
            public Fuse Circuit;
            public float Wear;       // 0 nuevo ... 1 fundido
            public bool Blown;
            public float ResetUntil; // tiempo de juego en que acaba el reinicio (0 = no se reinicia)
            public float Jitter = 1f;
            public float NextJitter;
            public float ResetDuration = FuseResetTime;  // duración del reinicio en curso
            public float NextRisk;                       // próxima tirada del fundido repentino
        }

        private struct Load
        {
            public float Weight;
            public bool HasCircuit;
            public Fuse Circuit;
        }

        private readonly FuseState[] _fuses = new FuseState[3];
        private readonly Dictionary<string, Load> _consumers = new Dictionary<string, Load>();
        private float _wearMult = 1f;
        private float _sabotage = 1f;
        private float _blackoutAt = -1f;
        private bool _outage;
        private bool _running;
        private float _now;
        private float _tickAcc;

        // ------------------------------------------------------------------ Eventos
        public event Action<Fuse> FuseBlown;
        /// <summary>El circuito vuelve a tener corriente tras un reinicio.</summary>
        public event Action<Fuse> FuseRestored;
        /// <summary>Empieza el reinicio (5 s sin corriente en ese circuito; 9 s si estaba fundido).</summary>
        public event Action<Fuse> FuseResetStarted;
        /// <summary>Los tres fundidos: el apagón llega en estos segundos.</summary>
        public event Action<float> Failing;
        /// <summary>Apagón total.</summary>
        public event Action Outage;

        private void Awake()
        {
            for (int i = 0; i < 3; i++) _fuses[i] = new FuseState { Circuit = (Fuse)i };
            Night.Power = this;
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(Night.Power, this)) Night.Power = null;
        }

        // ------------------------------------------------------------------ Ciclo de vida
        /// <summary>Arranca para una noche (powerDrainMultiplier de NightData).</summary>
        public void Begin(NightConfig config)
        {
            Begin(config != null ? config.PowerDrainMultiplier : 1f);
        }

        public void Begin(float powerDrainMultiplier)
        {
            _wearMult = powerDrainMultiplier;
            _sabotage = 1f;
            _blackoutAt = -1f;
            _outage = false;
            _now = 0f;
            _tickAcc = 0f;
            _consumers.Clear();
            // Desgaste inicial distinto para que no se fundan a la vez.
            for (int i = 0; i < 3; i++)
            {
                FuseState f = _fuses[i];
                f.Wear = UnityEngine.Random.value * 0.25f;
                f.Blown = false;
                f.ResetUntil = 0f;
                f.Jitter = 1f;
                f.NextJitter = 0f;
            }
            _running = true;
        }

        /// <summary>Congela el generador (fin de noche).</summary>
        public void Stop()
        {
            _running = false;
        }

        private void Update()
        {
            if (!_running) return;
            _now += Time.deltaTime;
            _tickAcc += Time.deltaTime;
            while (_tickAcc >= Tick)
            {
                _tickAcc -= Tick;
                DoTick(Tick);
            }
        }

        // ------------------------------------------------------------------ IPower
        /// <summary>Desgaste 0..100.</summary>
        public float Wear(Fuse f) { return _fuses[(int)f].Wear * 100f; }

        /// <summary>True si el circuito NO tiene corriente: fundido, reiniciándose o apagón total.</summary>
        public bool Blown(Fuse f) { return !CircuitOn(f); }

        /// <summary>
        /// Activa/desactiva un consumidor. Idempotente (se puede llamar cada frame).
        /// Pesos por clave: door_* = 1, light_* = 1, cams = 1, radio = 0.75; otra clave = 1.
        /// Nota (regla de la web): las cámaras van por la línea del generador, así que "cams" suma al uso global
        /// pero NO carga su propio fusible, aunque se pase Fuse.LightsCams.
        /// </summary>
        public void SetLoad(string key, Fuse f, bool on)
        {
            SetLoad(key, f, on, WeightFor(key));
        }

        /// <summary>Igual que SetLoad pero con peso explícito.</summary>
        public void SetLoad(string key, Fuse f, bool on, float weight)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_outage || !on || weight <= 0f)
            {
                _consumers.Remove(key);
                return;
            }
            Load l;
            l.Weight = weight;
            l.HasCircuit = key != KeyCams;
            l.Circuit = f;
            _consumers[key] = l;
        }

        /// <summary>
        /// Pico de REALIMENTAR en el fusible de la radio: normalmente +5..20 %; si ya pasa del 70 %, +5..7 %.
        /// max=true (repeler a alguien que no es el Locutor) siempre sube lo máximo.
        /// </summary>
        public void RepelSpike(bool max)
        {
            RepelSpikePct(max);
        }

        /// <summary>Como RepelSpike pero devuelve el % aplicado (0 si no había corriente).</summary>
        public float RepelSpikePct(bool max)
        {
            if (_outage) return 0f;
            FuseState f = _fuses[(int)Fuse.Radio];
            if (f.Blown || f.ResetUntil > 0f) return 0f;
            float r = max ? 1f : UnityEngine.Random.value;
            float pct = f.Wear >= 0.7f ? 5f + r * 2f : 5f + r * 15f;
            AddWear(f, pct / 100f);
            return pct;
        }

        /// <summary>
        /// Reinicia un fusible (fundido o gastado, como en la CAM 6 de la web). Durante FuseResetTime s su circuito
        /// no tiene corriente; al acabar queda con 0..5 % de desgaste.
        /// </summary>
        public void Reset(Fuse fuse)
        {
            TryReset(fuse);
        }

        public bool TryReset(Fuse fuse)
        {
            FuseState f = _fuses[(int)fuse];
            if (_outage || f.ResetUntil > 0f || !_running) return false;
            f.ResetDuration = f.Blown ? BlownResetTime : FuseResetTime;
            f.ResetUntil = _now + f.ResetDuration;
            _blackoutAt = -1f;
            if (FuseResetStarted != null) FuseResetStarted(fuse);
            return true;
        }

        // ------------------------------------------------------------------ API extra (HUD, IA, guion)
        public bool IsOutage { get { return _outage; } }
        public bool Running { get { return _running; } }

        /// <summary>¿Llega corriente a este circuito?</summary>
        public bool CircuitOn(Fuse fuse)
        {
            if (_outage) return false;
            FuseState f = _fuses[(int)fuse];
            return !f.Blown && f.ResetUntil <= 0f;
        }

        /// <summary>True solo si el fusible está realmente fundido (no cuenta el reinicio).</summary>
        public bool IsFuseBlown(Fuse fuse) { return _fuses[(int)fuse].Blown; }

        public bool IsResetting(Fuse fuse) { return _fuses[(int)fuse].ResetUntil > 0f; }

        /// <summary>0..1 del reinicio en curso.</summary>
        public float ResetProgress(Fuse fuse)
        {
            FuseState f = _fuses[(int)fuse];
            if (f.ResetUntil <= 0f) return 0f;
            return Mathf.Min(1f, 1f - Mathf.Max(0f, f.ResetUntil - _now) / f.ResetDuration);
        }

        /// <summary>Segundos que faltan para acabar el reinicio (0 si no se reinicia).</summary>
        public float ResetRemaining(Fuse fuse)
        {
            FuseState f = _fuses[(int)fuse];
            return f.ResetUntil <= 0f ? 0f : Mathf.Max(0f, f.ResetUntil - _now);
        }

        /// <summary>Segundos para el apagón con los tres fundidos (-1 si no hay peligro).</summary>
        public float BlackoutIn { get { return _blackoutAt < 0f ? -1f : Mathf.Max(0f, _blackoutAt - _now); } }

        /// <summary>1 (la oficina) + consumidores activos.</summary>
        public float Usage
        {
            get
            {
                float u = 1f;
                foreach (KeyValuePair<string, Load> kv in _consumers) u += kv.Value.Weight;
                return u;
            }
        }

        /// <summary>Para el HUD: 1..5 barras.</summary>
        public int UsageBars { get { return Mathf.Clamp(Mathf.RoundToInt(Usage), 1, 5); } }

        /// <summary>El fusible más gastado que sigue funcionando, 0..100 (para que la oficina parpadee).</summary>
        public float WorstWear
        {
            get
            {
                float w = 0f;
                for (int i = 0; i < 3; i++)
                {
                    FuseState f = _fuses[i];
                    if (!f.Blown && f.ResetUntil <= 0f) w = Mathf.Max(w, f.Wear);
                }
                return w * 100f;
            }
        }

        /// <summary>Gasto instantáneo (golpes en la persiana...): desgasta el fusible indicado o uno vivo al azar.</summary>
        public void Drain(float amount, Fuse? circuit)
        {
            if (_outage) return;
            FuseState f = null;
            if (circuit.HasValue) f = _fuses[(int)circuit.Value];
            else
            {
                List<FuseState> alive = new List<FuseState>(3);
                for (int i = 0; i < 3; i++) if (!_fuses[i].Blown && _fuses[i].ResetUntil <= 0f) alive.Add(_fuses[i]);
                if (alive.Count > 0) f = alive[UnityEngine.Random.Range(0, alive.Count)];
            }
            if (f == null || f.Blown || f.ResetUntil > 0f) return;
            AddWear(f, amount * DrainToWear);
        }

        /// <summary>Corriente extra (llamadas de R.): enfría todos los fusibles.</summary>
        public void Add(float amount)
        {
            if (_outage) return;
            for (int i = 0; i < 3; i++) if (!_fuses[i].Blown) _fuses[i].Wear = Mathf.Max(0f, _fuses[i].Wear - amount * 0.02f);
        }

        /// <summary>El Coro está destrozando el generador: los fusibles se gastan 2.5 veces más deprisa.</summary>
        public void SetSabotage(bool on) { _sabotage = on ? 2.5f : 1f; }

        /// <summary>El generador revienta: apagón inmediato.</summary>
        public void BreakGenerator() { DoBlackout(); }

        /// <summary>El fusible salta de golpe (la sobretensión del cuadro de detrás, 29-12-2026). Si se estaba reiniciando, se pierde
        /// lo que llevaba. Se vuelve a subir en la CAM 6 como cualquier fusible fundido.</summary>
        public void Trip(Fuse fuse)
        {
            if (_outage || !_running) return;
            FuseState f = _fuses[(int)fuse];
            f.ResetUntil = 0f;
            Blow(f);
        }

        /// <summary>Debug: fija el desgaste (0..100).</summary>
        public void DebugSetWear(Fuse fuse, float wear100)
        {
            FuseState f = _fuses[(int)fuse];
            f.Wear = Mathf.Clamp01(wear100 / 100f);
            if (f.Wear >= 1f && !f.Blown) Blow(f);
        }

        // ------------------------------------------------------------------ Interno
        private static float WeightFor(string key)
        {
            if (key == KeyRadio) return WeightRadio;
            if (key == KeyCams) return WeightCams;
            if (key == KeyDoorLeft || key == KeyDoorRight) return WeightDoor;
            if (key == KeyLightLeft || key == KeyLightRight) return WeightLight;
            return 1f;
        }

        private void DoTick(float dt)
        {
            if (_outage || !_running) return;
            float usageExtra = Usage - 1f;
            for (int i = 0; i < 3; i++)
            {
                FuseState f = _fuses[i];
                if (f.ResetUntil > 0f)
                {
                    if (_now >= f.ResetUntil) FinishReset(f);
                    continue;
                }
                if (f.Blown) continue;
                if (_now >= f.NextJitter)
                {
                    f.Jitter = 0.55f + UnityEngine.Random.value * 1.05f;
                    f.NextJitter = _now + 6f + UnityEngine.Random.value * 8f;
                }
                float load = 0f;
                foreach (KeyValuePair<string, Load> kv in _consumers)
                    if (kv.Value.HasCircuit && kv.Value.Circuit == f.Circuit) load += kv.Value.Weight;
                float rate = (BaseWear + GlobalWear * usageExtra + CircuitWear * load) * f.Jitter * _wearMult * _sabotage;
                AddWear(f, rate * dt);
                // Por encima del 80 %: cada 2 s, un 5 % de fundirse de golpe.
                if (!f.Blown && f.Wear >= RiskWear)
                {
                    if (f.NextRisk <= 0f) f.NextRisk = _now + RiskInterval;
                    else if (_now >= f.NextRisk)
                    {
                        f.NextRisk = _now + RiskInterval;
                        if (UnityEngine.Random.value < RiskChance) Blow(f);
                    }
                }
                else f.NextRisk = 0f;
            }

            // Los tres fundidos: el generador se ahoga.
            bool allDown = true;
            for (int i = 0; i < 3; i++) if (!(_fuses[i].Blown && _fuses[i].ResetUntil <= 0f)) allDown = false;
            if (!allDown) _blackoutAt = -1f;
            else if (_blackoutAt < 0f)
            {
                _blackoutAt = _now + BlackoutGrace;
                if (Failing != null) Failing(BlackoutGrace);
            }
            else if (_now >= _blackoutAt) DoBlackout();
        }

        private void AddWear(FuseState f, float amount)
        {
            f.Wear = Mathf.Min(1f, f.Wear + amount);
            if (f.Wear >= 1f) Blow(f);
        }

        private void Blow(FuseState f)
        {
            if (f.Blown) return;
            f.Blown = true;
            f.Wear = 1f;
            if (FuseBlown != null) FuseBlown(f.Circuit);
        }

        private void FinishReset(FuseState f)
        {
            f.ResetUntil = 0f;
            f.Blown = false;
            f.Wear = UnityEngine.Random.value * 0.05f;
            f.NextJitter = 0f;
            f.NextRisk = 0f;
            if (FuseRestored != null) FuseRestored(f.Circuit);
        }

        private void DoBlackout()
        {
            if (_outage) return;
            _outage = true;
            _blackoutAt = -1f;
            _consumers.Clear();
            if (Outage != null) Outage();
        }
    }
}
