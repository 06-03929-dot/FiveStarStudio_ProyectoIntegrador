using UnityEngine;

// Música y sonidos del juego, en Assets/Resources/Audio (copiados de la carpeta "Musica" del equipo).
public static class AudioJuego
{
    // Todos los sonidos de enemigos (Corredor, Arquero y Wendigo) están normalizados al mismo nivel y suenan con este volumen.
    public const float VolumenEnemigo = 0.8f;

    public static AudioClip Clip(string nombre)
    {
        var clip = Resources.Load<AudioClip>("Audio/" + nombre);
        if (clip == null) Debug.LogError("AudioJuego: no se encontró Assets/Resources/Audio/" + nombre);
        return clip;
    }

    // Reproduce un sonido suelto (2D) que no depende de ningún objeto de la escena.
    public static void Reproducir(AudioClip clip, float volumen)
    {
        if (clip == null) return;
        var go = new GameObject("Sonido " + clip.name);
        var f = go.AddComponent<AudioSource>();
        f.spatialBlend = 0f;
        f.clip = clip;
        f.volume = volumen;
        f.Play();
        Object.Destroy(go, clip.length + 0.2f);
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
