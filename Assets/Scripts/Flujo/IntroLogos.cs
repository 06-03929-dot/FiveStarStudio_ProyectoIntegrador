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

<<<<<<< HEAD
        // Logo de Five Star Studio con estilo de hueso y tinta (dibujado en Unity; el video queda en el proyecto).
        // Cualquier tecla, clic o botón del control lo salta.
        panelNegro.GetComponent<UnityEngine.UI.Image>().color = new Color(0.04f, 0.04f, 0.055f);
        Debug.Log("Intro: mostrando logo de Five Star Studio");
        var logo = LogoFiveStar.Crear(panelNegro.transform);
        yield return null;
        yield return logo.Reproducir(Saltar);
        yield return new WaitForSeconds(0.3f);
        logo.Destruir();
=======
        if (video != null && video.clip != null)
        {
            video.Prepare();
            for (float e = 0f; !video.isPrepared && e < esperaPreparar; e += Time.deltaTime)
                yield return null;

            if (video.isPrepared)
            {
                bool terminado = false;
                video.loopPointReached += _ => terminado = true;
                video.Play();
                yield return Alfa(grupoVideo, 0f, 1f, fundido * 0.3f);   // el video arranca casi de inmediato
                // Cualquier tecla, clic o botón del control salta el logo (antes había que esperarlo completo).
                yield return null;
                for (float t = 0f; !terminado && t < tiempoMaximo && !Saltar(); t += Time.deltaTime)
                    yield return null;
                yield return Alfa(grupoVideo, 1f, 0f, fundido);
                video.Stop();
            }
        }
>>>>>>> 9df3e86d9f47b3e1d215ba669e4784007a3cd755

        // El menú (con su imagen de fondo) aparece debajo mientras el negro se desvanece.
        alTerminar?.Invoke();
        yield return Alfa(panelNegro, 1f, 0f, fundido);
        panelNegro.gameObject.SetActive(false);
    }

    static bool Saltar()
    {
        var k = Keyboard.current;
        var m = Mouse.current;
        var g = Gamepad.current;
        return (k != null && k.anyKey.wasPressedThisFrame)
            || (m != null && m.leftButton.wasPressedThisFrame)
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
