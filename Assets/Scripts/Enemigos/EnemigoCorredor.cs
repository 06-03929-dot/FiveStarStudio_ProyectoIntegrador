using System.Collections;
using UnityEngine;

// Corredor: cruza el nivel a ras de piso de un lado al otro, con su animación 2D (Derecha / Izquierda).
// Al tocar a Murther le hace 5 % de daño (saltando por encima se esquiva). Tiene 20 % de vida:
// cada puñetazo le quita 5 % y lo frena un momento, así el segundo golpe del combo también entra.
[RequireComponent(typeof(Animator))]
public class EnemigoCorredor : MonoBehaviour, IEnemigoGolpeable
{
    public float velocidad = 7.8f;
    public float margenFuera = 3f;        // cuánto fuera de pantalla antes de desaparecer
    public float danio = 5f;
    public float alcance = 1.2f;          // distancia horizontal a la que golpea
    public float alturaGolpe = 1.7f;      // si los pies de Murther están más arriba, lo esquiva
    public float suelo = 0f;              // altura del piso del nivel (el Corredor corre ligeramente bajo ella)
    public float vidaMaxima = 20f;
    public float aturdidoTrasGolpe = 0.7f;
    public float retroceso = 0.9f;        // metros que recula con cada puñetazo
    public float volumenSonido = 0.75f;

    public float Vida { get; private set; }
    public bool Muerto { get; private set; }
    public float toleranciaVertical = 2.2f;
    public float ToleranciaVertical => toleranciaVertical;

    int direccion = 1;                    // +1 corre a la derecha, -1 a la izquierda
    Animator animator;
    Camera cam;
    MurtherVida murther;
    SpriteRenderer sprite;
    AudioSource sonido;
    float aturdidoT, retrocesoPendiente, sentidoRetroceso;

    public void Iniciar(int dir)
    {
        direccion = dir >= 0 ? 1 : -1;
        animator = GetComponent<Animator>();
        // Las carpetas del arte vienen al revés: "Derecha" está dibujado mirando a la izquierda
        // y "Izquierda" mirando a la derecha. Así el Corredor mira hacia donde corre.
        animator.Play(direccion > 0 ? "Izquierda" : "Derecha", 0, 0f);
    }

    void Awake()
    {
        Vida = vidaMaxima;
        cam = Camera.main;
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        murther = FindFirstObjectByType<MurtherVida>();
        volumenSonido = AudioJuego.VolumenEnemigo * 0.18f;       // el Corredor suena bastante más bajo que los demás
        sonido = AudioJuego.Fuente(gameObject, AudioJuego.Clip("Corredor"), true, 0f);
        sonido.Play();
    }

    // Puñetazo de Murther. "sentido" es hacia dónde va el golpe.
    public void RecibirDanio(float cantidad, float sentido)
    {
        if (Muerto) return;
        Vida = Mathf.Max(0f, Vida - cantidad);
        aturdidoT = aturdidoTrasGolpe;
        retrocesoPendiente = retroceso;
        sentidoRetroceso = Mathf.Sign(sentido);
        Debug.Log("Corredor recibe " + cantidad + " % de daño. Vida: " + Vida + " %");
        StopAllCoroutines();
        if (Vida <= 0f) { AlmaEnemigo.Soltar(sprite, 1); StartCoroutine(Morir()); }
        else StartCoroutine(Destello());
    }

    // Al tomar la llave, los enemigos del nivel se deshacen como tinta.
    public void Desaparecer()
    {
        if (Muerto) return;
        StopAllCoroutines();
        sentidoRetroceso = 0f;
        StartCoroutine(Morir());
    }

    IEnumerator Destello()
    {
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            if (sprite != null) sprite.color = Color.Lerp(new Color(1f, 0.25f, 0.25f), Color.white, t / 0.3f);
            yield return null;
        }
        if (sprite != null) sprite.color = Color.white;
    }

    // Se aplasta y se desvanece como una mancha de tinta.
    IEnumerator Morir()
    {
        Muerto = true;
        if (animator != null) animator.speed = 0f;
        Vector3 escala = transform.localScale;
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            float k = t / 0.45f;
            transform.localScale = new Vector3(escala.x * (1f + 0.35f * k), escala.y * (1f - 0.75f * k), escala.z);
            transform.position += Vector3.right * (sentidoRetroceso * 3f * (1f - k) * Time.deltaTime);
            if (sprite != null) sprite.color = new Color(1f, 0.3f, 0.3f, 1f - k);
            if (sonido != null) sonido.volume *= 0.9f;
            yield return null;
        }
        Destroy(gameObject);
    }

    void Update()
    {
        ActualizarSonido();
        if (Muerto) return;

        if (retrocesoPendiente > 0f)
        {
            float paso = Mathf.Min(retrocesoPendiente, 8f * Time.deltaTime);
            transform.position += Vector3.right * (sentidoRetroceso * paso);
            retrocesoPendiente -= paso;
        }
        if (aturdidoT > 0f)                // frenado por el golpe: no avanza ni hace daño
        {
            aturdidoT -= Time.deltaTime;
            if (animator != null) animator.speed = aturdidoT > 0f ? 0.25f : 1f;
            return;
        }

        transform.position += Vector3.right * (direccion * velocidad * Time.deltaTime);
        if (murther != null && !murther.Muerto)
        {
            Vector3 d = murther.transform.position - transform.position;
            if (Mathf.Abs(d.x) < alcance && murther.transform.position.y - suelo < alturaGolpe)
                murther.RecibirDanio(danio, CausaMuerte.Corredor);
        }
        if (cam == null) return;
        float mitad = cam.orthographicSize * cam.aspect + margenFuera;
        if (Mathf.Abs(transform.position.x - cam.transform.position.x) > mitad + 1f
            && Mathf.Sign(transform.position.x - cam.transform.position.x) == direccion)
            Destroy(gameObject);
    }

    // Se oye más fuerte cuanto más cerca está de Murther.
    void ActualizarSonido()
    {
        if (sonido == null || Muerto || murther == null) return;
        float distancia = Mathf.Abs(murther.transform.position.x - transform.position.x);
        sonido.volume = volumenSonido * Mathf.Clamp01(1f - (distancia - 3f) / 16f);
    }
}
