using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// La animación de la llave (la del video del equipo) hecha en vivo con el modelo 3D de la llave: así la llave
// se ve siempre completa, sin los recortes de los acercamientos del video. Del video solo se usa el sonido, y se
// respetan sus tiempos: nivel 1 la piedra de la puerta, nivel 2 la de la gota, nivel 3 la de la argolla y el
// despertar de la llave. La piedra se acerca, crece, se enciende, entra en su ranura y destella.
public class AnimacionLlave3D : MonoBehaviour
{
    static readonly float[] Cortes = { 0f, 11.9f, 15.9f, 24.3f };
    // Momento (segundos del video) en que cada piedra queda puesta.
    static readonly float[] Puesta = { 10f, 14.1f, 17.4f };
    static readonly string[] Piedras = { "Piedra_Puerta", "Piedra_Gota", "Piedra_Argolla" };
    static readonly string[] Nombres = { "La piedra de la puerta", "La piedra de la gota", "La piedra de la argolla" };
    // Ranuras en coordenadas del modelo (metros de Maya).
    static readonly Vector3[] Ranuras = { new Vector3(0f, 0.0211f, 0f), new Vector3(0f, 0.0312f, 0f), new Vector3(0f, 0.0558f, 0f) };

    const float Escala = 100f;                 // la llave de Maya mide 11 cm
    const float MediaAltura = 7.2f;            // mitad de lo que ve la cámara: sobra margen alrededor de la llave

    class Piedra
    {
        public Transform t;
        public Vector3 inicio, ranura;
        public Quaternion giro;
        public Material cuerpo, reflejo;
    }

    class Chispa
    {
        public Image imagen;
        public Vector2 velocidad;
    }

    public float Desde { get; private set; }
    public float Hasta { get; private set; }
    public Vector2 RanuraEnPantalla { get; private set; }     // respecto al centro, en una pantalla de 1080 de alto

    int nivel;
    Camera camara;
    RenderTexture textura;
    Transform rig, modelo;
    readonly Piedra[] piedras = new Piedra[3];
    Material hueso;
    Canvas canvas;
    CanvasGroup grupo;
    Image velo, halo, destello, anillo;
    Text titulo;
    readonly List<Chispa> chispas = new List<Chispa>();
    Texture2D texAnillo;
    VideoPlayer sonido;
    float chispasDesde = -1f;

    public static AnimacionLlave3D Crear(int nivel)
    {
        var modeloLlave = Resources.Load<GameObject>("Llave_Hueso_Maya/Llave_Hueso");
        var sombreado = Resources.Load<Shader>("Shaders/LlaveCine");
        if (modeloLlave == null || sombreado == null) return null;
        var a = new GameObject("Animación de la llave").AddComponent<AnimacionLlave3D>();
        a.nivel = Mathf.Clamp(nivel - 1, 0, 2);
        a.Desde = Cortes[a.nivel];
        a.Hasta = Cortes[a.nivel + 1];
        a.CrearEscena(modeloLlave, sombreado);
        a.CrearPantalla();
        a.CrearSonido();
        a.Mostrar(a.Desde, 0f);
        return a;
    }

    // La llave vive lejos del nivel, con su propia cámara, que la dibuja sobre fondo transparente.
    void CrearEscena(GameObject modeloLlave, Shader sombreado)
    {
        rig = new GameObject("Escenario de la llave").transform;
        rig.SetParent(transform, false);
        rig.position = new Vector3(0f, -600f, 0f);

        modelo = Instantiate(modeloLlave, rig, false).transform;
        foreach (var an in modelo.GetComponentsInChildren<Animator>(true)) an.enabled = false;
        modelo.localScale = Vector3.one * Escala;

        hueso = new Material(sombreado);
        foreach (var r in modelo.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int k = 0; k < mats.Length; k++) mats[k] = hueso;
            r.sharedMaterials = mats;
        }

