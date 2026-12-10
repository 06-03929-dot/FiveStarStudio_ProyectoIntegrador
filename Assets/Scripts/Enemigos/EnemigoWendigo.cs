using System.Collections;
using UnityEngine;

// Wendigo, enemigo del nivel 3. Es una cabeza enorme que merodea DETRÁS del mapa (solo se ve por los huecos del
// dibujo) y alterna dos apariciones:
//  - ronda: va hacia un lado (animación "Derecha" / "Izquierda"); a los 5 s asoma la cabeza por delante del mapa
//    sobre Murther y suelta una mordida hacia abajo (30 % de daño si lo alcanza); luego se esconde otra vez y
//    sigue hacia el lado contrario;
//  - frontal: entra por el orificio de la ventana del nivel ("Frontal") materializándose y, al terminar de atacar,
//    se desvanece: la entrada es el mismo efecto del desvanecido, al revés.
// Tiene 40 % de vida. Solo se le puede golpear cuando está por delante del mapa; los golpes de Murther le quitan
// lo mismo que a los demás enemigos (5 % puñetazo, 20 % puño proyectil, 30 % plumilla, 40 % cabeza).
[RequireComponent(typeof(Animator))]
public class EnemigoWendigo : MonoBehaviour, IEnemigoGolpeable
{
    public float vidaMaxima = 40f;
    public float danioMordida = 30f;
    public float escala = 3.0f;                 // más grande que el Corredor y el Arquero
    public float alturaRonda = 6.3f;            // altura de la cabeza mientras merodea detrás del mapa
    public float velocidadRonda = 3.2f;
    public float esperaAsomar = 5f;             // segundos de ronda antes de asomar y morder
    public float tiempoVulnerable = 1.6f;       // se queda abajo tras morder: ahí se le puede golpear
    public float duracionFrontal = 5f;
    public float tiempoMaterializar = 1.6f;     // lo que tarda en formarse mientras entra por la ventana
    public float tiempoDesvanecer = 1.6f;       // lo que tarda en deshacerse al terminar de atacar
    public Vector2 ventana = new Vector2(-0.5f, 6.2f);   // centro del orificio de la ventana del nivel 3
    public float toleranciaVertical = 4f;
    public float volumenSonido = 0.8f;
    public bool invertirDireccion = true;       // el dibujo de la carpeta "Derecha" mira a la izquierda: así mira hacia donde va
    public int ordenDetras = -105, ordenDelante = -80;
    public float zDetras = 12f, zDelante = 1.8f;      // delante del muro pero detrás de la plataforma y las columnas (z 0.6)

    public static int apariciones;                 // Wendigos que están fuera (asomando o saliendo por la ventana)
    public static bool HayApariciones { get { return apariciones > 0; } }
    bool fuera;
    public static event System.Action Mordio;      // cada vez que suelta una mordida (lo usa la luz de ataque del nivel 3)

    public float Vida { get; private set; }
    public bool Muerto { get; private set; }
    public bool Expuesto { get; private set; }                 // por delante del mapa: se le puede golpear
    public float ToleranciaVertical => toleranciaVertical;
    Transform IEnemigoGolpeable.transform => puntoGolpe;

    // El golpe de Murther se mide contra este punto (el centro de la cabeza); escondido, queda lejísimos.
    Transform puntoGolpe;
    float golpeBajo;

    Animator animator;
    SpriteRenderer sprite;
    MurtherVida murther;
    AudioClip sonidoWendigo, sonidoAtaque;
    AudioSource fuente;
    float centroX = 0f, mitadX = 12f;
    float escalaActual;
    bool enAnimacion;

    void Awake()
    {
        Vida = vidaMaxima;
        animator = GetComponent<Animator>();
        sprite = GetComponent<SpriteRenderer>();
        murther = FindFirstObjectByType<MurtherVida>();
        puntoGolpe = new GameObject("PuntoGolpe").transform;
        puntoGolpe.SetParent(transform, false);
        volumenSonido = AudioJuego.VolumenEnemigo;
        sonidoWendigo = AudioJuego.Clip("SonidoWendigo");
        sonidoAtaque = AudioJuego.Clip("AtaqueWendigo");
        fuente = AudioJuego.Fuente(gameObject, null, false, 1f);
        var fondo = GameObject.Find("Fondo");
        var sr = fondo != null ? fondo.GetComponent<SpriteRenderer>() : null;
        if (sr != null) { centroX = sr.bounds.center.x; mitadX = sr.bounds.extents.x; }
        escalaActual = escala;
        Poner(false);
        sprite.color = new Color(1f, 1f, 1f, 0f);
    }

