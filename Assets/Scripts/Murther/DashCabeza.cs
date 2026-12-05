using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// "MurtherProyectil": dash hacia delante solo con la cabeza de Murther. Durante el dash se oculta el
// cuerpo (manos, pies y torso) y la cabeza sale disparada en línea recta; al terminar el cuerpo vuelve.
//  - tecla M: el dash solo (sin daño);
//  - tecla H: el mismo dash como proyectil, 40 % de daño a cada enemigo que atraviesa; solo se puede usar
//    cuando ya se generó el 200 % de daño del nivel.
[RequireComponent(typeof(MurtherController))]
public class DashCabeza : MonoBehaviour
{
    public float velocidad = 26f;
    public float duracion = 0.28f;
    public float espera = 1f;                      // entre un dash y el siguiente
    public float volumen = 0.9f;
    public float danioH = 40f;                     // daño del proyectil de cabeza (tecla H)
    public float danioParaH = 200f;                // daño acumulado que lo habilita
    public float radioX = 1.6f, radioY = 2.6f;

    MurtherController control;
    AudioSource sonido;
    AudioClip clip;
    float libreDesde, finDash;
    bool activo, brazosApagados, conDanio;
    float avisoHasta;
    GolpeDeMurther golpe;
    readonly System.Collections.Generic.HashSet<IEnemigoGolpeable> tocados = new System.Collections.Generic.HashSet<IEnemigoGolpeable>();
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
            if (conDanio) DanarEnemigos();
            if (Time.time >= finDash) Terminar();
            return;
        }
        if (SceneManager.GetActiveScene().name == "Nivel1" || control.bloqueado) return;     // habilidad del nivel 2 en adelante
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool pedir = (k != null && k.mKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
        bool pedirH = (k != null && k.hKey.wasPressedThisFrame) || (g != null && g.leftShoulder.wasPressedThisFrame);
        if (pedir && Time.time >= libreDesde) Empezar(false);
        else if (pedirH && Time.time >= libreDesde)
        {
            var frasco = GetComponent<FrascoDeTinta>();
            if (frasco != null && frasco.DanioHecho >= danioParaH) Empezar(true);
            else if (Time.time > avisoHasta)
            {
                avisoHasta = Time.time + 3f;
                var progreso = GetComponent<ProgresoDelNivel>();
                if (progreso != null) progreso.Mostrar("La cabeza proyectil necesita " + danioParaH + " % de daño", 2.5f);
            }
        }
    }

    // Enemigos que toca la cabeza durante el dash (una vez cada uno).
    void DanarEnemigos()
    {
        if (golpe == null) return;
        float dir = control.Direccion >= 0f ? 1f : -1f;
        Vector3 cabeza = transform.position + Vector3.up * 1.4f;
        foreach (var e in FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None)) Tocar(e, cabeza, dir);
        foreach (var e in FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None)) Tocar(e, cabeza, dir);
        foreach (var e in FindObjectsByType<EnemigoWendigo>(FindObjectsSortMode.None)) Tocar(e, cabeza, dir);
    }

    void Tocar(IEnemigoGolpeable e, Vector3 cabeza, float dir)
    {
        if (e == null || e.Muerto || tocados.Contains(e)) return;
        Vector3 d = e.transform.position - cabeza;
        if (Mathf.Abs(d.x) > radioX || Mathf.Abs(d.y) > radioY) return;
        tocados.Add(e);
        golpe.AplicarDanio(e, danioH, dir);
    }

    void Empezar(bool daniar)
    {
        activo = true;
        conDanio = daniar;
        tocados.Clear();
        finDash = Time.time + duracion;
        float dir = control.Direccion >= 0f ? 1f : -1f;
        control.dashVelocidad = dir * velocidad;
        control.dashActivo = true;
        if (control.animator != null) control.animator.SetTrigger("CabezaProyectil");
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
        conDanio = false;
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
