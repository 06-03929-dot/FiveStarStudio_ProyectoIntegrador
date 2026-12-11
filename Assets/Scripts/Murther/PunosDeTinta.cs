using System.Collections.Generic;
using UnityEngine;

// "Puñetazo" y "PuñetazoAlternado" con la forma del dibujo del equipo, pero en 3D (PunoMalla): un puño de tinta
// con los nudillos al frente y tres dedos que gotean, con el mismo material de tinta del cuerpo de Murther.
// Mientras golpea se oculta el brazo del modelo (así no se ve la tira estirada) y en su lugar se dibuja un brazo
// completo, con la misma tinta, que va del hombro hasta el puño.
// - Puñetazo (J): el puño derecho recto al frente.
// - PuñetazoAlternado (J J): después del derecho, el puño izquierdo recto (un brazo a la vez).
// Con la plumilla (estocadas) se mueve el brazo del modelo, como antes.
[DefaultExecutionOrder(500)]                      // después de RigControlesAHuesos: ahí se pone la pose final de los huesos
[RequireComponent(typeof(MurtherController))]
public class PunosDeTinta : MonoBehaviour
{
    public float tamano = 1f;                     // escala general del puño
    public float suavizado = 22f;
    public float crecimientoImpacto = 0.55f;      // cuánto crece el puño al pegarle a un enemigo (0.55 = 55 % más)
    public float duracionImpacto = 0.34f;         // lo que tarda en volver a su tamaño
    float impactoDesde = -10f;

    class Mano
    {
        public Transform hueso, hombro, codo;
        public Renderer brazoModelo;              // mano_*_geo: se oculta mientras sale el puño
        public bool oculto;
        public Transform puno;                    // puño de tinta (sin padre: se coloca en LateUpdate)
        public Transform brazo;                   // brazo del hombro al puño (sin padre, vértices en el mundo)
        public Mesh mallaBrazo;
        public float peso;
    }

    public float tamanoRelativo = 0.52f;           // ancho del puño respecto a la altura del personaje
    public float grosorBrazo = 0.074f;            // radio del brazo respecto a la altura del personaje
    public float bordeCara = 0.98f;               // metros del centro de Murther al frente de su cabeza
    public float avancePuno = 0.05f;              // cuánto avanza el puño durante el golpe (altura del personaje)
    public float alcanceRelativo = 0.5f;         // cuánto se estira el brazo (altura del personaje)
    public float inclinacionGolpe = 7f;          // el cuerpo se inclina hacia delante al golpear (como en los videos de referencia)
    public float anguloEstocadaArriba = 62f;      // EstocadaArriba: la plumilla sube en diagonal
    public float anguloCaida = -78f;              // CaidaEstocada: la plumilla apunta hacia abajo
    public float largoPlumilla = 3.0f;            // metros
    public bool plumillaPuntaEnYMaximo = true;     // en el modelo, la cabeza dorada (lo que golpea) está en el extremo de arriba (Y máx.)
    [HideInInspector] public float descensoPlumilla;   // 1 -> 0: la plumilla baja a la mano al recogerla
    float alturaPersonaje = 1.5f;
    Transform plumilla;
    Material hueso;
    Renderer cabezaRenderer;
    readonly List<Renderer> solidos = new List<Renderer>();        // cabeza y cuerpo: el puño no los atraviesa

