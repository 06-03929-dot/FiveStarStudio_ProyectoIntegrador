using System.Collections;
using UnityEngine;

// Arquero del nivel 2: queda suspendido y quieto en el aire en un extremo del mapa (no persigue a Murther
// ni se mueve). Siempre mira hacia el interior del mapa y no gira: solo inclina el arco, despacio, de
// arriba hacia abajo hacia donde está Murther. Si Murther queda detrás de él (porque lo está atacando un
// Corredor) no se voltea ni dispara. Cada vez que termina su animación de ataque, la flecha sale en línea
// recta hacia donde está Murther (10 % de daño).
// Tiene 20 % de vida; cada puñetazo de Murther le quita lo mismo que al Corredor (5 %).
[RequireComponent(typeof(Animator))]
public class EnemigoArquero : MonoBehaviour, IEnemigoGolpeable
{
    public float vidaMaxima = 20f;
    public float margenExtremo = 3.2f;        // distancia al borde del mapa (queda quieto en el mundo, no sigue a Murther)
    public float altura = 5f;                 // altura fija en el mundo (parte alta del nivel)
    public float intervaloAtaque = 2.4f;      // pausa entre un disparo y el siguiente
    public float aturdidoTrasGolpe = 0.7f;
    public float toleranciaVertical = 3.4f;   // los puñetazos (que suben) lo alcanzan desde la plataforma
    public Vector2 puntoDisparo = new Vector2(1.1f, 0.15f);   // desde dónde sale la flecha (metros, sin escala)
    public float volumenSonido = 0.9f;
    public float giroAbajo = 75f;             // cuánto puede inclinar el arco hacia abajo
    public float giroArriba = 12f;            // y hacia arriba (casi siempre apunta hacia abajo: está en lo alto)
    public float velocidadApuntado = 40f;     // grados por segundo: apunta despacio
    public float tolerarApuntado = 10f;       // diferencia de ángulo con la que ya puede soltar la flecha
    public float tiempoCruce = 4.5f;          // lo que tarda en cambiar de lugar (recorre todo el mapa)
    public float profundidadV = 2.8f;         // cuánto baja el vértice de la V al cruzar

    public float Vida { get; private set; }
    public bool Muerto { get; private set; }
    public float ToleranciaVertical => toleranciaVertical;

    Animator animator;
    SpriteRenderer sprite;
    Camera cam;
    MurtherVida murther;
    float desplazamientoX;                   // posición respecto al centro del mapa (fija en el mundo)
    float centroMapaX;
    bool cruzando;
    float cruceT, cruceDesde, cruceHasta, cruceProfundidad;
    float aparecerT;
    int mira = 1;                            // hacia dónde mira (hacia Murther)
    bool atacando;
    float esperaAtaque, aturdidoT;

    void Awake()
    {
        Vida = vidaMaxima;
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        cam = Camera.main;
        murther = FindFirstObjectByType<MurtherVida>();
        esperaAtaque = Random.Range(0.8f, intervaloAtaque);
    }

    public void Iniciar(int ladoDeEntrada)
    {
        // Aparece quieto en el aire en un extremo del mapa (-1 izquierda, +1 derecha) y ahí se queda: no sigue
        // a Murther cuando éste avanza.
        if (cam == null) cam = Camera.main;
        float mitad = 12f;
        var fondo = GameObject.Find("Fondo");
        var sr = fondo != null ? fondo.GetComponent<SpriteRenderer>() : null;
        if (sr != null) { centroMapaX = sr.bounds.center.x; mitad = sr.bounds.extents.x; }
        desplazamientoX = (ladoDeEntrada >= 0 ? 1 : -1) * (mitad - margenExtremo);
        transform.position = new Vector3(centroMapaX + desplazamientoX, altura, transform.position.z);
        // Mira siempre hacia el interior: el del lado izquierdo mira a la derecha y el del derecho a la izquierda.
        mira = -(ladoDeEntrada >= 0 ? 1 : -1);
        PonerReposo();
    }

