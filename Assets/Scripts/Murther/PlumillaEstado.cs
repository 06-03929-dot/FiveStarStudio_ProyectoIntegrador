// Estado de la plumilla (Fondos/plumilla nivel 2): se consigue en el nivel 2 con 200 % de daño hecho y la vida
// completa (40 %) y se conserva en el nivel 3 con todas sus características. Es estático: sobrevive al cambio
// de escena; al empezar una partida nueva (nivel 1) se reinicia.
public static class PlumillaEstado
{
    public static bool Tiene { get; private set; }
    public const float Danio = 30f;             // daño de cada estocada con la plumilla a cualquier enemigo
    public const float DanioParaConseguirla = 200f;

    public static void Otorgar() { Tiene = true; }
    public static void Reiniciar() { Tiene = false; }
}
