using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// "MurtherProyectil": dash hacia delante solo con la cabeza de Murther. Durante el dash se oculta el
// cuerpo (manos, pies y torso) y la cabeza sale disparada en línea recta; al terminar el cuerpo vuelve.
//  - tecla M: el dash solo (sin daño);
//  - tecla H: ataque "MurtherProyectil": solo se ve la bola de tinta que dispara (sin la animación del brazo, que
//    se estiraba en una tira); sale en línea recta que hace 40 % de daño a cada enemigo que atraviesa; solo se puede
//    usar cuando ya se generó el 200 % de daño del nivel. No toca el dash de la tecla M.
[RequireComponent(typeof(MurtherController))]
public class DashCabeza : MonoBehaviour
{
    public float velocidad = 26f;
    public float duracion = 0.28f;
    public float espera = 1f;                      // entre un dash y el siguiente
    public float volumen = 0.9f;
    public float danioH = 40f;                     // daño del proyectil de cabeza (tecla H)
    public float danioParaH = 200f;                // daño acumulado que lo habilita
    public float cargaH = 0.12f;                   // pausa breve antes de soltar la bola de tinta

    MurtherController control;
    AudioSource sonido;
    AudioClip clip;
    float libreDesde, finDash;
    bool activo, brazosApagados;
    float avisoHasta, disparoH = -1f;
    GolpeDeMurther golpe;
    readonly System.Collections.Generic.List<Renderer> ocultos = new System.Collections.Generic.List<Renderer>();

    void Awake()
    {
        control = GetComponent<MurtherController>();
        golpe = GetComponent<GolpeDeMurther>();
        clip = AudioJuego.Clip("Dash");
        sonido = AudioJuego.Fuente(gameObject, null, false, 1f);
    }

    void Update()
    {
        if (activo)
        {
            if (Time.time >= finDash) Terminar();
            return;
        }
        if (control.caidaActiva) { disparoH = -1f; return; }        // durante la CaidaEstocada no sale la bola de tinta
        if (disparoH > 0f && Time.time >= disparoH) SoltarCabeza();
        if (SceneManager.GetActiveScene().name == "Nivel1" || control.bloqueado) return;     // habilidad del nivel 2 en adelante
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool pedir = (k != null && k.mKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
        bool pedirH = (k != null && k.hKey.wasPressedThisFrame) || (g != null && g.leftShoulder.wasPressedThisFrame);
        if (disparoH > 0f) return;                          // cargando el disparo
        if (pedir && Time.time >= libreDesde) Empezar();
        else if (pedirH && SceneManager.GetActiveScene().name == "Nivel3" && Time.time >= libreDesde)     // la bola de tinta es del nivel 3
        {
            var frasco = GetComponent<FrascoDeTinta>();
            if (frasco != null && frasco.DanioHecho >= danioParaH) CargarCabeza();
            else if (Time.time > avisoHasta)
            {
                avisoHasta = Time.time + 3f;
                var progreso = GetComponent<ProgresoDelNivel>();
                if (progreso != null) progreso.Mostrar("La cabeza proyectil necesita " + danioParaH + " % de daño", 2.5f);
            }
        }
    }

    // Tecla H: tras una pausa breve sale la bola de tinta (sin mover el cuerpo de Murther).
    void CargarCabeza()
    {
        libreDesde = Time.time + espera + cargaH;
        disparoH = Time.time + cargaH;
    }

    void SoltarCabeza()
    {
        disparoH = -1f;
        if (golpe == null) return;
        float dir = control.Direccion >= 0f ? 1f : -1f;
        ProyectilPuno.LanzarCabeza(transform.position + new Vector3(dir * 0.9f, 1.4f, -0.3f), dir, golpe, danioH);
        if (clip != null) sonido.PlayOneShot(clip, volumen);
    }

    void Empezar()
    {
        activo = true;
        finDash = Time.time + duracion;
        float dir = control.Direccion >= 0f ? 1f : -1f;
        control.dashVelocidad = dir * velocidad;
        control.dashActivo = true;
        if (clip != null) sonido.PlayOneShot(clip, volumen);

        // Solo la cabeza: se oculta lo demás del personaje (cuerpo, manos, pies, sombra y la plumilla) y se
        // detienen los brazos de ataque para que no sobresalga nada.
        var brazos = GetComponent<PunosDeTinta>();
        if (brazos != null) { brazosApagados = brazos.enabled; brazos.enabled = false; }
        ocultos.Clear();
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLowerInvariant();
            bool cabeza = n.Contains("cabeza") || n.StartsWith("ojo") || n.StartsWith("diente") || n.StartsWith("brillo");
            if (cabeza || !r.enabled || r is ParticleSystemRenderer) continue;
            if (r is SpriteRenderer || r is SkinnedMeshRenderer || r is MeshRenderer) { r.enabled = false; ocultos.Add(r); }
        }
    }

    void Terminar()
    {
        activo = false;
        control.dashActivo = false;
        libreDesde = Time.time + espera;
        foreach (var r in ocultos) if (r != null) r.enabled = true;
        ocultos.Clear();
        var brazos = GetComponent<PunosDeTinta>();
        if (brazos != null && brazosApagados) brazos.enabled = true;
        // La animación "MurtherProyectil" solo mueve el brazo izquierdo y dura más que el dash: si seguía
        // corriendo con el cuerpo ya visible, el brazo se estiraba en una tira larga. Al terminar el dash se
        // corta y Murther vuelve a su postura normal.
        if (control.animator != null)
        {
            control.animator.ResetTrigger("CabezaProyectil");
            control.animator.Play(PlumillaEstado.Tiene && !control.EnSuelo ? "SaltoPlumilla" : control.EnSuelo ? "Idle" : "Salto", 0, 0f);
        }
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.linearVelocity = new Vector2(rb.linearVelocity.x * 0.2f, rb.linearVelocity.y);   // frena al terminar
    }

    void OnDisable() { if (activo) Terminar(); }
}
