using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Pausa de los niveles: Esc o P en el teclado, o el botón de pausa del control. Detiene el juego y el sonido y
// muestra "Continuar" y "Menú principal". Se crea sola al arrancar: no hay que ponerla en ninguna escena.
public class PausaJuego : MonoBehaviour
{
    public static bool EnPausa { get; private set; }

    GameObject menu;
    Button continuar;
    MurtherController control;
    bool bloqueoAnterior;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Arrancar()
    {
        var go = new GameObject("Pausa");
        DontDestroyOnLoad(go);
        go.AddComponent<PausaJuego>();
    }

    void OnEnable() { SceneManager.sceneLoaded += AlCargar; }
    void OnDisable() { SceneManager.sceneLoaded -= AlCargar; }

    void AlCargar(Scene escena, LoadSceneMode modo)
    {
        if (!EnPausa) return;
        Quitar();
        Time.timeScale = 1f;
    }

    void Update()
    {
        var k = Keyboard.current;
        bool pedir = k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame);
        foreach (var g in Gamepad.all) pedir |= g.startButton.wasPressedThisFrame;
        if (!pedir) return;
        if (EnPausa) Continuar();
        else Pausar();
    }

    void Pausar()
    {
        // Solo dentro de un nivel, y no mientras se ve la llave, la piedra o Murther ha caído.
        control = FindFirstObjectByType<MurtherController>();
        if (control == null || !control.enabled || Time.timeScale <= 0f || ProgresoDelNivel.VideoLlave || PiedraEspejo.Ocupada) return;
        var vida = control.GetComponent<MurtherVida>();
        if (vida != null && vida.Muerto) return;

        EnPausa = true;
        bloqueoAnterior = control.bloqueado;
        control.bloqueado = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        CrearMenu();
    }

    void Continuar()
    {
        if (!EnPausa) return;
        var murther = control;
        bool bloqueo = bloqueoAnterior;
        Quitar();
        Time.timeScale = 1f;
        StartCoroutine(Soltar(murther, bloqueo));
    }

    // Un cuadro después: así el botón con el que se eligió "Continuar" no hace saltar a Murther.
    IEnumerator Soltar(MurtherController murther, bool bloqueo)
    {
        yield return null;
        if (murther != null && !EnPausa) murther.bloqueado = bloqueo;
    }

    void IrAlMenu()
    {
        Quitar();
        Time.timeScale = 1f;
        FlujoFader.Instancia.IrAEscena("MenuPrincipal");
    }

    void Quitar()
    {
        EnPausa = false;
        AudioListener.pause = false;
        if (menu != null) Destroy(menu);
    }

    void CrearMenu()
    {
        menu = new GameObject("Menú de pausa", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        menu.transform.SetParent(transform, false);
        var canvas = menu.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3500;
        var escala = menu.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 1f;

        var velo = new GameObject("Velo", typeof(RectTransform), typeof(Image));
        velo.transform.SetParent(menu.transform, false);
        var rt = (RectTransform)velo.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        velo.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

        Texto(menu.transform, "PAUSA", 110, new Vector2(0f, 220f), new Vector2(800f, 150f));
        continuar = Boton("Continuar", new Vector2(0f, 20f), Continuar);
        Boton("Menú principal", new Vector2(0f, -100f), IrAlMenu);

        // Para elegir con el ratón, las flechas o el control hace falta un EventSystem.
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(menu.transform, false);
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(continuar.gameObject);
    }

    Button Boton(string texto, Vector2 posicion, UnityEngine.Events.UnityAction accion)
    {
        var go = new GameObject("Boton " + texto, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(menu.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = new Vector2(560f, 90f);
        var boton = go.GetComponent<Button>();
        var colores = boton.colors;
        colores.normalColor = new Color(0.09f, 0.09f, 0.11f);
        colores.highlightedColor = colores.selectedColor = new Color(0.38f, 0.34f, 0.28f);
        colores.pressedColor = new Color(0.55f, 0.5f, 0.4f);
        boton.colors = colores;
        boton.onClick.AddListener(accion);
        Texto(go.transform, texto, 44, Vector2.zero, new Vector2(560f, 90f));
        return boton;
    }

    static void Texto(Transform padre, string contenido, int tamano, Vector2 posicion, Vector2 medida)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = posicion;
        rt.sizeDelta = medida;
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = contenido;
        t.fontSize = tamano;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.93f, 0.9f, 0.84f);
        t.raycastTarget = false;
        go.GetComponent<Outline>().effectColor = Color.black;
    }
}