    void Update()
    {
        if (Muerto) return;
        if (cam == null) cam = Camera.main;
        if (murther == null) murther = FindFirstObjectByType<MurtherVida>();

        if (aturdidoT > 0f)                           // frenado por el golpe: ni se mueve ni dispara
        {
            aturdidoT -= Time.deltaTime;
            return;
        }

        Fijar();
        Apuntar();
        Atacar();
    }

    // Suspendido en el aire: quieto, solo sigue a la cámara. Cuando se le ordena, cambia de lugar con el otro
    // arquero describiendo una V (baja hasta el vértice y vuelve a subir al otro extremo).
    void Fijar()
    {
        Vector3 p = transform.position;
        float y = altura;
        if (cruzando)
        {
            cruceT += Time.deltaTime / Mathf.Max(0.1f, tiempoCruce);
            float u = Mathf.Clamp01(cruceT);
            desplazamientoX = Mathf.Lerp(cruceDesde, cruceHasta, Mathf.SmoothStep(0f, 1f, u));
            y = altura - cruceProfundidad * (1f - Mathf.Abs(2f * u - 1f));       // la V: mínimo en la mitad del recorrido
            if (u >= 1f)
            {
                cruzando = false;
                mira = -mira;                         // ahora está en el otro extremo: mira hacia el interior
                if (!atacando) PonerReposo();
            }
        }
        p.x = centroMapaX + desplazamientoX;
        p.y = y;
        transform.position = p;
        if (aparecerT < 1f && sprite != null)             // aparece desvaneciéndose
        {
            aparecerT += Time.deltaTime / 0.5f;
            var c = sprite.color; c.a = Mathf.Clamp01(aparecerT); sprite.color = c;
        }
    }

    public bool Cruzando { get { return cruzando; } }
    public bool Ocupado { get { return cruzando || atacando; } }      // cruzando o soltando una flecha

    // Cambia de lugar con el otro extremo (el otro arquero hace lo mismo a la vez).
    public void Intercambiar()
    {
        if (Muerto || cruzando || atacando) return;
        cruzando = true;
        cruceT = 0f;
        cruceDesde = desplazamientoX;
        cruceHasta = -desplazamientoX;
        // El que sale de la izquierda baja más que el que sale de la derecha: así no se tapan al cruzarse.
        cruceProfundidad = desplazamientoX < 0f ? profundidadV : profundidadV * 0.55f;
    }

    // Las carpetas del arte vienen al revés: "Derecha" está dibujada mirando a la izquierda.
    void PonerReposo()
    {
        animator.Play(mira > 0 ? "Izquierda" : "Derecha", 0, 0f);
        animator.speed = 0f;                          // en reposo: con la flecha lista en el arco
    }

    // Murther delante del arquero (hacia donde mira)?  Detrás no se voltea ni dispara.
    bool MurtherAlFrente(out float adelante, out float dy)
    {
        adelante = dy = 0f;
        if (murther == null || murther.Muerto) return false;
        Vector3 d = (murther.transform.position + Vector3.up * 0.95f) - (transform.position + (Vector3)puntoDisparoMundo());
        adelante = d.x * mira;
        dy = d.y;
        return adelante > 1f;
    }

    float anguloObjetivo, anguloActual;

    // Inclina el arco solo en vertical (arriba/abajo), despacio, hacia Murther. No gira hacia atrás.
    void Apuntar()
    {
        float objetivo = 0f;
        if (MurtherAlFrente(out float adelante, out float dy))
            objetivo = Mathf.Clamp(Mathf.Atan2(dy, adelante) * Mathf.Rad2Deg, -giroAbajo, giroArriba);
        anguloObjetivo = objetivo;
        anguloActual = Mathf.MoveTowards(anguloActual, objetivo, velocidadApuntado * Time.deltaTime);
        // El dibujo mirando a la derecha sube con giros positivos; mirando a la izquierda es al revés.
        transform.rotation = Quaternion.Euler(0f, 0f, mira > 0 ? anguloActual : -anguloActual);
    }

    Vector2 puntoDisparoMundo()
    {
        return new Vector2(mira * puntoDisparo.x * Mathf.Abs(transform.localScale.x), puntoDisparo.y * transform.localScale.y);
    }

