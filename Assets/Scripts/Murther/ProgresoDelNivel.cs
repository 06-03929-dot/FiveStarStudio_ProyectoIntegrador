using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;
using UnityEngine.InputSystem;

// Progreso del nivel: al hacer 100 % de daño a los enemigos aparece la llave de hueso. Con la llave,
// llegar al fondo del lado derecho del mapa lleva al siguiente nivel (con su pantalla de carga).
[RequireComponent(typeof(MurtherController))]
public class ProgresoDelNivel : MonoBehaviour
{
    public float danioParaLlave = 100f;
    public float margenSalida = 2.4f;         // metros antes del borde derecho del fondo
    public float distanciaAparicion = 4.5f;   // la llave cae por delante de Murther

    public bool TieneLlave { get; private set; }
    public bool LlaveSuelta { get; private set; }
    public static bool VideoLlave { get; private set; }       // se está viendo la animación de la llave

    MurtherController control;
    FrascoDeTinta frasco;
    SpriteRenderer fondo;
    Text aviso, indicador;
    float avisoHasta, ultimoAvisoSinLlave = -99f;
    bool cambiando;
    int nivel = 1;
    PiedraEspejo piedras;
    Vector3 posLlave;                          // dónde queda la llave (después de la última columna)

    void Start()
    {
        control = GetComponent<MurtherController>();
        frasco = GetComponent<FrascoDeTinta>();
        var go = GameObject.Find("Fondo");
        if (go != null) fondo = go.GetComponent<SpriteRenderer>();
        CrearTextos();
        string actual = SceneManager.GetActiveScene().name;
        if (actual.StartsWith("Nivel") && int.TryParse(actual.Substring(5), out int n)) nivel = n;
        if (nivel == 1) { PiedraEspejo.Reiniciar(); PlumillaEstado.Reiniciar(); }      // partida nueva
        if (nivel >= 2 && frasco != null) frasco.recargaConL = true;   // niveles 2 y 3: con L se recarga vida gastando tinta
        if (nivel == 3) danioParaLlave = 200f;          // en el nivel 3 la llave aparece con 200 % de daño
        if (nivel == 2)
        {
            danioParaLlave = 150f;                      // en el nivel 2 la llave aparece con 150 % de daño
        }
        piedras = PiedraEspejo.Crear();
    }

    bool otorgandoPlumilla;

    void Update()
    {
        if (cambiando) return;
        RevisarPlumilla();
        if (!LlaveSuelta && !TieneLlave && frasco != null && frasco.DanioHecho >= danioParaLlave) SoltarLlave();

        if (aviso != null)
        {
            var c = aviso.color;
            c.a = Mathf.Clamp01((avisoHasta - Time.unscaledTime) / 0.6f);
            aviso.color = c;
        }

        if (fondo != null && control.enabled && transform.position.x >= fondo.bounds.max.x - margenSalida)
        {
            if (TieneLlave && !PiedraEspejo.Ocupada && !VideoLlave) Avanzar();
            else if (!TieneLlave && Time.unscaledTime - ultimoAvisoSinLlave > 6f)
            {
                ultimoAvisoSinLlave = Time.unscaledTime;
                Mostrar(LlaveSuelta ? "Recoge la llave para pasar" : "Necesitas la llave: derrota enemigos", 3f);
            }
        }
    }

    // Nivel 2: la plumilla se otorga al hacer 200 % de daño a los enemigos con la vida completa (40 %).
    void RevisarPlumilla()
    {
        if (nivel != 2 || otorgandoPlumilla || PlumillaEstado.Tiene || frasco == null) return;
        var vida = GetComponent<MurtherVida>();
        if (vida == null || vida.Muerto) return;
        if (frasco.DanioHecho >= PlumillaEstado.DanioParaConseguirla && vida.Vida >= vida.vidaMaxima - 0.01f)
            StartCoroutine(OtorgarPlumilla());
    }

