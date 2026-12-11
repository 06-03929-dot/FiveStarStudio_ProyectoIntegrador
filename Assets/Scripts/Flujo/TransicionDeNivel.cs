using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Transición entre niveles (reemplaza "Fondos/De nivel 1 al 2" y "transiciones de nivel 2 al 3"): se ve el castillo
// de "Fondos/castillo" sobre "de tras" con el estilo del juego, y el Murther de verdad sube por él del nivel 1 al 2
// o del 2 al 3. Los textos van con las letras dibujadas del título. Son las escenas Transicion1 y Transicion2
// (las arma Juego > Transiciones de nivel). Se salta con Enter, Espacio, Esc o A / Start del control.
public class TransicionDeNivel : MonoBehaviour
{
    public int indice = 1;                    // 1 = del nivel 1 al 2, 2 = del nivel 2 al 3

    const float PPU = 50f;                    // las imágenes son de 1600x900 px = 32x18 unidades

    // Línea por la que camina Murther por el piso del castillo (su borde de abajo), en píxeles de castillo.jpeg (x, y desde arriba).
    static readonly Vector2[] Camino =
    {
        new Vector2(210f, 688f), new Vector2(540f, 688f), new Vector2(670f, 553f),
        new Vector2(990f, 551f), new Vector2(1095f, 450f), new Vector2(1340f, 448f),
    };

    MurtherController murther;
    Rigidbody2D rb;
    Transform suelo;
    float yPies;                              // origen de Murther - sus pies
    float dSuelo;                             // origen del suelo - su cara de arriba
    Canvas lienzo;
    Image blanco;
    bool saltar, terminando, camina;
    float xFin;
    AudioSource musica;

    static Vector2 Mundo(Vector2 px) { return new Vector2((px.x - 800f) / PPU, (450f - px.y) / PPU); }

    // Altura del camino (mundo) en la posición x (mundo).
    static float AlturaCamino(float x)
    {
        float px = x * PPU + 800f;
        if (px <= Camino[0].x) return Mundo(Camino[0]).y;
        for (int i = 1; i < Camino.Length; i++)
        {
            if (px <= Camino[i].x)
            {
                float k = Mathf.InverseLerp(Camino[i - 1].x, Camino[i].x, px);
                return Mathf.Lerp(Mundo(Camino[i - 1]).y, Mundo(Camino[i]).y, k);
            }
        }
        return Mundo(Camino[Camino.Length - 1]).y;
    }

    // Carga la transición que sigue al nivel "nivelTerminado" (1 o 2). Si no la hay, va directo a "destino".
    public static void Ir(int nivelTerminado, string destino)
    {
        string escena = "Transicion" + nivelTerminado;
        if (Application.CanStreamedLevelBeLoaded(escena)) FlujoFader.Instancia.IrAEscena(escena);
        else FlujoFader.Instancia.IrAEscena(destino);
    }

    string Destino { get { return indice == 1 ? "Controles_Nivel2" : "Controles_Nivel3"; } }

    IEnumerator Start()
    {
        murther = FindFirstObjectByType<MurtherController>();
        var camaraNivel = FindFirstObjectByType<CamaraNivel>();
        if (camaraNivel != null) camaraNivel.enabled = false;
        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 6.2f;      // Murther se ve un poco más pequeño que en el juego (sin tocar su escala: el rig se deforma)
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.backgroundColor = Color.black;
        }
        CrearEscenario();
        CrearLienzo();
        musica = AudioJuego.Fuente(gameObject, AudioJuego.Clip("CruceDeNivel"), false, 0.8f);   // Musica/cruse de nivel
        musica.volume = 0f;
        if (musica.clip != null) musica.Play();                     // suena desde que aparece la animación

        float xIni = Mundo(new Vector2(indice == 1 ? 300f : 760f, 0f)).x;
        xFin = Mundo(new Vector2(indice == 1 ? 800f : 1250f, 0f)).x;
        if (murther != null)
        {
            rb = murther.GetComponent<Rigidbody2D>();
            var mt = murther.transform;
            var s = GameObject.Find("Suelo");
            if (s != null) suelo = s.transform;
            Physics2D.SyncTransforms();
            var cap = murther.GetComponent<Collider2D>();
            yPies = mt.position.y - cap.bounds.min.y;
            var sc = suelo != null ? suelo.GetComponent<Collider2D>() : null;
            if (sc != null) dSuelo = suelo.position.y - sc.bounds.max.y;
            Colocar(xIni);
            murther.usarEntradaExterna = true;
            murther.entradaExterna = 0f;
            camina = true;
        }
        yield return Esperar(0.8f);
        if (murther != null) murther.entradaExterna = 0.55f;