    ColumnaTrampa[] columnas;
    PlataformaFragil plataformaFragil;
    public float factorFrontal = 1.35f;         // la aparición frontal se ve más grande, como la lateral
    public float volumenAtaque = 1f;
    float EscalaFrontal { get { return escala * factorFrontal; } }
    Bounds plataforma;
    bool hayPlataforma;

    void Start()
    {
        columnas = FindObjectsByType<ColumnaTrampa>(FindObjectsSortMode.None);
        var plat = GameObject.Find("Plataforma");
        if (plat != null)
        {
            bool primero = true;
            foreach (var r in plat.GetComponentsInChildren<Renderer>(false))
            {
                if (primero) { plataforma = r.bounds; primero = false; } else plataforma.Encapsulate(r.bounds);
            }
            hayPlataforma = !primero;
            plataformaFragil = plat.GetComponent<PlataformaFragil>();
            if (plataformaFragil == null) plataformaFragil = plat.AddComponent<PlataformaFragil>();
        }
        StartCoroutine(Ciclo());
    }

    // Mientras cae o está en el suelo alguna columna (su ataque), el Wendigo no ataca.
    bool AtaqueDeColumna()
    {
        foreach (var c in columnas)
            if (c != null && c.gameObject.activeInHierarchy && (c.FaseActual == ColumnaTrampa.Fase.Bajando || c.FaseActual == ColumnaTrampa.Fase.EnSuelo)) return true;
        return false;
    }

    // Si Murther está debajo de la plataforma, devuelve la altura de su cara de arriba (la cabeza no la atraviesa
    // y la mordida no llega); si no hay nada encima, devuelve -1000.
    float TechoSobre(float x, float pies)
    {
        if (plataformaFragil != null && plataformaFragil.Rota) return -1000f;     // rota: ya no protege
        if (hayPlataforma && x >= plataforma.min.x - 0.3f && x <= plataforma.max.x + 0.3f && plataforma.max.y > pies + 1.9f)
            return plataforma.max.y;
        return -1000f;
    }

    // Cuenta al Wendigo como "fuera" mientras asoma o sale por la ventana (la luz de ataque espera a que termine).
    void Salir(bool terminado)
    {
        if (!terminado && !fuera) { fuera = true; apariciones++; }
        else if (terminado && fuera) { fuera = false; apariciones = Mathf.Max(0, apariciones - 1); }
    }

    void OnDestroy() { Salir(true); }

    void LateUpdate()
    {
        sprite.enabled = !LuzAtaqueNivel2.Ejecutando;                  // mientras dura la luz, no se ve
        // El punto de golpe no hereda la escala del sprite: queda en el mundo, a la altura de la cabeza.
        puntoGolpe.position = Expuesto ? new Vector3(transform.position.x, YCentro - golpeBajo, 0f) : new Vector3(transform.position.x, 1000f, 0f);
    }

    // El pivote del dibujo está abajo: "yCentro" es la altura del centro del cuadro (donde se razona todo).
    float Desfase { get { return sprite.sprite != null ? sprite.sprite.bounds.center.y * escalaActual : 0f; } }
    float YCentro { get { return transform.position.y + Desfase; } }
    void Colocar(float x, float yCentro, float z) { transform.position = new Vector3(x, yCentro - Desfase, z); }

    // ───────────── Ciclo ─────────────

    IEnumerator Ciclo()
    {
        yield return new WaitForSeconds(0.5f);
        int dir = Random.value < 0.5f ? -1 : 1;
        while (!Muerto)
        {
            for (int i = 0; i < 2 && !Muerto; i++)
            {
                yield return Ronda(dir);
                while (LuzAtaqueNivel2.Ejecutando || AtaqueDeColumna()) yield return null;      // con la luz o las columnas atacando no sale
                Salir(false);
                yield return AsomarYMorder(dir);
                Salir(true);
                dir = -dir;
            }
            while (LuzAtaqueNivel2.Ejecutando) yield return null;
            Salir(false);
            yield return Frontal();
            Salir(true);
        }
    }

    string Clip(int dir) { return (dir > 0) != invertirDireccion ? "Derecha" : "Izquierda"; }

