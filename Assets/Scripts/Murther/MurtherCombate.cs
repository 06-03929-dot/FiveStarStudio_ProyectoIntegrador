using UnityEngine;
using UnityEngine.InputSystem;

// Puñetazos de Murther. Con la tecla J (o K, o el botón X del control):
//  - una vez: "Puñetazo" (sonido "Ataque de tinta");
//  - dos veces en menos de 1 s: el segundo toque encadena "PuñetazoAlternado" (sonido "Ataque 2").
// Las animaciones son las de los FBX y el daño lo hace GolpeDeMurther.
[RequireComponent(typeof(MurtherController))]
public class MurtherCombate : MonoBehaviour
{
    public float ventanaCombo = 1f;
    public float duracionPuno = 0.42f;      // no se puede encadenar antes de que el brazo salga
    public float duracionAlternado = 0.55f;
    public float volumenGolpe = 0.9f;

    MurtherController control;
    GolpeDeMurther golpe;
    AudioSource sonido;
    AudioClip sonidoPuno, sonidoAlternado;
    float inicioPuno = -10f, libreDesde;
    bool comboDisponible, alternadoPendiente;

    void Awake()
    {
        control = GetComponent<MurtherController>();
        golpe = GetComponent<GolpeDeMurther>();
        if (golpe == null) golpe = gameObject.AddComponent<GolpeDeMurther>();
        if (GetComponent<PunosDeTinta>() == null) gameObject.AddComponent<PunosDeTinta>();   // puño de tinta 3D en la mano
        if (GetComponent<SinBarraDePies>() == null) gameObject.AddComponent<SinBarraDePies>();   // sin la barra negra de los pies
        sonidoPuno = AudioJuego.Clip("AtaqueTinta");
        sonidoAlternado = AudioJuego.Clip("Ataque2");
        sonido = AudioJuego.Fuente(gameObject, null, false, 1f);
    }

    void Update()
    {
        if (AtaquePresionado()) Atacar();
        if (alternadoPendiente && Time.time >= inicioPuno + duracionPuno * 0.7f)
        {
            alternadoPendiente = false;
            Disparar("PunoAlt");
            libreDesde = Time.time + duracionAlternado;
        }
    }

    // Público para pruebas o un control físico.
    public void Atacar()
    {
        if (comboDisponible && Time.time - inicioPuno <= ventanaCombo)
        {
            comboDisponible = false;
            alternadoPendiente = true;
        }
        else if (Time.time >= libreDesde)
        {
            Disparar("Puno");
            inicioPuno = Time.time;
            libreDesde = Time.time + duracionPuno;
            comboDisponible = true;
        }
    }

    void Disparar(string nombre)
    {
        bool alterno = nombre == "PunoAlt";
        if (control.animator != null) control.animator.SetTrigger(nombre);
        golpe.Lanzar(alterno);
        var clip = alterno ? sonidoAlternado : sonidoPuno;
        if (clip != null) sonido.PlayOneShot(clip, volumenGolpe);
    }

    static bool AtaquePresionado()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && (k.jKey.wasPressedThisFrame || k.kKey.wasPressedThisFrame))
            || (g != null && g.buttonWest.wasPressedThisFrame);
    }
}