    MurtherController control;
    readonly List<Mano> manos = new List<Mano>();
    Material tinta, brillo;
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
        foreach (var x in manos) { Mostrar(x); if (x.puno != null) Destroy(x.puno.gameObject); if (x.brazo != null) Destroy(x.brazo.gameObject); }
        manos.Clear();
        MedirPersonaje();
        tinta = MaterialTintaNegra();
        brillo = MaterialColor(new Color(0.62f, 0.62f, 0.66f));
        hueso = MaterialHueso();
        foreach (var r in control.GetComponentsInChildren<Renderer>(true)) if (r.name == "cabeza_geo") { cabezaRenderer = r; break; }
        solidos.Clear();
        foreach (var r in control.GetComponentsInChildren<Renderer>(true)) if (Sin(r.name) == "cabeza_geo" || Sin(r.name) == "cuerpo_geo") solidos.Add(r);
        huesos.TryGetValue("hombro_izq_jnt", out var hizq);
        huesos.TryGetValue("hombro_der_jnt", out var hder);
        huesos.TryGetValue("codo_izq_jnt", out var cizq);
        huesos.TryGetValue("codo_der_jnt", out var cder);
        manos.Add(Crear(izq, hizq != null ? hizq : izq.parent, cizq, "mano_izq_geo"));     // [0] izquierda: PuñetazoAlternado
        manos.Add(Crear(der, hder != null ? hder : der.parent, cder, "mano_der_geo"));     // [1] derecha: Puñetazo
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

    Mano Crear(Transform hueso, Transform hombro, Transform codo, string nombreMalla)
    {
        var raiz = new GameObject("Puño de tinta").transform;
        Parte(raiz, "Puño", PunoMalla.Cuerpo, tinta);
        Parte(raiz, "Reflejos", PunoMalla.Brillos, brillo);
        var m = new Mano { hueso = hueso, hombro = hombro, codo = codo, puno = raiz };
        foreach (var r in control.GetComponentsInChildren<Renderer>(true)) if (Sin(r.name) == nombreMalla) { m.brazoModelo = r; break; }
        raiz.gameObject.SetActive(false);
        var brazo = new GameObject("Brazo de tinta").transform;
        m.mallaBrazo = new Mesh { name = "BrazoDeTinta" };
        m.mallaBrazo.MarkDynamic();
        Parte(brazo, "Brazo", m.mallaBrazo, tinta);
        m.brazo = brazo;
        brazo.gameObject.SetActive(false);
        return m;
    }