    float LimiteX(float x) { return Mathf.Clamp(x, centroX - mitadX + 1f, centroX + mitadX - 1f); }

    // Merodea detrás del mapa en una dirección (esperaAsomar segundos).
    IEnumerator Ronda(int dir)
    {
        Poner(false);
        Escalar(escala);
        var cam = Camera.main;
        float mitadPantalla = cam != null ? cam.orthographicSize * cam.aspect : 9.7f;
        float x = LimiteX((cam != null ? cam.transform.position.x : centroX) - dir * (mitadPantalla + 2f));
        Colocar(x, alturaRonda, zDetras);
        animator.Play(Clip(dir), 0, 0f);
        animator.speed = 0f;
        yield return Aparecer(0.4f);
        for (float t = 0f; t < esperaAsomar; t += Time.deltaTime)
        {
            x = LimiteX(x + dir * velocidadRonda * Time.deltaTime);
            float bob = Mathf.Sin(Time.time * 1.6f) * 0.35f;
            Colocar(x, alturaRonda + bob, zDetras);
            yield return null;
        }
    }

    // Se coloca sobre Murther, sale por delante del mapa y muerde hacia abajo.
    IEnumerator AsomarYMorder(int dir)
    {
        if (murther == null) murther = FindFirstObjectByType<MurtherVida>();
        if (murther == null || murther.Muerto) yield break;

        // 1. Detrás del mapa, se desliza hasta quedar sobre Murther.
        Vector3 desde = new Vector3(transform.position.x, 0f, 0f);
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
            Colocar(Mathf.Lerp(desde.x, LimiteX(murther.transform.position.x), k), alturaRonda, zDetras);
            yield return null;
        }

