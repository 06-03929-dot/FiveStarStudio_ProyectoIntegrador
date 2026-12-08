using System.Collections.Generic;
using UnityEngine;

// Malla 3D del puño de tinta con la silueta del dibujo del equipo: puño cerrado con los nudillos al frente (+X) y
// tres dedos que gotean hacia atrás. La silueta se "infla" para darle volumen. Ancho 1, centrada en el origen.
public static class PunoMalla
{
    // Contorno en píxeles del dibujo de referencia (x a la derecha, y hacia abajo).
    static readonly float[] Silueta =
    {
        22,180, 36,171, 70,170, 96,166, 128,136, 158,106, 188,92, 212,97, 230,108, 250,103, 284,102, 305,112, 316,134,
        329,152, 339,186, 343,230, 345,268, 337,294, 322,311, 299,322, 270,317, 240,312, 200,308, 170,314, 140,309,
        104,306, 72,318, 36,323, 19,312, 15,299, 25,289, 50,286, 78,285, 87,275, 80,265, 58,262, 30,263, 12,256,
        8,241, 15,228, 33,223, 62,226, 83,220, 87,209, 76,202, 54,205, 31,209, 19,199
    };
    const float CentroX = 190f, CentroY = 207f, Ancho = 337f;
    const float Radio = 48f;            // píxeles desde el borde hasta el grosor máximo
    const float Grosor = 0.17f;         // medio grosor (en anchos de puño)

    // Reflejos grises del dibujo: trazos x,y y su grosor al final.
    static readonly float[][] Reflejos =
    {
        new float[] { 112,163, 140,133, 168,111, 194,105, 11 },
        new float[] { 250,117, 280,115, 300,124, 311,144, 10 },
        new float[] { 320,170, 328,205, 330,245, 327,282, 13 },
        new float[] { 268,188, 276,208, 276,232, 11 },
        new float[] { 212,268, 236,280, 268,285, 290,293, 13 },
        new float[] { 126,297, 150,293, 182,296, 10 },
    };

    static Mesh cuerpo, brillos;
    public static Mesh Cuerpo { get { if (cuerpo == null) cuerpo = CrearCuerpo(); return cuerpo; } }
    public static Mesh Brillos { get { if (brillos == null) brillos = CrearBrillos(); return brillos; } }

