using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Ataques de Murther.
//  Sin plumilla, con la tecla J (o el botón X del control):
//   - una vez: "Puñetazo" (5 % de daño, sonido "Ataque de tinta");
//   - dos veces en menos de 1 s: el segundo toque encadena "PuñetazoAlternado" (sonido "Ataque 2").
//  Con la plumilla (nivel 2 en adelante), 30 % de daño por estocada:
//   - J: "EstocadaFrontal" en lugar del Puñetazo; J J: "EstocadaArriba" en lugar del PuñetazoAlternado;
//   - en el aire, J + flecha abajo / AvPág al mismo tiempo: "CaidaEstocada" (se lanza hacia abajo con la plumilla).
//  Nivel 2 en adelante:
//   - K: "PuñoProyectil" (cuesta 25 % de tinta): lanza un puño que daña 20 % a los enemigos que atraviesa;
//   - M: dash con la cabeza ("MurtherProyectil", lo hace DashCabeza).
// Las animaciones son las de los FBX; el daño lo hace GolpeDeMurther.
[RequireComponent(typeof(MurtherController))]
public class MurtherCombate : MonoBehaviour
{
    public float ventanaCombo = 1f;
    public float duracionPuno = 0.42f;      // no se puede encadenar antes de que el brazo salga
    public float duracionAlternado = 0.55f;
    public float duracionEstocada = 0.5f;
    public float duracionEstocadaArriba = 0.55f;
    public float volumenGolpe = 0.9f;

    [Header("Puño proyectil (tecla K)")]
    public float tintaProyectil = 25f;
    public float danioProyectil = 20f;
    public float esperaProyectil = 0.8f;

    MurtherController control;
    GolpeDeMurther golpe;
    AudioSource sonido;
    AudioClip sonidoPuno, sonidoAlternado, sonidoEstocada, sonidoProyectil;
    float inicioPuno = -10f, libreDesde, libreProyectil;
    bool comboDisponible, alternadoPendiente, caidaEnCurso;
    float caidaInicio;
    float avisoTintaHasta;

    // El nivel 1 solo tiene puñetazos; las habilidades nuevas son del nivel 2 en adelante.
    bool Habilidades { get { return SceneManager.GetActiveScene().name != "Nivel1"; } }

    void Awake()
    {
        control = GetComponent<MurtherController>();
        golpe = GetComponent<GolpeDeMurther>();
        if (golpe == null) golpe = gameObject.AddComponent<GolpeDeMurther>();
        if (GetComponent<PunosDeTinta>() == null) gameObject.AddComponent<PunosDeTinta>();   // puño de tinta 3D en la mano
        if (GetComponent<DashCabeza>() == null) gameObject.AddComponent<DashCabeza>();       // dash con la cabeza (M)
        sonidoPuno = AudioJuego.Clip("AtaqueTinta");
        sonidoAlternado = AudioJuego.Clip("Ataque2");
        sonidoEstocada = AudioJuego.Clip("EstocadaPluma");
        sonidoProyectil = AudioJuego.Clip("LanzamientoPuno");
        sonido = AudioJuego.Fuente(gameObject, null, false, 1f);
    }

    void Update()
    {
        if (control.bloqueado || control.dashActivo) return;            // recogiendo la plumilla o en pleno dash

        if (caidaEnCurso && (control.EnSuelo || Time.time - caidaInicio > 1.6f)) TerminarCaida();

        bool atacar = AtaquePresionado();
        if (PlumillaEstado.Tiene && !control.EnSuelo && !caidaEnCurso && Habilidades && (atacar && AbajoMantenido() || AbajoPresionado() && AtaqueMantenido()))
            IniciarCaida();
        else if (atacar && !caidaEnCurso) Atacar();

        if (Habilidades && !caidaEnCurso && ProyectilPresionado()) LanzarPunoProyectil();     // no durante la CaidaEstocada

        if (alternadoPendiente && Time.time >= inicioPuno + duracionPuno * 0.7f)
        {
            alternadoPendiente = false;
            Disparar(PlumillaEstado.Tiene ? "EstocadaArriba" : "PunoAlt");
            libreDesde = Time.time + (PlumillaEstado.Tiene ? duracionEstocadaArriba : duracionAlternado);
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
            bool pluma = PlumillaEstado.Tiene;
            Disparar(pluma ? "Estocada" : "Puno");
            inicioPuno = Time.time;
            duracionPunoActual = pluma ? duracionEstocada : duracionPuno;
            libreDesde = Time.time + duracionPunoActual;
            comboDisponible = true;
        }
    }