        for (int i = 0; i < 3; i++)
        {
            var p = new Piedra { ranura = Ranuras[i] };
            foreach (var t in modelo.GetComponentsInChildren<Transform>(true))
                if (t.name == Piedras[i]) p.t = t;
            if (p.t == null) continue;
            p.inicio = p.t.localPosition;
            p.giro = p.t.localRotation;
            p.cuerpo = new Material(sombreado);
            p.reflejo = new Material(sombreado);
            foreach (var r in p.t.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = r.transform == p.t ? p.cuerpo : p.reflejo;
            piedras[i] = p;
        }

        var c = new GameObject("Cámara de la llave");
        c.transform.SetParent(rig, false);
        c.transform.localPosition = new Vector3(0f, 0f, -20f);
        camara = c.AddComponent<Camera>();
        camara.orthographic = true;
        camara.orthographicSize = MediaAltura;
        camara.nearClipPlane = 1f;
        camara.farClipPlane = 40f;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = new Color(0f, 0f, 0f, 0f);
        camara.allowHDR = false;
        // Del tamaño de la pantalla: no hay ningún marco que pueda cortar la llave.
        textura = new RenderTexture(Mathf.Max(640, Screen.width), Mathf.Max(360, Screen.height), 24, RenderTextureFormat.ARGB32);
        textura.antiAliasing = 4;
        camara.targetTexture = textura;
    }

