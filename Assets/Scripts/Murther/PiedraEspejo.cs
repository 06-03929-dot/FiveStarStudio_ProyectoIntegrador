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

    static Texture2D texPiedra, texVidrio;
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
            iconos[i] = Piedra(lienzo, "Icono " + (i + 1), IconoPos(i), 104f, ReflejoFinal(i + 1));
    }

    static Vector2 IconoPos(int i) { return new Vector2(88f + i * 118f, 82f); }   // abajo a la izquierda (ancla inferior izquierda)

    static Reflejo[] ReflejoFinal(int nivel)
    {
        if (nivel == 1) return new[] { Corredor };
        if (nivel == 2) return new[] { Arquero };
        return new[] { Murther };
    }

    // Llamado al tomar la llave: da la piedra del nivel y la presenta.
    public void Otorgar(int nivel)
    {
        if (nivel < 1 || nivel > 3 || nivel <= Obtenidas) return;
        Obtenidas = nivel;
        Ocupada = true;
        StartCoroutine(Presentar(nivel));
    }

    IEnumerator Presentar(int nivel)
    {
        var velo = Imagen(lienzo, "Velo", null, Vector2.zero, Vector2.zero, true);
        var rv = velo.rectTransform;
        rv.anchorMin = Vector2.zero; rv.anchorMax = Vector2.one; rv.offsetMin = rv.offsetMax = Vector2.zero;
        velo.color = new Color(0f, 0f, 0f, 0f);

        titulo = TextoTitulo(lienzo, "PIEDRA " + nivel + " DE 3");
        var grande = Piedra(lienzo, "Piedra grande", Vector2.zero, 560f, ReflejoInicial(nivel));
        grande.anchorMin = grande.anchorMax = new Vector2(0.5f, 0.5f);
        grande.anchoredPosition = new Vector2(0f, 20f);
        var grupo = grande.gameObject.AddComponent<CanvasGroup>();
        var grupoTitulo = titulo.gameObject.AddComponent<CanvasGroup>();

        // Aparece con un pequeño rebote.
        for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.7f;
            float esc = k < 0.7f ? Mathf.Lerp(0.2f, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f);
            grande.localScale = Vector3.one * esc;
            grupo.alpha = grupoTitulo.alpha = Mathf.Clamp01(k * 2f);
            velo.color = new Color(0f, 0f, 0f, 0.55f * Mathf.Clamp01(k * 2f));
            yield return null;
        }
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
            grande.anchoredPosition = Vector2.Lerp(inicio, destinoCentro, k);
            grande.localScale = Vector3.one * Mathf.Lerp(1f, 104f / 560f, k);
            grupoTitulo.alpha = 1f - k;
            velo.color = new Color(0f, 0f, 0f, 0.55f * (1f - k));
            yield return null;
        }
        Destroy(grande.gameObject);
        Destroy(titulo.gameObject);
        Destroy(velo.gameObject);
        iconos[nivel - 1] = Piedra(lienzo, "Icono " + nivel, destino, 104f, ReflejoFinal(nivel));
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
        PonerReflejos(piedra.Find("Reflejo"), piedra.sizeDelta.x, nuevos);
        for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime) { cont.alpha = t / 0.5f; yield return null; }
        cont.alpha = 1f;
    }

    // ---------- Dibujo de la piedra ----------

    // Piedra (anillo oscuro agrietado + cristal plateado) con su reflejo dentro y un brillo de vidrio encima.
    static RectTransform Piedra(Transform padre, string nombre, Vector2 pos, float tam, Reflejo[] reflejos)
    {
        if (texPiedra == null) CrearTexturas();
        var raiz = Imagen(padre, nombre, texPiedra, pos, new Vector2(tam, tam), true);
        var rt = raiz.rectTransform;
        rt.anchorMin = rt.anchorMax = Vector2.zero;       // esquina inferior izquierda; la grande se re-ancla al centro
        rt.anchoredPosition = pos;

        var cont = new GameObject("Reflejo", typeof(RectTransform), typeof(CanvasGroup));
        cont.transform.SetParent(rt, false);
        var rc = (RectTransform)cont.transform;
        rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(0.5f, 0.5f);
        rc.sizeDelta = new Vector2(tam, tam);
        rc.anchoredPosition = Vector2.zero;
        PonerReflejos(rc, tam, reflejos);

        var vidrio = Imagen(rt, "Vidrio", texVidrio, Vector2.zero, new Vector2(tam, tam), false);
        vidrio.rectTransform.anchorMin = vidrio.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        vidrio.rectTransform.anchoredPosition = Vector2.zero;
        return rt;
    }

    static void PonerReflejos(Transform cont, float tam, Reflejo[] reflejos)
    {
        for (int i = cont.childCount - 1; i >= 0; i--) Destroy(cont.GetChild(i).gameObject);
        int n = reflejos.Length;
        float lado = n == 1 ? tam * 0.74f : tam * 0.42f;
        Vector2[] sitios = n == 1
            ? new[] { Vector2.zero }
            : new[] { new Vector2(-tam * 0.19f, -tam * 0.15f), new Vector2(tam * 0.19f, -tam * 0.15f), new Vector2(0f, tam * 0.19f) };
        for (int i = 0; i < n; i++)
        {
            var tex = Resources.Load<Texture2D>(reflejos[i].textura);
            var img = Imagen(cont, "Enemigo " + i, tex, sitios[i], new Vector2(lado, lado), false);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition = sitios[i];
            var r = reflejos[i].uv;
            img.uvRect = new Rect(r.xMax, r.y, -r.width, r.height);       // el espejo invierte la imagen
            img.color = new Color(0.93f, 0.96f, 1f, 0.95f);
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

    // Texturas procedurales: roca oscura agrietada con el centro de cristal plateado, y el brillo del vidrio.
    static void CrearTexturas()
    {
        const int N = 256;
        var pied = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var vid = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var a = new Color[N * N];
        var b = new Color[N * N];
        float c = (N - 1) * 0.5f;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x - c) / c, dy = (y - c) / c;
                float ang = Mathf.Atan2(dy, dx);
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                // Borde irregular de roca.
                float borde = 0.97f - 0.05f * Mathf.PerlinNoise(Mathf.Cos(ang) * 1.6f + 5f, Mathf.Sin(ang) * 1.6f + 5f)
                              - 0.02f * Mathf.PerlinNoise(Mathf.Cos(ang) * 5f + 9f, Mathf.Sin(ang) * 5f + 9f);
                float interior = 0.76f;
                Color px = Color.clear;
                Color vc = Color.clear;
                if (r <= borde)
                {
                    float ruido = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.6f + Mathf.PerlinNoise(x * 0.2f, y * 0.2f) * 0.4f;
                    if (r > interior)
                    {
                        float v = 0.07f + 0.17f * ruido;
                        float fis = Mathf.PerlinNoise(x * 0.09f + 40f, y * 0.09f + 40f);
                        if (Mathf.Abs(fis - 0.5f) < 0.018f) v = 0.01f;                 // fisuras negras
                        float luz = Mathf.Clamp01(0.5f - dy * 0.5f + dx * -0.15f);      // arriba-izquierda más claro
                        px = new Color(v + 0.05f * luz, v + 0.045f * luz, v + 0.04f * luz, 1f);
                        if (r > borde - 0.02f) px = Color.Lerp(px, Color.black, 0.8f);
                    }
                    else
                    {
                        // Espejo: plateado, más claro arriba a la izquierda.
                        float d = Mathf.Clamp01(1f - (dx * -0.45f + dy * 0.55f + 1f) * 0.5f);
                        float v = Mathf.Lerp(0.9f, 0.52f, d) - 0.04f * ruido;
                        px = new Color(v * 0.97f, v, v * 1.03f, 1f);
                        float aro = Mathf.InverseLerp(interior, interior - 0.06f, r);   // sombra interior junto al borde
                        px = Color.Lerp(px, new Color(0.15f, 0.16f, 0.18f, 1f), Mathf.Clamp01(aro) * 0.7f);
                    }
                }
                a[y * N + x] = px;

                // Vidrio: viñeta suave y brillo en arco arriba a la izquierda (solo dentro del espejo).
                if (r < interior)
                {
                    float alfa = 0f;
                    float rb = Mathf.Sqrt((dx + 0.33f) * (dx + 0.33f) + (dy - 0.36f) * (dy - 0.36f));
                    if (rb < 0.3f) alfa = Mathf.Max(alfa, 0.5f * (1f - rb / 0.3f));
                    float arco = Mathf.Abs(r - 0.66f);
                    if (arco < 0.025f && dx < -0.1f && dy > 0.05f) alfa = Mathf.Max(alfa, 0.55f * (1f - arco / 0.025f));
                    vc = new Color(1f, 1f, 1f, alfa);
                }
                b[y * N + x] = vc;
            }
        pied.SetPixels(a); pied.Apply(false);
        vid.SetPixels(b); vid.Apply(false);
        texPiedra = pied;
        texVidrio = vid;
    }
}
