using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

// Cinemática de cómic. Si hay video ("Menú historia nuevo", de la carpeta Menu principal, en su copia MP4 a 1920) se reproduce a pantalla
// completa y al terminar pasa a la siguiente escena; si no, cada panel (imagen o texto temporal) ocupa la
// misma fracción de la duración total. Saltar con el botón o con Escape.
public class CinematicaComic : MonoBehaviour
{
    public float duracionTotal = 90f;
    public string escenaSiguiente = "Controles_Nivel1";
    public Image imagenPanel;
    public Text textoPanel;
    public Text textoTiempo;
    public Sprite[] paginas;           // opcional: páginas del cómic
    public VideoClip video;            // cinemática ya montada con subtítulos
    public RawImage pantallaVideo;     // donde se muestra el video
    public float margenFinal = 3f;     // segundos extra por si el video tarda en arrancar

    float t;
    bool terminando, conVideo;
    VideoPlayer reproductor;

    void Start()
    {
        if (video == null || pantallaVideo == null) return;
        conVideo = true;
        duracionTotal = (float)video.length + margenFinal;
        var textura = new RenderTexture((int)video.width, (int)video.height, 0);
        pantallaVideo.texture = textura;
        pantallaVideo.enabled = true;
        var ajuste = pantallaVideo.GetComponent<AspectRatioFitter>();
        if (ajuste != null) ajuste.aspectRatio = (float)video.width / video.height;
        if (imagenPanel != null) imagenPanel.enabled = false;
        if (textoPanel != null) textoPanel.text = "";
        reproductor = gameObject.AddComponent<VideoPlayer>();
        reproductor.playOnAwake = false;
        reproductor.isLooping = false;
        reproductor.renderMode = VideoRenderMode.RenderTexture;
        reproductor.targetTexture = textura;
        reproductor.audioOutputMode = VideoAudioOutputMode.Direct;
        reproductor.clip = video;
        reproductor.loopPointReached += _ => Saltar();
        reproductor.Play();
    }

    void Update()
    {
        if (terminando) return;
        t += Time.deltaTime;

        bool conImagenes = paginas != null && paginas.Length > 0;
        int paneles = conImagenes ? paginas.Length : TextosJuego.PanelesCinematica.Length;
        int i = Mathf.Clamp((int)(t / duracionTotal * paneles), 0, paneles - 1);
        if (conVideo) { }
        else if (conImagenes)
        {
            imagenPanel.sprite = paginas[i];
            imagenPanel.enabled = true;
            textoPanel.text = "";
        }
        else
        {
            textoPanel.text = TextosJuego.PanelesCinematica[i];
        }

        float total = conVideo ? duracionTotal - margenFinal : duracionTotal;
        int restante = Mathf.CeilToInt(Mathf.Max(0f, total - t));
        textoTiempo.text = (restante / 60) + ":" + (restante % 60).ToString("00");

        // Con control no había forma de saltarla (el botón "Saltar" no queda seleccionado): Start o B.
        var k = Keyboard.current;
        var g = Gamepad.current;
        if ((k != null && k.escapeKey.wasPressedThisFrame)
            || (g != null && (g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame))) Saltar();
        if (t >= duracionTotal) Saltar();
    }

    public void Saltar()
    {
        if (terminando) return;
        terminando = true;
        FlujoFader.Instancia.IrAEscena(escenaSiguiente);
    }
}
