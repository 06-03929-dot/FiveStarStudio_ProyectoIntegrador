using UnityEngine;
using UnityEngine.UI;

// Título del menú: letras blancas con textura de hueso (manchas, poros y grietas) y una sombra negra
// difuminada con profundidad. Se arma por código sobre el texto "Titulo" de MenuPrincipal.
// Capas, de atrás hacia delante: sombra difusa, extrusión oscura, contorno negro y letras de hueso.
public static class TituloMenu
{
    static Texture2D hueso;       // la textura se crea una vez y la comparten todos los títulos

    public static void Aplicar(Text titulo, int tamano = 104)
    {
        if (titulo == null || titulo.transform.parent == null) return;
        var padre = titulo.transform.parent;
        int indice = titulo.transform.GetSiblingIndex();
        titulo.fontSize = Mathf.Max(titulo.fontSize, tamano);
        float e = Mathf.Min(1f, titulo.fontSize / 104f);      // en letras más chicas, sombra y contorno más finos
        titulo.resizeTextForBestFit = false;
        var rt = titulo.rectTransform;
        Vector2 basePos = rt.anchoredPosition;

        // 1) Sombra negra difuminada: muchas copias suaves que se alejan hacia abajo y a la derecha.
        const int capasSombra = 14;
        for (int i = 0; i < capasSombra; i++)
        {
            float k = (i + 1f) / capasSombra;
            float radio = (4f + 26f * k) * e;
            Copia(titulo, padre, new Color(0f, 0f, 0f, 0.055f), basePos + new Vector2(8f + 14f * k, -10f - 16f * k) * e, ref indice);
            // anillo alrededor para que la sombra se ensanche en todas direcciones
            for (int a = 0; a < 6; a++)
            {
                float ang = a * Mathf.PI * 2f / 6f + i * 0.4f;
                Copia(titulo, padre, new Color(0f, 0f, 0f, 0.022f),
                      basePos + new Vector2(10f * e + Mathf.Cos(ang) * radio, -14f * e + Mathf.Sin(ang) * radio * 0.8f), ref indice);
            }
        }

        // 2) Extrusión: bloque oscuro que da profundidad (se va aclarando hacia las letras).
        const int pasos = 9;
        for (int i = pasos; i >= 1; i--)
        {
            float v = Mathf.Lerp(0.02f, 0.16f, 1f - i / (float)pasos);
            Copia(titulo, padre, new Color(v, v * 0.96f, v * 0.9f, 1f), basePos + new Vector2(i * 1.1f, -i * 1.5f) * e, ref indice);
        }

        // 3) Contorno negro.
        for (int a = 0; a < 12; a++)
        {
            float ang = a * Mathf.PI * 2f / 12f;
            Copia(titulo, padre, new Color(0f, 0f, 0f, 1f), basePos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (3.6f * e), ref indice);
        }

        // 4) Letras: texto blanco que sirve de máscara a la textura de hueso con grietas.
        titulo.color = Color.white;
        var mascara = titulo.gameObject.GetComponent<Mask>();
        if (mascara == null) mascara = titulo.gameObject.AddComponent<Mask>();
        mascara.showMaskGraphic = true;
        titulo.transform.SetSiblingIndex(indice);   // justo delante de todas las capas

        var relleno = new GameObject("Hueso", typeof(RectTransform), typeof(RawImage));
        relleno.transform.SetParent(titulo.transform, false);
        var rh = (RectTransform)relleno.transform;
        rh.anchorMin = Vector2.zero; rh.anchorMax = Vector2.one; rh.offsetMin = rh.offsetMax = Vector2.zero;
        var img = relleno.GetComponent<RawImage>();
        if (hueso == null) hueso = TexturaHueso(1600, 200);
        img.texture = hueso;
        img.raycastTarget = false;
    }

