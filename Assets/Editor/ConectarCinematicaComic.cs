using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Conecta "Menú con subtítulos" (Assets/Menu principal) en la escena Cinematica, en lugar de los textos
// "[Cómic] Página N". Menú: Juego > Cinemática - Menú con subtítulos. Es repetible.
public static class ConectarCinematicaComic
{
    const string RutaVideo = "Assets/Menu principal/Menú con subtítulos.mov";

    [MenuItem("Juego/Cinemática - Menú con subtítulos")]
    public static void Ejecutar()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("Detén el modo Play antes de ejecutar esta herramienta."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.OpenScene("Assets/Scenes/Cinematica.unity", OpenSceneMode.Single);
        var cine = Object.FindFirstObjectByType<CinematicaComic>();
        if (cine == null) { Debug.LogError("Cinematica no tiene el controlador."); return; }
        Conectar(cine);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("Cinemática: \"Menú con subtítulos\" conectado (" + (cine.video != null ? cine.video.length.ToString("0") + " s" : "sin video") + ").");
    }

    // También la usa ConstruirFlujoDelJuego al rehacer la escena.
    public static void Conectar(CinematicaComic cine)
    {
        var clip = AssetDatabase.LoadAssetAtPath<VideoClip>(RutaVideo);
        if (clip == null) { Debug.LogError("Falta el video " + RutaVideo); return; }
        cine.video = clip;

        var lienzo = cine.imagenPanel != null ? cine.imagenPanel.transform.parent : null;
        if (lienzo == null) return;
        var viejo = lienzo.Find("Video");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        var go = new GameObject("Video", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
        var rt = (RectTransform)go.transform;
        rt.SetParent(lienzo, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var raw = go.GetComponent<RawImage>();
        raw.raycastTarget = false;
        raw.color = Color.white;
        raw.enabled = false;                                  // se enciende al empezar el video
        var ajuste = go.GetComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        ajuste.aspectRatio = (float)clip.width / clip.height;
        go.transform.SetSiblingIndex(cine.imagenPanel.transform.GetSiblingIndex() + 1);   // sobre el fondo, bajo los textos
        cine.pantallaVideo = raw;
        EditorUtility.SetDirty(cine);
    }
}
