using UnityEngine;

public enum CausaMuerte { Corredor, Columna, Arquero, Ventana, Wendigo }

// Vida de Murther (40 % máximo, según el diseño). Al llegar a 0, o ante un golpe mortal,
// se muestra la cinemática de Game Over que corresponde a la causa.
[RequireComponent(typeof(MurtherController))]
public class MurtherVida : MonoBehaviour
{
    public float vidaMaxima = 40f;
    public float invulnerableTrasGolpe = 1f;
    public float empujon = 5f;

    public float Vida { get; private set; }
    public bool Muerto { get; private set; }

    float invulnerableHasta;

    void Awake()
    {
        Vida = vidaMaxima;
        AlmaEnemigo.Preparar();      // dibuja las almas que sueltan los enemigos
        // Interfaz de vida (cuerpo de tinta que se borra), arriba a la izquierda.
        if (GetComponent<VidaMurtherHUD>() == null) gameObject.AddComponent<VidaMurtherHUD>();
        // Pasos, carrera, salto y música del nivel.
        if (GetComponent<MurtherAudio>() == null) gameObject.AddComponent<MurtherAudio>();
        // Frasco de tinta china, arriba a la derecha.
        if (GetComponent<FrascoDeTinta>() == null) gameObject.AddComponent<FrascoDeTinta>();
        // Llave de hueso al 50 % de daño y paso al siguiente nivel.
        if (GetComponent<ProgresoDelNivel>() == null) gameObject.AddComponent<ProgresoDelNivel>();
    }

    public void RecibirDanio(float cantidad, CausaMuerte causa)
    {
        if (Muerto || Time.time < invulnerableHasta) return;
        invulnerableHasta = Time.time + invulnerableTrasGolpe;
        Vida = Mathf.Max(0f, Vida - cantidad);
        Debug.Log("Murther recibe " + cantidad + " % de daño (" + causa + "). Vida: " + Vida + " %");
        var salpicadura = GetComponent<MurtherTinta>();
        if (salpicadura != null) salpicadura.SalpicarGolpe();      // el golpe le hace salpicar tinta
        if (Vida <= 0f) Morir(causa);
        else
        {
            var rb = GetComponent<Rigidbody2D>();
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, empujon);
        }
    }

    // Recarga de vida (tecla L en el nivel 2). No pasa de la vida máxima.
    public void Curar(float cantidad)
    {
        if (Muerto || cantidad <= 0f) return;
        Vida = Mathf.Min(vidaMaxima, Vida + cantidad);
        Debug.Log("Murther recupera " + cantidad + " % de vida. Vida: " + Vida + " %");
    }

    public void Morir(CausaMuerte causa)
    {
        if (Muerto) return;
        Muerto = true;
        Vida = 0f;

        // Murther queda congelado mientras entra la cinemática.
        var control = GetComponent<MurtherController>();
        var combate = GetComponent<MurtherCombate>();
        if (combate != null) combate.enabled = false;
        control.enabled = false;
        var rb = GetComponent<Rigidbody2D>();
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        var gameOver = FindFirstObjectByType<GameOverControlador>();
        if (gameOver != null) gameOver.Mostrar(causa);
        else { IntroLogos.SaltarIntro = true; FlujoFader.Instancia.IrAEscena("MenuPrincipal"); }
    }
}
