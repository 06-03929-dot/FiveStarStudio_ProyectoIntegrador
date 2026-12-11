using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuPrincipalUI : MonoBehaviour
{
    public IntroLogos intro;
    public GameObject panelMenu;
    public GameObject panelCreditos;
    public GameObject panelSalir;
    public AudioSource musicaMenu;
    public string escenaCinematica = "Cinematica";

    bool iniciando;
    bool mostrandoLogo;       // el logo de Five Star tras los créditos (Esc no debe hacer otra cosa)

    void Awake()
    {
        // Título dibujado por el equipo, en color hueso (si faltara la imagen, letras de hueso por código).
        foreach (var texto in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (texto.text == "MURTHER IN THE LIMBO") { PonerTitulo(texto); break; }
        PonerNombreDibujado("Iniciar Juego", "BotonIniciar");
        PonerNombreDibujado("Créditos", "BotonCreditos");
        PonerNombreDibujado("Cerrar Juego", "BotonCerrar");
        panelMenu.SetActive(false);
        panelCreditos.SetActive(false);
        panelSalir.SetActive(false);
        panelCreditos.AddComponent<CreditosRodantes>().menu = this;      // los créditos suben como en una película
        // Canción del menú: empieza al terminar la intro del logo y se repite.
        if (musicaMenu != null && musicaMenu.clip == null)
        {
            musicaMenu.clip = AudioJuego.Clip("Menu");
            musicaMenu.loop = true;
            musicaMenu.volume = 0.7f;
        }
        intro.alTerminar = () =>
        {
            if (CreditosRodantes.AlLlegarAlMenu)      // se acaba de terminar el juego
            {
                CreditosRodantes.AlLlegarAlMenu = false;
                panelCreditos.SetActive(true);
                Seleccionar(panelCreditos);
                return;
            }
            panelMenu.SetActive(true);
            Seleccionar(panelMenu);
            if (musicaMenu != null && musicaMenu.clip != null) musicaMenu.Play();
        };
    }

    // "MURTHER" es el dibujo de "Menu principal/menu letras.png" e "IN THE LIMBO" está armado con sus mismos trazos.
    static void PonerTitulo(Text texto)
    {
        var dibujo = Resources.Load<Texture2D>("Titulo/TituloJuego");
        if (dibujo == null) { TituloMenu.Aplicar(texto); return; }
        texto.enabled = false;
        var go = new GameObject("Titulo dibujado", typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(texto.transform.parent, false);
        rt.sizeDelta = new Vector2(860f, 860f * dibujo.height / dibujo.width);
        rt.anchoredPosition = new Vector2(0f, 378f);
        var imagen = go.GetComponent<RawImage>();
        imagen.texture = dibujo;
        imagen.raycastTarget = false;
    }

    // Los botones principales llevan su nombre con las mismas letras dibujadas del título (Resources/Titulo/Boton*).
    void PonerNombreDibujado(string etiqueta, string recurso)
    {
        var dibujo = Resources.Load<Texture2D>("Titulo/" + recurso);
        if (dibujo == null || panelMenu == null) return;
        foreach (var texto in panelMenu.GetComponentsInChildren<Text>(true))
        {
            if (texto.text != etiqueta) continue;
            texto.enabled = false;
            var go = new GameObject("Nombre dibujado", typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(texto.transform.parent, false);
            rt.SetSiblingIndex(texto.transform.GetSiblingIndex() + 1);
            const float escala = 0.46f, altoLetras = 135f;          // mismo tamaño de letra en los tres (la tilde va arriba)
            rt.sizeDelta = new Vector2(dibujo.width * escala, dibujo.height * escala);
            rt.anchoredPosition = new Vector2(0f, -(dibujo.height - altoLetras) * escala * 0.5f);
            var imagen = go.GetComponent<RawImage>();
            imagen.texture = dibujo;
            imagen.raycastTarget = false;
            var trazo = texto.transform.parent.Find("Trazo de plumilla");
            if (trazo != null) trazo.SetAsLastSibling();               // la línea de la plumilla sigue encima del nombre
            return;
        }
    }

    void Update()
    {
        // Esc (teclado) o B / Círculo (control): cerrar la ventana de salida o volver de Créditos.
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool atras = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
        if (atras && !mostrandoLogo)
        {
            if (panelSalir.activeSelf) CancelarSalir();
            else if (panelCreditos.activeSelf) VolverDeCreditos();
        }

        // Si el ratón quitó la selección, el primer movimiento con flechas o control la recupera.
        var es = EventSystem.current;
        bool navega = (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.25f || g.dpad.ReadValue().sqrMagnitude > 0.25f))
                      || (k != null && (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame
                                        || k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame));
        if (navega && es != null && (es.currentSelectedGameObject == null || !es.currentSelectedGameObject.activeInHierarchy))
            Seleccionar(panelSalir.activeSelf ? panelSalir : panelCreditos.activeSelf ? panelCreditos : panelMenu);
    }

    public void IniciarJuego()
    {
        if (iniciando) return;      // evita reiniciar el fundido con doble clic
        iniciando = true;
        FlujoFader.Instancia.IrAEscena(escenaCinematica);
    }

    public void AbrirCreditos()
    {
        FlujoFader.Instancia.Transicion(() => { panelMenu.SetActive(false); panelCreditos.SetActive(true); Seleccionar(panelCreditos); });
    }

    // Los créditos llegaron al final solos: sale el logo de Five Star Studio y luego el menú.
    public void TerminarCreditos()
    {
        if (mostrandoLogo) return;
        if (intro == null) { VolverDeCreditos(); return; }
        mostrandoLogo = true;
        intro.StartCoroutine(intro.LogoTrasCreditos(
            () => { panelCreditos.SetActive(false); panelMenu.SetActive(true); },
            () => { mostrandoLogo = false; Seleccionar(panelMenu); }));
    }

    public void VolverDeCreditos()
    {
        FlujoFader.Instancia.Transicion(() => { panelCreditos.SetActive(false); panelMenu.SetActive(true); Seleccionar(panelMenu); });
    }

    public void PedirSalir()
    {
        panelSalir.SetActive(true);
        // Por seguridad, la opción marcada al abrir es "Cancelar".
        var no = panelSalir.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name.EndsWith(" No"));
        Seleccionar(panelSalir, no);
    }

    public void CancelarSalir()
    {
        panelSalir.SetActive(false);
        Seleccionar(panelMenu);
    }

    public void ConfirmarSalir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Sin un botón seleccionado, el EventSystem no puede navegar con el control ni con las flechas.
    static void Seleccionar(GameObject panel, Selectable preferido = null)
    {
        var es = EventSystem.current;
        if (es == null || panel == null) return;
        var destino = preferido != null ? preferido : panel.GetComponentsInChildren<Selectable>(false).FirstOrDefault(s => s.interactable);
        es.SetSelectedGameObject(null);
        if (destino != null) es.SetSelectedGameObject(destino.gameObject);
    }
}
