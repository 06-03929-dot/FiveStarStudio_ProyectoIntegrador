using UnityEngine;

// Ataque de luz del nivel 2. A los 3 s de empezar, las ventanas parpadean durante 3 s (negro "vacío" y
// blanco "Light atac") y luego quedan blancas: aparece la luz de las ventanas (LIght atac nivel 2).
// Si la luz toca a Murther, Game Over de la ventana. La luz no llega a la plataforma: encima de ella
// Murther está a salvo (es el refugio).
public class LuzAtaqueNivel2 : MonoBehaviour
{
    public SpriteRenderer fondo;               // referencia de posición y tamaño del dibujo del nivel
    public SpriteRenderer ventanas;            // lo que se ve a través de las ventanas
    public SpriteRenderer luz;                 // la luz que sale de las ventanas
    public Sprite ventanaVacia, ventanaBlanca; // "Vacio nivel 2." y "Fondo Light atac nivel 2"
    public Texture2D mascaraLuz;               // alfa de "LIght atac nivel 2" (debe ser legible)
    public Collider2D[] refugios;              // plataformas donde la luz no llega
    public float espera = 3f;
    public float duracionParpadeo = 3f;
    public float periodoParpadeo = 0.24f;
    public float umbralLetal = 0.25f;          // opacidad de la luz a partir de la cual cuenta como luz
    public float tiempoParaMatar = 0.8f;       // segundos seguidos dentro de la luz antes del Game Over (cruzarla de prisa sí se puede)
    public float margenRefugio = 0.2f;         // cuánto por debajo del borde de la plataforma cuenta como encima

    public bool LuzActiva { get; private set; }     // ya quedó blanca y es mortal
    float inicio, expuesto;
    MurtherVida murther;
    MurtherController control;
    CapsuleCollider2D cuerpo;

    void Start()
    {
        inicio = Time.time;
        murther = FindFirstObjectByType<MurtherVida>();
        if (murther != null)
        {
            control = murther.GetComponent<MurtherController>();
            cuerpo = murther.GetComponent<CapsuleCollider2D>();
        }
        Poner(false, false);
    }

    void Update()
    {
        float t = Time.time - inicio;
        if (t < espera) { Poner(false, false); return; }
        if (t < espera + duracionParpadeo)
        {
            bool encendida = Mathf.FloorToInt((t - espera) / (periodoParpadeo * 0.5f)) % 2 == 0;
            Poner(encendida, encendida);
            return;
        }
        Poner(true, true);
        LuzActiva = true;
        RevisarMurther();
    }

    void Poner(bool blancas, bool luzVisible)
    {
        if (ventanas != null) ventanas.sprite = blancas ? ventanaBlanca : ventanaVacia;
        if (luz != null) luz.enabled = luzVisible;
    }

    void RevisarMurther()
    {
        if (murther == null || murther.Muerto || control == null || !control.enabled) return;
        Bounds c = cuerpo != null ? cuerpo.bounds : new Bounds(murther.transform.position + Vector3.up, new Vector3(0.9f, 1.95f, 1f));
        // Puntos del cuerpo de Murther: pies, centro y cabeza.
        float x = c.center.x;
        bool toca = !EnRefugio(c) && (Toca(x, c.min.y + 0.05f) || Toca(x, c.center.y) || Toca(x, c.max.y - 0.05f)
                                      || Toca(c.min.x + 0.1f, c.center.y) || Toca(c.max.x - 0.1f, c.center.y));
        expuesto = toca ? expuesto + Time.deltaTime : Mathf.Max(0f, expuesto - Time.deltaTime * 2f);
        if (expuesto >= tiempoParaMatar)
        {
            Debug.Log("La luz de la ventana alcanzó a Murther.");
            murther.Morir(CausaMuerte.Ventana);
        }
    }

    // Encima de una plataforma (con los pies a su altura o más arriba) la luz no lo toca.
    bool EnRefugio(Bounds cuerpoMurther)
    {
        if (refugios == null) return false;
        foreach (var r in refugios)
        {
            if (r == null) continue;
            var b = r.bounds;
            if (cuerpoMurther.center.x >= b.min.x - 0.05f && cuerpoMurther.center.x <= b.max.x + 0.05f
                && cuerpoMurther.min.y >= b.max.y - margenRefugio) return true;
        }
        return false;
    }

    bool Toca(float x, float y)
    {
        if (mascaraLuz == null || fondo == null) return false;
        var b = fondo.bounds;
        float u = (x - b.min.x) / b.size.x, v = (y - b.min.y) / b.size.y;
        if (u < 0f || u > 1f || v < 0f || v > 1f) return false;
        return mascaraLuz.GetPixelBilinear(u, v).a >= umbralLetal;
    }
}
