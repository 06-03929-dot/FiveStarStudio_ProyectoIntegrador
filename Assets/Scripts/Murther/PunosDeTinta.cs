using System.Collections.Generic;
using UnityEngine;

// "Puñetazo" y "PuñetazoAlternado" con la forma del dibujo del equipo, pero en 3D: un puño de tinta negra
// (palma, nudillos y tres dedos que gotean hacia el brazo, más una gota suelta) que se pega a la
// mano del modelo y sigue su animación 3D. Usa el mismo material de tinta de Murther (contorno negro grueso,
// reflejos grises), así que se ve del mismo estilo que el personaje. No toca el modelo ni sus animaciones.
//  - Puñetazo y PuñetazoAlternado: el mismo puño, que sale del brazo derecho o del izquierdo.
[DefaultExecutionOrder(500)]                      // después de RigControlesAHuesos: ahí se pone la pose final de los huesos
[RequireComponent(typeof(MurtherController))]
public class PunosDeTinta : MonoBehaviour
{
    public float tamano = 1f;                     // escala general del puño
    public float suavizado = 22f;

    class Mano
    {
        public Transform hueso, hombro, codo;
        public Transform puno;                    // raíz del puño (sin padre: sigue al hueso en LateUpdate)
        public float peso;
        public bool alterno;
    }

    MurtherController control;
    readonly List<Mano> manos = new List<Mano>();
    Material tinta;
    bool listo, avisado;

    void Awake() { control = GetComponent<MurtherController>(); }
    void Start() { Preparar(); }

    // El animador puede cambiar de modelo; se reintenta hasta encontrar las manos.
    void Preparar()
    {
        if (control.animator == null) return;
        var huesos = new Dictionary<string, Transform>();
        foreach (var t in control.animator.transform.GetComponentsInChildren<Transform>(true)) huesos[Sin(t.name)] = t;
        if (!huesos.TryGetValue("mano_izq_jnt", out var izq) || !huesos.TryGetValue("mano_der_jnt", out var der))
        {
            if (!avisado)
            {
                avisado = true;
                var nombres = new List<string>();
                foreach (var k in huesos.Keys) if (k.ToLowerInvariant().Contains("mano") || k.ToLowerInvariant().Contains("hand")) nombres.Add(k);
                Debug.LogWarning("PunosDeTinta: no se encontraron mano_izq_jnt / mano_der_jnt. Huesos parecidos: " + string.Join(", ", nombres));
            }
            return;
        }
        foreach (var x in manos) if (x.puno != null) Destroy(x.puno.gameObject);
        manos.Clear();
        tinta = MaterialTintaNegra();
        huesos.TryGetValue("hombro_izq_jnt", out var hizq);
        huesos.TryGetValue("hombro_der_jnt", out var hder);
        huesos.TryGetValue("codo_izq_jnt", out var cizq);
        huesos.TryGetValue("codo_der_jnt", out var cder);
        manos.Add(Crear(izq, hizq != null ? hizq : izq.parent, cizq));     // [0] izquierda: PuñetazoAlternado
        manos.Add(Crear(der, hder != null ? hder : der.parent, cder));     // [1] derecha: Puñetazo
        listo = true;
    }

    static string Sin(string nombre)
    {
        int i = nombre.LastIndexOf(':');
        return i >= 0 ? nombre.Substring(i + 1) : nombre;
    }

