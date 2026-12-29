// Contrato común de la noche en Unity. Lo usan los tres módulos (Core, Office, Radio/HUD).
// NO cambiar firmas sin actualizar los tres módulos. Todo vive en el namespace DeadFrequency.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public enum Side { Left, Right }
    public enum CharId { Locutor, Mascota, Coro }
    /// <summary>Fusibles (como en el juego web): F1 puertas, F2 luces+cámaras, F3 radio.</summary>
    public enum Fuse { Doors = 0, LightsCams = 1, Radio = 2 }

    /// <summary>Reloj de la noche (Core).</summary>
    public interface INightClock
    {
        int NightNumber { get; }
        /// <summary>Hora actual 0..6 (0 = 12 AM). Fraccional.</summary>
        float Hour { get; }
        bool Running { get; }
        event Action<int> HourChanged;   // 1..6
        event Action Won;                // llega a las 6 AM
    }

    /// <summary>Energía / fusibles (Core). Valores 0..100 de desgaste por fusible; a 100 se funde.</summary>
    public interface IPower
    {
        float Wear(Fuse f);
        bool Blown(Fuse f);
        /// <summary>Consumo continuo: lo llaman Office/Radio cada frame mientras algo está activo.</summary>
        void SetLoad(string key, Fuse f, bool on);
        /// <summary>Pico de REALIMENTAR (regla del juego web): 5-20 %, o 5-7 % si ya pasa de 70; max=true siempre el máximo.</summary>
        void RepelSpike(bool max);
        /// <summary>Rearmar un fusible fundido (en la web se hace en la CAM 6).</summary>
        void Reset(Fuse f);
        event Action<Fuse> FuseBlown;
    }

    /// <summary>IA (Core). Cada animatrónico está en una sala del mapa (ids del juego web: 'estudio', 'pasillo_oeste',
    /// 'esquina_oeste', 'puerta_izq', 'oficina'...). Office decide qué se ve; Radio decide qué se oye.</summary>
    public interface IAI
    {
        IReadOnlyList<CharId> Active { get; }
        string RoomOf(CharId c);
        /// <summary>True si el animatrónico está en la puerta de ese lado (listo para entrar).</summary>
        bool AtDoor(CharId c, Side side);
        /// <summary>Lo llama Radio al pulsar REALIMENTAR sintonizado en la frecuencia del animatrónico. Devuelve si surtió efecto.</summary>
        bool Repel(CharId c);
        /// <summary>Lo llama Radio al pulsar CALMAR.</summary>
        bool Calm(CharId c);
        event Action<CharId, string, string> Moved;  // (quién, desde, hasta)
        event Action<CharId> Attack;                 // entra en la oficina -> susto y fin
    }

    /// <summary>Oficina (Office). Estado que la IA consulta para decidir si un ataque se bloquea.</summary>
    public interface IOffice
    {
        bool DoorClosed(Side s);
        bool LightOn(Side s);
        bool CamerasUp { get; }
        /// <summary>Sala que se está mirando en las cámaras (id del juego web) o null.</summary>
        string WatchedRoom { get; }
        void PlayJumpscare(CharId c, Action done);
    }

    /// <summary>Radio (Radio/HUD).</summary>
    public interface IRadio
    {
        bool Open { get; }
        /// <summary>Frecuencia sintonizada en kHz.</summary>
        float Freq { get; }
    }

    /// <summary>Localizador simple: cada módulo se registra en Awake.</summary>
    public static class Night
    {
        public static INightClock Clock;
        public static IPower Power;
        public static IAI AI;
        public static IOffice Office;
        public static IRadio Radio;
        /// <summary>Rutas de audio en Resources/Audio (sin extensión), p. ej. "voice/tutorial_n1_0".</summary>
        public static AudioClip Clip(string path) => Resources.Load<AudioClip>("Audio/" + path);
    }
}
