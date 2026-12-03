using UnityEngine;

// Enemigo al que los puñetazos de Murther pueden hacerle daño (Corredor, Arquero).
public interface IEnemigoGolpeable
{
    bool Muerto { get; }
    float Vida { get; }
    float ToleranciaVertical { get; }        // diferencia de altura máxima con Murther para que el golpe llegue
    Transform transform { get; }
    void RecibirDanio(float cantidad, float sentido);
}
