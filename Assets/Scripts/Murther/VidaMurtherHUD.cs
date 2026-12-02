using System;
using UnityEngine;
using UnityEngine.UI;

// Vida de Murther en la esquina superior izquierda: la animación "Animación de vida muther"
// (Assets/Resources/VidaMurther). Con cada golpe de 5 % el daño se acumula y la animación avanza
// hasta el cuadro de ese daño; la imagen tiembla y se tiñe de rojo un instante.
[RequireComponent(typeof(MurtherVida))]
public class VidaMurtherHUD : MonoBehaviour
{
    public float altoEnPantalla = 150f;           // en una pantalla de referencia de 1920x1080
    public Vector2 margen = new Vector2(30f, 24f);
    public float cuadrosPorSegundo = 14f;        // lo bastante lento para ver cómo se borra
    public float duracionGolpe = 0.35f;

    // Recuadro del dibujo dentro de los cuadros de 1280x720 (el resto es transparente).
    static readonly Rect Recorte = Rect.MinMaxRect(370f / 1280f, 1f - 616f / 720f, 960f / 1280f, 1f - 62f / 720f);
    const float Proporcion = (960f - 370f) / (616f - 62f);

    // Cuadro que corresponde a cada daño acumulado: 0, 5, 10 ... 40 %. Las carpetas del equipo son
    // los tramos 10 % (cuadros 1-9), 20 % (10-20), 30 % (21-29, queda la cabeza) y 40 % (30-34).
    static readonly int[] CuadroPorDanio = { 0, 4, 9, 15, 20, 22, 29, 32, 34 };
    const float PasoDanio = 5f;

    MurtherVida vida;
    Texture2D[] cuadros;
    RawImage imagen;
    Text porcentaje;
    float cuadro, vidaAnterior, golpeT = 99f;

    void Start()
    {
        vida = GetComponent<MurtherVida>();
        cuadros = Resources.LoadAll<Texture2D>("VidaMurther");
        if (cuadros.Length == 0)
        {
            Debug.LogError("VidaMurtherHUD: no se encontraron los cuadros en Assets/Resources/VidaMurther.");
            enabled = false;
            return;
        }
        Array.Sort(cuadros, (a, b) => string.CompareOrdinal(a.name, b.name));
        CrearInterfaz();
        vidaAnterior = vida.Vida;
        cuadro = CuadroPara(vida.Vida);
        imagen.texture = cuadros[Mathf.RoundToInt(cuadro)];
    }

    void CrearInterfaz()
    {
        var lienzo = new GameObject("HUD Vida", typeof(Canvas), typeof(CanvasScaler));
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;                 // debajo del Game Over (4000) y del fundido (5000)
        var escala = lienzo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 1f;

        // Halo suave detrás: sin él, el cuerpo negro no se distingue del fondo oscuro del nivel.
        var halo = new GameObject("Halo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        halo.transform.SetParent(lienzo.transform, false);
        halo.texture = TexturaHalo();
        halo.raycastTarget = false;
        var rh = halo.rectTransform;
        rh.anchorMin = rh.anchorMax = new Vector2(0f, 1f);
        rh.pivot = new Vector2(0.5f, 0.5f);
        rh.sizeDelta = new Vector2(altoEnPantalla * Proporcion * 1.5f, altoEnPantalla * 1.5f);
        rh.anchoredPosition = new Vector2(margen.x + altoEnPantalla * Proporcion * 0.5f, -margen.y - altoEnPantalla * 0.5f);

        var go = new GameObject("Vida de Murther", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(lienzo.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(margen.x, -margen.y);
        rt.sizeDelta = new Vector2(altoEnPantalla * Proporcion, altoEnPantalla);
        imagen = go.GetComponent<RawImage>();
        imagen.uvRect = Recorte;
        imagen.raycastTarget = false;

        // Porcentaje de vida, debajo de la calavera.
        var texto = new GameObject("Porcentaje de vida", typeof(RectTransform), typeof(Text), typeof(Outline));
        texto.transform.SetParent(lienzo.transform, false);
        var rp = (RectTransform)texto.transform;
        rp.anchorMin = rp.anchorMax = rp.pivot = new Vector2(0f, 1f);
        rp.anchoredPosition = new Vector2(margen.x, -margen.y - altoEnPantalla - 2f);
        rp.sizeDelta = new Vector2(altoEnPantalla * Proporcion, 52f);
        porcentaje = texto.GetComponent<Text>();
        porcentaje.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        porcentaje.fontSize = 40;
        porcentaje.fontStyle = FontStyle.Bold;
        porcentaje.alignment = TextAnchor.MiddleCenter;
        porcentaje.raycastTarget = false;
        var borde = texto.GetComponent<Outline>();
        borde.effectColor = Color.black;
        borde.effectDistance = new Vector2(3f, -3f);
    }

    public static Texture2D TexturaHalo()
    {
        const int n = 96;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float r = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f).magnitude / (n * 0.5f);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.45f, r)) * 0.7f;
                tex.SetPixel(x, y, new Color(0.47f, 0.43f, 0.52f, a));     // malva de las sombras del escenario
            }
        tex.Apply();
        return tex;
    }

    float CuadroPara(float cantidad)
    {
        float danio = Mathf.Clamp(vida.vidaMaxima - cantidad, 0f, vida.vidaMaxima);
        float paso = Mathf.Min(danio / PasoDanio, CuadroPorDanio.Length - 1);
        int i = Mathf.FloorToInt(paso);
        int j = Mathf.Min(i + 1, CuadroPorDanio.Length - 1);
        return Mathf.Min(Mathf.Lerp(CuadroPorDanio[i], CuadroPorDanio[j], paso - i), cuadros.Length - 1);
    }

    void Update()
    {
        if (vida.Vida < vidaAnterior) golpeT = 0f;
        vidaAnterior = vida.Vida;

        float destino = CuadroPara(vida.Vida);
        // Si falta mucho recorrido (golpe mortal de la columna) avanza más deprisa.
        float velocidad = Mathf.Abs(destino - cuadro) > 10f ? cuadrosPorSegundo * 3f : cuadrosPorSegundo;
        cuadro = Mathf.MoveTowards(cuadro, destino, velocidad * Time.unscaledDeltaTime);
        imagen.texture = cuadros[Mathf.Clamp(Mathf.RoundToInt(cuadro), 0, cuadros.Length - 1)];

        golpeT += Time.unscaledDeltaTime;
        float fuerza = 1f - Mathf.Clamp01(golpeT / duracionGolpe);
        imagen.color = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.35f), fuerza);
        var rt = imagen.rectTransform;
        float temblor = Mathf.Sin(Time.unscaledTime * 75f) * 9f * fuerza;
        rt.anchoredPosition = new Vector2(margen.x + temblor, -margen.y);

        // Baja a la par del daño: 40 %, 35 %, 30 % ...
        porcentaje.text = Mathf.RoundToInt(vida.Vida) + "%";
        porcentaje.color = Color.Lerp(new Color(0.93f, 0.9f, 0.84f), new Color(1f, 0.35f, 0.35f), fuerza);
    }
}
