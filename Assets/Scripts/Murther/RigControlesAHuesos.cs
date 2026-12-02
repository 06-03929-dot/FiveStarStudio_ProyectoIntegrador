using System.Collections.Generic;
using UnityEngine;

// El rig de Maya de Murther se anima con controles (curvas) y cinemática inversa, que Unity
// no calcula. Este componente copia el movimiento de cada control (respecto a su pose inicial)
// al hueso correspondiente, así las animaciones de Iddle, Run, Jump y los puñetazos mueven el cuerpo.
// Va en la raíz del modelo y se ejecuta después del Animator.
//  - Posiciones: siempre (descontando el giro del control global, para que nada quede torcido).
//  - Giros: solo los del reposo "Iddle" (cabeza que asiente y cadera que se mece), que no trae movimiento
//    de posición y por eso no se veía. Se miden respecto a su primer cuadro.
[DefaultExecutionOrder(-10)]
public class RigControlesAHuesos : MonoBehaviour
{
    class Par
    {
        public Transform control, hueso;
        public Vector3 posControl, posHueso, escalaControl, escalaHueso;
        public Quaternion rotControl, rotHueso;
        public Quaternion relReposo = Quaternion.identity;   // giro del control (respecto al global) en el primer cuadro de Iddle
        public Quaternion giroReposo = Quaternion.identity;  // último giro del reposo calculado
        public int profundidad;
        public bool usaEscala;
    }

    static readonly string[,] Mapa =
    {
        { "global_ctrl", "raiz_jnt" },
        { "cadera_ctrl", "cadera_jnt" },
        { "cabeza_ctrl", "cabeza_jnt" },
        { "hombro_izq_ctrl", "hombro_izq_jnt" },
        { "codo_izq_ctrl", "codo_izq_jnt" },
        { "mano_izq_ctrl", "mano_izq_jnt" },
        { "hombro_der_ctrl", "hombro_der_jnt" },
        { "codo_der_ctrl", "codo_der_jnt" },
        { "mano_der_ctrl", "mano_der_jnt" },
        { "rodilla_izq_ctrl", "rodilla_izq_jnt" },
        { "pie_izq_ctrl", "pie_izq_jnt" },
        { "rodilla_der_ctrl", "rodilla_der_jnt" },
        { "pie_der_ctrl", "pie_der_jnt" },
    };

    // Las animaciones de Maya giran el rig (p. ej. 67° en Y) y eso dejaría la cabeza y el cuerpo mirando
    // a lados distintos; por defecto solo se copian posiciones y la orientación del modelo no cambia.
    public bool copiarRotaciones = false;

    [Header("Reposo (Iddle)")]
    public bool animarReposo = true;
    public float amplificarReposo = 2f;       // el balanceo original es de 3-6°: así se nota
    public float suavizadoReposo = 0.2f;      // segundos para entrar y salir

    readonly List<Par> pares = new List<Par>();
    Animator animator;
    float pesoReposo;

    // El control global gira todo el rig en Maya; ese giro se descuenta de los demás controles
    // para que brazos y piernas se muevan respecto al cuerpo y no queden torcidos.
    Transform global;
    Quaternion rotGlobal = Quaternion.identity;

    void Awake()
    {
        animator = GetComponent<Animator>();
        var porNombre = new Dictionary<string, Transform>();
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (!porNombre.ContainsKey(t.name)) porNombre[t.name] = t;

        for (int i = 0; i < Mapa.GetLength(0); i++)
        {
            if (!porNombre.TryGetValue(Mapa[i, 0], out var c) || !porNombre.TryGetValue(Mapa[i, 1], out var h)) continue;
            pares.Add(new Par
            {
                control = c,
                hueso = h,
                posControl = Local(c.position),
                rotControl = LocalRot(c.rotation),
                escalaControl = c.lossyScale,
                posHueso = Local(h.position),
                rotHueso = LocalRot(h.rotation),
                escalaHueso = h.localScale,
                profundidad = Profundidad(h),
                usaEscala = Mapa[i, 1] == "cabeza_jnt",
            });
        }
        pares.Sort((a, b) => a.profundidad.CompareTo(b.profundidad));

        if (porNombre.TryGetValue("global_ctrl", out global)) rotGlobal = LocalRot(global.rotation);
        MedirReferenciaDelReposo();
    }

