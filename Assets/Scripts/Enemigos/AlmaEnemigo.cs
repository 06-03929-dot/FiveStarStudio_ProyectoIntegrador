using UnityEngine;

// Alma de un enemigo eliminado: el fantasma dibujado por el equipo ("Enemigos/Fantasmas", recortado en
// Resources/Almas/Fantasma). Sale de donde cayó con la cola hacia Murther, flota un momento y Murther la succiona
// empezando por la cola: se estira hacia él, se va deshaciendo en jirones de humo y la cabeza entra al final.
public class AlmaEnemigo : MonoBehaviour
{
    const float Flotando = 0.85f;             // segundos que flota antes de que Murther la succione
    const float Succion = 0.75f;              // segundos que tarda en succionarla
    const float Largo = 3.4f;                 // largo del fantasma en metros
    const int Jirones = 16;
    static Sprite fantasma;
    static Sprite jiron;

    Transform murther;
    SpriteRenderer cuerpo;
    Vector3 velocidad, salida;
    float t, fase, siguienteJiron;
    float espera;                             // las almas de un mismo enemigo no salen todas a la vez

    readonly SpriteRenderer[] humo = new SpriteRenderer[Jirones];
    readonly Vector3[] humoDesde = new Vector3[Jirones];
    readonly float[] humoEdad = new float[Jirones];
    int humoSiguiente;

    // "enemigo" marca dónde cayó; "cuantas" almas suelta.
    public static void Soltar(SpriteRenderer enemigo, int cuantas)
    {
        var vida = FindFirstObjectByType<MurtherVida>();
        if (vida == null || vida.Muerto || enemigo == null) return;
        Vector3 origen = enemigo.bounds.center;
        origen.z = vida.transform.position.z - 1.4f;          // por delante del escenario
        for (int i = 0; i < cuantas; i++)
        {
            var go = new GameObject("Alma");
            go.transform.position = origen;
            var a = go.AddComponent<AlmaEnemigo>();
            a.murther = vida.transform;
            a.espera = i * 0.2f;
            float lado = cuantas == 1 ? 0f : Mathf.Lerp(-1f, 1f, i / (float)(cuantas - 1));
            a.velocidad = new Vector3(lado * 3f + Random.Range(-0.4f, 0.4f), Random.Range(2.4f, 3.2f), 0f);
            a.Vestir();
        }
    }

    // Mancha de humo redonda y difusa (también la usa el Wendigo).
    public static Sprite Jiron { get { Preparar(); return jiron; } }

    // Dibuja los cuadros una sola vez (al empezar el nivel, para que no haya un tirón al primer enemigo).
    public static void Preparar()
    {
        if (fantasma != null && jiron != null) return;
        var dibujo = Resources.Load<Texture2D>("Almas/Fantasma");
        // El pivote va en la punta de la cola (a la derecha del dibujo): es lo que Murther succiona primero.
        if (dibujo != null) fantasma = Sprite.Create(dibujo, new Rect(0, 0, dibujo.width, dibujo.height), new Vector2(0.96f, 0.5f), dibujo.width / Largo);
        jiron = CrearJiron();
    }

    void Vestir()
    {
        fase = Random.Range(0f, 6.28f);
        Preparar();
        cuerpo = gameObject.AddComponent<SpriteRenderer>();
        cuerpo.sprite = fantasma;
        cuerpo.sortingOrder = 40;
        transform.localScale = Vector3.zero;
        for (int i = 0; i < Jirones; i++)
        {
            humo[i] = new GameObject("Jiron de alma").AddComponent<SpriteRenderer>();
            humo[i].sprite = jiron;
            humo[i].sortingOrder = 39;
            humo[i].enabled = false;
        }
    }

    void OnDestroy()
    {
        foreach (var j in humo) if (j != null) Destroy(j.gameObject);
    }

