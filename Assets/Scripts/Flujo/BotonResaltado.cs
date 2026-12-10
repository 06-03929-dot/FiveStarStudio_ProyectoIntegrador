using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Botón del menú con borde y relleno; se resalta al pasar el cursor (o al seleccionar con teclado o control)
// Al elegirlo (clic, Enter o el botón del control) una plumilla le traza una línea de tinta negra por el centro,
// encima del nombre.
public class BotonResaltado : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler,
    IPointerClickHandler, ISubmitHandler
{
    public Text texto;
    public Graphic borde;
    public Graphic relleno;
    public Color colorTexto = new Color(0.95f, 0.95f, 0.97f);
    public Color colorTextoResaltado = new Color(0.86f, 0.86f, 0.89f);
    public Color colorBorde = new Color(0.66f, 0.66f, 0.69f, 0.4f);
    public Color colorBordeResaltado = new Color(0.8f, 0.8f, 0.84f, 0.75f);
    public Color colorRelleno = new Color(0.03f, 0.03f, 0.06f, 0.78f);
    public Color colorRellenoResaltado = new Color(0.17f, 0.17f, 0.19f, 0.9f);
    public float escalaResaltado = 1.08f;
    public float velocidad = 12f;

    bool resaltado, marcado;
    Image trazo;
    float progresoTrazo;
    static Sprite spriteTrazo;

    void Awake()
    {
        var rt = (RectTransform)transform;
        var go = new GameObject("Trazo de plumilla", typeof(RectTransform), typeof(Image));
        var t = (RectTransform)go.transform;
        t.SetParent(rt, false);
        t.anchorMin = new Vector2(0.05f, 0.3f);
        t.anchorMax = new Vector2(0.95f, 0.7f);
        t.offsetMin = t.offsetMax = Vector2.zero;
        t.SetAsLastSibling();                       // encima de las letras: tacha el nombre elegido
        trazo = go.GetComponent<Image>();
        trazo.sprite = SpriteTrazo();
        trazo.type = Image.Type.Filled;
        trazo.fillMethod = Image.FillMethod.Horizontal;
        trazo.fillOrigin = (int)Image.OriginHorizontal.Left;
        trazo.fillAmount = 0f;
        trazo.raycastTarget = false;
    }

    void OnEnable() { resaltado = marcado = false; progresoTrazo = 0f; Aplicar(1f); }
    void OnDisable() { Aplicar(1f); }

    // El ratón mueve la selección: así nunca quedan dos botones resaltados a la vez
    // (uno elegido con el control o las flechas y otro bajo el cursor).
    public void OnPointerEnter(PointerEventData e)
    {
        resaltado = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnPointerExit(PointerEventData e)
    {
        resaltado = false;
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }
    public void OnSelect(BaseEventData e) { resaltado = true; }
    public void OnDeselect(BaseEventData e) { resaltado = false; marcado = false; }

    // La línea solo aparece al elegir el botón, no al pasar el cursor; vuelve a trazarse con cada clic.
    public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Marcar(); }
    public void OnSubmit(BaseEventData e) { Marcar(); }

    void Marcar()
    {
        marcado = true;
        progresoTrazo = 0f;
        foreach (var otro in FindObjectsByType<BotonResaltado>(FindObjectsSortMode.None))
            if (otro != this) otro.marcado = false;
    }

    void Update()
    {
        // La plumilla dibuja la línea de izquierda a derecha; al desmarcarse, la tinta se desvanece.
        progresoTrazo = Mathf.Clamp01(progresoTrazo + Time.unscaledDeltaTime * (marcado ? 1f / 0.32f : -1f / 0.18f));
        if (trazo != null)
        {
            trazo.fillAmount = marcado ? 1f - (1f - progresoTrazo) * (1f - progresoTrazo) : 1f;
            trazo.color = new Color(1f, 1f, 1f, marcado ? 1f : progresoTrazo);
        }

        float objetivo = resaltado ? escalaResaltado : 1f;
        float actual = transform.localScale.x;
        Aplicar(Mathf.Lerp(actual, objetivo, 1f - Mathf.Exp(-velocidad * Time.unscaledDeltaTime)));
    }

    void Aplicar(float escala)
    {
        transform.localScale = new Vector3(escala, escala, 1f);
        float k = Mathf.InverseLerp(1f, escalaResaltado, escala);
        if (texto != null) texto.color = Color.Lerp(colorTexto, colorTextoResaltado, k);
        if (borde != null) borde.color = Color.Lerp(colorBorde, colorBordeResaltado, k);
        if (relleno != null) relleno.color = Color.Lerp(colorRelleno, colorRellenoResaltado, k);
    }

    // Línea de tinta como hecha con plumilla: entra con presión (una gota), se engrosa, ondula un poco y termina en
    // una punta con un pequeño rasguño. Tinta negra con un filo gris muy fino para que se distinga sobre el botón.
    static Sprite SpriteTrazo()
    {
        if (spriteTrazo != null) return spriteTrazo;
        const int an = 512, al = 44;
        var px = new Color[an * al];
        var negro = new Color(0.02f, 0.018f, 0.022f);
        var filo = new Color(0.32f, 0.31f, 0.34f);
        for (int x = 0; x < an; x++)
        {
            float u = x / (an - 1f);
            float centro = al * 0.5f + Mathf.Sin(u * 7.5f) * 1.8f + Mathf.Sin(u * 23f) * 0.6f - Mathf.Pow(Mathf.Max(0f, u - 0.88f) / 0.12f, 2f) * 9f;
            float grueso = 5.5f + 6.5f * Mathf.Sin(Mathf.Clamp01(u / 0.92f) * Mathf.PI) * (0.8f + 0.2f * Mathf.PerlinNoise(u * 18f, 0.4f));
            if (u < 0.035f) grueso = Mathf.Lerp(10f, grueso, u / 0.035f);                       // gota al apoyar la plumilla
            if (u > 0.92f) grueso *= 1f - (u - 0.92f) / 0.08f * 0.85f;
            for (int y = 0; y < al; y++)
            {
                float d = Mathf.Abs(y + 0.5f - centro) - grueso;
                float grano = Mathf.PerlinNoise(x * 0.15f, y * 0.6f);
                if (d > 2.6f) continue;
                float alfa = Mathf.Clamp01(2.6f - d);
                var c = d > -1.2f ? filo : Color.Lerp(negro, new Color(0.1f, 0.095f, 0.11f), grano * 0.5f);
                if (grano > 0.8f && d < -1.2f) c = Color.Lerp(c, filo, 0.35f);                     // tinta seca, con brillo
                c.a = alfa;
                px[y * an + x] = c;
            }
        }
        var tex = new Texture2D(an, al, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels(px);
        tex.Apply(false);
        spriteTrazo = Sprite.Create(tex, new Rect(0, 0, an, al), new Vector2(0.5f, 0.5f), 100f);
        return spriteTrazo;
    }
}
