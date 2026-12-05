using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Las tres piedras espejo. Al terminar cada nivel (al tomar la llave) Murther consigue una:
//  - nivel 1: la piedra refleja al primer enemigo (Corredor);
//  - nivel 2: refleja al segundo enemigo (Arquero);
//  - nivel 3: refleja al tercero (Wendigo), después los tres enemigos juntos y al final a Murther.
// Las piedras ya conseguidas quedan abajo a la izquierda. Se dibujan por código (sin editar la escena).
public class PiedraEspejo : MonoBehaviour
{
    public static int Obtenidas;                 // se conserva entre niveles mientras dura la partida
    public static bool Ocupada { get; private set; }

    // Recorte cuadrado de cada imagen (en cuadros de 1280x720) para que el personaje llene la piedra.
    struct Reflejo { public string textura; public Rect uv; }
    static readonly Reflejo Corredor = new Reflejo { textura = "Piedra/corredor", uv = Rect.MinMaxRect(430f / 1280f, 1f - 565f / 720f, 960f / 1280f, 1f - 35f / 720f) };
    static readonly Reflejo Arquero = new Reflejo { textura = "Piedra/arquero", uv = Rect.MinMaxRect(160f / 1280f, 1f - 710f / 720f, 860f / 1280f, 1f - 10f / 720f) };
    static readonly Reflejo Wendigo = new Reflejo { textura = "Piedra/wendigo", uv = Rect.MinMaxRect(450f / 1280f, 1f - 420f / 720f, 870f / 1280f, 1f) };
    static readonly Reflejo Murther = new Reflejo { textura = "VidaMurther/vida_00", uv = Rect.MinMaxRect(360f / 1280f, 1f - 620f / 720f, 960f / 1280f, 1f - 20f / 720f) };

    static Texture2D[] texCuerpo = new Texture2D[3];      // cuerpo de cada piedra (forma de la animación de la llave)
    static Sprite[] sprMascara = new Sprite[3];           // zona de cristal donde se ve el reflejo
    Transform lienzo;
    Text titulo;
    readonly RectTransform[] iconos = new RectTransform[3];

    public static PiedraEspejo Crear()
    {
        var go = new GameObject("Piedras espejo");
        return go.AddComponent<PiedraEspejo>();
    }

    public static void Reiniciar() { Obtenidas = 0; Ocupada = false; }

    void Awake()
    {
        var c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 110;
        var e = gameObject.AddComponent<CanvasScaler>();
        e.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        e.referenceResolution = new Vector2(1920f, 1080f);
        e.matchWidthOrHeight = 1f;
        lienzo = transform;
    }

    void Start()
    {
        // Piedras de niveles anteriores en su sitio.
        for (int i = 0; i < Obtenidas; i++)
            iconos[i] = Piedra(lienzo, "Icono " + (i + 1), IconoPos(i), 104f, ReflejoFinal(i + 1), i);
    }

    static Vector2 IconoPos(int i) { return new Vector2(88f + i * 118f, 82f); }   // abajo a la izquierda (ancla inferior izquierda)

    static Reflejo[] ReflejoFinal(int nivel)
    {
        if (nivel == 1) return new[] { Corredor };
        if (nivel == 2) return new[] { Arquero };
        return new[] { Murther };
    }

    // Llamado al tomar la llave: da la piedra del nivel y la presenta.
    public void Otorgar(int nivel, Vector2 ranura)
    {
        if (nivel < 1 || nivel > 3 || nivel <= Obtenidas) { CamaraNivel.Restablecer(); return; }
        Obtenidas = nivel;
        Ocupada = true;
        StartCoroutine(Presentar(nivel, ranura));
    }

