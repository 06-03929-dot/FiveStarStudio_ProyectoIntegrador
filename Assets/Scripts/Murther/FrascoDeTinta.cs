using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Frasco de tinta china, arriba a la derecha: la animación "Animación de tinta china"
// (Assets/Resources/TintaChina). Se llena con el daño que Murther hace a los enemigos, hasta 200 %.
// Se muestra igual que la vida: mismo tamaño, mismo halo y un temblor al cambiar.
public class FrascoDeTinta : MonoBehaviour
{
    public float tintaMaxima = 200f;
    public float tintaPorDanio = 1f;              // 1 % de daño hecho = 1 % de tinta
    public float altoEnPantalla = 150f;           // igual que la vida (referencia 1920x1080)
    public Vector2 margen = new Vector2(30f, 24f);
    public float cuadrosPorSegundo = 14f;
    public float duracionAviso = 0.35f;

    [Header("Recarga de vida (nivel 2)")]
    public bool recargaConL;                      // con la tecla L se gasta tinta para recuperar vida
    public float costoRecarga = 50f;              // tinta que consume cada recarga
    public float vidaPorRecarga = 20f;            // vida que devuelve cada recarga

    public float Tinta { get; private set; }
    public float DanioHecho { get; private set; }     // daño total a enemigos en este nivel (no se limita a 200)

    // Cuadro de cada nivel: 0, 25, 50, 75, 100, 125, 150, 175 y 200 %. El equipo no entregó carpeta
    // de 150 %: la de 125 % trae cuadros suficientes para los dos niveles.
    static readonly int[] CuadroPorNivel = { 0, 3, 8, 13, 18, 22, 27, 32, 37 };
    const float PasoNivel = 25f;

    // Recuadro del frasco dentro de los cuadros de 1280x720 (el resto es transparente).
    static readonly Rect Recorte = Rect.MinMaxRect(462f / 1280f, 1f - 630f / 720f, 826f / 1280f, 1f - 163f / 720f);
    const float Proporcion = (826f - 462f) / (630f - 163f);

    Texture2D[] cuadros;
    RawImage imagen;
    float cuadro, avisoT = 99f;
    int nivelMostrado;

    void Start()
    {
        cuadros = Resources.LoadAll<Texture2D>("TintaChina");
        if (cuadros.Length == 0)
        {
            Debug.LogError("FrascoDeTinta: no se encontraron los cuadros en Assets/Resources/TintaChina.");
            enabled = false;
            return;
        }
        Array.Sort(cuadros, (a, b) => string.CompareOrdinal(a.name, b.name));
        CrearInterfaz();
        imagen.texture = cuadros[0];
    }

    // Gasta tinta (recarga de vida). Devuelve false si no alcanza.
    public bool Gastar(float cantidad)
    {
        if (Tinta + 0.001f < cantidad) return false;
        Tinta = Mathf.Max(0f, Tinta - cantidad);
        nivelMostrado = Mathf.FloorToInt(Tinta / PasoNivel + 0.001f);
        avisoT = 0f;                              // el frasco tiembla al gastarse
        Debug.Log("Tinta china: " + Tinta + " %");
        return true;
    }

    // Tecla L (o el botón de vida del control): con 50 % de tinta o más, recarga vida y se consume ese 50 %.
    void RevisarRecarga()
    {
        var k = Keyboard.current;
        var g = Gamepad.current;
        bool pedir = (k != null && k.lKey.wasPressedThisFrame) || (g != null && g.rightShoulder.wasPressedThisFrame);
        if (!recargaConL || !pedir || Time.timeScale <= 0f) return;      // en pausa no se recarga
        var vida = GetComponent<MurtherVida>();
        if (vida == null || vida.Muerto || vida.Vida >= vida.vidaMaxima - 0.01f) return;
        if (Tinta + 0.001f < costoRecarga) return;
        if (Gastar(costoRecarga)) vida.Curar(vidaPorRecarga);
    }

    // Tinta ganada al hacer daño a un enemigo.
    public void Ganar(float danioHecho)
    {
        if (danioHecho <= 0f) return;
        DanioHecho += danioHecho;
        float antes = Tinta;
        Tinta = Mathf.Min(tintaMaxima, Tinta + danioHecho * tintaPorDanio);
        if (Tinta > antes)
        {
            int nivel = Mathf.FloorToInt(Tinta / PasoNivel + 0.001f);
            if (nivel > nivelMostrado) { nivelMostrado = nivel; avisoT = 0f; }   // nuevo 25 %: tiembla
            Debug.Log("Tinta china: " + Tinta + " %");
            if (recargaConL && antes < costoRecarga && Tinta >= costoRecarga)
            {
                var progreso = GetComponent<ProgresoDelNivel>();
                if (progreso != null) progreso.Mostrar("Oprime " + (ControlArduino.Conectado ? "B" : "L") + " para aumentar tu salud y evitar ser corrompido", 3.5f);
            }
        }
    }

    void CrearInterfaz()
    {
        var lienzo = new GameObject("HUD Tinta china", typeof(Canvas), typeof(CanvasScaler));
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var escala = lienzo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 1f;

        float ancho = altoEnPantalla * Proporcion;
        var halo = new GameObject("Halo", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
        halo.transform.SetParent(lienzo.transform, false);
        halo.texture = VidaMurtherHUD.TexturaHalo();
        halo.raycastTarget = false;
        var rh = halo.rectTransform;
        rh.anchorMin = rh.anchorMax = new Vector2(1f, 1f);        // esquina superior derecha
        rh.pivot = new Vector2(0.5f, 0.5f);
        rh.sizeDelta = new Vector2(altoEnPantalla * 1.6f, altoEnPantalla * 1.5f);
        rh.anchoredPosition = new Vector2(-margen.x - ancho * 0.5f, -margen.y - altoEnPantalla * 0.5f);

        var go = new GameObject("Frasco", typeof(RectTransform), typeof(RawImage));
        go.transform.SetParent(lienzo.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-margen.x, -margen.y);
        rt.sizeDelta = new Vector2(ancho, altoEnPantalla);
        imagen = go.GetComponent<RawImage>();
        imagen.uvRect = Recorte;
        imagen.raycastTarget = false;
    }

    // La animación avanza solo al completar cada 25 % de daño.
    float CuadroPara(float cantidad)
    {
        int nivel = Mathf.Clamp(Mathf.FloorToInt(cantidad / PasoNivel + 0.001f), 0, CuadroPorNivel.Length - 1);
        return Mathf.Min(CuadroPorNivel[nivel], cuadros.Length - 1);
    }

    void Update()
    {
        RevisarRecarga();
        cuadro = Mathf.MoveTowards(cuadro, CuadroPara(Tinta), cuadrosPorSegundo * Time.unscaledDeltaTime);
        imagen.texture = cuadros[Mathf.Clamp(Mathf.RoundToInt(cuadro), 0, cuadros.Length - 1)];

        avisoT += Time.unscaledDeltaTime;
        float fuerza = 1f - Mathf.Clamp01(avisoT / duracionAviso);
        float temblor = Mathf.Sin(Time.unscaledTime * 75f) * 9f * fuerza;
        imagen.rectTransform.anchoredPosition = new Vector2(-margen.x + temblor, -margen.y);
    }
}