    static void Copia(Text original, Transform padre, Color color, Vector2 pos, ref int indice)
    {
        var go = new GameObject("Titulo capa", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        var ro = original.rectTransform;
        rt.anchorMin = ro.anchorMin; rt.anchorMax = ro.anchorMax; rt.pivot = ro.pivot;
        rt.sizeDelta = ro.sizeDelta; rt.anchoredPosition = pos;
        var t = go.GetComponent<Text>();
        t.font = original.font; t.fontSize = original.fontSize; t.fontStyle = original.fontStyle;
        t.alignment = original.alignment; t.text = original.text; t.supportRichText = false;
        t.horizontalOverflow = original.horizontalOverflow; t.verticalOverflow = original.verticalOverflow;
        t.color = color; t.raycastTarget = false;
        rt.SetSiblingIndex(indice++);      // cada capa nueva queda delante de las anteriores
    }

    // Hueso blanco con manchas suaves, poros y grietas negras.
    static Texture2D TexturaHueso(int an, int al)
    {
        var px = new Color[an * al];
        var azar = new System.Random(7);
        float ox = 13.7f, oy = 41.3f;
        for (int y = 0; y < al; y++)
            for (int x = 0; x < an; x++)
            {
                float manchas = Mathf.PerlinNoise(x * 0.012f + ox, y * 0.03f + oy) * 0.6f
                              + Mathf.PerlinNoise(x * 0.05f + oy, y * 0.09f + ox) * 0.4f;
                float grano = Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                float v = Mathf.Lerp(0.97f, 0.80f, Mathf.Clamp01(manchas * 1.15f - 0.2f)) - 0.035f * grano;
                float vol = Mathf.Lerp(0.93f, 1.03f, y / (float)al);        // más claro arriba (y crece hacia arriba)
                v *= vol;
                px[y * an + x] = new Color(Mathf.Min(1f, v), Mathf.Min(1f, v * 0.975f), Mathf.Min(1f, v * 0.93f), 1f);
            }

        // Poros.
        for (int i = 0; i < 900; i++)
            Punto(px, an, al, azar.Next(an), azar.Next(al), 0.8f + (float)azar.NextDouble() * 1.4f, 0.22f + (float)azar.NextDouble() * 0.2f);

        // Grietas.
        for (int i = 0; i < 46; i++)
        {
            float x = azar.Next(an), y = azar.Next(al);
            float ang = (float)(azar.NextDouble() * Mathf.PI * 2.0);
            Grieta(px, an, al, azar, x, y, ang, 26 + azar.Next(70), 1.3f, 1);
        }

        var tex = new Texture2D(an, al, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        tex.SetPixels(px);
        tex.Apply(false);
        return tex;
    }

    static void Grieta(Color[] px, int an, int al, System.Random azar, float x, float y, float ang, float largo, float grosor, int ramas)
    {
        float recorrido = 0f;
        while (recorrido < largo)
        {
            float paso = 2f + (float)azar.NextDouble() * 3f;
            ang += ((float)azar.NextDouble() - 0.5f) * 1.1f;
            float nx = x + Mathf.Cos(ang) * paso, ny = y + Mathf.Sin(ang) * paso;
            Segmento(px, an, al, x, y, nx, ny, grosor * (1f - 0.55f * recorrido / largo));
            x = nx; y = ny; recorrido += paso;
            if (ramas > 0 && azar.NextDouble() < 0.07)
                Grieta(px, an, al, azar, x, y, ang + ((float)azar.NextDouble() - 0.5f) * 2f, largo * 0.45f, grosor * 0.8f, ramas - 1);
        }
    }

    static void Segmento(Color[] px, int an, int al, float ax, float ay, float bx, float by, float radio)
    {
        int n = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay)) * 2f) + 1;
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            Punto(px, an, al, Mathf.Lerp(ax, bx, t), Mathf.Lerp(ay, by, t), radio, 1f);
        }
    }

    // Oscurece con un borde suave (negro azulado en el centro de la grieta, sombra tenue alrededor).
    static void Punto(Color[] px, int an, int al, float cx, float cy, float radio, float fuerza)
    {
        int r = Mathf.CeilToInt(radio + 2f);
        for (int y = Mathf.Max(0, (int)cy - r); y <= Mathf.Min(al - 1, (int)cy + r); y++)
            for (int x = Mathf.Max(0, (int)cx - r); x <= Mathf.Min(an - 1, (int)cx + r); x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                float a = d <= radio ? 1f : Mathf.Clamp01(1f - (d - radio) / 2f) * 0.35f;
                if (a <= 0f) continue;
                a *= fuerza;
                var c = px[y * an + x];
                px[y * an + x] = Color.Lerp(c, new Color(0.04f, 0.035f, 0.035f, 1f), a);
            }
    }
}
