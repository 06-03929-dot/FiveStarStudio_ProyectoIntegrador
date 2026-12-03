using System.Collections;
using UnityEngine;

// Arquero del nivel 2: queda suspendido en la parte alta de la pantalla y solo se mueve de lado a lado
// (no persigue a Murther ni baja). Mira hacia Murther y, cada vez que termina su animación de ataque,
// dispara una flecha en línea recta hacia donde está Murther (10 % de daño).
// Tiene 20 % de vida; cada puñetazo de Murther le quita lo mismo que al Corredor (5 %).
[RequireComponent(typeof(Animator))]
public class EnemigoArquero : MonoBehaviour, IEnemigoGolpeable
{
    public float vidaMaxima = 20f;
    public float velocidad = 3f;              // m/s de lado a lado
    public float altura = 5f;                 // altura fija en el mundo (parte alta del nivel)
    public float margenLados = 2.6f;          // cuánto antes del borde de la pantalla da la vuelta
    public float intervaloAtaque = 2.4f;      // pausa entre un disparo y el siguiente
    public float aturdidoTrasGolpe = 0.7f;
    public float toleranciaVertical = 3.4f;   // los puñetazos (que suben) lo alcanzan desde la plataforma
    public Vector2 puntoDisparo = new Vector2(1.1f, 0.15f);   // desde dónde sale la flecha (metros, sin escala)
    public float volumenSonido = 0.9f;

    public float Vida { get; private set; }
    public bool Muerto { get; private set; }
    public float ToleranciaVertical => toleranciaVertical;

    Animator animator;
    SpriteRenderer sprite;
    Camera cam;
    MurtherVida murther;
    int sentidoMovimiento = 1;               // +1 hacia la derecha, -1 hacia la izquierda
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
        // Entra por el lado indicado (-1 izquierda, +1 derecha) y avanza hacia el centro.
        sentidoMovimiento = -ladoDeEntrada;
        Mirar(true);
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

        Mover();
        if (!atacando) Mirar(false);
        Atacar();
    }

    // De lado a lado dentro de la pantalla, siempre a la misma altura.
    void Mover()
    {
        float mitad = cam.orthographicSize * cam.aspect - margenLados;
        float izquierda = cam.transform.position.x - mitad, derecha = cam.transform.position.x + mitad;
        Vector3 p = transform.position;
        p.y = altura;
        p.x += sentidoMovimiento * velocidad * Time.deltaTime;
        // Entra desde fuera de la pantalla sin teletransportarse: solo da la vuelta al llegar al límite avanzando hacia él.
        if (sentidoMovimiento > 0 && p.x >= derecha) { p.x = derecha; sentidoMovimiento = -1; }
        else if (sentidoMovimiento < 0 && p.x <= izquierda) { p.x = izquierda; sentidoMovimiento = 1; }
        transform.position = p;
    }

    // Las carpetas del arte vienen al revés: "Derecha" está dibujada mirando a la izquierda.
    void Mirar(bool forzar)
    {
        if (murther == null) return;
        int nuevo = murther.transform.position.x >= transform.position.x ? 1 : -1;
        if (!forzar && nuevo == mira) return;
        mira = nuevo;
        animator.Play(mira > 0 ? "Izquierda" : "Derecha", 0, 0f);
        animator.speed = 0f;                          // en reposo: con la flecha lista en el arco
    }

    void Atacar()
    {
        if (atacando) return;
        esperaAtaque -= Time.deltaTime;
        if (esperaAtaque > 0f || murther == null || murther.Muerto) return;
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
            Vector3 origen = transform.position + new Vector3(mira * puntoDisparo.x * Mathf.Abs(transform.localScale.x), puntoDisparo.y * transform.localScale.y, -0.1f);
            Vector3 objetivo = murther.transform.position + Vector3.up * 0.95f;      // el centro de Murther
            FlechaArquero.Disparar(origen, objetivo);
        }
        animator.speed = 0f;
        animator.Play(mira > 0 ? "Izquierda" : "Derecha", 0, 0f);
        esperaAtaque = intervaloAtaque;
        atacando = false;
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
        if (Vida <= 0f) StartCoroutine(Morir());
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