    // Copia del material de tinta negra del cuerpo de Murther (mismo shader, luz y contorno).
    Material MaterialTintaNegra()
    {
        foreach (var r in control.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null || m.shader.name != "Five Star/Murther Tinta") continue;
                string n = m.name.ToLowerInvariant();
                if ((n.Contains("black") || n.Contains("negro")) && !n.Contains("abs")) return new Material(m);
            }
        var sh = Shader.Find("Five Star/Murther Tinta");
        var respaldo = new Material(sh != null ? sh : Shader.Find("Universal Render Pipeline/Lit"));
        respaldo.SetColor("_BaseColor", new Color(0.1f, 0.1f, 0.12f));
        return respaldo;
    }

    Mano Crear(Transform hueso, Transform hombro, Transform codo)
    {
        var raiz = new GameObject("Puño de tinta").transform;
        // Orientado hacia +X: los nudillos al frente y los dedos hacia atrás (hacia el brazo).
        Esfera(raiz, new Vector3(0f, 0f, 0f), new Vector3(0.44f, 0.36f, 0.36f));              // palma
        for (int i = 0; i < 4; i++)                                                            // nudillos
            Esfera(raiz, new Vector3(0.2f, 0.13f - i * 0.085f, 0f), new Vector3(0.15f, 0.12f, 0.15f));
        Esfera(raiz, new Vector3(0.1f, -0.22f, 0.1f), new Vector3(0.2f, 0.12f, 0.12f));        // pulgar
        Esfera(raiz, new Vector3(0.13f, 0.12f, 0.1f), new Vector3(0.17f, 0.1f, 0.1f));         // pliegue de los nudillos
        Dedo(raiz, 0.12f, 0.46f, 0f, 0.115f);
        Dedo(raiz, 0f, 0.38f, -0.2f, 0.115f);
        Dedo(raiz, -0.12f, 0.3f, 0.1f, 0.1f);
        // Tres dedos que gotean hacia el brazo y una gota suelta, como en el dibujo del equipo.
        Esfera(raiz, new Vector3(-0.78f, -0.13f, 0f), new Vector3(0.1f, 0.07f, 0.07f));       // gota suelta
        var m = new Mano { hueso = hueso, hombro = hombro, codo = codo, puno = raiz };
        raiz.gameObject.SetActive(false);
        return m;
    }

    // Dedo que gotea hacia atrás: cápsula alargada con la punta redondeada y un leve caído.
    GameObject Dedo(Transform padre, float y, float largo, float caida, float grosor)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(padre, false);
        go.transform.localPosition = new Vector3(-0.1f - largo * 0.5f, y + caida * 0.2f, 0f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f + caida * 18f);
        go.transform.localScale = new Vector3(grosor, largo * 0.5f, grosor);
        go.GetComponent<Renderer>().sharedMaterial = tinta;
        return go;
    }

    GameObject Esfera(Transform padre, Vector3 pos, Vector3 escala)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.transform.SetParent(padre, false);
        s.transform.localPosition = pos;
        s.transform.localScale = escala;
        s.GetComponent<Renderer>().sharedMaterial = tinta;
        return s;
    }

    void LateUpdate()
    {
        if (listo && manos.Count < 2) listo = false;
        if (!listo) { if (Time.frameCount % 30 == 0) Preparar(); return; }
        float dir = control.Direccion >= 0f ? 1f : -1f;
        float t;
        int estado = EstadoGolpe(control.animator, out t);      // 0 = ninguno, 1 = Puñetazo, 2 = PuñetazoAlternado
        // Se estira rápido y se recoge: 0 -> 1 -> 0 durante la animación.
        float seno = estado == 0 ? 0f : Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
        float envolvente = Mathf.Pow(seno, 0.6f);

        // J = Puñetazo con el brazo derecho; J J = PuñetazoAlternado con el izquierdo.
        Mano activa = estado == 1 ? manos[1] : estado == 2 ? manos[0] : null;

        foreach (var m in manos)
        {
            float objetivo = m == activa ? envolvente : 0f;
            m.peso = Mathf.Lerp(m.peso, objetivo, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

            bool visible = m.peso > 0.03f;
            if (m.puno.gameObject.activeSelf != visible)
            {
                m.puno.gameObject.SetActive(visible);
            }
            if (!visible) continue;

            float k = tamano * Mathf.SmoothStep(0f, 1f, m.peso);       // los dos golpes usan el mismo puño
            // El brazo lo mueve la animación 3D del FBX; el puño del dibujo se pega a la mano y apunta
            // en la dirección del antebrazo (codo -> mano), con los dedos goteando hacia el brazo.
            Transform baseBrazo = m.codo != null ? m.codo : m.hombro;
            Vector3 d = m.hueso.position - baseBrazo.position;
            if (d.sqrMagnitude < 1e-6f) d = new Vector3(dir, 0f, 0f);
            d.z = 0f;
            if (d.sqrMagnitude < 1e-6f) d = new Vector3(dir, 0f, 0f);
            d.Normalize();
            m.puno.position = m.hueso.position + d * (0.12f * k);
            m.puno.rotation = Quaternion.FromToRotation(Vector3.right, d);
            m.puno.localScale = Vector3.one * k;
        }
    }

    void OnDisable() { foreach (var m in manos) if (m.puno != null) { m.puno.gameObject.SetActive(false); } }
    void OnDestroy() { foreach (var m in manos) if (m.puno != null) { Destroy(m.puno.gameObject); } }

    static int EstadoGolpe(Animator a, out float t)
    {
        t = 0f;
        if (a == null) return 0;
        var s = a.GetCurrentAnimatorStateInfo(0);
        if (s.IsName("PunoAlt")) { t = s.normalizedTime; return 2; }
        if (s.IsName("Puno")) { t = s.normalizedTime; return 1; }
        if (a.IsInTransition(0))
        {
            var n = a.GetNextAnimatorStateInfo(0);
            if (n.IsName("PunoAlt")) return 2;
            if (n.IsName("Puno")) return 1;
        }
        return 0;
    }
}