        if (indice == 1)
        {
            StartCoroutine(Texto("Titulo/Transicion1a", 0.4f, 2.4f));
            yield return Esperar(3.4f);
            StartCoroutine(Texto("Titulo/Transicion1b", 0.4f, 2.6f));
            yield return Esperar(3.6f);
        }
        else
        {
            StartCoroutine(Texto("Titulo/Transicion2", 0.4f, 3.4f));
            yield return Esperar(3.4f);
            yield return Esperar(2.6f);
            yield return Destello();
        }
        Terminar();
    }

    // Pone a Murther (y el suelo bajo sus pies) sobre la línea del castillo en x.
    void Colocar(float x)
    {
        float pies = AlturaCamino(x);
        rb.position = new Vector2(x, pies + yPies);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        murther.transform.position = new Vector3(x, pies + yPies, 0f);
        if (suelo != null) suelo.position = new Vector3(x, pies + dSuelo, suelo.position.z);
    }

    // La cámara va con Murther, de cerca, sobre el piso del castillo.
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null || murther == null) return;
        float x = murther.transform.position.x;
        var p = cam.transform.position;
        float y = AlturaCamino(x) + 1.4f;
        float k = 1f - Mathf.Exp(-6f * Time.deltaTime);
        cam.transform.position = new Vector3(Mathf.Lerp(p.x, x, k), Mathf.Lerp(p.y, y, k), -10f);
    }

    // Murther camina en horizontal; su altura (y el suelo bajo él) la marca la línea del castillo.
    void FixedUpdate()
    {
        if (!camina || rb == null) return;
        float x = rb.position.x;
        if (x >= xFin && murther.entradaExterna != 0f) murther.entradaExterna = 0f;
        float pies = AlturaCamino(x);
        rb.position = new Vector2(x, pies + yPies);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
        if (suelo != null) suelo.position = new Vector3(x, pies + dSuelo, suelo.position.z);
    }

    // Fondo negro + castillo + brillo de las ventanas, con los colores del juego.
    void CrearEscenario()
    {
        // Se quita lo que quede del nivel (fondos, columnas, paredes); quedan Murther, el suelo y las luces.
        foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) Destroy(sr.gameObject);
        foreach (var w in new[] { "ParedIzquierda", "ParedDerecha" }) { var g = GameObject.Find(w); if (g != null) Destroy(g); }

        Capa("Titulo/TransCastillo", 4f, -10, false);
        Capa("Titulo/TransBrillo", 3f, -5, true);
    }

    void Capa(string recurso, float z, int orden, bool aditivo)
    {
        var tex = Resources.Load<Texture2D>(recurso);
        if (tex == null) return;
        var go = new GameObject(recurso);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / 32f);
        sr.sortingOrder = orden;
        go.transform.position = new Vector3(0f, 0f, z);
        if (aditivo)
        {
            var sh = Shader.Find("Legacy Shaders/Particles/Additive");
            if (sh != null) sr.material = new Material(sh);
        }
    }

    // Espera "segundos" o hasta que el jugador salte la transición.
    IEnumerator Esperar(float segundos)
    {
        for (float t = 0f; t < segundos && !saltar; t += Time.deltaTime)
        {
            var k = Keyboard.current;
            var g = Gamepad.current;
            if (t > 0.3f && ((k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                                           || k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
                             || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame))))
                saltar = true;
            yield return null;
        }
    }

    void Terminar()
    {
        if (terminando) return;
        terminando = true;
        camina = false;
        if (murther != null) murther.entradaExterna = 0f;
        FlujoFader.Instancia.IrAEscena(Destino, 1.4f);      // la música se apaga despacio junto con la imagen
    }

    void Update()
    {
        if (saltar && !terminando) Terminar();
        if (musica != null)
            musica.volume = Mathf.MoveTowards(musica.volume, terminando ? 0f : 0.8f, Time.deltaTime * (terminando ? 0.8f / 1.3f : 0.8f / 0.6f));
    }

    void CrearLienzo()
    {
        var go = new GameObject("Textos de transicion", typeof(Canvas), typeof(CanvasScaler));
        lienzo = go.GetComponent<Canvas>();
        lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
        lienzo.sortingOrder = 100;
        var esc = go.GetComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1920f, 1080f);
        esc.matchWidthOrHeight = 0.5f;
        var b = new GameObject("Destello", typeof(RectTransform), typeof(Image));
        b.transform.SetParent(go.transform, false);
        var rt = (RectTransform)b.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        blanco = b.GetComponent<Image>();
        blanco.color = new Color(0.96f, 0.95f, 0.92f, 0f);
        blanco.raycastTarget = false;
    }

    // Un texto con las letras del título: aparece abajo, se queda y se va.
    IEnumerator Texto(string recurso, float entra, float dura)
    {
        var dibujo = Resources.Load<Texture2D>(recurso);
        if (dibujo == null) yield break;
        var go = new GameObject("Texto", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(lienzo.transform, false);
        go.transform.SetAsFirstSibling();
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        float escala = 0.6f;
        rt.sizeDelta = new Vector2(dibujo.width * escala, dibujo.height * escala);
        var img = go.GetComponent<RawImage>();
        img.texture = dibujo;
        img.raycastTarget = false;
        for (float t = 0f; t < entra + dura + entra; t += Time.deltaTime)
        {
            float a = Mathf.Clamp01(t / entra) * Mathf.Clamp01((entra + dura + entra - t) / entra);
            img.color = new Color(1f, 1f, 1f, a);
            rt.anchoredPosition = new Vector2(0f, 70f - (1f - Mathf.Clamp01(t / (entra * 2f))) * 18f);
            yield return null;
        }
        Destroy(go);
    }

    IEnumerator Destello()
    {
        for (float t = 0f; t < 0.5f && !saltar; t += Time.deltaTime)
        {
            blanco.color = new Color(0.96f, 0.95f, 0.92f, Mathf.Clamp01(t / 0.5f));
            yield return null;
        }
        blanco.color = new Color(0.96f, 0.95f, 0.92f, 1f);
    }
}
