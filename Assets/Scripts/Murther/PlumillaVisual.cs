using System.Collections.Generic;
using UnityEngine;

// La plumilla en 3D (Fondos/plumilla nivel 2, copiada a Resources/Plumilla): un asta marrón que se afina hacia abajo
// y una cabeza dorada en forma de gota arriba. La raíz se orienta con +X hacia la cabeza (la parte que golpea) y su
// origen queda donde la mano agarra el mango, cerca del extremo fino.
// Los dos materiales (Resources/Plumilla/PlumillaMango y PlumillaCabeza) son copias del material de la columna del
// nivel 1: mismo shader de tinta, trama y contorno, así que combinan con la columna y la plataforma del nivel 2.
public static class PlumillaVisual
{
    const float AltoDondeEmpiezaLaCabeza = 0.67f;      // fracción del largo: ahí está el cuello entre el mango y la cabeza

    public static Transform Crear(Material respaldo, float largo, bool cabezaEnYMaximo = true, float empunadura = 0.2f)
    {
        var prefab = Resources.Load<GameObject>("Plumilla/Plumilla");
        if (prefab == null) { Debug.LogError("Falta Assets/Resources/Plumilla/Plumilla.obj"); return null; }
        var raiz = new GameObject("Plumilla").transform;
        var inst = Object.Instantiate(prefab, raiz, false);
        inst.name = "Malla";
        foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.Destroy(c);

        var mf = inst.GetComponentInChildren<MeshFilter>();
        var mr = inst.GetComponentInChildren<MeshRenderer>();
        Bounds b = new Bounds(Vector3.zero, new Vector3(0.2f, 4f, 0.2f));
        if (mf != null && mf.sharedMesh != null)
        {
            var vs = mf.sharedMesh.vertices;
            if (vs.Length == 0) { Debug.LogError("PlumillaVisual: activa Read/Write en Resources/Plumilla/Plumilla.obj (menú Juego > Murther - Plumilla y proyectiles)."); return raiz; }
            Vector3 mn = vs[0], mx = vs[0];
            foreach (var p in vs) { mn = Vector3.Min(mn, p); mx = Vector3.Max(mx, p); }
            b = new Bounds((mn + mx) * 0.5f, mx - mn);
            mf.sharedMesh = DividirMangoYCabeza(mf.sharedMesh, cabezaEnYMaximo);
        }

        float k = largo / Mathf.Max(0.001f, b.size.y);
        inst.transform.localRotation = Quaternion.FromToRotation(Vector3.up, cabezaEnYMaximo ? Vector3.right : Vector3.left);
        inst.transform.localScale = Vector3.one * k;
        Vector3 centro = inst.transform.localRotation * (b.center * k);
        inst.transform.localPosition = -centro + Vector3.right * (largo * (0.5f - empunadura));   // la mano sujeta el mango

        var mango = Resources.Load<Material>("Plumilla/PlumillaMango");
        var cabeza = Resources.Load<Material>("Plumilla/PlumillaCabeza");
        if (mango == null) mango = respaldo;
        if (cabeza == null) cabeza = respaldo;
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterials = new[] { mango, cabeza };
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        return raiz;
    }

    // Reparte los triángulos en dos grupos: mango (abajo) y cabeza (arriba, desde el cuello).
    static Mesh DividirMangoYCabeza(Mesh origen, bool cabezaEnYMaximo)
    {
        var copia = Object.Instantiate(origen);
        copia.name = origen.name + "_mangoYcabeza";
        var v = copia.vertices;
        var tris = copia.triangles;
        // Alto real de los vértices (sin fiarse de bounds, que al primer uso puede venir sin calcular).
        float yMin = float.MaxValue, yMax = float.MinValue;
        foreach (var p in v) { if (p.y < yMin) yMin = p.y; if (p.y > yMax) yMax = p.y; }
        float corte = cabezaEnYMaximo
            ? yMin + (yMax - yMin) * AltoDondeEmpiezaLaCabeza
            : yMax - (yMax - yMin) * AltoDondeEmpiezaLaCabeza;
        var mango = new List<int>();
        var cabeza = new List<int>();
        for (int i = 0; i + 2 < tris.Length; i += 3)
        {
            float y = (v[tris[i]].y + v[tris[i + 1]].y + v[tris[i + 2]].y) / 3f;
            bool arriba = cabezaEnYMaximo ? y >= corte : y <= corte;
            var lista = arriba ? cabeza : mango;
            lista.Add(tris[i]); lista.Add(tris[i + 1]); lista.Add(tris[i + 2]);
        }
        copia.subMeshCount = 2;
        copia.SetTriangles(mango, 0);
        copia.SetTriangles(cabeza, 1);
        return copia;
    }
}