    // Animación "PlumillaRecogida": Murther se detiene, la plumilla baja a su mano y desde ahí es suya
    // (se conserva para el nivel 3).
    IEnumerator OtorgarPlumilla()
    {
        otorgandoPlumilla = true;
        control.bloqueado = true;
        Mostrar("¡Conseguiste la plumilla!", 4.5f);
        if (control.animator != null) control.animator.SetTrigger("Recoger");
        var pt = GetComponent<PunosDeTinta>();
        const float duracion = 2.38f;                // lo que dura PlumillaRecogida
        for (float t = 0f; t < duracion; t += Time.deltaTime)
        {
            if (pt != null) pt.descensoPlumilla = Mathf.Clamp01(1f - t / (duracion * 0.6f));   // baja en el primer 60 %
            if (t > duracion * 0.6f && !PlumillaEstado.Tiene) PlumillaEstado.Otorgar();
            yield return null;
        }
        PlumillaEstado.Otorgar();
        if (pt != null) pt.descensoPlumilla = 0f;
        control.bloqueado = false;
    }

    void SoltarLlave()
    {
        LlaveSuelta = true;
        // Al lado de la última columna (la más a la derecha), no encima de ella; sin columnas, hacia el fondo derecho.
        float x;
        var columnas = FindObjectsByType<ColumnaTrampa>(FindObjectsSortMode.None);
        if (columnas.Length > 0)
        {
            float maxX = float.MinValue;
            foreach (var c in columnas) maxX = Mathf.Max(maxX, c.transform.position.x);
            x = maxX + 3.2f;
        }
        else x = fondo != null ? Mathf.Lerp(fondo.bounds.min.x, fondo.bounds.max.x, 0.65f) : transform.position.x + 6f;
        if (fondo != null) x = Mathf.Min(x, fondo.bounds.max.x - margenSalida - 1.2f);   // que no pase de nivel sin querer
        posLlave = new Vector3(x, 3.9f, -0.4f);
        var llave = new GameObject("Llave de hueso").AddComponent<LlaveDeHueso>();
        llave.Iniciar(new Vector3(x, 0.95f + 1.4f, -0.4f), this);      // entra un poco más arriba y baja despacio
        Mostrar("¡Apareció la llave!", 3f);
    }

