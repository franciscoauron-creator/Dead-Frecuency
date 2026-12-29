// IA de los animatrónicos (port de src/game/ai/AISystem.ts).
// Cada animatrónico tiene una oportunidad de moverse cada `Interval` s: tira 1d20 y se mueve si saca <= agresividad.
// Agresividad 0 = nunca se mueve; 20 = siempre. Lee puertas/luces/cámaras de Night.Office (puede ser null en tests).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class AISystem : MonoBehaviour, IAI
    {
        /// <summary>Segundos que tarda el Coro en llegar corriendo a la puerta.</summary>
        private const float RunTime = 4.2f;
        /// <summary>Paso del reloj del Coro mientras espera en la puerta.</summary>
        private const float DoorStep = 0.25f;
        private const float CoroLitTime = 1.1f;

        // ------------------------------------------------------------------ Estado por animatrónico
        public sealed class Animatronic
        {
            public AnimatronicDef Def;
            /// <summary>Ruta y puerta del viaje actual (Kilo puede cambiar de puerta en cada viaje).</summary>
            public string[] Path;
            public Side Door;
            public string Room;
            public int PathIndex;
            public int BaseAggression;
            /// <summary>Enfado acumulado esta noche (radio, respuestas).</summary>
            public float Anger;
            public readonly List<Vector2> Calms = new List<Vector2>(); // x = cantidad, y = hasta (tiempo de juego)
            public int CalmUses;
            /// <summary>Tiempo de juego del último CALMAR (o de la última recuperación de un uso).</summary>
            public float LastCalmAt;
            /// <summary>Solo el Coro: 0..3.</summary>
            public int Stage;
            public bool Running;
            public int Bangs;
            /// <summary>Un boss lo tiene "ocupado": no se mueve.</summary>
            public bool Suspended;
            public int AttackTimer = -1;
            public float DoorOpenFor;
            /// <summary>Coro pillado por la luz: momento en que se da la vuelta y se va (-1 = no le ha dado).</summary>
            public float LitUntil = -1f;
            public float DoorClosedFor;
            public float NextBang;
            public int DoorTimer = -1;
            /// <summary>Coro echado con la luz: índice en su ruta al generador (-1 = no está vagando).</summary>
            public int Wander = -1;
            public int SabotageTimer = -1;
            public bool Chanting;
            public int OpportunityTimer = -1;

            public CharId Id { get { return Def.Id; } }
            public bool AtLast { get { return PathIndex == Path.Length - 1; } }
        }

        // ------------------------------------------------------------------ Mini gestor de temporizadores (como TimerManager)
        private sealed class TimerEntry
        {
            public float At;
            public float Interval; // <= 0 -> una sola vez
            public Action Fn;
        }

        private readonly Dictionary<int, TimerEntry> _timers = new Dictionary<int, TimerEntry>();
        private readonly List<int> _dueScratch = new List<int>();
        private int _nextTimerId = 1;
        private float _now;

        private int SetTimeout(Action fn, float delay)
        {
            int id = _nextTimerId++;
            _timers[id] = new TimerEntry { At = _now + Mathf.Max(0f, delay), Interval = 0f, Fn = fn };
            return id;
        }

        private int SetInterval(Action fn, float interval, float first)
        {
            int id = _nextTimerId++;
            _timers[id] = new TimerEntry { At = _now + Mathf.Max(0f, first), Interval = Mathf.Max(0.01f, interval), Fn = fn };
            return id;
        }

        private void ClearTimer(int id)
        {
            if (id > 0) _timers.Remove(id);
        }

        private void TickTimers(float dt)
        {
            _now += dt;
            _dueScratch.Clear();
            foreach (KeyValuePair<int, TimerEntry> kv in _timers) if (kv.Value.At <= _now) _dueScratch.Add(kv.Key);
            _dueScratch.Sort(); // orden de creación, para que sea determinista
            for (int i = 0; i < _dueScratch.Count; i++)
            {
                TimerEntry e;
                int id = _dueScratch[i];
                if (!_timers.TryGetValue(id, out e)) continue; // lo canceló otro callback
                if (e.Interval > 0f) e.At += e.Interval;
                else _timers.Remove(id);
                e.Fn();
            }
        }

        /// <summary>Tiempo de juego de la IA (s desde Begin).</summary>
        public float Now { get { return _now; } }

        // ------------------------------------------------------------------ Estado general
        private readonly List<Animatronic> _list = new List<Animatronic>();
        private readonly List<CharId> _active = new List<CharId>();
        private bool _playing;
        private bool _stopped = true;
        private readonly bool[] _prevLight = new bool[2];
        private bool _firstVisitWaited;

        public IReadOnlyList<CharId> Active { get { return _active; } }
        /// <summary>Estado interno de cada animatrónico activo (para HUD/debug).</summary>
        public IReadOnlyList<Animatronic> All { get { return _list; } }
        public int NightNumber { get; private set; }

        // ------------------------------------------------------------------ Eventos
        public event Action<CharId, string, string> Moved;
        public event Action<CharId> Attack;
        /// <summary>El animatrónico entra en la oficina por esa puerta: Office debe bloquear la puerta (no se puede cerrar).</summary>
        public event Action<Side> DoorJammed;
        /// <summary>Office debe apagar la luz de ese lado (al entrar alguien).</summary>
        public event Action<Side> ForceLightOff;
        /// <summary>El Coro ha roto la persiana: Office debe abrir la puerta de ese lado.</summary>
        public event Action<Side> ShutterBroken;
        /// <summary>El Coro empieza (true) o deja (false) de destrozar el generador.</summary>
        public event Action<CharId, bool> Sabotage;
        /// <summary>
        /// Pistas de sonido para Office/Radio: (quién, tipo, lado). Tipos: "knock", "footsteps_far", "footsteps_near",
        /// "footsteps_leave", "footsteps_run", "bang", "giggle", "chant", "gregorian_start", "gregorian_stop", "clang".
        /// </summary>
        public event Action<CharId, string, Side> Cue;

        private void Awake()
        {
            Night.AI = this;
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(Night.AI, this)) Night.AI = null;
        }

        // ------------------------------------------------------------------ Ciclo de vida
        /// <summary>Prepara y arranca la IA de la noche. aggression: agresividad base (0..20) de cada animatrónico activo.</summary>
        public void Begin(int night, Dictionary<CharId, int> aggression)
        {
            StopAll();
            _timers.Clear();
            _now = 0f;
            _list.Clear();
            _active.Clear();
            NightNumber = night;
            _firstVisitWaited = false;
            if (aggression != null)
            {
                // Orden fijo (Locutor, Mascota, Coro) para que sea reproducible.
                CharId[] order = { CharId.Locutor, CharId.Mascota, CharId.Coro };
                for (int i = 0; i < order.Length; i++)
                {
                    int aggr;
                    if (!aggression.TryGetValue(order[i], out aggr)) continue;
                    AnimatronicDef def = NightData.Def(order[i]);
                    Animatronic a = new Animatronic
                    {
                        Def = def,
                        Path = def.Path,
                        Door = def.Door,
                        Room = def.Path[0],
                        PathIndex = 0,
                        BaseAggression = aggr,
                    };
                    PickRoute(a);
                    a.Room = a.Path[0];
                    _list.Add(a);
                    _active.Add(def.Id);
                }
            }
            IOffice office = Night.Office;
            _prevLight[0] = office != null && office.LightOn(Side.Left);
            _prevLight[1] = office != null && office.LightOn(Side.Right);
            _stopped = false;
            _playing = true;
            // Relojes escalonados para que no se muevan a la vez.
            for (int i = 0; i < _list.Count; i++)
            {
                Animatronic a = _list[i];
                float first = a.Def.Interval * (1f + UnityEngine.Random.value);
                a.OpportunityTimer = SetInterval(() => Opportunity(a), a.Def.Interval, first);
            }
        }

        /// <summary>Fin de noche (o apagón): todo se queda quieto.</summary>
        public void StopAll()
        {
            _stopped = true;
            _playing = false;
            for (int i = 0; i < _list.Count; i++)
            {
                Animatronic a = _list[i];
                ClearTimer(a.AttackTimer); a.AttackTimer = -1;
                ClearTimer(a.DoorTimer); a.DoorTimer = -1;
                ClearTimer(a.SabotageTimer); a.SabotageTimer = -1;
                StopChant(a);
            }
        }

        private void Update()
        {
            if (_stopped) return;
            // Equivale al evento 'light:changed' de la web: detectamos el flanco de subida de cada luz.
            IOffice office = Night.Office;
            if (office != null)
            {
                for (int s = 0; s < 2; s++)
                {
                    Side side = (Side)s;
                    bool on = office.LightOn(side);
                    bool was = _prevLight[s];
                    _prevLight[s] = on;
                    if (on && !was) OnLightTurnedOn(side);
                }
            }
            TickTimers(Time.deltaTime);
        }

        // ------------------------------------------------------------------ IAI
        public string RoomOf(CharId c)
        {
            Animatronic a = Get(c);
            return a != null ? a.Room : null;
        }

        public bool AtDoor(CharId c, Side side)
        {
            Animatronic a = Get(c);
            return a != null && a.Room == NightData.DoorRoom(side);
        }

        /// <summary>
        /// REALIMENTAR (lo llama Radio sintonizado en su frecuencia). Lo devuelve a su sala inicial si está cerca
        /// (índice de ruta >= 2). Al Coro no le afecta. Si no estaba lo bastante cerca, se enfada (+1).
        /// OJO: el pico de consumo NO se aplica aquí; Radio debe llamar antes a Night.Power.RepelSpike(c != Locutor).
        /// </summary>
        public bool Repel(CharId c)
        {
            Animatronic a = Get(c);
            if (a == null || a.Room == NightData.Oficina) return false;
            // Al Coro no le afecta el acople: solo la luz la echa (y no se enfada).
            if (a.Def.Behavior == AiBehavior.Charger) return false;
            if (a.PathIndex < 2)
            {
                AddAnger(c, 1f);
                return false;
            }
            MoveTo(a, 0);
            EmitCue(a, "footsteps_leave");
            return true;
        }

        /// <summary>
        /// CALMAR (la sintonía). Si el Coro va hacia el generador, lo manda a casa. Si no, resta 6 * 0.6^usos
        /// de agresividad durante 30 s. Devuelve true si tuvo efecto (el cooldown lo gestiona Radio).
        /// </summary>
        public bool Calm(CharId c)
        {
            Animatronic a = Get(c);
            if (a == null) return false;
            if (SendHome(c)) return true;
            RecoverCalm(a);
            float amount = 6f * Mathf.Pow(0.6f, a.CalmUses);
            Calm(c, amount, 30f);
            return true;
        }

        /// <summary>Desgaste visible de CALMAR (02-12-2026, propuesta de las noches 6-10): cada uso deja la sintonía al ×0,6
        /// de eficacia con ese animatrónico, y se recupera un uso por cada CalmRecovery s de juego sin ponérsela.</summary>
        public const float CalmRecovery = 40f;

        void RecoverCalm(Animatronic a)
        {
            if (a.CalmUses <= 0) return;
            int back = Mathf.FloorToInt((_now - a.LastCalmAt) / CalmRecovery);
            if (back <= 0) return;
            a.CalmUses = Mathf.Max(0, a.CalmUses - back);
            a.LastCalmAt += back * CalmRecovery;
        }

        /// <summary>Eficacia actual de CALMAR con ese animatrónico (1 = nueva; 0,6 tras un uso; 0,36 tras dos...).</summary>
        public float CalmEfficacy(CharId c)
        {
            Animatronic a = Get(c);
            if (a == null) return 1f;
            RecoverCalm(a);
            return Mathf.Pow(0.6f, a.CalmUses);
        }

        // ------------------------------------------------------------------ Acciones externas (radio, guion, bosses)
        public Animatronic Get(CharId c)
        {
            for (int i = 0; i < _list.Count; i++) if (_list[i].Def.Id == c) return _list[i];
            return null;
        }

        /// <summary>Veces que se le ha puesto la sintonía (para los textos de Radio: >= 3 "se está acostumbrando").</summary>
        public int CalmUses(CharId c)
        {
            Animatronic a = Get(c);
            if (a != null) RecoverCalm(a);
            return a != null ? a.CalmUses : 0;
        }

        public void Calm(CharId c, float amount, float seconds)
        {
            Animatronic a = Get(c);
            if (a == null) return;
            a.Calms.Add(new Vector2(amount, _now + seconds));
            RecoverCalm(a);
            a.CalmUses++;
            a.LastCalmAt = _now;
            if (a.Def.Behavior == AiBehavior.Charger && !a.Running && a.DoorTimer < 0 && a.Wander < 0)
                a.Stage = Mathf.Max(0, a.Stage - 1);
        }

        /// <summary>¿Está el Coro vagando hacia el generador (o destrozándolo)?</summary>
        public bool IsWandering(CharId c)
        {
            Animatronic a = Get(c);
            return a != null && a.Wander >= 0;
        }

        /// <summary>La sintonía lo devuelve a su sitio si estaba vagando. Devuelve true si estaba vagando.</summary>
        public bool SendHome(CharId c)
        {
            Animatronic a = Get(c);
            if (a == null || a.Wander < 0 || a.Room == NightData.Oficina) return false;
            EmitCue(a, "footsteps_leave");
            ResetCharger(a, 0);
            return true;
        }

        public void AddAnger(CharId c, float delta)
        {
            Animatronic a = Get(c);
            if (a != null) a.Anger += delta;
        }

        /// <summary>Agresividad efectiva 0..20 (base + enfado - calmas vigentes).</summary>
        public float Aggression(CharId c)
        {
            Animatronic a = Get(c);
            return a != null ? Aggression(a) : 0f;
        }

        public void ForceRoom(CharId c, string room)
        {
            Animatronic a = Get(c);
            if (a == null || a.Room == NightData.Oficina) return;
            int index = Array.IndexOf(a.Path, room);
            if (index >= 0) MoveTo(a, index);
        }

        public void SetSuspended(CharId c, bool suspended)
        {
            Animatronic a = Get(c);
            if (a != null) a.Suspended = suspended;
        }

        /// <summary>Guion: vuelve a su sala inicial pase lo que pase.</summary>
        public void Retreat(CharId c)
        {
            Animatronic a = Get(c);
            if (a == null || a.Room == NightData.Oficina) return;
            if (a.Def.Behavior == AiBehavior.Charger) ResetCharger(a, 0);
            else MoveTo(a, 0);
        }

        /// <summary>Debug / guion: lo pone en la puerta.</summary>
        public void SendToDoor(CharId c)
        {
            Animatronic a = Get(c);
            if (a == null || a.Room == NightData.Oficina) return;
            if (a.Def.Behavior == AiBehavior.Charger)
            {
                EndWander(a);
                a.Stage = NightData.CoroMaxStage;
                StartRun(a);
            }
            else
            {
                MoveTo(a, a.Path.Length - 1);
                if (a.Def.Lurker) StartLurk(a);
            }
        }

        /// <summary>Animatrónicos en una sala.</summary>
        public List<CharId> Occupants(string room)
        {
            List<CharId> r = new List<CharId>();
            for (int i = 0; i < _list.Count; i++) if (_list[i].Room == room) r.Add(_list[i].Def.Id);
            return r;
        }

        /// <summary>Lo que susurra ahora por la radio (según su sala).</summary>
        public string Whisper(CharId c)
        {
            Animatronic a = Get(c);
            return a != null ? a.Def.WhisperFor(a.Room) : null;
        }

        /// <summary>Fase del Coro en el archivo (0 cortina, 1 asomado, 2 fuera, 3 corre).</summary>
        public int Stage(CharId c)
        {
            Animatronic a = Get(c);
            return a != null ? a.Stage : 0;
        }

        /// <summary>
        /// Fase de la cortina del archivo tal y como la pinta la CAM 2 de la web (CameraView.coroStage):
        /// 0 cerrada · 1 asomada · 2 fuera · 3 cabina vacía (corriendo, en la puerta o camino del generador).
        /// </summary>
        public int CoroVisualStage()
        {
            Animatronic a = Get(CharId.Coro);
            if (a == null) return 0;
            if (a.Running) return 3;
            if (a.Wander >= 0) return a.Room == NightData.Archivo ? 2 : 3;
            if (a.Room != NightData.Archivo) return 3;
            return a.Stage;
        }

        public bool IsSuspended(CharId c)
        {
            Animatronic a = Get(c);
            return a != null && a.Suspended;
        }

        // ------------------------------------------------------------------ Lectura de la oficina (null-safe)
        private static bool DoorClosed(Side s)
        {
            IOffice o = Night.Office;
            return o != null && o.DoorClosed(s);
        }

        private static bool LightOn(Side s)
        {
            IOffice o = Night.Office;
            return o != null && o.LightOn(s);
        }

        private static bool CamsOpen()
        {
            IOffice o = Night.Office;
            return o != null && o.CamerasUp;
        }

        private static string WatchedRoom()
        {
            IOffice o = Night.Office;
            if (o == null || !o.CamerasUp) return null;
            return o.WatchedRoom;
        }

        private static bool PowerOutage()
        {
            PowerSystem p = Night.Power as PowerSystem;
            return p != null && p.IsOutage;
        }

        // ------------------------------------------------------------------ Lógica
        private void PickRoute(Animatronic a)
        {
            if (a.Def.AltPath != null && UnityEngine.Random.value < 0.5f)
            {
                a.Path = a.Def.AltPath;
                a.Door = a.Def.AltDoor;
            }
            else
            {
                a.Path = a.Def.Path;
                a.Door = a.Def.Door;
            }
        }

        private float Aggression(Animatronic a)
        {
            a.Calms.RemoveAll(c => c.y <= _now);
            float calm = 0f;
            for (int i = 0; i < a.Calms.Count; i++) calm += a.Calms[i].x;
            return Mathf.Clamp(a.BaseAggression + a.Anger - calm, 0f, 20f);
        }

        private bool CanAct(Animatronic a)
        {
            return !_stopped && !a.Suspended && _playing && !PowerOutage() && a.Room != NightData.Oficina;
        }

        private bool Roll(Animatronic a)
        {
            int d20 = UnityEngine.Random.Range(1, 21); // 1..20
            return d20 <= Aggression(a);
        }

        private void Opportunity(Animatronic a)
        {
            if (!CanAct(a)) return;
            if (a.Def.Behavior == AiBehavior.Charger) ChargerOpportunity(a);
            else RoamerOpportunity(a);
        }

        private void RoamerOpportunity(Animatronic a)
        {
            // Kilo no puede moverse si lo estás mirando.
            if (a.Def.Behavior == AiBehavior.Shy && WatchedRoom() == a.Room) return;
            if (!Roll(a)) return;

            int last = a.Path.Length - 1;
            if (a.PathIndex == last)
            {
                // Kilo acecha en la puerta: su temporizador decide (ver StartLurk).
                if (a.Def.Lurker) return;
                Side side = a.Door;
                if (DoorClosed(side))
                {
                    if (a.Def.RadioOnly)
                    {
                        // El Locutor no se rinde: llama a la persiana hasta que lo echas por radio.
                        EmitCue(a, "knock");
                        return;
                    }
                    // Puerta cerrada: se rinde y vuelve al principio (o casi).
                    MoveTo(a, UnityEngine.Random.value < 0.5f ? 0 : 1);
                    EmitCue(a, "footsteps_leave");
                }
                else if (a.Def.RadioOnly && NightNumber == 1 && !_firstVisitWaited)
                {
                    // Noche 1: la primera visita del Locutor dura más. Llama y espera a que le den entrada.
                    _firstVisitWaited = true;
                    EmitCue(a, "knock");
                }
                else
                {
                    EnterOffice(a);
                }
                return;
            }

            // Casi siempre avanza; a veces duda y retrocede.
            bool back = a.PathIndex > 0 && UnityEngine.Random.value < 0.15f;
            MoveTo(a, a.PathIndex + (back ? -1 : 1));
            string toRoom = a.Path[a.PathIndex];
            if (toRoom.StartsWith("esquina", StringComparison.Ordinal)) EmitCue(a, "footsteps_far");
            if (toRoom.StartsWith("puerta", StringComparison.Ordinal)) EmitCue(a, "footsteps_near");
            if (a.Def.Lurker && a.PathIndex == last) StartLurk(a);
        }

        // ------------------------------------------------------------------ Kilo: acecho en la puerta
        private void OnLightTurnedOn(Side side)
        {
            if (_stopped || !_playing) return;
            string doorRoom = NightData.DoorRoom(side);
            Animatronic kilo = null;
            // Copia: FleeFromLight cambia salas.
            List<Animatronic> here = new List<Animatronic>();
            for (int i = 0; i < _list.Count; i++) if (_list[i].Room == doorRoom) here.Add(_list[i]);
            // El Coro se espanta con la luz aunque la persiana esté cerrada.
            for (int i = 0; i < here.Count; i++) if (here[i].Def.LightRepel) CaughtByLight(here[i]);
            // Kila ya NO ataca al iluminarla: la luz solo deja verla (se ríe bajito). Hay que cerrarle la puerta.
            for (int i = 0; i < here.Count; i++) if (here[i].Def.Lurker) { kilo = here[i]; break; }
            if (kilo != null) EmitCue(kilo, "giggle");
        }

        private void StartLurk(Animatronic a)
        {
            ClearTimer(a.AttackTimer);
            a.AttackTimer = SetTimeout(() => EndLurk(a), a.Def.LurkMin + UnityEngine.Random.value * (a.Def.LurkMax - a.Def.LurkMin));
            // Una risita al otro lado de la puerta: la única pista sin encender la luz.
            EmitCue(a, "giggle");
        }

        private void EndLurk(Animatronic a)
        {
            a.AttackTimer = -1;
            if (!CanAct(a) || !a.AtLast) return;
            if (DoorClosed(a.Door))
            {
                // Se cansa de esperar y se va... quizá por la otra puerta.
                EmitCue(a, "footsteps_leave");
                MoveTo(a, 0);
            }
            else
            {
                EnterOffice(a);
            }
        }

        /// <summary>Le has encendido la luz: se abalanza.</summary>
        private void Pounce(Animatronic a)
        {
            if (_stopped || !_playing || a.Room == NightData.Oficina) return;
            ClearTimer(a.AttackTimer);
            string from = a.Room;
            a.Room = NightData.Oficina;
            if (DoorJammed != null) DoorJammed(a.Door);
            if (Moved != null) Moved(a.Def.Id, from, NightData.Oficina);
            a.AttackTimer = SetTimeout(() =>
            {
                a.AttackTimer = -1;
                if (_playing && Attack != null) Attack(a.Def.Id);
            }, 0.25f);
        }

        // ------------------------------------------------------------------ Coro: carga desde el archivo
        private void ChargerOpportunity(Animatronic a)
        {
            // Corriendo, esperando en la puerta o vagando hacia el generador: ya no depende de las tiradas.
            if (a.Running || a.DoorTimer >= 0 || a.Wander >= 0) return;
            // Mirarlo por la cámara ya NO lo detiene: sigue avanzando aunque lo vigiles (es más lento a cambio).
            if (!Roll(a)) return;
            a.Stage++;
            if (a.Stage >= NightData.CoroMaxStage) StartRun(a);
        }

        private void StartRun(Animatronic a)
        {
            a.Running = true;
            MoveTo(a, 1);
            EmitCue(a, "footsteps_run");
            ClearTimer(a.AttackTimer);
            a.AttackTimer = SetTimeout(() => ArriveRun(a), RunTime);
        }

        private void ArriveRun(Animatronic a)
        {
            a.AttackTimer = -1;
            if (!a.Running || _stopped || !_playing) return;
            if (a.Def.LightRepel) { ArriveAtDoor(a); return; }
            Side side = a.Door;
            if (DoorClosed(side))
            {
                a.Bangs++;
                EmitCue(a, "bang");
                PowerSystem p = Night.Power as PowerSystem;
                if (p != null) p.Drain(2 + a.Bangs * 2, Fuse.Doors);
                ResetCharger(a, UnityEngine.Random.value < 0.5f ? 0 : 1);
            }
            else
            {
                MoveTo(a, 2);
                EnterOffice(a);
            }
        }

        // ------------------------------------------------------------------ Coro: se echa con la luz
        private void ArriveAtDoor(Animatronic a)
        {
            a.Running = false;
            MoveTo(a, a.Path.Length - 1);
            a.DoorOpenFor = 0f;
            a.LitUntil = -1f;
            a.DoorClosedFor = 0f;
            a.NextBang = 0f;
            ClearTimer(a.DoorTimer);
            // Mientras espera en tu puerta, canta (gregoriano a tres voces).
            StopChant(a);
            a.Chanting = true;
            EmitCue(a, "gregorian_start");
            a.DoorTimer = SetInterval(() => DoorWatchStep(a), DoorStep, DoorStep);
        }

        private void DoorWatchStep(Animatronic a)
        {
            if (!CanAct(a) || !a.AtLast) { StopDoorWatch(a); return; }
            Side side = a.Door;
            // Con luz se va, esté la puerta como esté.
            if (a.LitUntil >= 0f || LightOn(side)) { CaughtByLight(a); return; }
            if (DoorClosed(side))
            {
                // Aporrea la persiana, cada vez más fuerte. Si aguanta cerrada demasiado, la rompe.
                a.DoorClosedFor += DoorStep;
                if (a.DoorClosedFor >= a.NextBang)
                {
                    EmitCue(a, "bang");
                    a.NextBang = a.DoorClosedFor + Mathf.Max(0.7f, 1.6f - a.DoorClosedFor * 0.12f);
                }
                if (a.DoorClosedFor >= a.Def.ClosedLimit)
                {
                    StopDoorWatch(a);
                    if (ShutterBroken != null) ShutterBroken(side);
                    Pounce(a);
                }
            }
            else
            {
                a.DoorOpenFor += DoorStep;
                if (a.DoorOpenFor >= a.Def.OpenWait)
                {
                    StopDoorWatch(a);
                    EnterOffice(a);
                }
            }
        }

        private void StopDoorWatch(Animatronic a)
        {
            ClearTimer(a.DoorTimer);
            a.DoorTimer = -1;
            StopChant(a);
        }

        private void StopChant(Animatronic a)
        {
            if (!a.Chanting) return;
            a.Chanting = false;
            EmitCue(a, "gregorian_stop");
        }

        /// <summary>La luz la espanta: se va corriendo... y, si es saboteadora, baja a por el generador.</summary>
        /// <summary>29-12: la luz le pilla asomándose; se le ve un momento en la puerta antes de salir huyendo. Basta con haberla
        /// encendido: aunque la apagues, se va igual.</summary>
        private void CaughtByLight(Animatronic a)
        {
            if (a.LitUntil < 0f) { a.LitUntil = Time.time + CoroLitTime; return; }
            if (Time.time >= a.LitUntil) FleeFromLight(a);
        }

        private void FleeFromLight(Animatronic a)
        {
            a.LitUntil = -1f;
            if (a.Room == NightData.Oficina || !a.AtLast) return;
            StopDoorWatch(a);
            // Espantada, se aleja cantando.
            EmitCue(a, "chant");
            EmitCue(a, "footsteps_leave");
            if (a.Def.Saboteur) StartWander(a);
            else ResetCharger(a, 0);
        }

        private void ResetCharger(Animatronic a, int stage)
        {
            ClearTimer(a.AttackTimer);
            a.AttackTimer = -1;
            StopDoorWatch(a);
            EndWander(a);
            a.Running = false;
            a.Stage = stage;
            MoveTo(a, 0);
        }

        // ------------------------------------------------------------------ Coro: vaga hasta el generador
        private void StartWander(Animatronic a)
        {
            ClearTimer(a.AttackTimer);
            a.AttackTimer = -1;
            a.Running = false;
            a.Stage = NightData.CoroMaxStage;
            a.Wander = 0;
            a.PathIndex = 0;
            SetRoom(a, a.Def.SabotageRoute[0]);
            ScheduleWanderStep(a);
        }

        private void ScheduleWanderStep(Animatronic a)
        {
            a.AttackTimer = SetTimeout(() => WanderStep(a), a.Def.DwellMin + UnityEngine.Random.value * (a.Def.DwellMax - a.Def.DwellMin));
        }

        private void WanderStep(Animatronic a)
        {
            a.AttackTimer = -1;
            if (a.Wander < 0 || _stopped || !_playing) return;
            // Si un boss lo tiene ocupado, espera.
            if (a.Suspended) { ScheduleWanderStep(a); return; }
            string[] route = a.Def.SabotageRoute;
            a.Wander = Mathf.Min(route.Length - 1, a.Wander + 1);
            SetRoom(a, route[a.Wander]);
            if (route[a.Wander] == NightData.Generador) StartSabotage(a);
            else ScheduleWanderStep(a);
        }

        /// <summary>Destroza el generador: los fusibles se queman más rápido y, si nadie lo calma a tiempo, apagón.</summary>
        private void StartSabotage(Animatronic a)
        {
            float time = a.Def.BreakTime * Mathf.Max(0.6f, 1f - Aggression(a) * 0.015f);
            PowerSystem p = Night.Power as PowerSystem;
            if (p != null) p.SetSabotage(true);
            if (Sabotage != null) Sabotage(a.Def.Id, true);
            EmitCue(a, "clang");
            ClearTimer(a.SabotageTimer);
            a.SabotageTimer = SetInterval(() => EmitCue(a, "clang"), 2.6f, 2.6f);
            a.AttackTimer = SetTimeout(() =>
            {
                a.AttackTimer = -1;
                if (a.Wander < 0 || _stopped || !_playing) return;
                ClearTimer(a.SabotageTimer);
                a.SabotageTimer = -1;
                PowerSystem pw = Night.Power as PowerSystem;
                if (pw != null) pw.BreakGenerator();
            }, time);
        }

        private void EndWander(Animatronic a)
        {
            if (a.Wander < 0) return;
            bool wasSabotaging = a.SabotageTimer >= 0;
            a.Wander = -1;
            ClearTimer(a.SabotageTimer);
            a.SabotageTimer = -1;
            PowerSystem p = Night.Power as PowerSystem;
            if (p != null) p.SetSabotage(false);
            if (wasSabotaging && Sabotage != null) Sabotage(a.Def.Id, false);
        }

        // ------------------------------------------------------------------ Movimiento
        /// <summary>Cambia de sala fuera de su ruta normal (el Coro vagando).</summary>
        private void SetRoom(Animatronic a, string room)
        {
            string from = a.Room;
            a.Room = room;
            if (from != room && Moved != null) Moved(a.Def.Id, from, room);
        }

        private void EnterOffice(Animatronic a)
        {
            string from = a.Room;
            a.Room = NightData.Oficina;
            if (DoorJammed != null) DoorJammed(a.Door);
            if (ForceLightOff != null) ForceLightOff(a.Door);
            if (Moved != null) Moved(a.Def.Id, from, NightData.Oficina);
            // Si estás en las cámaras, te deja mirar un poco más... y te espera al bajar el monitor.
            float delay = a.Def.AttackDelay + (CamsOpen() ? 1.5f + UnityEngine.Random.value * 2f : 0f);
            a.AttackTimer = SetTimeout(() =>
            {
                a.AttackTimer = -1;
                if (_playing && Attack != null) Attack(a.Def.Id);
            }, delay);
        }

        private void MoveTo(Animatronic a, int index)
        {
            string from = a.Room;
            bool wasAtDoor = a.AtLast;
            a.PathIndex = Mathf.Clamp(index, 0, a.Path.Length - 1);
            // Si deja la puerta, se cancela su acecho; al volver al inicio elige puerta de nuevo.
            if (a.Def.Lurker && wasAtDoor && !a.AtLast)
            {
                ClearTimer(a.AttackTimer);
                a.AttackTimer = -1;
            }
            if (a.PathIndex == 0 && a.Def.AltPath != null) PickRoute(a);
            a.Room = a.Path[a.PathIndex];
            if (from != a.Room && Moved != null) Moved(a.Def.Id, from, a.Room);
        }

        private void EmitCue(Animatronic a, string kind)
        {
            if (Cue != null) Cue(a.Def.Id, kind, a.Door);
        }
    }
}
