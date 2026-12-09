using UnityEngine;

// Alma de un enemigo eliminado: un espíritu gris de rostro hueco que grita, con el borde desgarrado y manchado de tinta.
// Sale de donde cayó, flota un momento y Murther la succiona: se estira hacia él empezando por la cola, se va
// deshaciendo en jirones y se desvanece al entrar en su cuerpo.
public class AlmaEnemigo : MonoBehaviour
{
    const float Flotando = 0.85f;             // segundos que flota antes de que Murther la succione
    const float Succion = 0.75f;              // segundos que tarda en succionarla
    const float Tamano = 2.8f;                // alto del alma en metros

    const int Cuadros = 12;                   // cuadros del movimiento de la cola
    const int Jirones = 16;
    static Sprite[] almas;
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
        if (almas != null && almas[0] != null) return;
        almas = new Sprite[Cuadros];
        for (int i = 0; i < Cuadros; i++) almas[i] = CrearAlma(i * Mathf.PI * 2f / Cuadros);
        jiron = CrearJiron();
    }

    void Vestir()
    {
        fase = Random.Range(0f, 6.28f);
        Preparar();
        cuerpo = gameObject.AddComponent<SpriteRenderer>();
        cuerpo.sprite = almas[0];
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
        cuerpo.sprite = almas[(int)(Time.time * 12f + fase * 2f) % Cuadros];
        t += Time.deltaTime;
        MoverJirones(meta);

        if (t < Flotando)                                     // sale del enemigo y flota
        {
            velocidad *= Mathf.Exp(-2.6f * Time.deltaTime);
            transform.position += (velocidad + new Vector3(Mathf.Sin(t * 6f + fase) * 0.5f, 0.25f, 0f)) * Time.deltaTime;
            salida = transform.position;
            float aparecer = Mathf.SmoothStep(0f, 1f, t / 0.3f);
            float latido = 1f + 0.05f * Mathf.Sin(t * 9f + fase);
            transform.localScale = new Vector3(2f - latido, latido, 1f) * aparecer;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5f + fase) * 7f);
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
        var apunta = Quaternion.FromToRotation(Vector3.up, -(meta - transform.position).normalized);
        transform.rotation = Quaternion.Slerp(Quaternion.identity, apunta, jalon);
        float resto = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, s));   // se desvanece al final
        float distancia = Vector3.Distance(transform.position, meta);
        float largo = Mathf.Min((1f + 0.9f * jalon) * Mathf.Lerp(0.35f, 1f, resto), 0.3f + distancia / (Tamano * 0.5f));
        transform.localScale = new Vector3((1f - 0.55f * s) * Mathf.Lerp(0.2f, 1f, resto), largo, 1f);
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

    // Alma en pena (x de -1 a 1, y de -1.25 a 1.25): la silueta de un espíritu con el borde desgarrado y una cola que
    // serpentea; la cara tiene las cuencas hundidas, lágrimas de tinta y la boca estirada en un grito.
    // Cada tira de la cola: de dónde sale, hasta dónde llega y qué tan gruesa es.
    static readonly Vector2[,] Tiras =
    {
        { new Vector2(0.0f, 0.15f),   new Vector2(0.26f, -1.18f) },
        { new Vector2(-0.22f, 0.12f), new Vector2(-0.34f, -0.74f) },
        { new Vector2(0.22f, 0.12f),  new Vector2(0.5f, -0.5f) },
    };
    static readonly float[] GrosorTira = { 0.42f, 0.22f, 0.18f };

    static Sprite CrearAlma(float momento)
    {
        const int an = 160, al = 200, trozos = 52;
        const float resplandor = 0.16f;
        float pixel = 2f / an;
        var dist = new float[an * al];
        for (int i = 0; i < dist.Length; i++) dist[i] = 9f;

        Circulo(dist, an, al, new Vector2(0f, 0.5f), 0.52f, resplandor);             // cabeza
        Circulo(dist, an, al, new Vector2(0f, 0.14f), 0.44f, resplandor);
        for (int l = 0; l < GrosorTira.Length; l++)
            for (int k = 0; k < trozos; k++)
            {
                float u = k / (trozos - 1f);
                var c = Vector2.Lerp(Tiras[l, 0], Tiras[l, 1], u);
                c.x += Mathf.Sin(momento - u * 7f + l * 1.7f) * 0.15f * u;
                Circulo(dist, an, al, c, GrosorTira[l] * Mathf.Pow(1f - u, 0.8f) + 0.012f, resplandor);
            }
        var px = new Color[an * al];
        var tinta = new Color(0.025f, 0.02f, 0.028f);
        var sombra = new Color(0.09f, 0.085f, 0.105f);
        var gris = new Color(0.31f, 0.3f, 0.34f);
        var palido = new Color(0.68f, 0.67f, 0.68f);
        for (int y = 0; y < al; y++)
            for (int x = 0; x < an; x++)
            {
                float cx = (x + 0.5f) * pixel - 1f, cy = (y + 0.5f - al * 0.5f) * pixel;
                float grano = Mathf.PerlinNoise(cx * 8f + 3f, cy * 8f - momento * 0.15f);
                float d = dist[y * an + x];
                d += (Mathf.PerlinNoise(cx * 13f + 11f, cy * 13f + Mathf.Sin(momento) * 0.4f) - 0.5f) * 0.07f;   // borde roto
                if (d >= resplandor) continue;

                // Cuerpo: pálido en la cabeza y cada vez más oscuro hacia la cola, manchado y achurado con tinta.
                float altura = Mathf.Clamp01((cy + 0.55f) / 1.25f);
                var color = Color.Lerp(sombra, gris, altura * 1.6f);
                color = Color.Lerp(color, palido, Mathf.Clamp01((altura - 0.45f) * 1.8f) * Mathf.Clamp01(-d / 0.22f));
                color = Color.Lerp(color, sombra, Mathf.Clamp01((grano - 0.55f) * 2.2f));
                float raya = Mathf.Repeat((cx * 0.87f + cy * 0.5f) / 0.085f + grano * 0.6f, 1f);
                if (raya < 0.32f && d > -0.2f && (cx > 0.1f || cy < -0.1f)) color = Color.Lerp(color, tinta, 0.8f * Mathf.Clamp01((d + 0.2f) / 0.07f));
                color = Color.Lerp(color, tinta, Mathf.Clamp01((d + 0.045f) / pixel));                  // contorno de tinta

                // Cuencas hundidas, con una sombra alrededor.
                float cuenca = Mathf.Min(Ovalo(cx + 0.2f, cy - 0.55f, 0.13f, 0.16f, -0.6f), Ovalo(cx - 0.2f, cy - 0.55f, 0.13f, 0.16f, 0.6f));
                float abre = 0.035f * Mathf.Sin(momento * 2f);                                          // el grito tiembla
                float boca = Ovalo(cx - 0.012f * Mathf.Sin(cy * 18f), cy - 0.09f + abre, 0.115f, 0.23f + abre, 0f);
                float hueco = Mathf.Min(cuenca, boca);
                hueco += (grano - 0.5f) * 0.035f;
                color = Color.Lerp(color, sombra, Mathf.Clamp01(1f - hueco / 0.09f) * 0.85f);

                // Lágrimas de tinta que escurren de los ojos.
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    float baja = (0.46f - cy) / (lado < 0 ? 0.36f : 0.27f);
                    float centro = lado * 0.23f + Mathf.Sin(cy * 23f + lado) * 0.014f;
                    if (baja > 0f && baja < 1f && Mathf.Abs(cx - centro) < 0.034f * (1f - baja) + 0.006f) color = Color.Lerp(color, tinta, 0.92f);
                }
                color = Color.Lerp(color, tinta, Mathf.Clamp01(0.5f - hueco / pixel));

                // Un punto de luz muerta en el fondo de cada ojo.
                float punto = Mathf.Min(new Vector2(cx + 0.19f, cy - 0.54f).magnitude, new Vector2(cx - 0.19f, cy - 0.54f).magnitude);
                color = Color.Lerp(color, new Color(0.9f, 0.89f, 0.86f), Mathf.Clamp01(1f - punto / 0.032f) * 1.3f);

                color.a = Mathf.Lerp(0.3f, 0.96f, Mathf.Clamp01((cy + 1.1f) / 1.0f));                   // la cola se deshace
                float halo = Mathf.Clamp01(1f - d / resplandor);
                var fuera = new Color(0.55f, 0.54f, 0.6f, halo * halo * 0.5f * color.a);
                px[y * an + x] = Color.Lerp(fuera, color, Mathf.Clamp01(0.5f - d / pixel));
            }
        var tex = new Texture2D(an, al, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px);
        tex.Apply(false);
        return Sprite.Create(tex, new Rect(0, 0, an, al), new Vector2(0.5f, 0.5f), al / Tamano);
    }

    // Distancia aproximada al borde de un óvalo girado.
    static float Ovalo(float x, float y, float rx, float ry, float giro)
    {
        float c = Mathf.Cos(giro), s = Mathf.Sin(giro);
        float a = (x * c + y * s) / rx, b = (y * c - x * s) / ry;
        return (Mathf.Sqrt(a * a + b * b) - 1f) * Mathf.Min(rx, ry);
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

    // Distancia al borde de la figura; solo se recorren los píxeles cercanos al círculo.
    static void Circulo(float[] dist, int an, int al, Vector2 c, float radio, float margen)
    {
        float pixel = 2f / an, alcance = radio + margen;
        int x0 = Mathf.Max(0, (int)((c.x - alcance + 1f) / pixel)), x1 = Mathf.Min(an - 1, (int)((c.x + alcance + 1f) / pixel) + 1);
        int y0 = Mathf.Max(0, (int)((c.y - alcance) / pixel + al * 0.5f)), y1 = Mathf.Min(al - 1, (int)((c.y + alcance) / pixel + al * 0.5f) + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f) * pixel - 1f - c.x, dy = (y + 0.5f - al * 0.5f) * pixel - c.y;
                float d = Mathf.Sqrt(dx * dx + dy * dy) - radio;
                if (d < dist[y * an + x]) dist[y * an + x] = d;
            }
    }
}