    float duracionPunoActual = 0.42f;

    void Disparar(string nombre)
    {
        if (control.animator != null)
        {
            // Con la plumilla solo hay estocadas: se borra cualquier puñetazo que hubiera quedado pendiente en el
            // animador (si no, al volver a reposo salía un puñetazo antes de la estocada).
            if (PlumillaEstado.Tiene) { control.animator.ResetTrigger("Puno"); control.animator.ResetTrigger("PunoAlt"); }
            control.animator.SetTrigger(nombre);
        }
        switch (nombre)
        {
            case "Puno": golpe.Lanzar(false); Sonar(sonidoPuno); break;
            case "PunoAlt": golpe.Lanzar(true); Sonar(sonidoAlternado); break;
            case "Estocada":                       // plumilla al frente: llega lejos y a la altura del pecho
                golpe.LanzarZona(0.12f, 0.42f, -0.4f, 5.2f, -2.6f, 2.4f, PlumillaEstado.Danio);
                Sonar(sonidoEstocada);
                break;
            case "EstocadaArriba":                 // plumilla en diagonal hacia arriba: alcanza a los arqueros
                golpe.LanzarZona(0.12f, 0.5f, -0.6f, 3.6f, 0.4f, 8f, PlumillaEstado.Danio);
                Sonar(sonidoEstocada);
                break;
        }
    }

    void Sonar(AudioClip clip) { if (clip != null) sonido.PlayOneShot(clip, volumenGolpe); }

    // ───────────── Caída con estocada ─────────────

    void IniciarCaida()
    {
        caidaEnCurso = true;
        caidaInicio = Time.time;
        control.caidaActiva = true;
        if (control.animator != null) control.animator.SetTrigger("Caida");
        golpe.LanzarZona(0f, 1.7f, -1.8f, 1.8f, -5f, 1.2f, PlumillaEstado.Danio);     // golpea lo que queda debajo
        Sonar(sonidoEstocada);
    }

    void TerminarCaida()
    {
        caidaEnCurso = false;
        control.caidaActiva = false;
        golpe.Terminar();
    }

    // ───────────── Puño proyectil ─────────────

    void LanzarPunoProyectil()
    {
        if (Time.time < libreProyectil) return;
        var frasco = GetComponent<FrascoDeTinta>();
        if (frasco == null || !frasco.Gastar(tintaProyectil))
        {
            if (Time.time > avisoTintaHasta)
            {
                avisoTintaHasta = Time.time + 3f;
                var progreso = GetComponent<ProgresoDelNivel>();
                if (progreso != null) progreso.Mostrar("El puño proyectil necesita " + tintaProyectil + " % de tinta", 2.5f);
            }
            return;
        }
        libreProyectil = Time.time + esperaProyectil;
        // Con la plumilla en la mano derecha, el puño sale con el brazo izquierdo y la plumilla no se suelta:
        // no se usa la animación (mueve el brazo derecho); PunosDeTinta dibuja el golpe del izquierdo.
        var punos = GetComponent<PunosDeTinta>();
        if (PlumillaEstado.Tiene && punos != null) punos.ProyectilIzquierdo(duracionPuno);
        else if (control.animator != null) control.animator.SetTrigger("PunoProyectil");
        Sonar(sonidoProyectil);
        float dir = control.Direccion >= 0f ? 1f : -1f;
        ProyectilPuno.Lanzar(transform.position + new Vector3(dir * 0.9f, 1.0f, -0.3f), dir, golpe, danioProyectil);
    }

    // ───────────── Entrada ─────────────

    static bool AtaquePresionado()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && k.jKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);
    }

    static bool AtaqueMantenido()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && k.jKey.isPressed) || (g != null && g.buttonWest.isPressed);
    }

    // La flecha de abajo / AvPág (la tecla "Av Pág" es PageDown) o el botón de abajo del control.
    static bool AbajoMantenido()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && (k.downArrowKey.isPressed || k.pageDownKey.isPressed)) || (g != null && g.dpad.down.isPressed);
    }

    static bool AbajoPresionado()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && (k.downArrowKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame)) || (g != null && g.dpad.down.wasPressedThisFrame);
    }

    static bool ProyectilPresionado()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        return (k != null && k.kKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame);
    }
}