    IEnumerator Presentar(int nivel, Vector2 ranura)
    {
        formaGrande = Mathf.Clamp(nivel - 1, 0, 2);
        var velo = Imagen(lienzo, "Velo", null, Vector2.zero, Vector2.zero, true);
        var rv = velo.rectTransform;
        rv.anchorMin = Vector2.zero; rv.anchorMax = Vector2.one; rv.offsetMin = rv.offsetMax = Vector2.zero;
        velo.color = new Color(0f, 0f, 0f, 0f);

        titulo = TextoTitulo(lienzo, "PIEDRA " + nivel + " DE 3");
        var grande = Piedra(lienzo, "Piedra grande", Vector2.zero, 560f, ReflejoInicial(nivel), nivel - 1);
        grande.anchorMin = grande.anchorMax = new Vector2(0.5f, 0.5f);
        grande.anchoredPosition = ranura;
        // Resplandor ámbar detrás de la piedra.
        var halo = Imagen(grande, "Halo", VidaMurtherHUD.TexturaHalo(), Vector2.zero, new Vector2(1000f, 1000f), false);
        halo.rectTransform.anchorMin = halo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        halo.rectTransform.anchoredPosition = Vector2.zero;
        halo.rectTransform.SetAsFirstSibling();
        halo.color = new Color(1f, 0.72f, 0.35f, 0.5f);
        var grupo = grande.gameObject.AddComponent<CanvasGroup>();
        var grupoTitulo = titulo.gameObject.AddComponent<CanvasGroup>();

        // Sale de la ranura de la llave y se acerca al centro mientras la cámara se acerca a ella; al final, un pequeño rebote.
        const float sale = 1.6f;
        var centro = new Vector2(0f, 20f);
        for (float t = 0f; t < sale; t += Time.unscaledDeltaTime)
        {
            float k = t / sale;
            float m = Mathf.SmoothStep(0f, 1f, k);
            CamaraNivel.Zoom = Mathf.Lerp(1f, 1.7f, m);
            grande.anchoredPosition = Vector2.Lerp(ranura, centro, m);
            float esc = k < 0.8f ? Mathf.Lerp(0.12f, 1.12f, Mathf.SmoothStep(0f, 1f, k / 0.8f)) : Mathf.Lerp(1.12f, 1f, (k - 0.8f) / 0.2f);
            grande.localScale = Vector3.one * esc;
            grupo.alpha = Mathf.Clamp01(k * 4f);
            grupoTitulo.alpha = Mathf.Clamp01(k * 2f);
            velo.color = new Color(0f, 0f, 0f, 0.55f * Mathf.Clamp01(k * 2f));
            yield return null;
        }
        CamaraNivel.Zoom = 1.7f;
        grande.anchoredPosition = centro;
        grande.localScale = Vector3.one;
        grupo.alpha = grupoTitulo.alpha = 1f;

        yield return new WaitForSecondsRealtime(2.2f);

        if (nivel == 3)
        {
            // El reflejo cambia: primero los tres enemigos juntos y al final Murther.
            yield return CambiarReflejo(grande, new[] { Corredor, Arquero, Wendigo });
            yield return new WaitForSecondsRealtime(2.4f);
            yield return CambiarReflejo(grande, new[] { Murther });
            yield return new WaitForSecondsRealtime(2.6f);
        }

        // La piedra viaja a su lugar, abajo a la izquierda.
        var destino = IconoPos(nivel - 1);
        var inicio = grande.anchoredPosition;
        var padre = (RectTransform)lienzo;
        Vector2 destinoCentro = new Vector2(destino.x - padre.rect.width * 0.5f, destino.y - padre.rect.height * 0.5f);
        for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.8f; k = k * k * (3f - 2f * k);
            CamaraNivel.Zoom = Mathf.Lerp(1.7f, 1f, k);                // la cámara vuelve a Murther
            grande.anchoredPosition = Vector2.Lerp(inicio, destinoCentro, k);
            grande.localScale = Vector3.one * Mathf.Lerp(1f, 104f / 560f, k);
            grupoTitulo.alpha = 1f - k;
            velo.color = new Color(0f, 0f, 0f, 0.55f * (1f - k));
            yield return null;
        }
        CamaraNivel.Restablecer();
        Destroy(grande.gameObject);
        Destroy(titulo.gameObject);
        Destroy(velo.gameObject);
        iconos[nivel - 1] = Piedra(lienzo, "Icono " + nivel, destino, 104f, ReflejoFinal(nivel), nivel - 1);
        Ocupada = false;
    }

    static Reflejo[] ReflejoInicial(int nivel)
    {
        return new[] { nivel == 1 ? Corredor : nivel == 2 ? Arquero : Wendigo };
    }

    IEnumerator CambiarReflejo(RectTransform piedra, Reflejo[] nuevos)
    {
        var cont = piedra.Find("Reflejo").GetComponent<CanvasGroup>();
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime) { cont.alpha = 1f - t / 0.4f; yield return null; }
        PonerReflejos(piedra.Find("Reflejo"), piedra.sizeDelta.x, nuevos, formaGrande);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { cont.alpha = t / 0.5f; yield return null; }
        cont.alpha = 1f;
    }

    // ---------- Dibujo de la piedra ----------

    // Piedra con la forma de la animación de la llave (1: arco de "la puerta", 2: gota, 3: redonda), de cristal ámbar,
    // con el reflejo del enemigo dentro y un brillo encima.
    static RectTransform Piedra(Transform padre, string nombre, Vector2 pos, float tam, Reflejo[] reflejos, int forma)
    {
        if (texCuerpo[0] == null) CrearTexturas();
        forma = Mathf.Clamp(forma, 0, 2);
        var raiz = Imagen(padre, nombre, texCuerpo[forma], pos, new Vector2(tam, tam), true);
        var rt = raiz.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;       // esquina inferior izquierda; la grande se re-ancla al centro
        rt.anchoredPosition = pos;

        // El reflejo solo se ve dentro del cristal de la piedra (máscara con su forma).
        var cont = new GameObject("Reflejo", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Mask));
        cont.transform.SetParent(rt, false);
        var rc = (RectTransform)cont.transform;
        rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(0.5f, 0.5f);
        rc.sizeDelta = new Vector2(tam, tam);
        rc.anchoredPosition = Vector2.zero;
        var mascara = cont.GetComponent<Image>();
        mascara.sprite = sprMascara[forma];
        mascara.raycastTarget = false;
        cont.GetComponent<Mask>().showMaskGraphic = false;
        PonerReflejos(rc, tam, reflejos, forma);
        return rt;
    }

    int formaGrande;

    // Cada enemigo se ajusta al cristal de su piedra (cuadrado inscrito en la forma), sin cortarse.
    static void PonerReflejos(Transform cont, float tam, Reflejo[] reflejos, int forma)
    {
        for (int i = cont.childCount - 1; i >= 0; i--) Destroy(cont.GetChild(i).gameObject);
        int n = reflejos.Length;
        float[] ladoUno = { 0.42f, 0.335f, 0.463f };           // arco, gota, redonda
        float[] alturaUno = { -0.07f, -0.10f, 0f };
        forma = Mathf.Clamp(forma, 0, 2);
        float lado = n == 1 ? tam * ladoUno[forma] : tam * 0.19f;
        Vector2[] sitios = n == 1
            ? new[] { new Vector2(0f, tam * alturaUno[forma]) }
            : new[] { new Vector2(-tam * 0.1f, -tam * 0.075f), new Vector2(tam * 0.1f, -tam * 0.075f), new Vector2(0f, tam * 0.115f) };
        for (int i = 0; i < n; i++)
        {
            var tex = Resources.Load<Texture2D>(reflejos[i].textura);
            var img = Imagen(cont, "Enemigo " + i, tex, sitios[i], new Vector2(lado, lado), false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = sitios[i];
            var r = reflejos[i].uv;
            img.uvRect = new Rect(r.xMax, r.y, -r.width, r.height);       // el espejo invierte la imagen
            img.color = new Color(1f, 0.9f, 0.72f, 0.95f);       // tinte ámbar de la piedra
        }
    }

    static RawImage Imagen(Transform padre, string nombre, Texture textura, Vector2 pos, Vector2 tam, bool raiz)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(padre, false);
        var img = go.GetComponent<RawImage>();
        img.texture = textura;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.sizeDelta = tam;
        rt.anchoredPosition = pos;
        if (textura == null) img.color = Color.white;
        return img;
    }

    static Text TextoTitulo(Transform padre, string texto)
    {
        var go = new GameObject("Titulo piedra", typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1200f, 80f);
        rt.anchoredPosition = new Vector2(0f, -330f);
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 58;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.93f, 0.9f, 0.82f);
        t.text = texto;
        t.raycastTarget = false;
        var o = go.GetComponent<Outline>();
        o.effectColor = Color.black;
        o.effectDistance = new Vector2(4f, -4f);
        return t;
    }

    // Distancia con signo al borde de cada forma (negativa dentro), en coordenadas de -1 a 1.
    static float Forma(int f, float x, float y)
    {
        if (f == 0)                                    // arco: rectángulo con la parte de arriba redonda
        {
            if (y > 0.25f) return Mathf.Sqrt(x * x + (y - 0.25f) * (y - 0.25f)) - 0.56f;
            return Mathf.Max(Mathf.Abs(x) - 0.56f, Mathf.Abs(y + 0.3f) - 0.55f);
        }
        if (f == 1)                                    // gota
        {
            if (y < -0.2f) return Mathf.Sqrt(x * x + (y + 0.2f) * (y + 0.2f)) - 0.6f;
            float t = (y + 0.2f) / 1.1f;
            if (t >= 1f) return y - 0.9f + Mathf.Abs(x);
            return Mathf.Abs(x) - 0.6f * Mathf.Pow(1f - t, 1.4f);
        }
        return Mathf.Sqrt(x * x + y * y) - 0.78f;      // redonda
    }

    // Texturas procedurales: cuerpo de piedra ámbar (borde oscuro biselado, cristal en el centro, brillo)
    // y la máscara de su cristal.
    static void CrearTexturas()
    {
        const int N = 256;
        float c = (N - 1) * 0.5f;
        for (int f = 0; f < 3; f++)
        {
            var cuerpo = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var mask = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var a = new Color[N * N];
            var m = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Forma(f, dx, dy) * 0.5f * N;                       // en píxeles
                    float afuera = Mathf.Clamp01(0.5f - d);                      // borde suavizado
                    Color px = Color.clear;
                    if (afuera > 0f)
                    {
                        float ruido = Mathf.PerlinNoise(x * 0.04f + f * 7f, y * 0.04f) * 0.6f + Mathf.PerlinNoise(x * 0.18f, y * 0.18f) * 0.4f;
                        float grosor = -d;                                       // píxeles hacia adentro
                        Color marron = Color.Lerp(new Color(0.24f, 0.15f, 0.09f), new Color(0.62f, 0.42f, 0.2f), Mathf.Clamp01(0.5f + dy * 0.45f + (ruido - 0.5f) * 0.4f));
                        if (grosor < 6f) marron = Color.Lerp(new Color(0.07f, 0.05f, 0.04f), marron, grosor / 6f);   // contorno de tinta
                        if (grosor > 16f)
                        {
                            // cristal oscuro donde va el reflejo
                            float v = Mathf.Lerp(0.16f, 0.08f, Mathf.Clamp01(0.5f - dy * 0.5f));
                            marron = new Color(v * 1.15f, v, v * 0.8f, 1f);
                        }
                        px = new Color(marron.r, marron.g, marron.b, afuera);
                    }
                    a[y * N + x] = px;
                    m[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - (d + 16f)));
                }
            // Brillo de vidrio arriba a la izquierda, dentro del cristal.
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    if (m[y * N + x].a < 0.5f) continue;
                    float dx = (x - c) / c + 0.3f, dy = (y - c) / c - 0.34f;
                    float r = Mathf.Sqrt(dx * dx * 1.8f + dy * dy);
                    float brillo = r < 0.22f ? 0.5f * (1f - r / 0.22f) : 0f;
                    if (brillo > 0f) a[y * N + x] = Color.Lerp(a[y * N + x], Color.white, brillo);
                }
            cuerpo.SetPixels(a); cuerpo.Apply(false);
            mask.SetPixels(m); mask.Apply(false);
            texCuerpo[f] = cuerpo;
            sprMascara[f] = Sprite.Create(mask, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
