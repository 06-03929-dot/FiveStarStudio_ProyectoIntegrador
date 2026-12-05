using System.Collections.Generic;
using UnityEngine;

// "PuñoProyectil" (tecla K): un puño de tinta sale disparado hacia delante en línea recta y atraviesa a los
// enemigos que encuentra, haciendo 20 % de daño a cada uno (una vez). Desaparece al recorrer su alcance.
public class ProyectilPuno : MonoBehaviour
{
    public float velocidad = 19f;
    public float alcance = 16f;
    public float radioX = 1.1f, radioY = 2.4f;     // el Corredor se mide por los pies: radio vertical generoso

    float direccion, recorrido, danio;
    bool cabeza;
    GolpeDeMurther golpe;
    readonly HashSet<IEnemigoGolpeable> tocados = new HashSet<IEnemigoGolpeable>();
    Transform visual;

    public static ProyectilPuno Lanzar(Vector3 origen, float dir, GolpeDeMurther quien, float danioDelProyectil)
    {
        var go = new GameObject("Puño proyectil");
        go.transform.position = origen;
        var p = go.AddComponent<ProyectilPuno>();
        p.direccion = dir >= 0f ? 1f : -1f;
        p.golpe = quien;
        p.danio = danioDelProyectil;
        p.Construir(MaterialTinta(quien));
        return p;
    }

    // Tecla H: una cabeza de tinta que atraviesa a los enemigos (40 % a cada uno).
    public static ProyectilPuno LanzarCabeza(Vector3 origen, float dir, GolpeDeMurther quien, float danioDelProyectil)
    {
        var go = new GameObject("Cabeza proyectil");
        go.transform.position = origen;
        var p = go.AddComponent<ProyectilPuno>();
        p.direccion = dir >= 0f ? 1f : -1f;
        p.golpe = quien;
        p.danio = danioDelProyectil;
        p.cabeza = true;
        p.alcance = 22f;
        p.velocidad = 22f;
        p.radioX = 1.5f; p.radioY = 2.6f;
        p.Construir(MaterialTinta(quien));
        return p;
    }

    static Material MaterialTinta(GolpeDeMurther quien)
    {
        foreach (var r in quien.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null || m.shader.name != "Five Star/Murther Tinta") continue;
                string n = m.name.ToLowerInvariant();
                if ((n.Contains("black") || n.Contains("negro")) && !n.Contains("abs")) return new Material(m);
            }
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var respaldo = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
        respaldo.color = new Color(0.07f, 0.07f, 0.08f);
        return respaldo;
    }

    // Un puño cerrado de tinta: palma, nudillos y pulgar, mirando hacia donde vuela.
    void Construir(Material tinta)
    {
        visual = new GameObject("Puño").transform;
        visual.SetParent(transform, false);
        if (cabeza)
        {
            Esfera(Vector3.zero, new Vector3(1.5f, 1.4f, 1.4f), tinta);
            var blanco = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default")); blanco.color = Color.white;
            Esfera(new Vector3(0.45f, 0.22f, -0.55f), new Vector3(0.28f, 0.34f, 0.2f), blanco);
            Esfera(new Vector3(0.45f, 0.22f, 0.55f), new Vector3(0.28f, 0.34f, 0.2f), blanco);
            visual.rotation = Quaternion.Euler(0f, direccion > 0f ? 0f : 180f, 0f);
            return;
        }
        Esfera(new Vector3(0f, 0f, 0f), new Vector3(0.9f, 0.72f, 0.72f), tinta);
        for (int i = 0; i < 4; i++) Esfera(new Vector3(0.42f, 0.27f - i * 0.17f, 0f), new Vector3(0.3f, 0.24f, 0.3f), tinta);
        Esfera(new Vector3(0.2f, -0.44f, 0.18f), new Vector3(0.42f, 0.24f, 0.24f), tinta);
        visual.localScale = Vector3.one * 1.15f;
        visual.rotation = Quaternion.Euler(0f, direccion > 0f ? 0f : 180f, 0f);
    }

    void Esfera(Vector3 pos, Vector3 escala, Material m)
    {
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.transform.SetParent(visual, false);
        s.transform.localPosition = pos;
        s.transform.localScale = escala;
        s.GetComponent<Renderer>().sharedMaterial = m;
    }

    void Update()
    {
        float paso = velocidad * Time.deltaTime;
        transform.position += new Vector3(direccion * paso, 0f, 0f);
        recorrido += paso;
        if (visual != null && !cabeza) visual.localRotation = Quaternion.Euler(recorrido * 90f, direccion > 0f ? 0f : 180f, 0f);   // gira al volar

        foreach (var e in FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None)) Tocar(e);
        foreach (var e in FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None)) Tocar(e);
        foreach (var e in FindObjectsByType<EnemigoWendigo>(FindObjectsSortMode.None)) Tocar(e);
        if (recorrido >= alcance) Destroy(gameObject);
    }

    void Tocar(IEnemigoGolpeable e)
    {
        if (e == null || e.Muerto || tocados.Contains(e)) return;
        Vector3 d = e.transform.position - transform.position;
        if (Mathf.Abs(d.x) > radioX || Mathf.Abs(d.y) > radioY) return;
        tocados.Add(e);
        golpe.AplicarDanio(e, danio, direccion);          // 20 % a cada enemigo que atraviesa
    }
}
