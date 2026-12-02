using UnityEngine;

// Música y sonidos del juego, en Assets/Resources/Audio (copiados de la carpeta "Musica" del equipo).
public static class AudioJuego
{
    public static AudioClip Clip(string nombre)
    {
        var clip = Resources.Load<AudioClip>("Audio/" + nombre);
        if (clip == null) Debug.LogError("AudioJuego: no se encontró Assets/Resources/Audio/" + nombre);
        return clip;
    }

    // Fuente 2D (se oye igual en toda la pantalla).
    public static AudioSource Fuente(GameObject donde, AudioClip clip, bool bucle, float volumen)
    {
        var f = donde.AddComponent<AudioSource>();
        f.playOnAwake = false;
        f.clip = clip;
        f.loop = bucle;
        f.volume = volumen;
        f.spatialBlend = 0f;
        return f;
    }
}
