using UnityEngine;

// Columna Dórica que cae desde la parte superior del nivel. Ciclo: espera 3 s arriba (en el último
// segundo tiembla como aviso), baja en 2 s, se queda 1 s en el suelo, sube en 3 s y repite.
// Al golpear el suelo se le abren grietas, que se borran cuando vuelve arriba.
// Si alcanza a Murther mientras baja, lo aplasta. El pivote del objeto es la base de la columna.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class ColumnaTrampa : MonoBehaviour
{
    public enum Fase { Arriba, Bajando, EnSuelo, Subiendo }

    [Header("Tiempos (segundos)")]
    public float esperaArriba = 3f;
    public float tiempoBajada = 2f;
    public float tiempoEnSuelo = 1f;
    public float tiempoSubida = 3f;
    public float desfaseInicial = 0f;     // espera extra solo la primera vez (para alternar columnas)

    [Header("Grietas al caer")]
    public SpriteRenderer grietas;        // sprite delante de la columna, con pivote en su base
    public float tiempoAbrirGrietas = 0.3f;
    public float tiempoBorrarGrietas = 0.8f;

    [Header("Recorrido (altura de la base)")]
    public float alturaArriba = 9.4f;
    public float alturaSuelo = 0f;

    [Header("Aviso")]
    public Transform visual;
    public float avisoDuracion = 1f;
    public float temblor = 0.09f;

    [Header("Aplastamiento")]
    public float mediaAnchuraMurther = 0.45f;
    public float alturaMurther = 1.95f;

    public Fase FaseActual { get; private set; } = Fase.Arriba;

    Rigidbody2D rb;
    AudioSource sonido;
    AudioClip sonidoColumna;
    BoxCollider2D caja;
    MurtherVida murther;
    float t, baseX, grietaT = -1f, borradoT = -1f;
    Vector3 visualBase, escalaGrietas = Vector3.one;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        caja = GetComponent<BoxCollider2D>();
        baseX = transform.position.x;
        transform.position = new Vector3(baseX, alturaArriba, transform.position.z);
        if (visual != null) visualBase = visual.localPosition;
        if (grietas != null)
        {
            escalaGrietas = grietas.transform.localScale;
            grietas.enabled = false;
        }
        t = -desfaseInicial;
    }

    void Start()
    {
        murther = FindFirstObjectByType<MurtherVida>();
        sonidoColumna = AudioJuego.Clip("ColumnaNivel1");              // Musica/Columna nivel1
        sonido = AudioJuego.Fuente(gameObject, null, false, 1f);
    }

    public bool Rota { get; private set; }

    // Ataque del Wendigo: la columna se cuartea como al golpear el suelo, tiembla, se rompe en pedazos y se regenera.
    public void Romper(float regeneraEn)
    {
        if (Rota) return;
        StartCoroutine(RomperYRegenerar(regeneraEn));
    }

    System.Collections.IEnumerator RomperYRegenerar(float regeneraEn)
    {
        Rota = true;
        // El golpe de la cabeza la hace bajar un poco para que se vea y se abren sus grietas (las mismas del suelo).
        float arriba = alturaArriba, abajo = alturaArriba - 3.2f;
        for (float s0 = 0f; s0 < 0.25f; s0 += Time.deltaTime)
        {
            rb.position = new Vector2(baseX, Mathf.Lerp(arriba, abajo, s0 / 0.25f));
            yield return null;
        }
        rb.position = new Vector2(baseX, abajo);
        grietaT = 0f; borradoT = -1f;                                  // se abren las grietas
        for (float s = 0f; s < 0.7f; s += Time.deltaTime)               // tiembla
        {
            if (visual != null) visual.localPosition = visualBase + new Vector3(Mathf.Sin(Time.time * 80f) * temblor * 1.6f, 0f, 0f);
            yield return null;
        }
        var zona = new Bounds(new Vector3(baseX, abajo + 1.5f, 0f), new Vector3(caja.size.x, 3f, 0.5f));
        var piezas = GetComponentsInChildren<Renderer>();
        Material mat = null;
        foreach (var r in piezas) { if (mat == null && !(r is SpriteRenderer)) mat = r.sharedMaterial; r.enabled = false; }
        caja.enabled = false;
        grietaT = -1f; borradoT = -1f;
        Fragmento.Esparcir(zona, mat, 12, 0.5f);
        yield return new WaitForSeconds(regeneraEn);
        // Regenerada: vuelve entera arriba y retoma su ciclo.
        foreach (var r in piezas) if (!(r is SpriteRenderer sr && sr == grietas)) r.enabled = true;
        caja.enabled = true;
        grietaT = -1f; borradoT = -1f;
        if (grietas != null) grietas.enabled = false;
        if (visual != null) visual.localPosition = visualBase;
        rb.position = new Vector2(baseX, arriba);
        FaseActual = Fase.Arriba;
        t = 0f;
        Rota = false;
    }

    void FixedUpdate()
    {
        if (Rota) return;
        t += Time.fixedDeltaTime;
        float y = alturaArriba;
        switch (FaseActual)
        {
            case Fase.Arriba:
                if (t >= esperaArriba) Cambiar(Fase.Bajando);
                break;
            case Fase.Bajando:
                float k = Mathf.Clamp01(t / tiempoBajada);
                y = Mathf.Lerp(alturaArriba, alturaSuelo, k * k);      // acelera como una caída
                RevisarAplastamiento(y);
                if (t >= tiempoBajada) Cambiar(Fase.EnSuelo);
                break;
            case Fase.EnSuelo:
                y = alturaSuelo;
                if (t >= tiempoEnSuelo) Cambiar(Fase.Subiendo);
                break;
            case Fase.Subiendo:
                y = Mathf.Lerp(alturaSuelo, alturaArriba, Mathf.Clamp01(t / tiempoSubida));
                if (t >= tiempoSubida) Cambiar(Fase.Arriba);
                break;
        }
        rb.MovePosition(new Vector2(baseX, y));
    }

    void Update()
    {
        ActualizarGrietas();
        if (visual == null || Rota) return;
        bool avisando = FaseActual == Fase.Arriba && t >= esperaArriba - avisoDuracion;
        float dx = avisando ? Mathf.Sin(Time.time * 70f) * temblor : 0f;
        visual.localPosition = visualBase + new Vector3(dx, 0f, 0f);
    }

    void Cambiar(Fase fase)
    {
        FaseActual = fase;
        t = 0f;
        if (fase == Fase.Bajando) SonarColumna();
        if (fase == Fase.EnSuelo) { grietaT = 0f; borradoT = -1f; }       // golpe contra el suelo
        else if (fase == Fase.Arriba && grietaT >= 0f) borradoT = 0f;     // ya arriba: se cierran
    }

    // El estruendo de la caída: se oye más fuerte cuanto más cerca está Murther.
    void SonarColumna()
    {
        if (sonido == null || sonidoColumna == null) return;
        float distancia = murther != null ? Mathf.Abs(murther.transform.position.x - baseX) : 0f;
        float volumen = Mathf.Clamp01(1f - (distancia - 4f) / 16f) * 0.9f;
        if (volumen > 0.02f) sonido.PlayOneShot(sonidoColumna, volumen);
    }

    // Se abren desde la base hacia arriba en el golpe y se desvanecen al volver a su sitio.
    void ActualizarGrietas()
    {
        if (grietas == null || grietaT < 0f) return;
        grietaT += Time.deltaTime;
        float k = Mathf.Clamp01(grietaT / tiempoAbrirGrietas);
        k = 1f - (1f - k) * (1f - k);
        grietas.enabled = true;
        grietas.transform.localScale = new Vector3(escalaGrietas.x, escalaGrietas.y * Mathf.Lerp(0.2f, 1f, k), escalaGrietas.z);

        float alfa = 1f;
        if (borradoT >= 0f)
        {
            borradoT += Time.deltaTime;
            alfa = 1f - Mathf.Clamp01(borradoT / tiempoBorrarGrietas);
            if (alfa <= 0f) { grietaT = -1f; borradoT = -1f; grietas.enabled = false; return; }
        }
        grietas.color = new Color(1f, 1f, 1f, alfa);
    }

    void RevisarAplastamiento(float baseColumna)
    {
        if (Rota) return;
        if (murther == null || murther.Muerto) return;
        Vector3 p = murther.transform.position;
        float mitad = caja.size.x * 0.5f + mediaAnchuraMurther;
        // Le cae encima: está debajo y la base ya llegó a la altura de su cabeza.
        if (Mathf.Abs(p.x - baseX) < mitad * 0.92f && baseColumna <= p.y + alturaMurther + 0.15f
            && baseColumna > p.y - 0.5f)
            murther.Morir(CausaMuerte.Columna);
    }
}