        // 2. Asoma por delante del mapa y baja siguiendo a Murther; se queda quieto un momento antes de morder.
        Poner(true);
        golpeBajo = 1.1f * escala;
        Expuesto = true;
        Sonar();
        float pies = murther.transform.position.y;
        float yMordida = pies + 1.1f + 1.77f * escala;              // con la mandíbula a la altura del pecho de Murther
        float techo = TechoSobre(murther.transform.position.x, pies);
        if (techo > -999f && !(plataformaFragil != null && plataformaFragil.Golpes >= 1)) yMordida = Mathf.Max(yMordida, techo + 1.77f * escala + 0.05f);   // no atraviesa la plataforma (salvo cuando la rompe)   // no atraviesa la plataforma
        float yAsomo = yMordida + 1.6f;
        for (float t = 0f; t < 1.1f; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 1.1f);
            float objetivoX = LimiteX(murther.transform.position.x);
            float x = t < 0.75f ? Mathf.MoveTowards(transform.position.x, objetivoX, 9f * Time.deltaTime) : transform.position.x;
            float temblor = t > 0.75f ? Mathf.Sin(Time.time * 60f) * 0.07f : 0f;
            Colocar(x + temblor, Mathf.Lerp(alturaRonda, yAsomo, k), zDelante);
            yield return null;
        }
        while (AtaqueDeColumna() && !Muerto) yield return null;       // espera a que las columnas terminen su ataque
        float xMordida = transform.position.x;
        pies = murther.transform.position.y;
        yMordida = pies + 1.1f + 1.77f * escala;
        techo = TechoSobre(xMordida, pies);
        if (techo > -999f && !(plataformaFragil != null && plataformaFragil.Golpes >= 1)) yMordida = Mathf.Max(yMordida, techo + 1.77f * escala + 0.05f);   // no atraviesa la plataforma (salvo cuando la rompe)

        // 3. Mordida hacia abajo: la animación trae el golpe de la mandíbula.
        animator.Play(Clip(dir), 0, 0f);
        animator.speed = 1f;
        bool mordido = false, detenido = false;
        float limite = 4f;
        while (limite > 0f)
        {
            limite -= Time.deltaTime;
            float nt = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            // La cabeza baja hasta la altura de la mordida a medida que avanza la animación.
            float bajada = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(nt / 0.45f));
            Colocar(xMordida, Mathf.Lerp(yAsomo, yMordida, bajada), zDelante);
            if (!mordido && nt >= 0.42f)
            {
                mordido = true;
                Morder(xMordida);
            }
            if (!detenido && nt >= 0.55f)
            {
                detenido = true;                       // se queda abajo, vulnerable
                animator.speed = 0f;
                yield return new WaitForSeconds(tiempoVulnerable);
                animator.speed = 1f;
            }
            if (nt >= 0.97f) break;
            yield return null;
        }

        // 4. Terminó de atacar: se desvanece y vuelve a merodear detrás del mapa.
        animator.speed = 0f;
        Expuesto = false;
        yield return Desvanecer(tiempoDesvanecer * 0.7f);
        Poner(false);
    }

    void Morder(float x)
    {
        Mordio?.Invoke();
        if (sonidoAtaque != null) fuente.PlayOneShot(sonidoAtaque, volumenAtaque);      // "Ataque wendigo"
        // Si la cabeza atraviesa una columna, la cuartea y se rompe (luego se regenera).
        foreach (var c in columnas)
            if (c != null && !c.Rota && c.gameObject.activeInHierarchy && Mathf.Abs(c.transform.position.x - x) < 1.0f * escala) c.Romper(8f);
        if (murther == null || murther.Muerto) return;
        // Ataque contra la plataforma (Murther debajo): la primera vez se cuartea y tiembla; la segunda se rompe y la mordida sí lo alcanza.
        if (TechoSobre(murther.transform.position.x, murther.transform.position.y) > -999f && plataformaFragil != null)
        {
            if (plataformaFragil.Golpes >= 1) plataformaFragil.Romper();
            else plataformaFragil.Agrietar();
        }
        if (TechoSobre(murther.transform.position.x, murther.transform.position.y) > -999f) return;     // la plataforma lo protege
        float dx = Mathf.Abs(murther.transform.position.x - x);
        if (dx > 1.1f * escala) return;                                       // alcanzó a apartarse
        float yMandibula = YCentro - 1.77f * escala;
        float pechoMurther = murther.transform.position.y + 1.0f;
        if (pechoMurther < yMandibula - 0.8f) return;                // la mandíbula pasó por debajo (no hay: está en el piso)
        murther.RecibirDanio(danioMordida, CausaMuerte.Wendigo);
    }

    // El ataque frontal también castiga la plataforma: la primera vez se cuartea y tiembla; la segunda se rompe
    // (y si Murther está debajo, le hace el daño de la mordida).
    void GolpearPlataformaFrontal()
    {
        if (sonidoAtaque != null) fuente.PlayOneShot(sonidoAtaque, volumenAtaque);
        if (plataformaFragil == null || !hayPlataforma) return;
        bool debajo = murther != null && !murther.Muerto && TechoSobre(murther.transform.position.x, murther.transform.position.y) > -999f;
        if (plataformaFragil.Rota) return;
        if (plataformaFragil.Golpes >= 1)
        {
            plataformaFragil.Romper();
            if (debajo) murther.RecibirDanio(danioMordida, CausaMuerte.Wendigo);
        }
        else plataformaFragil.Agrietar();
    }

    // Entra por la ventana materializándose, se queda atacando delante del mapa y al final se desvanece.
    IEnumerator Frontal()
    {
        Escalar(EscalaFrontal * 0.5f);
        sprite.color = new Color(1f, 1f, 1f, 0f);
        Poner(true);
        Colocar(ventana.x, ventana.y, zDelante);
        animator.Play("Frontal", 0, 0f);
        animator.speed = 1f;
        Sonar();
        yield return Materializar(tiempoMaterializar);
        golpeBajo = 0f;
        Expuesto = true;
        GolpearPlataformaFrontal();
        for (float t = 0f; t < duracionFrontal; t += Time.deltaTime)
        {
            float bob = Mathf.Sin(Time.time * 2f) * 0.15f;
            Colocar(ventana.x, ventana.y + bob, zDelante);
            yield return null;
        }
        Expuesto = false;
        yield return Desvanecer(tiempoDesvanecer);
        Poner(false);
        yield return new WaitForSeconds(0.8f);
    }

    static readonly Color Espectro = new Color(0.38f, 0.32f, 0.55f);      // tono con el que aparece y se va

    // Humo que se escapa de la cabeza hacia arriba: sale tanto al entrar por la ventana como al desvanecerse.
    void SoltarHumo(float x, float y, float radio = -1f)
    {
        if (radio < 0f) radio = 0.9f * escalaActual;
        var sale = new Vector3(x, y, zDelante) + (Vector3)(Random.insideUnitCircle * radio);
        var hacia = sale + new Vector3(Random.Range(-1f, 1f), Random.Range(1.2f, 2.8f), 0f);
        JironHumo.Soltar(sale, hacia, 0.8f, Random.Range(1.2f, 2.4f), ordenDelante + 1);
    }

    // El desvanecido al revés: entre el mismo humo, la cabeza sale de la ventana y se hace sólida.
    IEnumerator Materializar(float segundos)
    {
        // Primero sale el humo de la ventana, como al desvanecerse, y entre él se va formando la cabeza.
        float radio = 0.9f * EscalaFrontal;
        float siguiente = 0f;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            for (siguiente -= Time.deltaTime; siguiente <= 0f; siguiente += 0.03f) SoltarHumo(ventana.x, ventana.y, radio);
            yield return null;
        }
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            float k = t / segundos, falta = 1f - k;
            Escalar(Mathf.Lerp(EscalaFrontal * 0.5f, EscalaFrontal, Mathf.SmoothStep(0f, 1f, k)));
            float parpadeo = Mathf.PerlinNoise(Time.time * 17f, 0.7f) * falta;
            var color = Color.Lerp(Color.white, Espectro, falta);
            color.a = Mathf.Clamp01(k - parpadeo * 0.5f);
            sprite.color = color;
            Colocar(ventana.x + Mathf.Sin(Time.time * 26f) * 0.14f * falta, ventana.y + 0.9f * falta * falta, zDelante);
            for (siguiente -= Time.deltaTime; siguiente <= 0f && k < 0.9f; siguiente += 0.03f) SoltarHumo(ventana.x, ventana.y, radio);
            yield return null;
        }
        sprite.color = Color.white;
    }

    // Se deshace donde está: se vuelve transparente mientras el humo se le escapa hacia arriba.
    IEnumerator Desvanecer(float segundos)
    {
        float x = transform.position.x, y = YCentro, z = transform.position.z;
        float siguiente = 0f;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            float k = t / segundos;
            float parpadeo = Mathf.PerlinNoise(Time.time * 17f, 0.7f) * k;
            var color = Color.Lerp(Color.white, Espectro, k);
            color.a = Mathf.Clamp01(1f - k - parpadeo * 0.5f);
            sprite.color = color;
            Colocar(x + Mathf.Sin(Time.time * 26f) * 0.14f * k, y + 0.9f * k * k, z);
            for (siguiente -= Time.deltaTime; siguiente <= 0f && k < 0.85f; siguiente += 0.04f) SoltarHumo(x, y);
            yield return null;
        }
        sprite.color = new Color(1f, 1f, 1f, 0f);
    }

    // ───────────── Utilidades ─────────────

    // Detrás del mapa (se ve por los huecos del dibujo) o delante de él.
    void Poner(bool delante)
    {
        sprite.sortingOrder = delante ? ordenDelante : ordenDetras;
        var p = transform.position;
        p.z = delante ? zDelante : zDetras;
        transform.position = p;
    }

    void Escalar(float e)
    {
        escalaActual = e;
        transform.localScale = new Vector3(e, e, 1f);
    }

    IEnumerator Aparecer(float segundos)
    {
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            sprite.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / segundos));
            yield return null;
        }
        sprite.color = Color.white;
    }

    void Sonar() { if (sonidoWendigo != null) fuente.PlayOneShot(sonidoWendigo, volumenSonido); }

    // ───────────── Daño ─────────────

    public void RecibirDanio(float cantidad, float sentido)
    {
        if (Muerto || !Expuesto) return;
        Vida = Mathf.Max(0f, Vida - cantidad);
        Debug.Log("Wendigo recibe " + cantidad + " % de daño. Vida: " + Vida + " %");
        if (Vida <= 0f) { StopAllCoroutines(); AlmaEnemigo.Soltar(sprite, 3); StartCoroutine(Morir()); }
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
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            sprite.color = Color.Lerp(new Color(1f, 0.25f, 0.25f), Color.white, t / 0.3f);
            yield return null;
        }
        sprite.color = Color.white;
    }

    IEnumerator Morir()
    {
        Muerto = true;
        Expuesto = false;
        Salir(true);
        animator.speed = 0f;
        Vector3 e = transform.localScale;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            float k = t / 0.8f;
            transform.localScale = new Vector3(e.x * (1f + 0.25f * k), e.y * (1f - 0.7f * k), e.z);
            transform.position += Vector3.down * (1.2f * k * Time.deltaTime);
            sprite.color = new Color(1f, 0.3f, 0.3f, 1f - k);
            yield return null;
        }
        Destroy(gameObject);
    }
}