    void CrearPantalla()
    {
        var lienzo = new GameObject("Pantalla animación llave", typeof(Canvas), typeof(CanvasScaler));
        lienzo.transform.SetParent(transform, false);
        canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4000;
        var escala = lienzo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 1f;
        grupo = lienzo.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;

        velo = NuevaImagen("Velo", null, Vector2.zero);
        Estirar(velo.rectTransform);
        velo.color = new Color(0f, 0f, 0f, 0.72f);

        var texHalo = VidaMurtherHUD.TexturaHalo();
        var puntoSuave = Sprite.Create(texHalo, new Rect(0, 0, texHalo.width, texHalo.height), new Vector2(0.5f, 0.5f), 100f);
        halo = NuevaImagen("Halo", puntoSuave, new Vector2(600f, 600f));

        var llave = new GameObject("Llave", typeof(RectTransform), typeof(RawImage));
        llave.transform.SetParent(canvas.transform, false);
        Estirar((RectTransform)llave.transform);
        llave.GetComponent<RawImage>().texture = textura;

        destello = NuevaImagen("Destello", puntoSuave, new Vector2(300f, 300f));

        texAnillo = new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64f, 64f)) / 64f;
                texAnillo.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - Mathf.Abs(d - 0.9f) / 0.06f)));
            }
        texAnillo.Apply();
        anillo = NuevaImagen("Anillo", Sprite.Create(texAnillo, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 100f), Vector2.zero);

        for (int i = 0; i < 36; i++)
        {
            var ch = new Chispa { imagen = NuevaImagen("Chispa", puntoSuave, Vector2.one * Random.Range(8f, 22f)) };
            float ang = Random.Range(0f, Mathf.PI * 2f);
            ch.velocidad = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * Random.Range(60f, 260f);
            ch.imagen.enabled = false;
            chispas.Add(ch);
        }

        var go = new GameObject("Título", typeof(RectTransform), typeof(Text), typeof(Outline));
        go.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 22f);
        rt.sizeDelta = new Vector2(1200f, 80f);
        titulo = go.GetComponent<Text>();
        titulo.font = Font.CreateDynamicFontFromOSFont(new[] { "Garamond", "Georgia", "Times New Roman" }, 48);
        titulo.fontSize = 48;
        titulo.fontStyle = FontStyle.Italic;
        titulo.alignment = TextAnchor.MiddleCenter;
        titulo.raycastTarget = false;
        titulo.color = new Color(0f, 0f, 0f, 0f);
        go.GetComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
    }

    Image NuevaImagen(string nombre, Sprite sprite, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas.transform, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.rectTransform.sizeDelta = tam;
        return img;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    void CrearSonido()
    {
        var clip = Resources.Load<VideoClip>("Video/AnimacionLlave");
        if (clip == null) return;
        sonido = gameObject.AddComponent<VideoPlayer>();
        sonido.playOnAwake = false;
        sonido.isLooping = false;
        sonido.renderMode = VideoRenderMode.APIOnly;
        sonido.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;     // suena aunque el juego esté detenido
        sonido.audioOutputMode = VideoAudioOutputMode.Direct;
        sonido.clip = clip;
        sonido.prepareCompleted += v => { v.time = Desde; v.Play(); };
        sonido.Prepare();
    }

    static float Tramo(float t, float a, float b) { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t)); }

    // Posición en la pantalla (respecto al centro, 1080 de alto) de un punto del mundo del escenario de la llave.
    Vector2 EnPantalla(Vector3 mundo)
    {
        var v = camara.WorldToViewportPoint(mundo);
        return new Vector2((v.x - 0.5f) * 1080f * camara.aspect, (v.y - 0.5f) * 1080f);
    }

    // Dibuja el instante "t" (segundos del video). "visible" es la opacidad de toda la animación.
    public void Mostrar(float t, float visible)
    {
        grupo.alpha = visible;
        float local = t - Desde;

        // La llave aparece, se mece de frente (nunca de canto) y se acerca un poco, siempre completa.
        float aparece = Tramo(local, 0f, 1.2f);
        float acerca = 1f + 0.08f * Tramo(t, Puesta[nivel] - 3.5f, Puesta[nivel] - 1f);
        float giroY = Mathf.Sin(t * 0.9f) * 9f;
        float despierta = nivel == 2 ? Tramo(t, 19.3f, 22f) : 0f;      // nivel 3: la llave da una vuelta completa
        giroY = giroY * (1f - Tramo(t, 19f, 19.4f) * (nivel == 2 ? 1f : 0f)) + 360f * despierta;
        camara.orthographicSize = MediaAltura / Mathf.Lerp(acerca, 1f, nivel == 2 ? Tramo(t, 18.4f, 19.4f) : 0f);
        modelo.localRotation = Quaternion.Euler(0f, 180f + giroY, 0f);
        modelo.localScale = Vector3.one * Escala * Mathf.Lerp(0.85f, 1f, aparece);
        // Un poco arriba del centro, para dejar sitio al título (su caja va de -0.053 a 0.059 en Maya).
        modelo.localPosition = new Vector3(0f, 0.05f + Mathf.Sin(t * 1.5f) * 0.08f, 0f);

        float luzLlave = nivel == 2 ? Mathf.Sin(Mathf.InverseLerp(19.3f, 23f, t) * Mathf.PI) : 0f;
        hueso.SetColor("_Color", new Color(0.89f, 0.86f, 0.78f));
        hueso.SetColor("_Sombra", new Color(0.56f, 0.5f, 0.41f));
        hueso.SetColor("_Emision", new Color(0.25f, 0.18f, 0.07f) * luzLlave);

        float golpe = Puesta[nivel];
        for (int i = 0; i < 3; i++)
        {
            var p = piedras[i];
            if (p == null) continue;
            float oro = 0f;
            if (i < nivel)                       // puestas en niveles anteriores
            {
                p.t.localPosition = p.ranura;
                p.t.localRotation = Quaternion.identity;
                p.t.localScale = Vector3.one;
            }
            else if (i > nivel)                  // todavía flotando
            {
                p.t.localPosition = p.inicio + Vector3.up * (Mathf.Sin(t * 1.7f + i * 2f) * 0.0012f);
                p.t.localRotation = p.giro;
                p.t.localScale = Vector3.one;
            }
            else
            {
                float sale = Tramo(t, golpe - 3f, golpe - 1.8f);      // se acerca y crece
                float entra = Tramo(t, golpe - 0.6f, golpe);          // entra en su ranura
                Vector3 flota = p.inicio + Vector3.up * (Mathf.Sin(t * 1.7f + i * 2f) * 0.0012f);
                // Al lado de su ranura, grande y a la vista.
                Vector3 muestra = new Vector3(Mathf.Sign(p.inicio.x) * 0.026f, p.ranura.y, 0.03f);
                Vector3 pos = Vector3.Lerp(Vector3.Lerp(flota, muestra, sale), p.ranura, entra);
                p.t.localPosition = pos;
                p.t.localRotation = Quaternion.Slerp(p.giro, Quaternion.Euler(0f, Mathf.Sin(t * 2.2f) * 25f, 0f), sale);
                p.t.localRotation = Quaternion.Slerp(p.t.localRotation, Quaternion.identity, entra);
                p.t.localScale = Vector3.one * Mathf.Lerp(Mathf.Lerp(1f, 2.6f, sale), 1f, entra);
                oro = Tramo(t, golpe - 1.7f, golpe - 0.8f) * (1f - Tramo(t, golpe + 0.2f, golpe + 0.9f));
            }
            p.cuerpo.SetColor("_Color", Color.Lerp(new Color(0.2f, 0.17f, 0.15f), new Color(0.8f, 0.63f, 0.36f), oro));
            p.cuerpo.SetColor("_Sombra", Color.Lerp(new Color(0.05f, 0.045f, 0.05f), new Color(0.55f, 0.4f, 0.2f), oro));
            p.cuerpo.SetColor("_Brillo", new Color(0.5f, 0.5f, 0.55f));
            p.cuerpo.SetColor("_Emision", new Color(0.18f, 0.12f, 0.03f) * oro);
            p.reflejo.SetColor("_Color", Color.Lerp(new Color(0.45f, 0.46f, 0.5f), new Color(1f, 0.97f, 0.86f), oro));
            p.reflejo.SetColor("_Sombra", Color.Lerp(new Color(0.3f, 0.31f, 0.34f), new Color(1f, 0.9f, 0.7f), oro));
        }

        var activa = piedras[nivel];
        Vector2 enRanura = EnPantalla(modelo.TransformPoint(Ranuras[nivel]));
        RanuraEnPantalla = enRanura;

        // Resplandor de la piedra encendida (detrás) y de la llave al despertar.
        float luz = Tramo(t, golpe - 1.7f, golpe - 0.8f) * (1f - Tramo(t, golpe + 0.1f, golpe + 0.8f));
        if (luzLlave > 0f)
        {
            halo.rectTransform.anchoredPosition = EnPantalla(modelo.TransformPoint(new Vector3(0f, 0.035f, 0f)));
            halo.rectTransform.sizeDelta = Vector2.one * 900f;
            halo.color = new Color(1f, 0.82f, 0.45f, 0.55f * luzLlave);
        }
        else
        {
            if (activa != null) halo.rectTransform.anchoredPosition = EnPantalla(activa.t.position);
            halo.rectTransform.sizeDelta = Vector2.one * 420f;
            halo.color = new Color(1f, 0.88f, 0.6f, 0.75f * luz);
        }

        // Al quedar puesta: destello, anillo que se abre y chispas.
        float d = t - golpe;
        destello.rectTransform.anchoredPosition = enRanura;
        destello.color = new Color(1f, 0.95f, 0.8f, d >= -0.1f && d < 0.7f ? 0.9f * (1f - Mathf.Clamp01(d / 0.7f)) : 0f);
        anillo.rectTransform.anchoredPosition = enRanura;
        float k = Mathf.Clamp01(d / 0.9f);
        anillo.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(60f, 620f, 1f - (1f - k) * (1f - k));
        anillo.color = new Color(1f, 0.93f, 0.76f, d >= 0f ? 0.85f * (1f - k) : 0f);
        foreach (var ch in chispas)
        {
            bool viva = d >= 0f && d < 1.4f;
            ch.imagen.enabled = viva;
            if (!viva) continue;
            ch.imagen.rectTransform.anchoredPosition = enRanura + ch.velocidad * (1f - Mathf.Exp(-2.5f * d)) / 1.4f + Vector2.down * (30f * d * d);
            ch.imagen.color = new Color(1f, 0.95f, 0.78f, 1f - d / 1.4f);
        }

        // Título como en el video.
        bool final = nivel == 2 && t >= 19.3f;
        titulo.text = final ? "La llave despierta" : Nombres[nivel];
        float a = final ? Tramo(t, 19.3f, 20f) : Tramo(t, golpe - 3.2f, golpe - 2.4f) * (1f - Tramo(t, golpe + 0.8f, golpe + 1.5f));
        titulo.color = new Color(0.94f, 0.89f, 0.76f, a);
    }

    void OnDestroy()
    {
        if (camara != null) camara.targetTexture = null;
        if (textura != null) { textura.Release(); Destroy(textura); }
        if (texAnillo != null) Destroy(texAnillo);
        if (hueso != null) Destroy(hueso);
        foreach (var p in piedras)
            if (p != null) { Destroy(p.cuerpo); Destroy(p.reflejo); }
    }
}