    // Distancia al contorno, positiva por dentro (en píxeles).
    static float Distancia(float px, float py)
    {
        bool dentro = false;
        float min = float.MaxValue;
        int n = Silueta.Length / 2;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            float ax = Silueta[i * 2], ay = Silueta[i * 2 + 1], bx = Silueta[j * 2], by = Silueta[j * 2 + 1];
            if ((ay > py) != (by > py) && px < (bx - ax) * (py - ay) / (by - ay) + ax) dentro = !dentro;
            float dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / Mathf.Max(0.0001f, dx * dx + dy * dy));
            float ex = px - ax - dx * t, ey = py - ay - dy * t;
            min = Mathf.Min(min, ex * ex + ey * ey);
        }
        return (dentro ? 1f : -1f) * Mathf.Sqrt(min);
    }

    static float Altura(float d)
    {
        float k = Mathf.Clamp01(d / Radio);
        return Grosor * Mathf.Sqrt(k * (2f - k));
    }

    static Vector3 Punto(float px, float py, float z) { return new Vector3((px - CentroX) / Ancho, (CentroY - py) / Ancho, z); }

    // Rejilla recortada por el contorno: la cara de delante y la de atrás se juntan en el borde.
    static Mesh CrearCuerpo()
    {
        const float paso = 4f;
        var vertices = new List<Vector3>();
        var triangulos = new List<int>();
        var indices = new Dictionary<long, int>();
        for (float y = 84f; y < 332f; y += paso)
            for (float x = 4f; x < 352f; x += paso)
            {
                var esquinas = new[] { new Vector2(x, y), new Vector2(x + paso, y), new Vector2(x + paso, y + paso), new Vector2(x, y + paso) };
                var d = new float[4];
                for (int i = 0; i < 4; i++) d[i] = Distancia(esquinas[i].x, esquinas[i].y);
                var poli = new List<Vector3>();           // x, y en píxeles; z = distancia al borde
                for (int i = 0; i < 4; i++)
                {
                    int j = (i + 1) % 4;
                    if (d[i] > 0f) poli.Add(new Vector3(esquinas[i].x, esquinas[i].y, d[i]));
                    if ((d[i] > 0f) != (d[j] > 0f))
                    {
                        var c = Vector2.Lerp(esquinas[i], esquinas[j], d[i] / (d[i] - d[j]));
                        poli.Add(new Vector3(c.x, c.y, 0f));
                    }
                }
                if (poli.Count < 3) continue;
                for (int cara = -1; cara <= 1; cara += 2)
                {
                    var ids = new int[poli.Count];
                    for (int i = 0; i < poli.Count; i++)
                    {
                        var p = poli[i];
                        int lado = p.z <= 0f ? 0 : cara;            // los del borde se comparten entre las dos caras
                        long clave = ((long)Mathf.RoundToInt(p.x * 16f) * 100000L + Mathf.RoundToInt(p.y * 16f)) * 4L + lado + 1;
                        if (!indices.TryGetValue(clave, out ids[i]))
                        {
                            ids[i] = vertices.Count;
                            vertices.Add(Punto(p.x, p.y, cara * Altura(p.z)));
                            indices[clave] = ids[i];
                        }
                    }
                    // Delante (z negativa, hacia la cámara) y atrás con el sentido invertido.
                    for (int i = 1; i + 1 < ids.Length; i++)
                    {
                        triangulos.Add(ids[0]);
                        triangulos.Add(cara < 0 ? ids[i] : ids[i + 1]);
                        triangulos.Add(cara < 0 ? ids[i + 1] : ids[i]);
                    }
                }
            }
        var malla = new Mesh { name = "PuñoDeTinta" };
        malla.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        malla.SetVertices(vertices);
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }

    // Cintas pegadas a la superficie por los dos lados (al mirar a la izquierda el puño se gira).
    static Mesh CrearBrillos()
    {
        var vertices = new List<Vector3>();
        var triangulos = new List<int>();
        foreach (var r in Reflejos)
        {
            var linea = new List<Vector2>();
            int puntos = (r.Length - 1) / 2;
            for (int i = 0; i + 1 < puntos; i++)
                for (int k = 0; k < 6; k++)
                    linea.Add(Vector2.Lerp(new Vector2(r[i * 2], r[i * 2 + 1]), new Vector2(r[i * 2 + 2], r[i * 2 + 3]), k / 6f));
            linea.Add(new Vector2(r[puntos * 2 - 2], r[puntos * 2 - 1]));
            float grosor = r[r.Length - 1];
            for (int cara = -1; cara <= 1; cara += 2)
            {
                int inicio = vertices.Count;
                for (int i = 0; i < linea.Count; i++)
                {
                    var dir = (linea[Mathf.Min(i + 1, linea.Count - 1)] - linea[Mathf.Max(i - 1, 0)]).normalized;
                    float punta = Mathf.Sin(Mathf.PI * (i + 0.5f) / linea.Count);          // más fino en las puntas
                    var n = new Vector2(-dir.y, dir.x) * (grosor * 0.5f * Mathf.Lerp(0.35f, 1f, punta));
                    foreach (var q in new[] { linea[i] + n, linea[i] - n })
                        vertices.Add(Punto(q.x, q.y, cara * (Altura(Distancia(q.x, q.y)) + 0.024f)));
                }
                for (int i = 0; i + 1 < linea.Count; i++)
                {
                    int a = inicio + i * 2, b = a + 1, c = a + 2, d = a + 3;
                    triangulos.AddRange(new[] { a, c, b, b, c, d, a, b, c, b, d, c });     // doble cara
                }
            }
        }
        var malla = new Mesh { name = "BrillosDelPuño" };
        malla.SetVertices(vertices);
        malla.SetTriangles(triangulos, 0);
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }
}
