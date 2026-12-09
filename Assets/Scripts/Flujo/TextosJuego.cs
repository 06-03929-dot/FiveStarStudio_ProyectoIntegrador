// Todos los textos del flujo en un solo lugar. Los marcadores [PDF] hay que
// reemplazarlos por el texto exacto del documento de diseño.
public static class TextosJuego
{
    public const string TituloJuego = "MURTHER IN THE LIMBO";

    public const string Controles =
        "Moverse:  A / D  o  Flechas\n" +
        "Saltar:  Espacio\n" +
        "Esquivar:  Shift  o  J\n" +
        "Atacar:  K  o  X";

    public static readonly string[] FrasesNivel =
    {
        "El casco de Murther aún no es tan resistente como se cree, evita recibir el golpe directo para no ir al sueño eterno",
        "[PDF] Frase del Nivel 2",
        "[PDF] Frase del Nivel 3",
    };

    public const string TituloCreditos = "CRÉDITOS";
    // Un renglón por línea. "#" = título con las letras del menú, "*" = subtítulo, vacío = espacio.
    public const string Creditos =
        "*Coordinadoras:\n" +
        "Valeria Guadalupe Jiménez Popomeyá\n" +
        "Helen Cruz Orantes\n" +
        "\n" +
        "\n" +
        "#Dirección de Arte\n" +
        "Iver de Jesús Pérez Espinosa\n" +
        "Valeria Guadalupe Jiménez Popomeyá\n" +
        "Helen Cruz Orantes\n" +
        "Rafael Ramos Vásquez\n" +
        "Adrián Santamaria Fragoso\n" +
        "\n" +
        "\n" +
        "#Animación\n" +
        "Valeria Guadalupe Jiménez Popomeyá\n" +
        "Iver de Jesús Pérez Espinosa\n" +
        "Rafael Ramos Vásquez\n" +
        "Miguel Ángel Pérez Velázquez\n" +
        "\n" +
        "\n" +
        "#Dirección de Música\n" +
        "Adrián Santamaria Fragoso\n" +
        "Iver de Jesús Pérez Espinosa\n" +
        "\n" +
        "\n" +
        "#Programación\n" +
        "Valeria Guadalupe Jiménez Popomeyá\n" +
        "Helen Cruz Orantes\n" +
        "Iver de Jesús Pérez Espinosa\n" +
        "\n" +
        "\n" +
        "Five Star Studios\n" +
        "Murther Creations\n" +
        "\n" +
        "\n" +
        "\n" +
        "Gracias por jugar";

    public const string PreguntaSalir = "¿Estás seguro de que quieres salir del juego?";

    public static readonly string[] PanelesCinematica =
    {
        "[Cómic] Página 1",
        "[Cómic] Página 2",
        "[Cómic] Página 3",
        "[Cómic] Página 4",
        "[Cómic] Página 5",
        "[Cómic] Página 6",
    };
}