    void Update()
    {
        if (espera > 0f) { espera -= Time.deltaTime; if (espera > 0f) return; }
        if (murther == null) { Destroy(gameObject); return; }
        Vector3 meta = murther.position + new Vector3(0f, 1f, 0f);
        meta.z = transform.position.z;
        t += Time.deltaTime;
        MoverJirones(meta);

        if (t < Flotando)                                     // sale del enemigo y flota
        {
            velocidad *= Mathf.Exp(-2.6f * Time.deltaTime);
            transform.position += (velocidad + new Vector3(Mathf.Sin(t * 6f + fase) * 0.5f, 0.25f, 0f)) * Time.deltaTime;
            salida = transform.position;
            float aparecer = Mathf.SmoothStep(0f, 1f, t / 0.3f);
            float latido = 1f + 0.06f * Mathf.Sin(t * 9f + fase);
            transform.localScale = new Vector3(latido, 2f - latido, 1f) * aparecer;
            Mirar(meta - transform.position, Mathf.Sin(t * 5f + fase) * 8f);
            cuerpo.color = new Color(1f, 1f, 1f, aparecer);
            return;
        }

        // Succión: cada vez más rápido, en un remolino que se cierra sobre Murther.
        float s = Mathf.Clamp01((t - Flotando) / Succion);
        float k = s * s;
        Vector3 recta = meta - salida;
        Vector3 dir = recta.sqrMagnitude > 0.01f ? recta.normalized : Vector3.down;
        var costado = new Vector3(-dir.y, dir.x, 0f);
        transform.position = Vector3.Lerp(salida, meta, k) + costado * (Mathf.Sin(s * Mathf.PI * 3f) * 0.55f * (1f - s) * s * 2f);

        // La cola apunta a Murther y el cuerpo se alarga y se adelgaza, como si lo jalaran.
        float jalon = Mathf.SmoothStep(0f, 1f, s * 2.5f);
        Mirar(meta - transform.position, 0f);
        float resto = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, s));   // se desvanece al final
        float distancia = Vector3.Distance(transform.position, meta);
        float largo = (1f + 0.9f * jalon) * Mathf.Lerp(0.25f, 1f, resto);
        transform.localScale = new Vector3(largo, (1f - 0.55f * s) * Mathf.Lerp(0.2f, 1f, resto), 1f);
        cuerpo.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.25f, 1f, 1f - k) * Mathf.Clamp01(resto * 2f));

        if (s < 1f)
        {
            siguienteJiron -= Time.deltaTime;
            if (siguienteJiron <= 0f) { siguienteJiron = 0.035f; SoltarJiron(); }
        }
        else
        {
            cuerpo.enabled = false;
            if (t > Flotando + Succion + 0.4f) Destroy(gameObject);   // espera a que entren los últimos jirones
        }
    }

    // En el dibujo la cola queda a la derecha: se voltea para que la cola apunte siempre hacia Murther.
    void Mirar(Vector3 hacia, float inclinacion)
    {
        if (hacia.sqrMagnitude < 0.0001f) return;
        bool derecha = hacia.x > 0f;
        cuerpo.flipX = !derecha;
        float angulo = Mathf.Atan2(hacia.y, Mathf.Abs(hacia.x)) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, (derecha ? angulo : -angulo) + inclinacion);
    }

    void SoltarJiron()
    {
        int i = humoSiguiente++ % Jirones;
        humoDesde[i] = transform.position + (Vector3)(Random.insideUnitCircle * 0.55f * (1f - 0.5f * (t - Flotando) / Succion));
        humoEdad[i] = 0f;
        humo[i].enabled = true;
        humo[i].transform.position = humoDesde[i];
    }

    void MoverJirones(Vector3 meta)
    {
        for (int i = 0; i < Jirones; i++)
        {
            if (!humo[i].enabled) continue;
            humoEdad[i] += Time.deltaTime / 0.35f;
            float e = humoEdad[i];
            if (e >= 1f) { humo[i].enabled = false; continue; }
            Vector3 antes = humo[i].transform.position;
            humo[i].transform.position = Vector3.Lerp(humoDesde[i], meta, e * e);
            Vector3 paso = humo[i].transform.position - antes;
            if (paso.sqrMagnitude > 0.0001f) humo[i].transform.rotation = Quaternion.FromToRotation(Vector3.up, paso.normalized);
            humo[i].transform.localScale = new Vector3(0.7f - 0.55f * e, 1f + 1.2f * e, 1f);
            humo[i].color = new Color(0.24f, 0.23f, 0.27f, 0.85f * (1f - e));
        }
    }

    static Sprite CrearJiron()
    {
        const int n = 32;
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                float v = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                px[y * n + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(v * 1.8f));
            }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 0.45f);
    }
}
