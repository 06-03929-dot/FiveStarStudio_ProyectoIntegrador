using UnityEngine;

// Ataque de luz del nivel 2. A los 3 s de empezar, las ventanas parpadean durante 3 s (negro "vacío" y
// blanco "Light atac") y luego quedan blancas, con los rayos de luz de "LIght atac nivel 2" saliendo de
// ellas. Mientras los rayos se mantienen, si tocan a Murther lo eliminan de inmediato (Game Over de la
// ventana). La luz no llega a la plataforma: encima de ella Murther está a salvo (es el refugio).
public class LuzAtaqueNivel2 : MonoBehaviour
{
    public SpriteRenderer fondo;               // referencia de posición y tamaño del dibujo del nivel
    public SpriteRenderer ventanas;            // lo que se ve a través de las ventanas
    public SpriteRenderer luz;                 // los rayos de luz de las ventanas
    public Sprite ventanaVacia, ventanaBlanca; // "Vacio nivel 2." y "Fondo Light atac nivel 2"
    public Texture2D mascaraLuz;               // alfa de "LIght atac nivel 2" (debe ser legible)
    public Collider2D[] refugios;              // plataformas donde la luz no llega
    [Header("Tiempos (segundos)")]
    public float espera = 3f;                  // desde que empieza el nivel
    public float duracionParpadeo = 3f;        // aviso: las ventanas y los rayos parpadean
    public float duracionLuz = 2f;             // los rayos se mantienen encendidos (y matan) solo este tiempo
    public float descanso = 5f;                // sin rayos: espera para que vuelva a salir el ataque
    public float periodoParpadeo = 0.24f;
    public float umbralLetal = 0.02f;          // todo el margen de la luz (hasta el borde más tenue) mata de inmediato
    public float margenRefugio = 0.2f;         // cuánto por debajo del borde de la plataforma cuenta como encima

    public bool LuzActiva { get; private set; }     // los rayos están encendidos: tocarlos mata
    float inicio;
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
        LuzActiva = false;
        if (t < espera) { Poner(false, false); return; }

        // Ciclo: parpadeo (aviso) -> luz 2 s (mortal) -> descanso -> parpadeo ...
        // Las ventanas quedan blancas después del primer aviso.
        float ciclo = duracionParpadeo + duracionLuz + descanso;
        float c = (t - espera) % Mathf.Max(0.1f, ciclo);
        bool primerCiclo = t - espera < ciclo;
        if (c < duracionParpadeo)
        {
            bool encendida = Mathf.FloorToInt(c / (periodoParpadeo * 0.5f)) % 2 == 0;
            Poner(encendida || !primerCiclo, encendida);
        }
        else if (c < duracionParpadeo + duracionLuz)
        {
            Poner(true, true);
            LuzActiva = true;
            RevisarMurther();                  // el contacto mata en el mismo cuadro
        }
        else Poner(true, false);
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
        if (EnRefugio(c)) return;
        // Puntos del cuerpo de Murther: pies, centro y cabeza.
        float x = c.center.x;
        if (Toca(x, c.min.y + 0.05f) || Toca(x, c.center.y) || Toca(x, c.max.y - 0.05f)
            || Toca(c.min.x + 0.1f, c.center.y) || Toca(c.max.x - 0.1f, c.center.y))
        {
            Debug.Log("La luz de la ventana tocó a Murther: Game Over inmediato.");
            murther.Morir(CausaMuerte.Ventana);
        }
    }

    // Encima de la plataforma (con los pies a su altura o más arriba) la luz no lo toca.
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
