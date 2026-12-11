using UnityEngine;
using UnityEngine.UI;

// Créditos como los de una película: suben despacio con su música ("creditos" de la carpeta Musica). Se ven desde el
// botón "Créditos" del menú y solos al terminar el juego. Al final regresan al menú; "Volver", Esc o B los saltan.
// El texto está en TextosJuego.Creditos. MenuPrincipalUI lo pone sobre el panel de créditos.
public class CreditosRodantes : MonoBehaviour
{
    public static bool AlLlegarAlMenu;        // lo activa el último nivel: el menú abre directo los créditos

    public MenuPrincipalUI menu;

    const float Velocidad = 65f;              // unidades de pantalla por segundo (pantalla de 1080 de alto)
    const float PausaFinal = 8f;              // cuánto se queda "Gracias por jugar" al final

    static readonly Color Crema = new Color(0.93f, 0.9f, 0.84f);

    RectTransform lista;
    AudioSource musica;
    float posicion, finRecorrido, esperaFinal;
    float centroUltimo;                       // distancia del inicio de la lista al centro del último renglón
    bool terminado;

    void OnEnable()
    {
        if (lista == null) Construir();
        posicion = 0f;
        esperaFinal = 0f;
        terminado = false;
        lista.anchoredPosition = Vector2.zero;
        if (menu != null && menu.musicaMenu != null) menu.musicaMenu.Stop();
        if (musica.clip != null) musica.Play();
    }

    void OnDisable()
    {
        if (musica != null) musica.Stop();
        // Al volver al menú regresa su canción (no cuando se está cambiando de escena).
        if (!gameObject.scene.isLoaded || menu == null || menu.musicaMenu == null) return;
        if (menu.musicaMenu.clip != null && menu.musicaMenu.isActiveAndEnabled) menu.musicaMenu.Play();
    }

    void Update()
    {
        if (terminado) return;
        // Empieza debajo de la pantalla y termina cuando el último renglón llega al centro.
        finRecorrido = centroUltimo + ((RectTransform)transform).rect.height * 0.5f;
        float paso = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        if (posicion < finRecorrido)
        {
            posicion = Mathf.Min(finRecorrido, posicion + Velocidad * paso);
            lista.anchoredPosition = new Vector2(0f, posicion);
            return;
        }
        esperaFinal += paso;
        if (esperaFinal >= PausaFinal && menu != null)
        {
            terminado = true;
            menu.TerminarCreditos();
        }
    }

    void Construir()
    {
        // El título y el texto fijos de la escena se cambian por la lista que sube.
        foreach (var nombre in new[] { "Titulo", "Info" })
        {
            var viejo = transform.Find(nombre);
            if (viejo != null) viejo.gameObject.SetActive(false);
        }

        var velo = new GameObject("Fondo creditos", typeof(RectTransform), typeof(Image));
        velo.transform.SetParent(transform, false);
        var rv = (RectTransform)velo.transform;
        rv.anchorMin = Vector2.zero; rv.anchorMax = Vector2.one; rv.offsetMin = rv.offsetMax = Vector2.zero;
        velo.GetComponent<Image>().color = new Color(0.01f, 0.01f, 0.015f, 0.9f);
        velo.transform.SetSiblingIndex(0);

        lista = new GameObject("Lista", typeof(RectTransform)).GetComponent<RectTransform>();
        lista.SetParent(transform, false);
        lista.anchorMin = lista.anchorMax = new Vector2(0.5f, 0f);
        lista.pivot = new Vector2(0.5f, 1f);
        lista.sizeDelta = new Vector2(1600f, 0f);
        lista.SetSiblingIndex(1);

        float y = 0f;
        Titulo(TextosJuego.TituloCreditos, 120, ref y);
        y += 60f;
        foreach (var linea in TextosJuego.Creditos.Split('\n'))
        {
            if (linea.Length == 0) { y += 70f; continue; }
            if (linea[0] == '#') Titulo(linea.Substring(1), 100, ref y);          // títulos con las letras del menú
            else if (linea[0] == '*') Renglon(linea.Substring(1), 58, ref y);    // subtítulo
            else Renglon(linea, 46, ref y);
        }

        // "Volver" queda abajo a la derecha, para no tapar los nombres.
        var boton = GetComponentInChildren<Button>(true);
        if (boton != null)
        {
            var volver = (RectTransform)boton.transform;
            volver.anchorMin = volver.anchorMax = volver.pivot = new Vector2(1f, 0f);
            volver.anchoredPosition = new Vector2(-40f, 36f);
            volver.sizeDelta = new Vector2(260f, 70f);
            var texto = volver.GetComponentInChildren<Text>();
            if (texto != null) texto.fontSize = 38;
            volver.SetAsLastSibling();
        }

        musica = AudioJuego.Fuente(gameObject, AudioJuego.Clip("Creditos"), false, 0.8f);
    }

    void Renglon(string contenido, int tamano, ref float y)
    {
        float alto = tamano * 1.35f;
        var t = NuevoTexto(lista, contenido, tamano, y, alto);
        t.color = Crema;
        var borde = t.gameObject.AddComponent<Outline>();
        borde.effectColor = Color.black;
        borde.effectDistance = new Vector2(3f, -3f);
        centroUltimo = y + alto * 0.5f;
        y += alto;
    }

    void Titulo(string contenido, int tamano, ref float y)
    {
        float alto = tamano * 1.45f;
        // Cada título en su propia caja: las capas del efecto de hueso quedan juntas y en orden.
        var caja = new GameObject("Titulo " + contenido, typeof(RectTransform)).GetComponent<RectTransform>();
        caja.SetParent(lista, false);
        caja.anchorMin = caja.anchorMax = caja.pivot = new Vector2(0.5f, 1f);
        caja.anchoredPosition = new Vector2(0f, -y);
        caja.sizeDelta = new Vector2(1600f, alto);
        // Con las mismas letras dibujadas del título del menú (Resources/Titulo/Creditos*); si faltara, letras de hueso.
        var dibujo = Resources.Load<Texture2D>("Titulo/Creditos" + SinAcentos(contenido));
        if (dibujo != null)
        {
            var go = new GameObject("Titulo dibujado", typeof(RectTransform), typeof(RawImage));
            var rt = (RectTransform)go.transform;
            rt.SetParent(caja, false);
            float escala = tamano * 0.0068f;
            rt.sizeDelta = new Vector2(dibujo.width * escala, dibujo.height * escala);
            rt.anchoredPosition = new Vector2(0f, -(dibujo.height - 135f) * escala * 0.5f);
            var imagen = go.GetComponent<RawImage>();
            imagen.texture = dibujo;
            imagen.raycastTarget = false;
        }
        else TituloMenu.Aplicar(NuevoTexto(caja, contenido, tamano, 0f, alto), tamano);
        centroUltimo = y + alto * 0.5f;
        y += alto + 14f;
    }

    // "Dirección de Arte" -> "DIRECCIONDEARTE": el nombre de su imagen.
    static string SinAcentos(string texto)
    {
        var sb = new System.Text.StringBuilder();
        foreach (char c in texto.ToUpperInvariant().Normalize(System.Text.NormalizationForm.FormD))
            if (c >= 'A' && c <= 'Z') sb.Append(c);
        return sb.ToString();
    }

    static Text NuevoTexto(Transform padre, string contenido, int tamano, float y, float alto)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -y);
        rt.sizeDelta = new Vector2(1600f, alto);
        var t = go.GetComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = contenido;
        t.fontSize = tamano;
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }
}
