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
        public Transform brazo;                   // brazo de tinta que reemplaza al brazo del modelo mientras golpea
        public Vector3 escalaCodo = Vector3.one, escalaMano = Vector3.one;
        public SkinnedMeshRenderer malla;            // malla del brazo completo (hombro + codo + mano)
        public Mesh mallaOriginal, mallaSoloPuno;    // la segunda solo conserva la mano (el puño), sin el brazo estirado
        public Transform puno;                    // raíz del puño (sin padre: sigue al hueso en LateUpdate)
        public float peso;
        public bool alterno;
    }

    public float tamanoRelativo = 0.55f;           // ancho del puño respecto a la altura del personaje
    public float alcanceRelativo = 0.5f;         // cuánto se estira el brazo (altura del personaje)
    public float escalaPuno = 2.6f;               // cuánto crece la mano 3D del personaje para formar el puño
    public float escalaAntebrazo = 1.25f;          // cuánto engruesa el antebrazo 3D mientras golpea
    public float inclinacionGolpe = 12f;          // el cuerpo se inclina hacia delante al golpear (como en los videos de referencia)
    public float anguloHorizontal = 8f;           // Puñetazo (y primer golpe del Alternado): el brazo sale casi recto hacia delante
    public float anguloGolpe = 55f;               // segundo golpe del Alternado: el brazo sube en diagonal
    float alturaPersonaje = 1.5f;

    MurtherController control;
    readonly List<Mano> manos = new List<Mano>();
    Material tinta, brillo, borde;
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
        foreach (var x in manos) if (x.puno != null) { Destroy(x.puno.gameObject); Destroy(x.brazo.gameObject); }
        manos.Clear();
        MedirPersonaje();
        tinta = MaterialColor(new Color(0.07f, 0.07f, 0.08f));
        brillo = MaterialColor(new Color(0.55f, 0.55f, 0.58f));
        borde = MaterialColor(new Color(0.36f, 0.36f, 0.4f));
        huesos.TryGetValue("hombro_izq_jnt", out var hizq);
        huesos.TryGetValue("hombro_der_jnt", out var hder);
        huesos.TryGetValue("codo_izq_jnt", out var cizq);
        huesos.TryGetValue("codo_der_jnt", out var cder);
        manos.Add(Crear(izq, hizq != null ? hizq : izq.parent, cizq));     // [0] izquierda: PuñetazoAlternado
        manos.Add(Crear(der, hder != null ? hder : der.parent, cder));     // [1] derecha: Puñetazo
        listo = true;
    }

    void MedirPersonaje()
    {
        bool hay = false; Bounds b = new Bounds();
        foreach (var r in control.animator.GetComponentsInChildren<Renderer>(false))
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
        }
        if (hay && b.size.y > 0.2f) { alturaPersonaje = b.size.y; }
        else alturaPersonaje = 1.5f;
    }

    // La malla del brazo es una sola (hombro, codo y mano). Se crea una copia con solo los triángulos de la mano:
    // mientras dura el golpe se usa esa copia y el brazo estirado (la tira negra) desaparece; el puño no cambia.
    void PrepararMalla(Mano m)
    {
        foreach (var r in control.animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (r.sharedMesh == null) continue;
            // La malla del brazo es una sola, pesada a hombro, codo y mano. Lo que se estira en una tira es la piel
            // que depende del hombro; la parte sin peso del hombro (antebrazo + puño) es la que se conserva.
            int idxMano = m.hombro != null ? System.Array.IndexOf(r.bones, m.hombro) : -1;   // peso del hombro
            if (idxMano < 0 || System.Array.IndexOf(r.bones, m.hueso) < 0) continue;
            if (!r.sharedMesh.isReadable)
            {
                Debug.LogWarning("PunosDeTinta: activa Read/Write en Muther_rig_IK.fbx para ocultar el brazo estirado.");
                return;
            }
            var origen = r.sharedMesh;
            var pesos = origen.boneWeights;
            var tris = origen.triangles;
            var solo = new List<int>();
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                int n = 0;
                for (int k = 0; k < 3; k++) if (PesoMano(pesos[tris[i + k]], idxMano) < 0.15f) n++;
                if (n == 3) { solo.Add(tris[i]); solo.Add(tris[i + 1]); solo.Add(tris[i + 2]); }
            }
            var copia = Instantiate(origen);
            copia.name = origen.name + "_soloPuno";
            copia.SetTriangles(solo, 0);
            m.malla = r; m.mallaOriginal = origen; m.mallaSoloPuno = copia;
            Debug.Log("PunosDeTinta: brazo sin tira activo en " + r.name + " (" + solo.Count / 3 + " de " + tris.Length / 3 + " triángulos).");
            return;
        }
    }

    static float PesoMano(BoneWeight w, int idx)
    {
        float s = 0f;
        if (w.boneIndex0 == idx) s += w.weight0;
        if (w.boneIndex1 == idx) s += w.weight1;
        if (w.boneIndex2 == idx) s += w.weight2;
        if (w.boneIndex3 == idx) s += w.weight3;
        return s;
    }

    static string Sin(string nombre)
    {
        int i = nombre.LastIndexOf(':');
        return i >= 0 ? nombre.Substring(i + 1) : nombre;
    }

    // Copia del material de tinta negra del cuerpo de Murther (mismo shader, luz y contorno).
    static Material MaterialColor(Color c)
    {
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Color");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        var mat = new Material(sh);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
        return mat;
    }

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
        // Contorno claro (el fondo es oscuro) y reflejos grises sobre la tinta, como los del dibujo.
        Esfera(raiz, Vector3.zero, new Vector3(0.5f, 0.42f, 0.30f), borde);
        Esfera(raiz, new Vector3(0.02f, 0f, -0.05f), new Vector3(0.44f, 0.36f, 0.34f), tinta);
        Esfera(raiz, new Vector3(0.08f, 0.1f, -0.2f), new Vector3(0.22f, 0.07f, 0.06f), brillo);
        Esfera(raiz, new Vector3(0.18f, -0.02f, -0.2f), new Vector3(0.07f, 0.2f, 0.06f), brillo);
        Esfera(raiz, new Vector3(-0.05f, -0.12f, -0.2f), new Vector3(0.18f, 0.05f, 0.06f), brillo);
        Dedo(raiz, 0.12f, 0.46f, 0f, 0.115f);
        Dedo(raiz, 0f, 0.38f, -0.2f, 0.115f);
        Dedo(raiz, -0.12f, 0.3f, 0.1f, 0.1f);
        // Tres dedos que gotean hacia el brazo y una gota suelta, como en el dibujo del equipo.
        Esfera(raiz, new Vector3(-0.78f, -0.13f, 0f), new Vector3(0.1f, 0.07f, 0.07f));       // gota suelta
        var brazo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        Destroy(brazo.GetComponent<Collider>());
        brazo.GetComponent<Renderer>().sharedMaterial = tinta;
        brazo.name = "Brazo de tinta";
        brazo.SetActive(false);
        var m = new Mano { brazo = brazo.transform, escalaCodo = codo != null ? codo.localScale : Vector3.one, escalaMano = hueso.localScale, hueso = hueso, hombro = hombro, codo = codo, puno = raiz };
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

    GameObject Esfera(Transform padre, Vector3 pos, Vector3 escala, Material mat = null)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.transform.SetParent(padre, false);
        s.transform.localPosition = pos;
        s.transform.localScale = escala;
        s.GetComponent<Renderer>().sharedMaterial = mat != null ? mat : tinta;
        return s;
    }

    void LateUpdate()
    {
        if (listo && manos.Count < 2) listo = false;
        if (!listo) { if (Time.frameCount % 30 == 0) Preparar(); return; }
        float dir = control.Direccion >= 0f ? 1f : -1f;
        float t;
        int estado = EstadoGolpe(control.animator, out t);      // 0 = ninguno, 1 = Puñetazo, 2 = PuñetazoAlternado
        if (float.IsNaN(t) || float.IsInfinity(t)) t = 0f;
        // Se estira rápido y se recoge: 0 -> 1 -> 0 durante la animación.
        float seno = estado == 0 ? 0f : Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
        float envolvente = Mathf.Pow(seno, 0.6f);

        // El cuerpo se inclina con el golpe y vuelve a su sitio al terminar.
        float lean = estado == 0 ? 0f : inclinacionGolpe * envolvente;
        control.inclinacion = Mathf.Lerp(control.inclinacion, lean, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

        // J = Puñetazo: brazo derecho hacia arriba. J J = PuñetazoAlternado: derecho y luego izquierdo, los dos hacia arriba.
        float u = Mathf.Clamp01(t);
        float envDer = 0f, envIzq = 0f;
        if (estado == 1) envDer = envolvente;
        else if (estado == 2)
        {
            if (u < 0.5f) envDer = Mathf.Pow(Mathf.Sin(u * 2f * Mathf.PI), 0.6f);
            else envIzq = Mathf.Pow(Mathf.Sin((u - 0.5f) * 2f * Mathf.PI), 0.6f);
        }

        foreach (var m in manos)
        {
            if (m.codo != null) m.codo.localScale = m.escalaCodo;      // la animación no toca la escala: se restaura cada cuadro
            m.hueso.localScale = m.escalaMano;
            float objetivo = m == manos[1] ? envDer : envIzq;
            if (float.IsNaN(m.peso)) m.peso = 0f;
            m.peso = Mathf.Lerp(m.peso, objetivo, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

            bool visible = m.peso > 0.03f;
            if (!visible) continue;

            // El brazo 3D del personaje se estira hacia arriba y adelante (reemplaza la animación del FBX) y el
            // puño del dibujo va pegado a su mano, siguiendo la dirección del brazo.
            float H = alturaPersonaje;
            // Como en los videos de referencia: Puñetazo = brazo derecho recto al frente; Alternado = derecho al
            // frente y luego el izquierdo hacia arriba.
            float ang = (m == manos[0] ? anguloGolpe : anguloHorizontal) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(dir * Mathf.Cos(ang), Mathf.Sin(ang), 0f);
            float e = Mathf.SmoothStep(0f, 1f, m.peso);
            Vector3 s0 = m.hombro.position;
            // El brazo sale primero hacia delante por debajo de la cabeza (el codo queda pasado el borde del casco)
            // y desde ahí sube en diagonal: así nunca cruza la cabeza.
            Vector3 codoMeta = s0 + new Vector3(dir * 0.42f * H, -0.04f * H, 0f);
            codoMeta.z = m.hueso.position.z - 0.6f;
            Vector3 meta = codoMeta + d * (alcanceRelativo * H);
            if (m.codo != null) m.codo.position = Vector3.Lerp(m.codo.position, codoMeta, e);   // primero el codo: la mano es su hija
            m.hueso.position = Vector3.Lerp(m.hueso.position, meta, e);
            // El puño es la propia mano 3D del personaje, agrandada: mismo modelo y mismo material.
            m.hueso.localScale = m.escalaMano * Mathf.Lerp(1f, escalaPuno, e);
            if (m.codo != null) m.codo.localScale = m.escalaCodo * Mathf.Lerp(1f, escalaAntebrazo, e);
            m.puno.gameObject.SetActive(false);           // sin geometría extra
            m.brazo.gameObject.SetActive(false);       // sin brazo de tinta: solo el puño del dibujo
        }
    }

    void OnDisable() { foreach (var m in manos) if (m.puno != null) { m.puno.gameObject.SetActive(false); m.brazo.gameObject.SetActive(false); if (m.codo != null) m.codo.localScale = m.escalaCodo; m.hueso.localScale = m.escalaMano; if (m.malla != null) m.malla.sharedMesh = m.mallaOriginal; } }
    void OnDestroy() { foreach (var m in manos) if (m.puno != null) { Destroy(m.puno.gameObject); Destroy(m.brazo.gameObject); if (m.malla != null) m.malla.sharedMesh = m.mallaOriginal; if (m.mallaSoloPuno != null) Destroy(m.mallaSoloPuno); } }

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
