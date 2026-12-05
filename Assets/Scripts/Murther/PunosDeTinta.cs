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
    public float anguloEstocadaArriba = 62f;      // EstocadaArriba: la plumilla sube en diagonal
    public float anguloCaida = -78f;              // CaidaEstocada: la plumilla apunta hacia abajo
    public float largoPlumilla = 3.0f;            // metros
    public bool plumillaPuntaEnYMaximo = true;     // en el modelo, la cabeza dorada (lo que golpea) está en el extremo de arriba (Y máx.)
    [HideInInspector] public float descensoPlumilla;   // 1 -> 0: la plumilla baja a la mano al recogerla
    float alturaPersonaje = 1.5f;
    Transform plumilla;
    Material hueso;
    Renderer cabezaRenderer;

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
        hueso = MaterialHueso();
        foreach (var r in control.GetComponentsInChildren<Renderer>(true)) if (r.name == "cabeza_geo") { cabezaRenderer = r; break; }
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
    // La plumilla lleva el material del casco de Murther (hueso con trama y contorno de tinta).
    Material MaterialHueso()
    {
        foreach (var r in control.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
                if (m != null && m.shader != null && m.shader.name == "Five Star/Murther Tinta" && m.name.ToLowerInvariant().Contains("headwhite")) return new Material(m);
        return MaterialColor(new Color(0.85f, 0.82f, 0.74f));
    }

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

    // 0 -> 1 -> 0 con k de 0 a 1. Sin(pi) da un negativo diminuto y Pow(negativo, 0.6) es NaN: eso dejaba
    // la inclinación del cuerpo en NaN y Murther ya no volteaba después de golpear.
    static float Envolvente(float k)
    {
        float seno = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI));
        return Mathf.Pow(seno, 0.6f);
    }

    void LateUpdate()
    {
        if (listo && manos.Count < 2) listo = false;
        if (!listo) { if (Time.frameCount % 30 == 0) Preparar(); return; }
        float dir = control.Direccion >= 0f ? 1f : -1f;
        float t;
        int estado = EstadoGolpe(control.animator, out t);      // 0 ninguno, 1 puño, 2 puño alterno, 3 estocada frontal, 4 estocada arriba, 5 caída
        if (float.IsNaN(t) || float.IsInfinity(t)) t = 0f;
        // Se estira rápido y se recoge: 0 -> 1 -> 0 durante la animación.
        float envolvente = estado == 0 ? 0f : Envolvente(Mathf.Clamp01(t));

        // El cuerpo se inclina con el golpe y vuelve a su sitio al terminar.
        float inclinacionMaxima = estado == 4 ? inclinacionGolpe * 0.3f : estado == 5 ? 0f : inclinacionGolpe;
        float lean = estado == 0 ? 0f : inclinacionMaxima * envolvente;
        if (float.IsNaN(control.inclinacion)) control.inclinacion = 0f;
        control.inclinacion = Mathf.Lerp(control.inclinacion, lean, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

        // J = Puñetazo: brazo derecho hacia arriba. J J = PuñetazoAlternado: derecho y luego izquierdo, los dos hacia arriba.
        float u = Mathf.Clamp01(t);
        float envDer = 0f, envIzq = 0f;
        if (estado == 1 || estado >= 3) envDer = envolvente;      // el brazo derecho; con la plumilla es el que la lleva
        else if (estado == 2)
        {
            if (u < 0.5f) envDer = Envolvente(u * 2f);
            else envIzq = Envolvente((u - 0.5f) * 2f);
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
            float angGrados = m == manos[0] ? anguloGolpe : anguloHorizontal;
            if (estado == 3) angGrados = 4f;
            else if (estado == 4) angGrados = anguloEstocadaArriba;
            else if (estado == 5) angGrados = anguloCaida;
            float ang = angGrados * Mathf.Deg2Rad;
            Vector3 d = new Vector3(dir * Mathf.Cos(ang), Mathf.Sin(ang), 0f);
            float e = Mathf.SmoothStep(0f, 1f, m.peso);
            Vector3 s0 = m.hombro.position;
            // El brazo sale primero hacia delante por debajo de la cabeza (el codo queda pasado el borde del casco)
            // y desde ahí sube en diagonal: así nunca cruza la cabeza.
            Vector3 codoMeta = s0 + (estado == 5 ? new Vector3(dir * 0.12f * H, 0.02f * H, 0f) : new Vector3(dir * 0.42f * H, -0.04f * H, 0f));
            codoMeta.z = m.hueso.position.z - 0.6f;
            Vector3 meta = codoMeta + d * (alcanceRelativo * H * (estado >= 3 ? 0.85f : 1f));
            if (m == manos[1]) dirEstocada = d;
            if (m.codo != null) m.codo.position = Vector3.Lerp(m.codo.position, codoMeta, e);   // primero el codo: la mano es su hija
            m.hueso.position = Vector3.Lerp(m.hueso.position, meta, e);
            // El puño es la propia mano 3D del personaje, agrandada: mismo modelo y mismo material.
            // Con la plumilla la mano sujeta el arma: no se agranda como puño.
            float crecer = estado >= 3 ? 1f : escalaPuno;
            m.hueso.localScale = m.escalaMano * Mathf.Lerp(1f, crecer, e);
            if (m.codo != null) m.codo.localScale = m.escalaCodo * Mathf.Lerp(1f, estado >= 3 ? 1f : escalaAntebrazo, e);
            m.puno.gameObject.SetActive(false);           // sin geometría extra
            m.brazo.gameObject.SetActive(false);       // sin brazo de tinta: solo el puño del dibujo
        }
        ColocarPlumilla(estado, dir);
    }

    Vector3 dirEstocada = Vector3.right;

    // La plumilla va en la mano derecha: de reposo apunta arriba y adelante; al atacar sigue la dirección del brazo.
    void ColocarPlumilla(int estado, float dir)
    {
        bool mostrar = PlumillaEstado.Tiene || descensoPlumilla > 0.001f;
        if (plumilla == null && mostrar) plumilla = PlumillaVisual.Crear(hueso != null ? hueso : tinta, largoPlumilla, plumillaPuntaEnYMaximo);
        if (plumilla == null) return;
        if (plumilla.gameObject.activeSelf != mostrar) plumilla.gameObject.SetActive(mostrar);
        if (!mostrar) return;

        var mano = manos[1].hueso;
        Vector3 d = new Vector3(dir * Mathf.Cos(52f * Mathf.Deg2Rad), Mathf.Sin(52f * Mathf.Deg2Rad), 0f);   // reposo: inclinada hacia delante
        if (estado >= 3 && manos[1].peso > 0.03f) d = Vector3.Slerp(d, dirEstocada, Mathf.Clamp01(manos[1].peso * 1.5f));
        // Siempre por delante de la cabeza (hacia la cámara): así, al mirar a cualquier lado, la plumilla no
        // atraviesa el casco.
        Vector3 pos = mano.position;
        float zFrente = cabezaRenderer != null ? cabezaRenderer.bounds.min.z : mano.position.z;
        pos.z = Mathf.Min(mano.position.z - 0.15f, zFrente - 0.4f);
        if (estado < 3) pos.x += dir * 0.5f;                  // de reposo, un poco adelantada: deja libre la cara
        if (descensoPlumilla > 0.001f)
        {
            pos += Vector3.up * (3.2f * descensoPlumilla);
            d = Quaternion.Euler(0f, 0f, descensoPlumilla * 40f) * d;
        }
        plumilla.position = pos;
        plumilla.rotation = Quaternion.FromToRotation(Vector3.right, d);
    }

    void OnDisable() { if (plumilla != null) plumilla.gameObject.SetActive(false); foreach (var m in manos) if (m.puno != null) { m.puno.gameObject.SetActive(false); m.brazo.gameObject.SetActive(false); if (m.codo != null) m.codo.localScale = m.escalaCodo; m.hueso.localScale = m.escalaMano; if (m.malla != null) m.malla.sharedMesh = m.mallaOriginal; } }
    void OnDestroy() { if (plumilla != null) Destroy(plumilla.gameObject); foreach (var m in manos) if (m.puno != null) { Destroy(m.puno.gameObject); Destroy(m.brazo.gameObject); if (m.malla != null) m.malla.sharedMesh = m.mallaOriginal; if (m.mallaSoloPuno != null) Destroy(m.mallaSoloPuno); } }

    static int Codigo(AnimatorStateInfo s)
    {
        if (s.IsName("PunoAlt")) return 2;
        if (s.IsName("Puno") || s.IsName("PunoProyectil")) return 1;
        if (s.IsName("EstocadaFrontal")) return 3;
        if (s.IsName("EstocadaArriba")) return 4;
        if (s.IsName("CaidaEstocada")) return 5;
        return 0;
    }

    static int EstadoGolpe(Animator a, out float t)
    {
        t = 0f;
        if (a == null) return 0;
        var s = a.GetCurrentAnimatorStateInfo(0);
        int c = Codigo(s);
        if (c != 0) { t = s.normalizedTime; return c; }
        if (a.IsInTransition(0)) return Codigo(a.GetNextAnimatorStateInfo(0));
        return 0;
    }
}
