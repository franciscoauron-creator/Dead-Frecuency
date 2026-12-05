// Port de src/game/data/menuLines.ts: lo que dicen los animatrónicos del escenario en el menú principal.
// El audio está en Assets/Resources/Menu/Voices/<voice>.mp3. Los textos son subtítulos (guion nuevo):
// el Locutor amable y obsesionado con la emisión, Kila (Mascota) con su caja de música
// y el Coro, tres voces que se sienten vacías.
namespace DeadFrequency
{
    public enum MenuSpeaker { Locutor, Mascota, Coro }

    public struct MenuLine
    {
        public MenuSpeaker who;
        public string voice;
        public string text;
        public MenuLine(MenuSpeaker who, string voice, string text) { this.who = who; this.voice = voice; this.text = text; }
    }

    public static class MenuLines
    {
        public static readonly MenuLine[] All =
        {
            new MenuLine(MenuSpeaker.Locutor, "menu_loc_0", "No se vaya, oyente. Tras la pausa... la emisión debe continuar."),
            new MenuLine(MenuSpeaker.Locutor, "menu_loc_1", "La Hora Kilohercio, en antena desde 1980. Nadie me ha pedido que pare."),
            new MenuLine(MenuSpeaker.Locutor, "menu_loc_2", "¿Cómodo en su butaca? El auditorio está lleno. Solo he ampliado al personal."),
            new MenuLine(MenuSpeaker.Locutor, "menu_loc_3", "Buenas noches, San Martín del Valle. Él ya no está... pero yo sí. Yo siempre."),
            new MenuLine(MenuSpeaker.Mascota, "menu_kilo_0", "Tilín, tilín... ¿Oyes mi cajita? Si la escuchas entera, no me iré."),
            new MenuLine(MenuSpeaker.Mascota, "menu_kilo_1", "Je, je... cuando apagues la pantalla, ¿podré ir a verte?"),
            new MenuLine(MenuSpeaker.Mascota, "menu_kilo_2", "Dale cuerda, dale cuerda... la canción se para y yo empiezo a andar."),
            new MenuLine(MenuSpeaker.Mascota, "menu_kilo_3", "Shhh... el Locutor me mira. Siempre me mira. No le dejes."),
            new MenuLine(MenuSpeaker.Mascota, "menu_kilo_4", "¿Por qué no pulsas Nueva partida? Te estoy esperando..."),
            new MenuLine(MenuSpeaker.Mascota, "menu_kilo_5", "Me llamo Kila. Antes tenía otro nombre... pero no me acuerdo. ¿Tú sí?"),
            new MenuLine(MenuSpeaker.Coro, "menu_coro_0", "Mmmm... el telón sube... y el aire nos llena la garganta."),
            new MenuLine(MenuSpeaker.Coro, "menu_coro_1", "Una voz... dos voces... tres voces... y ninguna está entera."),
            new MenuLine(MenuSpeaker.Coro, "menu_coro_2", "Quédate a escuchar. Cantamos para no sentir lo que nos falta."),
            new MenuLine(MenuSpeaker.Coro, "menu_coro_3", "Laaa... tres cabezas, una túnica. Aplaudimos solos."),
            // Algunas frases de la partida, para variar.
            new MenuLine(MenuSpeaker.Mascota, "w_mascota_estudio", "¡SINTONIZA LA DIVERSIÓN! ¡SINTONIZA LA DIVERSIÓN!"),
            new MenuLine(MenuSpeaker.Coro, "coro_n3_1", "Tres voces, un solo cuerpo. Y aun así... nos sentimos vacíos."),
        };

        /// <summary>Dónde está cada uno en el fondo del menú (para el rótulo) y su panorama.</summary>
        public static void Speaker(MenuSpeaker who, out float x, out float y, out float pan)
        {
            switch (who)
            {
                case MenuSpeaker.Mascota: x = 1000; y = 370; pan = 0.5f; break;
                case MenuSpeaker.Coro: x = 300; y = 378; pan = -0.5f; break;
                default: x = 640; y = 236; pan = 0f; break;
            }
        }
    }
}
