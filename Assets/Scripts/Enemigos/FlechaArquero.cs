using UnityEngine;

// Flecha del Arquero (Assets/Enemigos/Flecha nivel 2): sale hacia donde estaba Murther al soltarla y
// viaja rápido en línea recta. Si lo alcanza le hace 10 % de daño ("Fecha que golpea Nivel2");
// si no, al salir de la pantalla o clavarse en el piso suena "Flecha que no golpea Nivel2".
public class FlechaArquero : MonoBehaviour
{
    public float velocidad = 17f;
    public float danio = 10f;
    public float largoEnJuego = 3.4f;          // metros (a la escala de Murther y los enemigos)
    public float radioX = 0.9f, radioY = 1.15f;
    public float volumenGolpe = 0.9f, volumenFalla = 0.7f;

    // Ángulo con el que el dibujo apunta su punta (hacia arriba y a la izquierda, en grados).
    const float AnguloPuntaDelDibujo = 153f;

    Vector3 direccion;
    Collider2D[] columnas;
    Bounds plataforma;
    bool hayPlataforma;
    MurtherVida murther;
    Camera cam;
    bool terminada;

    public static FlechaArquero Disparar(Vector3 origen, Vector3 objetivo, float largo = 0f)
    {
        var go = new GameObject("Flecha del Arquero");
        go.transform.position = origen;
        var f = go.AddComponent<FlechaArquero>();
        if (largo > 0.1f) f.largoEnJuego = largo;
        f.direccion = (objetivo - origen);
        f.direccion.z = 0f;
        f.direccion = f.direccion.sqrMagnitude < 0.0001f ? Vector3.down : f.direccion.normalized;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Flecha/FlechaNivel2");
        sr.sortingOrder = 20;
        if (sr.sprite != null)
        {
            // El dibujo ocupa ~71 % del ancho de su imagen: se escala para que la flecha visible mida largoEnJuego.
            float k = f.largoEnJuego / Mathf.Max(0.01f, sr.sprite.bounds.size.x * 0.714f);
            go.transform.localScale = new Vector3(k, k, 1f);
        }
        float angulo = Mathf.Atan2(f.direccion.y, f.direccion.x) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angulo - AnguloPuntaDelDibujo);
        return f;
    }

    void Start()
    {
        volumenGolpe = volumenFalla = AudioJuego.VolumenEnemigo;
        cam = Camera.main;
        murther = FindFirstObjectByType<MurtherVida>();
        // Obstáculos que frenan la flecha: las columnas que caen y la plataforma (el cuerpo entero, no solo su cara de arriba).
        var cols = FindObjectsByType<ColumnaTrampa>(FindObjectsSortMode.None);
        columnas = new Collider2D[cols.Length];
        for (int i = 0; i < cols.Length; i++) columnas[i] = cols[i].GetComponent<Collider2D>();
        var plat = GameObject.Find("Plataforma");
        if (plat != null)
        {
            Bounds b = default; bool primero = true;
            foreach (var r in plat.GetComponentsInChildren<Renderer>(false))
            {
                if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
            }
            if (!primero)
            {
                // El borde inferior es una punta en V: se usa el 65 % de arriba para no frenar flechas que pasan por los lados bajos.
                float alto = b.size.y * 0.65f;
                plataforma = new Bounds(new Vector3(b.center.x, b.max.y - alto * 0.5f, 0f), new Vector3(b.size.x, alto, 100f));
                hayPlataforma = true;
            }
        }
    }

    bool Bloqueada(Vector3 punta)
    {
        if (hayPlataforma && plataforma.Contains(new Vector3(punta.x, punta.y, 0f))) return true;
        foreach (var c in columnas)
            if (c != null && c.enabled && c.OverlapPoint(punta)) return true;
        return false;
    }

    void Update()
    {
        if (terminada) return;
        transform.position += direccion * (velocidad * Time.deltaTime);
        Vector3 punta = transform.position;
        if (Bloqueada(punta)) { Terminar(false); return; }      // choca con una columna o con la plataforma

        if (murther != null && !murther.Muerto)
        {
            Vector3 centro = murther.transform.position + Vector3.up * 0.95f;
            if (Mathf.Abs(punta.x - centro.x) < radioX && Mathf.Abs(punta.y - centro.y) < radioY)
            {
                murther.RecibirDanio(danio, CausaMuerte.Arquero);
                Terminar(true);
                return;
            }
        }

        bool alPiso = punta.y <= 0.05f;
        bool fuera = cam != null && (Mathf.Abs(punta.x - cam.transform.position.x) > cam.orthographicSize * cam.aspect + 2f
                                     || punta.y > cam.transform.position.y + cam.orthographicSize + 2f);
        if (alPiso || fuera) Terminar(false);
    }

    void Terminar(bool golpeo)
    {
        terminada = true;
        var clip = AudioJuego.Clip(golpeo ? "FlechaGolpea" : "FlechaFalla");
        if (golpeo) AudioJuego.Reproducir(clip, volumenGolpe);
        else SonidoQueSeAleja.Soltar(clip, volumenFalla);      // baja mientras la flecha se pierde de vista
        Destroy(gameObject);
    }
}

// El sonido de la flecha fallada se va apagando, como si la flecha se alejara, hasta quedar en silencio.
public class SonidoQueSeAleja : MonoBehaviour
{
    const float Duracion = 2.2f;

    AudioSource fuente;
    float volumen, t;

    public static void Soltar(AudioClip clip, float volumen)
    {
        if (clip == null) return;
        var go = new GameObject("Sonido de flecha que se aleja");
        var s = go.AddComponent<SonidoQueSeAleja>();
        s.volumen = volumen;
        s.fuente = AudioJuego.Fuente(go, clip, false, volumen);
        s.fuente.Play();
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = 1f - Mathf.Clamp01(t / Duracion);
        fuente.volume = volumen * k * k;      // cae rápido al principio y termina suave
        if (t >= Duracion) Destroy(gameObject);
    }
}