    public void Recoger()
    {
        TieneLlave = true;
        LlaveSuelta = false;
        // Los enemigos de este nivel desaparecen y ya no salen más.
        foreach (var g in FindObjectsByType<GeneradorCorredores>(FindObjectsSortMode.None)) g.enabled = false;
        foreach (var e in FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None)) e.Desaparecer();
        foreach (var g in FindObjectsByType<GeneradorArqueros>(FindObjectsSortMode.None)) g.enabled = false;
        foreach (var e in FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None)) e.Desaparecer();
        foreach (var g in FindObjectsByType<GeneradorWendigo>(FindObjectsSortMode.None)) g.enabled = false;
        foreach (var e in FindObjectsByType<EnemigoWendigo>(FindObjectsSortMode.None)) e.Desaparecer();
        foreach (var l in FindObjectsByType<LuzAtaqueNivel2>(FindObjectsSortMode.None)) l.enabled = false;
        StartCoroutine(PresentarLlave());
        if (indicador != null) indicador.gameObject.SetActive(true);
        Mostrar("Tienes la llave. Ve al fondo, a la derecha", 4.5f);
    }

    // Al tomar la llave: la animación de la llave se ve dentro del escenario, sin su fondo negro, después de la última
    // columna, bajando despacio desde arriba; después la piedra del nivel sale de la ranura de la llave, la cámara
    // se acerca a ella y se ve el reflejo de su enemigo (en el nivel 3, los tres enemigos y al final Murther).
    IEnumerator PresentarLlave()
    {
        var clip = Resources.Load<VideoClip>("Video/AnimacionLlave");
        if (clip != null)
        {
            VideoLlave = true;
            // La animación tiene una parte por piedra: nivel 1 (la llave y la piedra de la puerta), nivel 2 (la segunda
            // piedra) y nivel 3 (la tercera y el despertar de la llave). Cada nivel solo muestra la suya.
            float[] cortes = { 0f, 11.9f, 15.9f, (float)clip.length };
            int i = Mathf.Clamp(nivel - 1, 0, 2);
            yield return ReproducirVideo(clip, cortes[i], cortes[i + 1]);
            VideoLlave = false;
        }
        if (piedras != null) piedras.Otorgar(nivel, new Vector2(0f, 60f));     // la piedra sale del centro de la llave
        else CamaraNivel.Restablecer();
    }

    IEnumerator ReproducirVideo(VideoClip clip, float desde, float hasta)
    {
        float escalaTiempo = Time.timeScale;
        Time.timeScale = 0f;                              // el juego se detiene mientras dura la animación
        bool bloqueo = control.bloqueado;
        control.bloqueado = true;
        var pausadas = new System.Collections.Generic.List<AudioSource>();
        foreach (var f in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (f.isPlaying) { f.Pause(); pausadas.Add(f); }

        var textura = new RenderTexture((int)clip.width, (int)clip.height, 0);
        var go = new GameObject("Animación de la llave");
        var video = go.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;     // sigue aunque el juego esté detenido (timeScale 0)
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = textura;
        video.audioOutputMode = VideoAudioOutputMode.Direct;
        video.clip = clip;
        bool terminado = false;
        video.loopPointReached += _ => terminado = true;
        video.Prepare();
        for (float e = 0f; !video.isPrepared && e < 5f; e += Time.unscaledDeltaTime) yield return null;

        // El video se ve completo y centrado, tal cual la animación, sin su fondo negro: la llave queda sobre el
        // escenario oscurecido (el negro del video es transparente).
        var lienzo = new GameObject("Pantalla animación llave", typeof(Canvas));
        lienzo.transform.SetParent(go.transform, false);
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4000;
        var velo = new GameObject("Velo", typeof(RectTransform), typeof(Image));
        Estirar(velo, lienzo.transform);
        velo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        var pantalla = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        Estirar(pantalla, lienzo.transform);
        var imagen = pantalla.GetComponent<RawImage>();
        imagen.texture = textura;
        var sombreado = Resources.Load<Shader>("Shaders/LlaveSinFondo");
        Material material = null;
        if (sombreado != null) { material = new Material(sombreado); imagen.material = material; }
        var ajuste = pantalla.GetComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        ajuste.aspectRatio = (float)textura.width / textura.height;
        var grupo = pantalla.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        if (desde > 0.01f) video.time = desde;
        video.Play();

        float limite = (hasta - desde) + 4f;
        for (float t = 0f; !terminado && t < limite; t += Time.unscaledDeltaTime)
        {
            float entra = Mathf.Clamp01(t / 0.6f);
            velo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f * entra);
            grupo.alpha = entra;
            if (t > 0.5f && video.time >= hasta - 0.03f) break;
            var k2 = Keyboard.current; var g = Gamepad.current;
            bool saltar = (k2 != null && k2.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame);
            if (t > 1f && saltar) break;
            yield return null;
        }
        // Se desvanece (la piedra sale enseguida del centro de la llave).
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            grupo.alpha = 1f - t / 0.35f;
            velo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f * (1f - t / 0.35f));
            yield return null;
        }
        video.Stop();
        Destroy(go);
        if (material != null) Destroy(material);
        textura.Release();
        foreach (var f in pausadas) if (f != null) f.UnPause();
        control.bloqueado = bloqueo;
        Time.timeScale = escalaTiempo;
    }

    static void Estirar(GameObject go, Transform padre)
    {
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void Avanzar()
    {
        cambiando = true;
        string siguiente = nivel < 3 ? "Controles_Nivel" + (nivel + 1) : "MenuPrincipal";
        control.enabled = false;
        GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        FlujoFader.Instancia.IrAEscena(siguiente);
    }

    public void Mostrar(string texto, float segundos)
    {
        if (aviso == null) return;
        aviso.text = texto;
        avisoHasta = Time.unscaledTime + segundos;
    }

    // Mensaje arriba al centro e indicador de llave debajo del frasco de tinta.
    void CrearTextos()
    {
        var lienzo = new GameObject("HUD Progreso", typeof(Canvas), typeof(CanvasScaler));
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var escala = lienzo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 1f;

        aviso = NuevoTexto(lienzo.transform, "Aviso", 46, TextAnchor.UpperCenter, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(1500f, 70f));
        aviso.color = new Color(0.93f, 0.9f, 0.84f, 0f);
        indicador = NuevoTexto(lienzo.transform, "Llave", 40, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(-30f, -214f), new Vector2(330f, 52f));
        indicador.text = "LLAVE";
        indicador.color = new Color(0.93f, 0.9f, 0.78f);
        indicador.gameObject.SetActive(false);
    }

    static Text NuevoTexto(Transform padre, string nombre, int tamano, TextAnchor alineacion, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = tamano;
        t.fontStyle = FontStyle.Bold;
        t.alignment = alineacion;
        t.raycastTarget = false;
        var borde = go.GetComponent<Outline>();
        borde.effectColor = Color.black;
        borde.effectDistance = new Vector2(3f, -3f);
        return t;
    }
}