    // Toma el primer cuadro de "Iddle" como pose de referencia y deja el modelo como estaba.
    void MedirReferenciaDelReposo()
    {
        if (animator == null || animator.runtimeAnimatorController == null || global == null) return;
        AnimationClip reposo = null;
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip != null && clip.name == "Idle") { reposo = clip; break; }
        if (reposo == null) return;

        var todos = GetComponentsInChildren<Transform>(true);
        var pos = new Vector3[todos.Length];
        var rot = new Quaternion[todos.Length];
        var esc = new Vector3[todos.Length];
        for (int i = 0; i < todos.Length; i++) { pos[i] = todos[i].localPosition; rot[i] = todos[i].localRotation; esc[i] = todos[i].localScale; }

        reposo.SampleAnimation(gameObject, 0f);
        foreach (var p in pares) p.relReposo = Relativo(p);

        for (int i = 0; i < todos.Length; i++) { todos[i].localPosition = pos[i]; todos[i].localRotation = rot[i]; todos[i].localScale = esc[i]; }
    }

    // Giro del control respecto al control global (sin el giro general del rig).
    Quaternion Relativo(Par p)
    {
        return Quaternion.Inverse(LocalRot(global.rotation)) * LocalRot(p.control.rotation);
    }

    bool EnReposo()
    {
        if (!animarReposo || animator == null || animator.runtimeAnimatorController == null) return false;
        var estado = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        return estado.IsName("Idle");
    }

    void LateUpdate()
    {
        bool reposo = EnReposo();
        pesoReposo = Mathf.MoveTowards(pesoReposo, reposo ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, suavizadoReposo));

        foreach (var p in pares)
        {
            Vector3 actual = Local(p.control.position);
            if (global != null && p.control != global)
            {
                Vector3 g = Local(global.position);
                actual = g + rotGlobal * Quaternion.Inverse(LocalRot(global.rotation)) * (actual - g);
            }
            Vector3 dp = actual - p.posControl;
            p.hueso.position = transform.TransformPoint(p.posHueso + dp);

            if (copiarRotaciones)
            {
                Quaternion dr = LocalRot(p.control.rotation) * Quaternion.Inverse(p.rotControl);
                p.hueso.rotation = transform.rotation * (dr * p.rotHueso);
            }
            else if (global != null && p.control != global)
            {
                // Al salir del reposo se deshace el último giro (sin mezclarlo con el de la animación siguiente).
                if (reposo)
                {
                    var local = Relativo(p) * Quaternion.Inverse(p.relReposo);
                    p.giroReposo = rotGlobal * local * Quaternion.Inverse(rotGlobal);
                }
                var giro = Quaternion.SlerpUnclamped(Quaternion.identity, p.giroReposo, pesoReposo * amplificarReposo);
                p.hueso.rotation = transform.rotation * (giro * p.rotHueso);
            }

            if (p.usaEscala)
            {
                Vector3 s = p.control.lossyScale;
                p.hueso.localScale = new Vector3(
                    p.escalaHueso.x * Razon(s.x, p.escalaControl.x),
                    p.escalaHueso.y * Razon(s.y, p.escalaControl.y),
                    p.escalaHueso.z * Razon(s.z, p.escalaControl.z));
            }
        }
    }

    Vector3 Local(Vector3 mundo) { return transform.InverseTransformPoint(mundo); }
    Quaternion LocalRot(Quaternion mundo) { return Quaternion.Inverse(transform.rotation) * mundo; }
    static float Razon(float a, float b) { return Mathf.Abs(b) > 1e-5f ? a / b : 1f; }

    static int Profundidad(Transform t)
    {
        int n = 0;
        for (; t.parent != null; t = t.parent) n++;
        return n;
    }
}
