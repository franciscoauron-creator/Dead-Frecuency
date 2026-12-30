// Datos estáticos de la noche (port de src/game/data/map.ts, animatronics.ts y nights.ts).
// Todo el balanceo vive aquí, igual que en el juego web.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    /// <summary>Comportamiento base de cada animatrónico.</summary>
    public enum AiBehavior { Roamer, Shy, Charger }

    /// <summary>Cámara del monitor: código ('1A'...), sala, nombre visible y posición en el minimapa (360x300).</summary>
    public sealed class CameraDef
    {
        public readonly string Id;
        public readonly string Room;
        public readonly string Name;
        public readonly Vector2 MapPos;

        public CameraDef(string id, string room, string name, float x, float y)
        {
            Id = id; Room = room; Name = name; MapPos = new Vector2(x, y);
        }
    }

    /// <summary>Definición de un animatrónico (port de AnimatronicDef).</summary>
    public sealed class AnimatronicDef
    {
        public CharId Id;
        /// <summary>Id del juego web ('locutor', 'mascota', 'coro'): sirve para audios ("w_locutor_estudio"...).</summary>
        public string Key;
        public string Name;
        public AiBehavior Behavior;
        /// <summary>Ruta desde su sala inicial hasta la puerta (la última sala es la puerta).</summary>
        public string[] Path;
        public Side Door;
        /// <summary>Segundos entre oportunidades de movimiento.</summary>
        public float Interval;
        /// <summary>Segundos que tarda en atacar una vez dentro de la oficina.</summary>
        public float AttackDelay;
        /// <summary>La puerta cerrada no lo espanta: solo se va con REALIMENTAR por radio.</summary>
        public bool RadioOnly;

        /// <summary>Ruta alternativa (por la otra puerta), null si no tiene. En cada viaje elige una al azar.</summary>
        public string[] AltPath;
        public Side AltDoor;

        /// <summary>Acecha en la puerta LurkMin..LurkMax s antes de entrar. Con la luz encendida, ataca al instante.</summary>
        public bool Lurker;
        public float LurkMin, LurkMax;

        /// <summary>Se echa con la luz. Puerta abierta sin luz: entra a los OpenWait s; cerrada: la rompe a los ClosedLimit s.</summary>
        public bool LightRepel;
        public float OpenWait, ClosedLimit;

        /// <summary>Tras echarlo con la luz huye a una sala con cámara al azar, se esconde HideMin..HideMax s y luego destroza los
        /// cables: apagón a los BreakTime s si nadie lo echa con una sobretensión (CamPanel).</summary>
        public bool Saboteur;
        public float HideMin, HideMax, BreakTime;

        /// <summary>Susurros por la radio según la sala (pista de posición).</summary>
        public Dictionary<string, string> Whispers;
        public string DefaultWhisper;

        public string WhisperFor(string room)
        {
            string w;
            if (room != null && Whispers != null && Whispers.TryGetValue(room, out w)) return w;
            return DefaultWhisper;
        }
    }

    /// <summary>Configuración de una noche (port de NightConfig).</summary>
    public sealed class NightConfig
    {
        public const string BossOnAir = "onAir";
        public const string BossDeadFrequency = "deadFrequency";

        public int NightNumber;
        public string Title;
        /// <summary>type: 'boss' en la web (noches 5 y 10).</summary>
        public bool IsBoss;
        /// <summary>BossOnAir ('onAir') o null.</summary>
        public string Boss;
        /// <summary>
        /// introDuration de la web. OJO: en la web solo alarga el fundido del rótulo; la fase 'intro' dura siempre 4 s
        /// (NightController.introDuration). -1 = sin definir (4 s).
        /// </summary>
        public float IntroDuration = -1f;
        /// <summary>Narrativa previa a la noche ('intro' en la 1, 'after{n-1}' en el resto).</summary>
        public string PreNightNarrativeId;
        public float RealSecondsPerHour = 60f;
        public float[] HourDurationMultipliers = NightData.LateHoursLonger;
        public int StartHour = 0;
        public int EndHour = 6;
        public float PowerDrainMultiplier = 1f;
        public Dictionary<CharId, int> Aggression = new Dictionary<CharId, int>();
        public string[] CommunicationEvents = new string[0];
        public string[] Tips = new string[0];

        /// <summary>Duración real (s) de la hora con índice hourIndex (0 = la de las 12 AM). Igual que hourDuration() en types.ts.</summary>
        public float HourDuration(int hourIndex)
        {
            float mult = 1f;
            if (HourDurationMultipliers != null && hourIndex >= 0 && hourIndex < HourDurationMultipliers.Length)
                mult = HourDurationMultipliers[hourIndex];
            return Mathf.Max(1f, RealSecondsPerHour * Mathf.Max(0.1f, mult));
        }

        public float TotalDuration()
        {
            float t = 0f;
            for (int i = 0; i < EndHour - StartHour; i++) t += HourDuration(i);
            return t;
        }
    }

    public static class NightData
    {
        // ------------------------------------------------------------------ Salas (ids del juego web)
        public const string Estudio = "estudio";
        public const string Control = "control";
        public const string Vestibulo = "vestibulo";
        public const string Archivo = "archivo";
        public const string Antena = "antena";
        public const string PasilloOeste = "pasillo_oeste";
        public const string EsquinaOeste = "esquina_oeste";
        public const string PasilloEste = "pasillo_este";
        public const string EsquinaEste = "esquina_este";
        public const string Generador = "generador";
        public const string PuertaIzq = "puerta_izq";
        public const string PuertaDer = "puerta_der";
        public const string Oficina = "oficina";

        public static readonly string[] Rooms =
        {
            Estudio, Control, Vestibulo, Archivo, Antena, PasilloOeste, EsquinaOeste,
            PasilloEste, EsquinaEste, Generador, PuertaIzq, PuertaDer, Oficina,
        };

        public static readonly Dictionary<string, string> RoomNames = new Dictionary<string, string>
        {
            { Estudio, "Estudio A" },
            { Control, "Sala de control" },
            { Vestibulo, "Vestíbulo" },
            { Archivo, "Archivo de cintas" },
            { Antena, "Sala de la antena" },
            { PasilloOeste, "Pasillo oeste" },
            { EsquinaOeste, "Esquina oeste" },
            { PasilloEste, "Pasillo este" },
            { EsquinaEste, "Esquina este" },
            { Generador, "Sala del generador" },
            { PuertaIzq, "Puerta izquierda" },
            { PuertaDer, "Puerta derecha" },
            { Oficina, "Oficina" },
        };

        /// <summary>Cámaras del monitor (v0.4: posiciones del plano de la estación conectada).</summary>
        public static readonly CameraDef[] Cameras =
        {
            new CameraDef("1A", Estudio, "Estudio A", 172, 58),
            new CameraDef("1B", Control, "Sala de control", 82, 124),
            new CameraDef("1C", Vestibulo, "Vestíbulo", 300, 112),
            new CameraDef("2", Archivo, "Archivo de cintas", 172, 134),
            new CameraDef("3A", PasilloOeste, "Pasillo oeste", 110, 192),
            new CameraDef("3B", EsquinaOeste, "Esquina oeste", 118, 244),
            new CameraDef("4A", PasilloEste, "Pasillo este", 252, 186),
            new CameraDef("4B", EsquinaEste, "Esquina este", 228, 244),
            new CameraDef("5", Antena, "Sala de la antena", 300, 32),
            new CameraDef("6", Generador, "Sala del generador", 172, 194),
        };

        public static readonly Vector2 OfficeMapPos = new Vector2(172, 272);

        /// <summary>Pasillos del minimapa (MAP_LINKS). Las puertas no se dibujan: cuelgan de la oficina.</summary>
        public static readonly string[,] MapLinks =
        {
            { Estudio, Control },
            { Estudio, Vestibulo },
            { Estudio, Archivo },
            { Vestibulo, Antena },
            { Control, PasilloOeste },
            { Archivo, PasilloOeste },
            { Archivo, Generador },
            { Vestibulo, PasilloEste },
            { PasilloOeste, EsquinaOeste },
            { PasilloEste, EsquinaEste },
            { EsquinaOeste, Oficina },
            { EsquinaEste, Oficina },
        };

        /// <summary>Vecinos de la oficina (incluye las dos puertas, que solo se ven con la luz).</summary>
        public static readonly string[] OfficeNeighbours = { EsquinaOeste, EsquinaEste, PuertaIzq, PuertaDer };

        private static Dictionary<string, List<string>> _graph;

        /// <summary>Grafo de salas no dirigido: MapLinks + puertas (esquina -> puerta -> oficina).</summary>
        public static IReadOnlyList<string> Neighbours(string room)
        {
            if (_graph == null)
            {
                _graph = new Dictionary<string, List<string>>();
                for (int i = 0; i < MapLinks.GetLength(0); i++) Link(MapLinks[i, 0], MapLinks[i, 1]);
                Link(EsquinaOeste, PuertaIzq);
                Link(PuertaIzq, Oficina);
                Link(EsquinaEste, PuertaDer);
                Link(PuertaDer, Oficina);
            }
            List<string> list;
            if (room != null && _graph.TryGetValue(room, out list)) return list;
            return new List<string>();
        }

        private static void Link(string a, string b)
        {
            List<string> la, lb;
            if (!_graph.TryGetValue(a, out la)) { la = new List<string>(); _graph[a] = la; }
            if (!_graph.TryGetValue(b, out lb)) { lb = new List<string>(); _graph[b] = lb; }
            if (!la.Contains(b)) la.Add(b);
            if (!lb.Contains(a)) lb.Add(a);
        }

        public static CameraDef CameraForRoom(string room)
        {
            for (int i = 0; i < Cameras.Length; i++) if (Cameras[i].Room == room) return Cameras[i];
            return null;
        }

        public static CameraDef CameraById(string id)
        {
            for (int i = 0; i < Cameras.Length; i++) if (Cameras[i].Id == id) return Cameras[i];
            return null;
        }

        public static Vector2 RoomMapPos(string room)
        {
            if (room == Oficina || room == PuertaIzq || room == PuertaDer) return OfficeMapPos;
            CameraDef c = CameraForRoom(room);
            return c != null ? c.MapPos : OfficeMapPos;
        }

        public static string DoorRoom(Side s) { return s == Side.Left ? PuertaIzq : PuertaDer; }

        public static string RoomName(string room)
        {
            string n;
            return room != null && RoomNames.TryGetValue(room, out n) ? n : room;
        }

        // ------------------------------------------------------------------ Animatrónicos

        /// <summary>Fases del Coro en el archivo: 0 cortina cerrada · 1 asomado · 2 fuera · 3 corre.</summary>
        public const int CoroMaxStage = 3;

        public static readonly AnimatronicDef Locutor = new AnimatronicDef
        {
            Id = CharId.Locutor,
            Key = "locutor",
            Name = "EL LOCUTOR",
            Behavior = AiBehavior.Roamer,
            Path = new[] { Estudio, Control, PasilloOeste, EsquinaOeste, PuertaIzq },
            Door = Side.Left,
            Interval = 5f,
            AttackDelay = 1.4f,
            RadioOnly = true,
            Whispers = new Dictionary<string, string>
            {
                { Estudio, "«…la fila uno, vacía. La dos, también…»" },
                { Control, "«…quién me ha tocado los mandos…»" },
                { PasilloOeste, "«…oigo pasos. Qué alegría. Se ha levantado alguien…»" },
                { EsquinaOeste, "«…prevenidos en oficina. Tres, dos…»" },
                { PuertaIzq, "«¿Da usted su permiso?»" },
            },
            DefaultWhisper = "«...buenas noches, oyentes...»",
        };

        public static readonly AnimatronicDef Mascota = new AnimatronicDef
        {
            Id = CharId.Mascota,
            Key = "mascota",
            Name = "KILA",
            Behavior = AiBehavior.Shy,
            Path = new[] { Estudio, Vestibulo, PasilloEste, EsquinaEste, PuertaDer },
            Door = Side.Right,
            AltPath = new[] { Estudio, Control, PasilloOeste, EsquinaOeste, PuertaIzq },
            AltDoor = Side.Left,
            Interval = 3f,
            AttackDelay = 0.6f,
            Lurker = true,
            LurkMin = 10f,
            LurkMax = 14f,
            Whispers = new Dictionary<string, string>
            {
                { Estudio, "«…cuenta tú, que yo me escondo…»" },
                { Vestibulo, "«…la puerta de la calle no abre. Ya he probado…»" },
                { PasilloEste, "«…un, dos, tres…»" },
                { EsquinaEste, "«…no vale mirar tanto…»" },
                { PuertaDer, "«…te toca. Abre los ojos…»" },
                { Control, "«…aquí me dijo que esperara un momento…»" },
                { PasilloOeste, "«…un, dos, tres…»" },
                { EsquinaOeste, "«…no vale mirar tanto…»" },
                { PuertaIzq, "«…te toca. Abre los ojos…»" },
            },
            DefaultWhisper = "«...tilín, tilín... je, je...»",
        };

        public static readonly AnimatronicDef Coro = new AnimatronicDef
        {
            Id = CharId.Coro,
            Key = "coro",
            Name = "EL CORO",
            Behavior = AiBehavior.Charger,
            Path = new[] { Archivo, PasilloOeste, PuertaIzq },
            Door = Side.Left,
            Interval = 8.5f,   // más lento (antes 5,5 s) porque mirarlo ya no lo congela
            AttackDelay = 0.3f,
            LightRepel = true,
            OpenWait = 4f,
            ClosedLimit = 7f,
            Saboteur = true,
            HideMin = 12f,     // tiempo para buscarlo por las cámaras y darse la vuelta (29-12-2026)
            HideMax = 16f,
            BreakTime = 40f,
            Whispers = new Dictionary<string, string>
            {
                { Archivo, "«…¿quién ha apagado la luz? …Tú. …No, tú…»" },
                { PasilloOeste, "«¡¡EN EL AIRE!!»" },
                { PuertaIzq, "«…ábrenos. Solo queremos decirte una cosa…»" },
                { Generador, "«…esto suena mal. Déjame a mí…»" },
            },
            DefaultWhisper = "«...mmmmmm...»",
        };

        public static AnimatronicDef Def(CharId c)
        {
            switch (c)
            {
                case CharId.Locutor: return Locutor;
                case CharId.Mascota: return Mascota;
                default: return Coro;
            }
        }

        // ------------------------------------------------------------------ Noches

        /// <summary>Las horas tardías duran más (multiplicador por hora, 12 AM..5 AM).</summary>
        public static readonly float[] LateHoursLonger = { 0.8f, 0.9f, 1.0f, 1.1f, 1.25f, 1.4f };

        private static Dictionary<CharId, int> Aggr(int locutor, int mascota, int coro)
        {
            var d = new Dictionary<CharId, int>();
            if (locutor >= 0) d[CharId.Locutor] = locutor;
            if (mascota >= 0) d[CharId.Mascota] = mascota;
            if (coro >= 0) d[CharId.Coro] = coro;
            return d;
        }

        /// <summary>Como night() de nights.ts: rellena los valores por defecto (preNightNarrativeId...).</summary>
        private static NightConfig N(NightConfig c)
        {
            if (string.IsNullOrEmpty(c.PreNightNarrativeId))
                c.PreNightNarrativeId = c.NightNumber == 1 ? "intro" : "after" + (c.NightNumber - 1);
            return c;
        }

        /// <summary>Las 10 noches (port de nights.ts). -1 en Aggr = ese animatrónico no está activo.
        /// Bosses: noche 5 (EN DIRECTO, el Locutor) y noche 10 (DEAD FREQUENCY, la propia señal).</summary>
        public static readonly NightConfig[] Nights =
        {
            N(new NightConfig
            {
                NightNumber = 1,
                Title = "Primer turno",
                RealSecondsPerHour = 45f,
                PowerDrainMultiplier = 0.75f,
                Aggression = Aggr(3, -1, -1),
                CommunicationEvents = new[] { "tutorial_n1" },
                Tips = new[] { "Lleva el ratón a los bordes para mirar a las puertas." },
            }),
            N(new NightConfig
            {
                NightNumber = 2,
                Title = "La caja de música",
                Aggression = Aggr(5, 3, -1),
                CommunicationEvents = new[] { "briefing_n2", "locutor_n2" },
            }),
            // Noche 3: minijuego del archivo (ArchivoNight, en la escena del paseo; Flow.StartNight la manda allí).
            // Esta entrada solo existe para la numeración y por si la oficina se abre con -dfnight 3.
            N(new NightConfig
            {
                NightNumber = 3,
                Title = "El archivo",
                Aggression = Aggr(3, -1, -1),
                CommunicationEvents = new string[0],
            }),
            // Noche 4: la antigua noche 3 (el Coro despierta). La antigua noche 4 (solo subía la dificultad) se quitó;
            // de ella se conserva la llamada de «¿R.?».
            N(new NightConfig
            {
                NightNumber = 4,
                Title = "Tres voces",
                PowerDrainMultiplier = 0.75f,   // 29-12: con las cámaras que se caen, los fusibles aguantan más
                Aggression = Aggr(6, 5, 3),
                CommunicationEvents = new[] { "briefing_n3", "coro_n3", "anonimo_n4" },
            }),
            N(new NightConfig
            {
                NightNumber = 5,
                Title = "EN DIRECTO",
                PowerDrainMultiplier = 0.75f,
                IsBoss = true,
                Boss = NightConfig.BossOnAir,
                IntroDuration = 7f,
                Aggression = Aggr(6, 6, 5),
                CommunicationEvents = new[] { "briefing_n5", "boss1_intro" },
            }),
            N(new NightConfig
            {
                NightNumber = 6,
                Title = "Retransmisión",
                PowerDrainMultiplier = 1.15f,
                Aggression = Aggr(8, 7, 6),
                CommunicationEvents = new[] { "briefing_n6", "r_n6" },
            }),
            N(new NightConfig
            {
                NightNumber = 7,
                Title = "La otra voz",
                PowerDrainMultiplier = 1.2f,
                Aggression = Aggr(10, 9, 8),
                CommunicationEvents = new[] { "briefing_n7", "fantasma_n7" },
            }),
            N(new NightConfig
            {
                NightNumber = 8,
                Title = "La cinta",
                PowerDrainMultiplier = 1.25f,
                Aggression = Aggr(12, 11, 10),
                CommunicationEvents = new[] { "briefing_n8", "cinta_n8", "fantasma_n8" },
            }),
            N(new NightConfig
            {
                NightNumber = 9,
                Title = "Cierre de emisión",
                PowerDrainMultiplier = 1.3f,
                Aggression = Aggr(14, 13, 12),
                CommunicationEvents = new[] { "briefing_n9", "r_n9", "fantasma_n9" },
            }),
            // Noche 10 (02-12-2026): DEAD FREQUENCY, el transmisor (Bosses/DeadFrequencyBoss). Más difícil que la 9 en
            // conjunto: la corrupción sube sola y hay que purgarla mientras los tres atacan.
            N(new NightConfig
            {
                NightNumber = 10,
                Title = "DEAD FREQUENCY",
                IsBoss = true,
                Boss = NightConfig.BossDeadFrequency,
                IntroDuration = 7f,
                PowerDrainMultiplier = 0.7f,   // 30-12: con el Operador y los apagones, a 0,9 el bot perdía siempre
                Aggression = Aggr(11, 11, 10),
                CommunicationEvents = new[] { "briefing_n10" },
            }),
        };

        /// <summary>Número de noches (10).</summary>
        public static int NightCount { get { return Nights.Length; } }

        /// <summary>Configuración de la noche n (1..10). Fuera de rango devuelve la más cercana.</summary>
        public static NightConfig GetNight(int n)
        {
            int i = Mathf.Clamp(n, 1, Nights.Length) - 1;
            return Nights[i];
        }
    }
}
