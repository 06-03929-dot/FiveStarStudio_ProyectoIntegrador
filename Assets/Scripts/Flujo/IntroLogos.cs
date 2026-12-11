using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Video;

// Intro: logo de Five Star Studio sobre fondo oscuro y, al terminar, avisa al menú.
public class IntroLogos : MonoBehaviour
{
    public VideoPlayer video;
    public CanvasGroup grupoVideo;
    public CanvasGroup panelNegro;
    public float fundido = 0.6f;
    public float esperaPreparar = 5f;
    public float tiempoMaximo = 20f;
    public Action alTerminar;
    public static bool SaltarIntro;      // al volver por Game Over se va directo al menú, sin la intro de Five Star

    IEnumerator Start()
    {
        if (SaltarIntro)      // tras morir se vuelve directo al menú, sin el logo
        {
            SaltarIntro = false;
            grupoVideo.alpha = 0f;
            panelNegro.gameObject.SetActive(false);
            alTerminar?.Invoke();
            yield break;
        }
        grupoVideo.alpha = 0f;
        panelNegro.alpha = 1f;
        yield return null;

        // Logo de Five Star Studio con estilo de hueso y tinta (dibujado en Unity; el video queda en el proyecto).
        // Se salta con Enter, Espacio, Esc o A / Start del control (un clic no, para no saltarlo sin querer).
        panelNegro.GetComponent<UnityEngine.UI.Image>().color = new Color(0.04f, 0.04f, 0.055f);
        Debug.Log("Intro: mostrando logo de Five Star Studio");
        var logo = LogoFiveStar.Crear(panelNegro.transform);
        yield return null;
        yield return logo.Reproducir(Saltar);
        yield return new WaitForSeconds(0.3f);
        logo.Destruir();

        // El menú (con su imagen de fondo) aparece debajo mientras el negro se desvanece.
        alTerminar?.Invoke();
        yield return Alfa(panelNegro, 1f, 0f, fundido);
        panelNegro.gameObject.SetActive(false);
    }

    // Al terminar los créditos: el negro cubre la pantalla, sale el logo y debajo ya está el menú.
    public IEnumerator LogoTrasCreditos(Action alCubrir, Action alTerminarLogo)
    {
        panelNegro.gameObject.SetActive(true);
        panelNegro.transform.SetAsLastSibling();
        panelNegro.GetComponent<UnityEngine.UI.Image>().color = new Color(0.04f, 0.04f, 0.055f);
        yield return Alfa(panelNegro, 0f, 1f, fundido);
        alCubrir?.Invoke();
        var logo = LogoFiveStar.Crear(panelNegro.transform);
        yield return null;
        yield return logo.Reproducir(Saltar);
        yield return new WaitForSeconds(0.3f);
        logo.Destruir();
        alTerminarLogo?.Invoke();
        yield return Alfa(panelNegro, 1f, 0f, fundido);
        panelNegro.gameObject.SetActive(false);
    }

    static bool Saltar()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                              || k.spaceKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame))
            || (g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame));
    }

    static IEnumerator Alfa(CanvasGroup g, float a, float b, float dur)
    {
        // Tope por cuadro: si la carga inicial produce un cuadro muy largo, el fundido no se salta.
        for (float t = 0f; t < dur; t += Mathf.Min(Time.deltaTime, 1f / 30f))
        {
            g.alpha = Mathf.Lerp(a, b, t / dur);
            yield return null;
        }
        g.alpha = b;
    }
}
