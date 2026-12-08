using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Menú principal animado con las tres capas de la carpeta "Menu principal/menu animado": las ruinas del fondo
// flotan despacio, el escenario se mueve con profundidad al mover el ratón o el joystick y Murther respira.
// Va sobre la imagen fija del menú (ImagenMenu) y ocupa su mismo encuadre.
[RequireComponent(typeof(RectTransform))]
public class MenuAnimado : MonoBehaviour
{
    public Texture2D fondoTrasero;
    public Texture2D escenario;
    public Texture2D murther;

    // Dónde están los pies de Murther dentro de su capa (para que respire sin despegarse del piso).
    static readonly Vector2 Pies = new Vector2(0.489f, 0.225f);

    RectTransform atras, frente, personaje;
    Vector2 puntero;

    void Awake()
    {
        if (fondoTrasero == null || escenario == null || murther == null) return;      // queda la imagen fija
        var fija = GetComponent<Image>();
        if (fija != null) fija.enabled = false;
        atras = Capa("Ruinas del fondo", fondoTrasero, new Vector2(0.5f, 0.5f));
        frente = Capa("Escenario", escenario, new Vector2(0.5f, 0.5f));
        personaje = Capa("Murther", murther, Pies);
    }

    RectTransform Capa(string nombre, Texture2D textura, Vector2 pivote)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(RawImage));
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = pivote;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var imagen = go.GetComponent<RawImage>();
        imagen.texture = textura;
        imagen.raycastTarget = false;
        return rt;
    }

    // La palanca que más se esté empujando: la de cualquier control o joystick.
    static Vector2 Palanca()
    {
        Vector2 mejor = Vector2.zero;
        foreach (var g in Gamepad.all)
        {
            var izq = g.leftStick.ReadValue();
            var der = g.rightStick.ReadValue();
            if (izq.sqrMagnitude > mejor.sqrMagnitude) mejor = izq;
            if (der.sqrMagnitude > mejor.sqrMagnitude) mejor = der;
        }
        foreach (var j in Joystick.all)
        {
            var v = j.stick.ReadValue();
            if (v.sqrMagnitude > mejor.sqrMagnitude) mejor = v;
        }
        return mejor;
    }

    void Update()
    {
        if (atras == null) return;
        float t = Time.unscaledTime;

        // Profundidad con el ratón o el joystick (-1..1). Mientras se empuja una palanca manda ella; al soltarla,
        // vuelve a mandar la posición del ratón.
        Vector2 meta = Vector2.zero;
        var m = Mouse.current;
        if (m != null && Screen.width > 0 && Screen.height > 0)
        {
            var p = m.position.ReadValue();
            meta = new Vector2(Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f));
        }
        Vector2 palanca = Palanca();
        if (palanca.sqrMagnitude > 0.03f) meta = Vector2.ClampMagnitude(palanca, 1f);
        puntero = Vector2.Lerp(puntero, meta, 1f - Mathf.Exp(-4f * Time.unscaledDeltaTime));

        // Un poco más grandes que el cuadro: al moverse nunca dejan ver un borde.
        atras.localScale = Vector3.one * 1.15f;
        atras.anchoredPosition = new Vector2(Mathf.Sin(t * 0.23f) * 28f, Mathf.Sin(t * 0.37f) * 18f) - puntero * 60f;
        atras.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.19f) * 0.8f);

        float lento = 1.07f + 0.008f * Mathf.Sin(t * 0.3f);
        frente.localScale = Vector3.one * lento;
        Vector2 despl = new Vector2(Mathf.Sin(t * 0.17f) * 5f, Mathf.Sin(t * 0.3f) * 3f) - puntero * 32f;
        frente.anchoredPosition = despl;

        // Murther sigue al escenario (los pies siguen en su sitio) y respira.
        float aire = Mathf.Sin(t * 2.1f);
        var marco = ((RectTransform)transform).rect.size;
        Vector2 desdeCentro = Vector2.Scale(Pies - new Vector2(0.5f, 0.5f), marco);
        personaje.anchoredPosition = despl + desdeCentro * (lento - 1f) - puntero * 8f;   // un poco más cerca
        personaje.localScale = new Vector3(lento * (1f - 0.012f * aire), lento * (1f + 0.028f * aire), 1f);
    }
}
