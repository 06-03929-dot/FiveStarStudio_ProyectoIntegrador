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
    public float descanso = 8f;                // sin rayos: espera para que vuelva a salir el ataque
    public float periodoParpadeo = 0.24f;
    public bool soloTrasMordida;               // nivel 3: el ataque sale 5 s después de cada mordida del Wendigo (no por tiempo)
    public float esperaTrasMordida = 5f;
    public bool ocultarVentanasEnReposo;       // nivel 3: antes del primer aviso se ve el bosque en vez del "vacío"
    public float umbralLetal = 0.02f;          // todo el margen de la luz (hasta el borde más tenue) mata de inmediato
    public float margenRefugio = 0.2f;         // cuánto por debajo del borde de la plataforma cuenta como encima

    public static bool Ejecutando { get; private set; }       // nivel 3: el ataque (aviso y luz) está en curso
    public bool LuzActiva { get; private set; }     // los rayos están encendidos: tocarlos mata
    float inicio, inicioSecuencia = -1f, lanzarEn = -1f;
    AudioSource fuenteSonido;
    AudioClip sonidoLuz;
    int cicloSonado = -1;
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
        Poner(false, false, true);
        sonidoLuz = AudioJuego.Clip("LuzAtaque");                       // Musica/LIght atac nivel 2
        fuenteSonido = AudioJuego.Fuente(gameObject, null, false, 1f);
        if (soloTrasMordida) EnemigoWendigo.Mordio += AlMorder;
    }

    void OnDestroy() { EnemigoWendigo.Mordio -= AlMorder; Ejecutando = false; }
    void OnDisable() { Ejecutando = false; }

    void AlMorder()
    {
        if (!enabled || inicioSecuencia >= 0f || lanzarEn >= 0f) return;     // ya hay un ataque en curso o programado
        lanzarEn = Time.time + esperaTrasMordida;
    }

    void Sonar() { if (sonidoLuz != null && fuenteSonido != null) fuenteSonido.PlayOneShot(sonidoLuz, 0.9f); }

    // Nivel 3: parpadeo, luz y vuelta al reposo, una sola vez por mordida.
    void ActualizarPorMordida()
    {
        LuzActiva = false;
        if (inicioSecuencia < 0f)
        {
            // Si el Wendigo está fuera (asomando o saliendo por la ventana), el ataque espera a que se vaya.
            if (lanzarEn >= 0f && Time.time >= lanzarEn && !EnemigoWendigo.HayApariciones) { inicioSecuencia = Time.time; lanzarEn = -1f; Ejecutando = true; Sonar(); }
            else { Poner(false, false, true); return; }
        }
        float c = Time.time - inicioSecuencia;
        if (c < duracionParpadeo)
        {
            bool encendida = Mathf.FloorToInt(c / (periodoParpadeo * 0.5f)) % 2 == 0;
            Poner(encendida, encendida);
        }
        else if (c < duracionParpadeo + duracionLuz)
        {
            Poner(true, true);
            LuzActiva = true;
            RevisarMurther();
        }
        else { inicioSecuencia = -1f; Ejecutando = false; Poner(false, false, true); }
    }

    void Update()
    {
        if (soloTrasMordida) { ActualizarPorMordida(); return; }
        float t = Time.time - inicio;
        LuzActiva = false;
        if (t < espera) { Poner(false, false, true); return; }

        // Ciclo: parpadeo (aviso) -> luz 2 s (mortal) -> descanso -> parpadeo ...
        // Las ventanas quedan blancas después del primer aviso.
        float ciclo = duracionParpadeo + duracionLuz + descanso;
        float c = (t - espera) % Mathf.Max(0.1f, ciclo);
        bool primerCiclo = t - espera < ciclo;
        int numeroCiclo = Mathf.FloorToInt((t - espera) / Mathf.Max(0.1f, ciclo));
        if (numeroCiclo != cicloSonado) { cicloSonado = numeroCiclo; Sonar(); }     // suena mientras se ejecuta el ataque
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

    void Poner(bool blancas, bool luzVisible, bool reposo = false)
    {
        if (ventanas != null)
        {
            ventanas.sprite = blancas ? ventanaBlanca : ventanaVacia;
            ventanas.enabled = !(reposo && ocultarVentanasEnReposo);
        }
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