    // Solo dispara cuando está dentro de la vista: no ataca desde fuera de la pantalla.
    bool EnPantalla()
    {
        if (cam == null) return true;
        float mitad = cam.orthographicSize * cam.aspect;
        return Mathf.Abs(transform.position.x - cam.transform.position.x) < mitad - 0.5f;
    }

    void Atacar()
    {
        if (atacando) return;
        esperaAtaque -= Time.deltaTime;
        if (cruzando || esperaAtaque > 0f || !EnPantalla() || !MurtherAlFrente(out _, out _)) return;
        if (Mathf.Abs(anguloActual - anguloObjetivo) > tolerarApuntado) return;      // primero termina de apuntar
        StartCoroutine(Disparo());
    }

    IEnumerator Disparo()
    {
        atacando = true;
        animator.Play(mira > 0 ? "Izquierda" : "Derecha", 0, 0f);
        animator.speed = 1f;
        yield return null;
        // Espera a que termine la animación de ataque (cuerda tensada y suelta).
        float limite = 2f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.normalizedTime >= 0.97f) break;
            yield return null;
        }
        if (!Muerto && murther != null && !murther.Muerto)
        {
            // Sale de la punta del arco, ya inclinado hacia Murther, y va en línea recta hacia él.
            Vector3 origen = transform.position + transform.rotation * new Vector3(mira * puntoDisparo.x * Mathf.Abs(transform.localScale.x), puntoDisparo.y * transform.localScale.y, -0.1f);
            Vector3 objetivo = murther.transform.position + Vector3.up * 0.95f;      // el centro de Murther
            FlechaArquero.Disparar(origen, objetivo, LargoFlechaEnMano());
        }
        animator.speed = 0f;
        animator.Play(mira > 0 ? "Izquierda" : "Derecha", 0, 0f);
        esperaAtaque = intervaloAtaque;
        atacando = false;
    }

    // La flecha disparada mide lo mismo que la que lleva en el arco (un poco más corta que la del arco: 0.32 del ancho de su dibujo).
    float LargoFlechaEnMano()
    {
        float ancho = sprite != null && sprite.sprite != null ? sprite.bounds.size.x : 6f;
        return ancho * 0.32f;
    }

    // Puñetazo de Murther. "sentido" es hacia dónde va el golpe.
    public void RecibirDanio(float cantidad, float sentido)
    {
        if (Muerto) return;
        Vida = Mathf.Max(0f, Vida - cantidad);
        aturdidoT = aturdidoTrasGolpe;
        Debug.Log("Arquero recibe " + cantidad + " % de daño. Vida: " + Vida + " %");
        StopAllCoroutines();
        atacando = false;
        esperaAtaque = intervaloAtaque * 0.6f;
        if (Vida <= 0f) { AlmaEnemigo.Soltar(sprite, 1); StartCoroutine(Morir()); }
        else StartCoroutine(Destello());
    }

    // Al tomar la llave, los enemigos del nivel se deshacen como tinta.
    public void Desaparecer()
    {
        if (Muerto) return;
        StopAllCoroutines();
        StartCoroutine(Morir());
    }

    IEnumerator Destello()
    {
        animator.speed = 0f;
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            if (sprite != null) sprite.color = Color.Lerp(new Color(1f, 0.25f, 0.25f), Color.white, t / 0.3f);
            yield return null;
        }
        if (sprite != null) sprite.color = Color.white;
    }

    // Se aplasta y se desvanece como una mancha de tinta (igual que el Corredor).
    IEnumerator Morir()
    {
        Muerto = true;
        animator.speed = 0f;
        Vector3 escala = transform.localScale;
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            transform.localScale = new Vector3(escala.x * (1f + 0.35f * k), escala.y * (1f - 0.75f * k), escala.z);
            transform.position += Vector3.down * (1.5f * k * Time.deltaTime);
            if (sprite != null) sprite.color = new Color(1f, 0.3f, 0.3f, 1f - k);
            yield return null;
        }
        Destroy(gameObject);
    }
}
