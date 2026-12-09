using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

// Cinemática de derrota según lo que mató a Murther: aparece en cuanto muere. Al terminar (o al saltarla con Esc,
// Start o B) regresa a MenuPrincipal; al recargar las escenas, el progreso empieza de cero.
public class GameOverControlador : MonoBehaviour
{
    public VideoClip videoCorredor;
    public VideoClip videoColumna;
    public VideoClip videoArquero;           // nivel 2: flechas
    public VideoClip videoVentana;           // nivel 2: luz de las ventanas
    public VideoClip videoWendigo;           // nivel 3: mordida del Wendigo
    public float saltarDespuesDe = 1f;
    public string escenaAlTerminar = "MenuPrincipal";

    bool activo, terminado;

    public void Mostrar(CausaMuerte causa)
    {
        if (activo) return;
        activo = true;
        Debug.Log("Game Over: " + causa + " (cinemática y regreso al menú)");
        IntroLogos.SaltarIntro = true;      // regresa directo al menú (sin la intro de Five Star)
        foreach (var g in FindObjectsByType<GeneradorCorredores>(FindObjectsSortMode.None)) g.enabled = false;
        foreach (var g in FindObjectsByType<GeneradorArqueros>(FindObjectsSortMode.None)) g.enabled = false;
        foreach (var g in FindObjectsByType<GeneradorWendigo>(FindObjectsSortMode.None)) g.enabled = false;
        foreach (var l in FindObjectsByType<LuzAtaqueNivel2>(FindObjectsSortMode.None)) l.enabled = false;
        // Callar música, pasos y enemigos: la cinemática trae su propio audio.
        foreach (var fuente in FindObjectsByType<AudioSource>(FindObjectsSortMode.None)) fuente.Stop();
        foreach (var pasos in FindObjectsByType<MurtherAudio>(FindObjectsSortMode.None)) pasos.enabled = false;
        foreach (var corredor in FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None)) corredor.gameObject.SetActive(false);
        foreach (var arquero in FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None)) arquero.gameObject.SetActive(false);
        foreach (var w in FindObjectsByType<EnemigoWendigo>(FindObjectsSortMode.None)) w.gameObject.SetActive(false);
        foreach (var flecha in FindObjectsByType<FlechaArquero>(FindObjectsSortMode.None)) flecha.gameObject.SetActive(false);
        VideoClip clip = videoCorredor;
        if (causa == CausaMuerte.Columna) clip = videoColumna;
        else if (causa == CausaMuerte.Arquero) clip = videoArquero;
        else if (causa == CausaMuerte.Ventana) clip = videoVentana;
        else if (causa == CausaMuerte.Wendigo) clip = videoWendigo;
        // La columna trae un segundo en negro al principio: se salta para que se vea enseguida.
        StartCoroutine(Rutina(clip, causa == CausaMuerte.Columna ? 1.0 : 0.0));
    }

    IEnumerator Rutina(VideoClip clip, double desde)
    {
        if (clip == null)
        {
            Debug.LogError("GameOverControlador: falta asignar el video de Game Over.");
            FlujoFader.Instancia.IrAEscena(escenaAlTerminar);
            yield break;
        }

        // La pantalla de Game Over tapa el juego en el mismo instante de la muerte.
        var textura = new RenderTexture((int)clip.width, (int)clip.height, 0);
        var imagen = CrearPantalla(textura);
        var video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.isLooping = false;
        video.renderMode = VideoRenderMode.RenderTexture;
        video.targetTexture = textura;
        video.audioOutputMode = VideoAudioOutputMode.Direct;
        video.clip = clip;
        video.loopPointReached += _ => terminado = true;
        video.Prepare();
        for (float e = 0f; !video.isPrepared && e < 5f; e += Time.unscaledDeltaTime) yield return null;
        video.time = desde;
        video.Play();
        // Hasta que llega el primer cuadro se ve negro (la textura nueva todavía no tiene imagen).
        for (float e = 0f; video.frame < 0 && e < 1f; e += Time.unscaledDeltaTime) yield return null;
        imagen.color = Color.white;

        float limite = (float)clip.length + 3f;
        for (float t = 0f; !terminado && t < limite; t += Time.unscaledDeltaTime)
        {
            if (t > saltarDespuesDe && SaltarPresionado()) break;
            yield return null;
        }
        FlujoFader.Instancia.IrAEscena(escenaAlTerminar);
    }

    RawImage CrearPantalla(RenderTexture textura)
    {
        var lienzo = new GameObject("PantallaGameOver", typeof(Canvas));
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4000;          // debajo del fundido a negro (5000)

        var negro = new GameObject("Negro", typeof(RectTransform), typeof(Image));
        Estirar(negro, lienzo.transform);
        negro.GetComponent<Image>().color = Color.black;

        var pantalla = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        Estirar(pantalla, lienzo.transform);
        var imagen = pantalla.GetComponent<RawImage>();
        imagen.texture = textura;
        imagen.color = Color.black;
        var ajuste = pantalla.GetComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        ajuste.aspectRatio = (float)textura.width / textura.height;
        return imagen;
    }

    static void Estirar(GameObject go, Transform padre)
    {
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static bool SaltarPresionado()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && k.escapeKey.wasPressedThisFrame)
            || (g != null && (g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame));
    }
}
