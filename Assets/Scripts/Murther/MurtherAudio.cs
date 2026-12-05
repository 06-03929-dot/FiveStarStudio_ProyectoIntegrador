using UnityEngine;
using UnityEngine.SceneManagement;

// Sonidos de Murther y música del nivel: pasos al avanzar (Caminata + Caminata2 unidas), "Correr"
// al mantener el avance y "Salto" en cada salto.
[RequireComponent(typeof(MurtherController))]
public class MurtherAudio : MonoBehaviour
{
    public float volumenMusica = 0.35f;
    public float volumenPasos = 0.9f;
    public float volumenSalto = 0.85f;
    public float tonoCorrer = 1.2f;       // "correr" es el mismo audio que "Caminata": más rápido se distingue

    MurtherController control;
    AudioSource pasos, efectos;
    AudioClip caminar, correr, salto;

    void Start()
    {
        control = GetComponent<MurtherController>();
        caminar = AudioJuego.Clip("Caminata");
        correr = AudioJuego.Clip("Correr");
        salto = AudioJuego.Clip("Salto");
        pasos = AudioJuego.Fuente(gameObject, caminar, true, volumenPasos);
        efectos = AudioJuego.Fuente(gameObject, null, false, 1f);
        control.Salto += AlSaltar;

        string escena = SceneManager.GetActiveScene().name;
        if (escena == "Nivel1" || escena == "Nivel2" || escena == "Nivel3")   // Musica/Nivel1, Nivel 2 y Nivel3
        {
            var musica = AudioJuego.Fuente(new GameObject("Música del nivel"), AudioJuego.Clip(escena), true, volumenMusica);
            musica.Play();
        }
    }

    void OnDestroy() { if (control != null) control.Salto -= AlSaltar; }

    void AlSaltar(TipoSalto tipo)
    {
        if (ProgresoDelNivel.VideoLlave || PiedraEspejo.Ocupada) return;
        if (salto != null) efectos.PlayOneShot(salto, volumenSalto);
    }

    void Update()
    {
        if (ProgresoDelNivel.VideoLlave || PiedraEspejo.Ocupada)      // al tomar la llave no suena nada del personaje
        {
            if (pasos.isPlaying) pasos.Stop();
            efectos.Stop();
            return;
        }
        bool avanzando = control.enabled && control.EnSuelo && Mathf.Abs(control.VelocidadX) > 1f;
        if (!avanzando)
        {
            if (pasos.isPlaying) pasos.Stop();
            return;
        }
        var clip = control.Corriendo ? correr : caminar;
        if (pasos.clip != clip) { pasos.Stop(); pasos.clip = clip; }
        pasos.pitch = control.Corriendo ? tonoCorrer : 1f;
        if (!pasos.isPlaying && clip != null) pasos.Play();
    }
}