    static void Parte(Transform padre, string nombre, Mesh malla, Material material)
    {
        var go = new GameObject(nombre, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(padre, false);
        go.GetComponent<MeshFilter>().sharedMesh = malla;
        var r = go.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void Impacto() { impactoDesde = Time.time; }

    // Puño proyectil con la plumilla en la derecha: golpe recto del brazo izquierdo, sin animación del modelo.
    float proyIzqDesde = -10f, proyIzqDuracion = 0.42f;
    public void ProyectilIzquierdo(float duracion) { proyIzqDesde = Time.time; proyIzqDuracion = Mathf.Max(0.1f, duracion); }

    // 0 -> 1 -> 0: crece de golpe y regresa con un pequeño rebote, como si fuera elástico.
    float Estiron()
    {
        float k = (Time.time - impactoDesde) / duracionImpacto;
        if (k < 0f || k >= 1f) return 0f;
        if (k < 0.25f) return Mathf.Sin(k / 0.25f * Mathf.PI * 0.5f);
        float r = (k - 0.25f) / 0.75f;
        return Mathf.Cos(r * Mathf.PI * 1.5f) * (1f - r);
    }

    // Guarda el puño y devuelve el brazo del modelo.
    static void Mostrar(Mano m)
    {
        Guardar(m);
        DevolverBrazo(m);
    }

    static void Guardar(Mano m)
    {
        if (m.puno != null) m.puno.gameObject.SetActive(false);
        if (m.brazo != null) m.brazo.gameObject.SetActive(false);
    }

    const int Tramos = 18, Lados = 12;
    readonly Vector3[] puntosBrazo = new Vector3[(Tramos + 1) * Lados];

    // Tubo curvo del hombro a la muñeca: sale por debajo de la cabeza y llega al puño siguiendo su inclinación.
    void DibujarBrazo(Mano m, Vector3 hombro, float dir, Vector3 frentePuno, float ancho, float H, float alturaSalida)
    {
        Vector3 muneca = m.puno.position - frentePuno * (ancho * 0.2f);
        // El brazo nace dentro del cuerpo (a la altura de su centro) y sale por su frente hacia el puño.
        float salida = AlturaCuerpo(hombro) + alturaSalida * H;      // sigue al cuerpo aunque la animación lo levante
        float centro = control.transform.position.x;
        Vector3 p0 = new Vector3(centro + dir * bordeCara * 0.2f, salida + 0.015f * H, muneca.z + 0.15f);
        Vector3 p1 = new Vector3(centro + dir * bordeCara * 1.05f, salida - 0.015f * H, muneca.z + 0.1f);
        Vector3 p2 = muneca - frentePuno * (ancho * 0.45f);
        for (int i = 0; i <= Tramos; i++)
        {
            float t = (float)i / Tramos, r = 1f - t;
            Vector3 p = r * r * r * p0 + 3f * r * r * t * p1 + 3f * r * t * t * p2 + t * t * t * muneca;
            Vector3 tangente = (3f * r * r * (p1 - p0) + 6f * r * t * (p2 - p1) + 3f * t * t * (muneca - p2)).normalized;
            Vector3 u = Vector3.Cross(tangente, Vector3.forward).normalized;
            Vector3 v = Vector3.Cross(tangente, u);
            // Más grueso en el nacimiento y en el antebrazo, un poco más delgado en el codo.
            float radio = grosorBrazo * H * (Mathf.Lerp(1.1f, 1f, t) - 0.18f * Mathf.Sin(t * Mathf.PI));
            for (int j = 0; j < Lados; j++)
            {
                float a = j * Mathf.PI * 2f / Lados;
                puntosBrazo[i * Lados + j] = p + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radio;
            }
        }
        bool nueva = m.mallaBrazo.vertexCount == 0;
        m.mallaBrazo.vertices = puntosBrazo;
        if (nueva)
        {
            var triangulos = new List<int>();
            for (int i = 0; i < Tramos; i++)
                for (int j = 0; j < Lados; j++)
                {
                    int a = i * Lados + j, b = a + Lados, c = i * Lados + (j + 1) % Lados, d = c + Lados;
                    triangulos.AddRange(new[] { a, c, b, b, c, d });
                }
            m.mallaBrazo.SetTriangles(triangulos, 0);
        }
        m.mallaBrazo.RecalculateNormals();
        m.mallaBrazo.RecalculateBounds();
        m.brazo.gameObject.SetActive(true);
    }

    static void DevolverBrazo(Mano m)
    {
        if (m.oculto && m.brazoModelo != null) m.brazoModelo.enabled = true;
        m.oculto = false;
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
        int estado = EstadoGolpe(control.animator, out t);      // 0 ninguno, 1 puño, 2 puño alterno, 3 estocada frontal, 4 estocada arriba, 5 caída, 6 puño proyectil izquierdo
        // Con la plumilla no hay puñetazos: si el animador entrara a uno, se dibuja como estocada.
        if (PlumillaEstado.Tiene && (estado == 1 || estado == 2)) estado = estado == 2 ? 4 : 3;
        float proy = (Time.time - proyIzqDesde) / proyIzqDuracion;
        if (proy >= 0f && proy < 1f && (estado == 0 || estado == 6)) { estado = 6; t = proy; }
        if (float.IsNaN(t) || float.IsInfinity(t)) t = 0f;
        bool dePuno = estado == 1 || estado == 2 || estado == 6;     // golpe con puño de tinta (no estocada)
        // Se estira rápido y se recoge: 0 -> 1 -> 0 durante la animación.
        float envolvente = estado == 0 ? 0f : Envolvente(Mathf.Clamp01(t));

        // El cuerpo se inclina con el golpe y vuelve a su sitio al terminar.
        float inclinacionMaxima = estado == 4 ? inclinacionGolpe * 0.3f : estado == 5 ? 0f : inclinacionGolpe;
        float lean = estado == 0 ? 0f : inclinacionMaxima * envolvente;
        if (float.IsNaN(control.inclinacion)) control.inclinacion = 0f;
        control.inclinacion = Mathf.Lerp(control.inclinacion, lean, 1f - Mathf.Exp(-suavizado * Time.deltaTime));

        // J = Puñetazo: puño derecho. J J = PuñetazoAlternado: primero el derecho y de ahí el izquierdo.
        float u = Mathf.Clamp01(t);
        float envDer = 0f, envIzq = 0f;
        if (estado == 1 || (estado >= 3 && estado <= 5)) envDer = envolvente;      // el brazo derecho; con la plumilla es el que la lleva
        else if (estado == 2 || estado == 6)
        {
            envIzq = envolvente;                              // el derecho se recoge y sale solo el izquierdo
        }

        // Mientras dura un puñetazo no se ve ningún brazo del modelo: las animaciones los estiran en una tira.
        // Con el puño proyectil izquierdo solo se oculta ese brazo: el derecho sigue con la plumilla.
        if (dePuno) sinBrazosHasta = Time.time + 0.08f;
        bool sinBrazos = dePuno && Time.time < sinBrazosHasta;

        foreach (var m in manos)
        {
            bool ocultar = sinBrazos && (estado != 6 || m == manos[0]);
            if (ocultar && m.brazoModelo != null && m.brazoModelo.enabled) { m.brazoModelo.enabled = false; m.oculto = true; }
            else if (!ocultar) DevolverBrazo(m);

            float objetivo = m == manos[1] ? envDer : envIzq;
            if (float.IsNaN(m.peso)) m.peso = 0f;
            m.peso = Mathf.Lerp(m.peso, objetivo, 1f - Mathf.Exp(-suavizado * Time.deltaTime));
            if (m.peso <= 0.03f) { Guardar(m); continue; }

            float H = alturaPersonaje;
            float e = Mathf.SmoothStep(0f, 1f, m.peso);
            Vector3 s0 = m.hombro.position;

            if (dePuno)
            {
                // El puño nunca entra en el personaje: sus dedos (la parte de atrás) quedan siempre pasado el borde de
                // la cabeza y del cuerpo. Los dos golpes son rectos; el izquierdo sale un poco más arriba y llega más
                // lejos, para que se note que es el otro brazo.
                bool izquierdo = m == manos[0];
                // Recorrido del golpe: toma impulso, sale rápido, aguanta un instante y se recoge. Al empezar el
                // golpe izquierdo, el derecho solo termina de recogerse.
                float avance = (estado == 2 || estado == 6) && !izquierdo ? e * 0.3f : Recorrido(u);
                float estiron = Estiron();
                float ancho = tamanoRelativo * H * tamano * Mathf.Lerp(0.8f, 1f, e) * (1f + crecimientoImpacto * estiron);
                float recto = izquierdo ? 0.42f : 0.3f;       // la cabeza se inclina hacia delante
                float x = control.transform.position.x + dir * (bordeCara + recto + ancho * 0.4f + avancePuno * 2f * H * avance);
                float y = AlturaCuerpo(s0) + (izquierdo ? 0.02f : -0.025f) * H + 0.14f * ancho * Mathf.Max(0f, estiron);   // al crecer no se entierra en el piso
                m.puno.position = new Vector3(x, y, s0.z - 1.1f);
                m.puno.rotation = Quaternion.Euler(0f, dir > 0f ? 0f : 180f, 0f);
                m.puno.localScale = new Vector3(1f + 0.14f * estiron, 1f - 0.05f * estiron, 1f) * ancho;   // se estira hacia el golpe
                m.puno.gameObject.SetActive(true);
                DibujarBrazo(m, s0, dir, new Vector3(dir, 0f, 0f), ancho, H, izquierdo ? -0.045f : -0.06f);
                continue;
            }

            // Estocadas con la plumilla: el brazo del modelo se estira (primero adelante por debajo de la cabeza).
            Guardar(m);
            float ang = (estado == 4 ? anguloEstocadaArriba : estado == 5 ? anguloCaida : 4f) * Mathf.Deg2Rad;
            Vector3 d = new Vector3(dir * Mathf.Cos(ang), Mathf.Sin(ang), 0f);
            // En la CaidaEstocada la mano se queda pegada al costado (la plumilla es la que apunta abajo); si se estira
            // el brazo hacia abajo, con la caída tan rápida se ve separado del cuerpo.
            Vector3 codoMeta = s0 + (estado == 5 ? new Vector3(dir * 0.1f * H, -0.06f * H, 0f) : new Vector3(dir * 0.42f * H, -0.04f * H, 0f));
            codoMeta.z = m.hueso.position.z - 0.6f;
            Vector3 metaMano = codoMeta + d * (alcanceRelativo * H * (estado == 5 ? 0.3f : 0.85f));
            if (m == manos[1]) dirEstocada = d;
            // CaidaEstocada: los brazos se quedan en la pose de la animación, pegados al cuerpo; solo la plumilla
            // gira para apuntar hacia abajo. (Mover los huesos de la mano la separaba del cuerpo al caer.)
            if (estado == 5) continue;
            if (m.codo != null) m.codo.position = Vector3.Lerp(m.codo.position, codoMeta, e);   // primero el codo: la mano es su hija
            m.hueso.position = Vector3.Lerp(m.hueso.position, metaMano, e);
        }
        ColocarPlumilla(estado, dir);
    }

    // 0 = junto al cuerpo, 1 = golpe completo, según el momento (0..1) de la animación.
    static float Recorrido(float u)
    {
        if (u < 0.16f) return -0.35f * Mathf.Sin(u / 0.16f * Mathf.PI * 0.5f);                       // toma impulso
        if (u < 0.42f) { float k = 1f - (u - 0.16f) / 0.26f; return Mathf.Lerp(1.12f, -0.35f, k * k * k); }   // sale rápido
        if (u < 0.65f) return Mathf.Lerp(1.12f, 1f, (u - 0.42f) / 0.23f);                              // aguanta
        return Mathf.SmoothStep(1f, 0f, (u - 0.65f) / 0.35f);                                          // se recoge
    }

    float sinBrazosHasta;                          // hasta cuándo siguen ocultos los brazos del modelo

    // Altura del centro del cuerpo en este momento (de ahí salen los brazos).
    float AlturaCuerpo(Vector3 hombro)
    {
        foreach (var r in solidos)
            if (r != null && Sin(r.name) == "cuerpo_geo") return r.bounds.center.y;
        return hombro.y - 0.1f * alturaPersonaje;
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
        bool estocada = estado >= 3 && estado <= 5;
        if (estocada && manos[1].peso > 0.03f) d = Vector3.Slerp(d, dirEstocada, Mathf.Clamp01(manos[1].peso * 1.5f));
        // Siempre por delante de la cabeza (hacia la cámara): así, al mirar a cualquier lado, la plumilla no
        // atraviesa el casco.
        Vector3 pos = mano.position;
        float zFrente = cabezaRenderer != null ? cabezaRenderer.bounds.min.z : mano.position.z;
        pos.z = Mathf.Min(mano.position.z - 0.15f, zFrente - 0.4f);
        if (!estocada) pos.x += dir * 0.5f;                  // de reposo, un poco adelantada: deja libre la cara
        if (descensoPlumilla > 0.001f)
        {
            pos += Vector3.up * (3.2f * descensoPlumilla);
            d = Quaternion.Euler(0f, 0f, descensoPlumilla * 40f) * d;
        }
        plumilla.position = pos;
        plumilla.rotation = Quaternion.FromToRotation(Vector3.right, d);
    }

    void OnDisable()
    {
        if (plumilla != null) plumilla.gameObject.SetActive(false);
        foreach (var m in manos) { Mostrar(m); m.peso = 0f; }
    }

    void OnDestroy()
    {
        if (plumilla != null) Destroy(plumilla.gameObject);
        foreach (var m in manos)
        {
            if (m.puno != null) Destroy(m.puno.gameObject);
            if (m.brazo != null) Destroy(m.brazo.gameObject);
            if (m.mallaBrazo != null) Destroy(m.mallaBrazo);
        }
    }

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
