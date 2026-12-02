using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Logo de Five Star Studio con la temática del juego: las cinco bolitas son de hueso (poros, manchas,
// fisuras y contorno de tinta) y las líneas son negras con fisuras claras como grietas de hueso.
// Repite la animación del video del equipo (las bolitas se juntan, se trazan las líneas, aparece
// "FIVE STAR" y después "STUDIO"), pero dibujada en Unity.
public class LogoFiveStar
{
    // Medidas sobre una pantalla de referencia de 1920 x 1080 (tomadas del video).
    static readonly Vector2[] Puntos =
    {
        new Vector2(-450f, 159f),      // arriba
        new Vector2(-283f, 38f),       // derecha
        new Vector2(-347f, -158f),     // abajo a la derecha
        new Vector2(-552f, -158f),     // abajo a la izquierda
        new Vector2(-584f, 38f),       // izquierda
    };
    static readonly int[,] Lineas = { { 0, 2 }, { 2, 4 }, { 4, 1 }, { 1, 3 }, { 3, 0 } };   // la estrella
    static readonly Color Hueso = new Color(0.9f, 0.86f, 0.77f);
    static readonly Color Tinta = new Color(0.02f, 0.02f, 0.025f);

    const float Duracion = 5.5f;
    const float RadioBolita = 36f;

    RectTransform raiz;
    RectTransform[] bolitas = new RectTransform[5];
    RectTransform[] lineas = new RectTransform[5];
    Image[] imagenesLinea = new Image[5];
    Text cinco, estudio;
    Vector2[] inicio = new Vector2[5];
    readonly System.Collections.Generic.List<Object> temporales = new System.Collections.Generic.List<Object>();

    public static LogoFiveStar Crear(Transform padre)
    {
        var l = new LogoFiveStar();
        l.Construir(padre);
        return l;
    }

    public void Destruir()
    {
        if (raiz != null) Object.Destroy(raiz.gameObject);
        foreach (var o in temporales) if (o != null) Object.Destroy(o);
    }

    void Construir(Transform padre)
    {
        raiz = Rect("Logo Five Star", padre);
        Estirar(raiz);

        var rng = new System.Random(5);
        for (int i = 0; i < 5; i++)
        {
            int j = Lineas[i, 0], k = Lineas[i, 1];
            var linea = Rect("Línea " + i, raiz);
            imagenesLinea[i] = linea.gameObject.AddComponent<Image>();
            imagenesLinea[i].sprite = Hacer(TexturaLinea(i * 13 + 3), 8f);
            imagenesLinea[i].raycastTarget = false;
            Vector2 a = Puntos[j], b = Puntos[k];
            linea.pivot = new Vector2(0f, 0.5f);
            linea.anchoredPosition = a;
            linea.sizeDelta = new Vector2((b - a).magnitude, 30f);
            linea.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            linea.localScale = new Vector3(0f, 1f, 1f);
            lineas[i] = linea;
        }

        for (int i = 0; i < 5; i++)
        {
            var b = Rect("Bolita " + i, raiz);
            var img = b.gameObject.AddComponent<Image>();
            img.sprite = Hacer(TexturaHueso(i * 7 + 1), 100f);
            img.raycastTarget = false;
            b.sizeDelta = Vector2.one * RadioBolita * 2.2f;
            // Empiezan cerca del centro de la estrella y se van abriendo.
            inicio[i] = new Vector2(-450f, 0f) + new Vector2((float)(rng.NextDouble() - 0.5), (float)(rng.NextDouble() - 0.5)) * 160f;
            b.anchoredPosition = inicio[i];
            b.localScale = Vector3.zero;
            bolitas[i] = b;
        }

        cinco = CrearTexto("FIVE STAR", 128, new Vector2(-165f, 56f), FontStyle.Bold);
        estudio = CrearTexto("S   T   U   D   I   O", 54, new Vector2(-165f, -78f), FontStyle.Normal);
    }

    Text CrearTexto(string contenido, int tamano, Vector2 posicion, FontStyle estilo)
    {
        var r = Rect(contenido, raiz);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0f, 0.5f);
        r.anchoredPosition = posicion;
        r.sizeDelta = new Vector2(900f, tamano * 1.4f);
        var t = r.gameObject.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = contenido;
        t.fontSize = tamano;
        t.fontStyle = estilo;
        t.alignment = TextAnchor.MiddleLeft;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.color = new Color(Hueso.r, Hueso.g, Hueso.b, 0f);
        t.raycastTarget = false;
        var borde = r.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(0f, 0f, 0f, 0.9f);
        borde.effectDistance = new Vector2(4f, -4f);
        return t;
    }

    // Reproduce la animación; salta si "saltar()" devuelve verdadero.
    public IEnumerator Reproducir(System.Func<bool> saltar)
    {
        for (float t = 0f; t < Duracion; t += Time.deltaTime)
        {
            if (t > 0.4f && saltar != null && saltar()) yield break;
            Animar(t);
            yield return null;
        }
    }

    void Animar(float t)
    {
        for (int i = 0; i < 5; i++)
        {
            float k = Suavizar((t - 0.15f - 0.07f * i) / 1.0f);
            bolitas[i].anchoredPosition = Vector2.Lerp(inicio[i], Puntos[i], k);
            float aparece = Mathf.Clamp01((t - 0.1f - 0.06f * i) / 0.25f);
            float pulso = t > 3.9f && t < 4.9f ? 1f + 0.12f * Mathf.Sin((t - 3.9f) * Mathf.PI) * (i % 2 == 0 ? 1f : 0.6f) : 1f;
            bolitas[i].localScale = Vector3.one * (aparece * pulso);
        }
        for (int i = 0; i < 5; i++)
        {
            float k = Suavizar((t - 1.05f - 0.1f * i) / 0.45f);
            lineas[i].localScale = new Vector3(k, 1f, 1f);
        }
        Revelar(cinco, t, 2.35f, 0.8f);
        Revelar(estudio, t, 3.1f, 0.75f);
    }

    void Revelar(Text texto, float t, float desde, float dur)
    {
        float k = Suavizar((t - desde) / dur);
        var c = texto.color;
        c.a = k;
        texto.color = c;
        var p = texto.rectTransform.anchoredPosition;
        texto.rectTransform.anchoredPosition = new Vector2(-165f + (1f - k) * 46f, p.y);
    }

    static float Suavizar(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

    // ───────────── Texturas ─────────────

    // Bolita de hueso: manchas, poros, sombra suave, fisuras y contorno de tinta.
    Texture2D TexturaHueso(int semilla)
    {
        const int n = 192;
        var rng = new System.Random(semilla);
        float ox = (float)rng.NextDouble() * 100f, oy = (float)rng.NextDouble() * 100f;
        var px = new Color[n * n];
        var fisuras = new System.Collections.Generic.List<Vector2>();
        for (int f = 0; f < 3; f++)
        {
            // Cada fisura nace en la orilla y se mete hacia el centro en zigzag.
            float ang = (float)rng.NextDouble() * Mathf.PI * 2f;
            var p = new Vector2(n * 0.5f, n * 0.5f) + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * n * 0.46f;
            var dir = -new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            for (int s = 0; s < 14; s++)
            {
                fisuras.Add(p);
                dir = Rotar(dir, ((float)rng.NextDouble() - 0.5f) * 1.4f);
                p += dir * (4f + (float)rng.NextDouble() * 4f);
                if ((p - new Vector2(n * 0.5f, n * 0.5f)).magnitude < n * 0.18f) break;
            }
            fisuras.Add(new Vector2(-999f, -999f));       // corte entre fisuras
        }

        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                var d = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f);
                float r = d.magnitude / (n * 0.5f);
                float borde = Mathf.Clamp01((1f - r) * n * 0.5f);              // 1 dentro, 0 fuera (suave)
                if (borde <= 0f) { px[y * n + x] = Color.clear; continue; }

                float manchas = Mathf.PerlinNoise(ox + x * 0.045f, oy + y * 0.045f) * 0.6f
                              + Mathf.PerlinNoise(ox + x * 0.16f, oy + y * 0.16f) * 0.3f
                              + Mathf.PerlinNoise(ox + x * 0.5f, oy + y * 0.5f) * 0.1f;
                var c = Color.Lerp(new Color(0.6f, 0.55f, 0.44f), new Color(0.96f, 0.93f, 0.84f), manchas);
                float luz = Mathf.Clamp01(0.5f + (-d.x * 0.5f + d.y * 0.7f) / (n * 0.55f));      // arriba a la izquierda
                c *= Mathf.Lerp(0.62f, 1.08f, luz);
                // Poros: puntitos oscuros dispersos.
                float poro = Mathf.PerlinNoise(ox * 3f + x * 0.9f, oy * 3f + y * 0.9f);
                if (poro > 0.8f) c = Color.Lerp(c, new Color(0.3f, 0.26f, 0.2f), (poro - 0.8f) * 4f);
                // Fisuras
                float fis = DistanciaFisura(fisuras, new Vector2(x, y));
                if (fis < 1.6f) c = Color.Lerp(c, new Color(0.1f, 0.08f, 0.06f), 1f - fis / 1.6f);
                else if (fis < 3f) c = Color.Lerp(c, new Color(0.45f, 0.4f, 0.32f), (3f - fis) / 1.4f * 0.5f);
                // Contorno de tinta
                float anillo = Mathf.Clamp01((r - 0.86f) / 0.06f);
                c = Color.Lerp(c, Tinta, anillo);
                c.a = borde;
                px[y * n + x] = c;
            }
        }
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        tex.SetPixels(px);
        tex.Apply(true);
        temporales.Add(tex);
        return tex;
    }

    static Vector2 Rotar(Vector2 v, float a)
    {
        float c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    static float DistanciaFisura(System.Collections.Generic.List<Vector2> ruta, Vector2 p)
    {
        float mejor = 99f;
        for (int i = 0; i + 1 < ruta.Count; i++)
        {
            Vector2 a = ruta[i], b = ruta[i + 1];
            if (a.x < -900f || b.x < -900f) continue;
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            mejor = Mathf.Min(mejor, Vector2.Distance(p, a + ab * t));
        }
        return mejor;
    }

    // Línea negra con borde irregular y fisuras claras de hueso (a lo largo y cruzadas).
    Texture2D TexturaLinea(int semilla)
    {
        const int largo = 512, ancho = 48;
        var rng = new System.Random(semilla);
        float ox = (float)rng.NextDouble() * 100f;
        var px = new Color[largo * ancho];
        var cruces = new System.Collections.Generic.List<Vector3>();      // x, largo, lado
        for (int i = 0; i < 9; i++)
            cruces.Add(new Vector3(30f + (float)rng.NextDouble() * (largo - 60f), 5f + (float)rng.NextDouble() * 7f, rng.NextDouble() < 0.5 ? -1f : 1f));

        for (int x = 0; x < largo; x++)
        {
            float mitad = ancho * 0.5f;
            float grosor = mitad * (0.5f + 0.1f * Mathf.PerlinNoise(ox + x * 0.04f, 3f));
            float centro = mitad + (Mathf.PerlinNoise(ox + x * 0.02f, 9f) - 0.5f) * 4f;
            float fisuraY = centro + (Mathf.PerlinNoise(ox + x * 0.07f, 21f) - 0.5f) * grosor * 1.1f;
            float presente = Mathf.PerlinNoise(ox + x * 0.035f, 40f);                // la fisura va y viene
            for (int y = 0; y < ancho; y++)
            {
                float dentro = grosor - Mathf.Abs(y - centro);
                if (dentro <= -1f) { px[y * largo + x] = Color.clear; continue; }
                var c = Tinta;
                float alfa = Mathf.Clamp01(dentro + 1f);
                if (dentro < 2.2f) c = Color.Lerp(Tinta, new Color(0.55f, 0.51f, 0.43f), Mathf.Clamp01(1f - dentro / 2.2f) * 0.8f);   // filo de hueso
                if (presente > 0.5f)
                {
                    float f = Mathf.Abs(y - fisuraY);
                    if (f < 1.2f) c = Color.Lerp(c, new Color(0.88f, 0.84f, 0.74f), 1f - f / 1.2f);
                }
                foreach (var cruz in cruces)
                {
                    float dx = x - cruz.x;
                    if (Mathf.Abs(dx) < 1.1f)
                    {
                        float desde = cruz.z < 0f ? centro - cruz.y : centro;
                        if (y >= desde && y <= desde + cruz.y && dentro > 3f) c = Color.Lerp(c, new Color(0.85f, 0.8f, 0.7f), 0.85f);
                    }
                }
                c.a = alfa;
                px[y * largo + x] = c;
            }
        }
        var tex = new Texture2D(largo, ancho, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        tex.SetPixels(px);
        tex.Apply(true);
        temporales.Add(tex);
        return tex;
    }

    Sprite Hacer(Texture2D tex, float ppu)
    {
        var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), ppu);
        temporales.Add(s);
        return s;
    }

    static RectTransform Rect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return rt;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
