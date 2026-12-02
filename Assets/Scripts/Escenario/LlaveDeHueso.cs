using UnityEngine;

// La llave de hueso (Assets/Resources/Llave_Hueso_Maya: FBX del equipo con sus tres piedras espejo).
// Cae por delante de Murther, queda flotando y girando con un halo, y se recoge al tocarla.
public class LlaveDeHueso : MonoBehaviour
{
    public float altoEnJuego = 1.7f;          // metros
    public float alturaFlotando = 0.95f;      // flota algo abajo, al alcance de Murther
    public float velocidadBajada = 0.45f;     // m/s: baja despacio
    public float alcanceRecoger = 1.4f;
    public float giro = 80f;                  // grados por segundo

    ProgresoDelNivel progreso;
    Transform malla, halo;
    SpriteRenderer haloSprite;
    Transform murther;
    float baseY, recogidaT = -1f, bambolear, tiempo, aparecer, escalaBase = 1f;

    public void Iniciar(Vector3 posicion, ProgresoDelNivel dueno)
    {
        progreso = dueno;
        murther = dueno.transform;
        transform.position = posicion;
        baseY = alturaFlotando;
        Construir();
    }

    void Construir()
    {
        // Modelo de la carpeta "Llave_Hueso_Maya_FBX" (Assets/Resources/Llave_Hueso_Maya): la llave con sus tres
        // piedras espejo. Mide 12 cm en Maya; se escala a "altoEnJuego" metros y se centra.
        var modelo = Resources.Load<GameObject>("Llave_Hueso_Maya/Llave_Hueso");
        if (modelo == null)
        {
            Debug.LogError("LlaveDeHueso: no se encontró Assets/Resources/Llave_Hueso_Maya/Llave_Hueso.fbx");
            return;
        }
        var pivote = new GameObject("Giro").transform;
        pivote.SetParent(transform, false);
        var instancia = Instantiate(modelo, pivote, false);
        instancia.name = "Malla";
        malla = instancia.transform;
        foreach (var anim in instancia.GetComponentsInChildren<Animator>(true)) anim.enabled = false;   // quieta: solo se mece

        // Mismo estilo de tinta que Murther y su vida: sombreado por bandas, contorno negro y trama.
        // Se copian los materiales de Murther: hueso del casco (trama y contorno) y tinta negra de su cuerpo.
        var hueso = MaterialDeMurther(false) ?? MaterialTinta(new Color(0.88f, 0.86f, 0.8f), false);
        var piedra = MaterialDeMurther(true) ?? MaterialTinta(new Color(0.16f, 0.17f, 0.2f), true);
        var reflejo = MaterialDeMurther(false) ?? MaterialTinta(new Color(0.78f, 0.8f, 0.84f), true);

        var rend = instancia.GetComponentsInChildren<Renderer>(true);
        bool primero = true;
        Bounds b = new Bounds();
        foreach (var r in rend)
        {
            var mats = r.sharedMaterials;
            for (int k = 0; k < mats.Length; k++)
            {
                string n = mats[k] != null ? mats[k].name : "";
                mats[k] = n.Contains("Reflejo") ? reflejo : n.Contains("Piedra") ? piedra : hueso;
            }
            r.sharedMaterials = mats;
            if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
        }
        float escala = altoEnJuego / Mathf.Max(0.0001f, Mathf.Max(b.size.x, b.size.y));
        pivote.localScale = Vector3.one * escala;
        escalaBase = escala;
        malla.localPosition = -(b.center - pivote.position);      // centra la llave en el eje de giro
        halo = pivote;

        // Halo cálido detrás de la llave.
        var h = new GameObject("Halo", typeof(SpriteRenderer));
        h.transform.SetParent(transform, false);
        h.transform.localPosition = new Vector3(0f, 0f, 0.4f);
        haloSprite = h.GetComponent<SpriteRenderer>();
        var tex = VidaMurtherHUD.TexturaHalo();
        haloSprite.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 32f);
        haloSprite.color = new Color(0.9f, 0.9f, 0.95f, 0.45f);
        haloSprite.sortingOrder = 4;
        h.transform.localScale = Vector3.one * 2.6f;
    }

    // Copia de un material real de Murther (misma luz, bandas, trama y contorno que él).
    static Material MaterialDeMurther(bool tintaNegra)
    {
        var control = FindFirstObjectByType<MurtherController>();
        if (control == null) return null;
        foreach (var r in control.GetComponentsInChildren<Renderer>(true))
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null || m.shader.name != "Five Star/Murther Tinta") continue;
                string n = m.name.ToLowerInvariant();
                if (n.Contains("shi") || n.Contains("abs")) continue;          // ojos
                bool negro = n.Contains("black") || n.Contains("negro");
                if (negro == tintaNegra) return new Material(m);
            }
        return null;
    }

    // Material del shader "Five Star/Murther Tinta" (el de Murther): luz propia fija, como las columnas.
    static Material MaterialTinta(Color color, bool tintaNegra)
    {
        var sh = Shader.Find("Five Star/Murther Tinta");
        if (sh == null)
        {
            var respaldo = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            respaldo.SetColor("_BaseColor", color);
            return respaldo;
        }
        var m = new Material(sh);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_LuzPropia", 1f);
        m.SetFloat("_Umbral", 0.55f);
        m.SetFloat("_GrosorContorno", 0.03f);
        if (tintaNegra)
        {
            m.SetColor("_ColorSombra", new Color(0.5f, 0.5f, 0.56f));
            m.SetColor("_ColorBorde", new Color(0.55f, 0.57f, 0.66f));
            m.SetFloat("_AnchoBorde", 0.3f);
            m.SetColor("_ColorBrillo", new Color(0.8f, 0.82f, 0.9f));
            m.SetFloat("_TamBrillo", 0.04f);
        }
        else
        {
            m.SetColor("_ColorSombra", new Color(0.34f, 0.31f, 0.38f));
            m.SetFloat("_Trama", 0.75f);
            m.SetFloat("_TramaEscala", 14f);
            m.SetFloat("_TramaGrosor", 0.3f);
            m.SetFloat("_TramaCruzada", 0.6f);
            m.SetFloat("_UmbralProfundo", 0.42f);
        }
        m.SetColor("_Emision", new Color(0.05f, 0.05f, 0.05f));
        return m;
    }

    void Update()
    {
        if (recogidaT >= 0f) { Desvanecer(); return; }
        // Se mece de frente (no da vueltas completas, así nunca se ve de canto ni deformada).
        tiempo += Time.deltaTime;
        if (halo != null) halo.localRotation = Quaternion.Euler(0f, Mathf.Sin(tiempo * 1.3f) * 32f, 8f);

        // Aparece poco a poco, baja despacio hasta su altura y se queda flotando con un vaivén.
        aparecer = Mathf.Min(1f, aparecer + Time.deltaTime / 1.4f);
        float esc = Mathf.SmoothStep(0f, 1f, aparecer);
        if (malla != null) halo.localScale = Vector3.one * escalaBase * esc;
        var p = transform.position;
        if (p.y > baseY + 0.02f)
        {
            p.y = Mathf.MoveTowards(p.y, baseY, velocidadBajada * Time.deltaTime);
            if (p.y <= baseY + 0.02f) bambolear = 0f;
        }
        else
        {
            bambolear += Time.deltaTime;
            p.y = baseY + Mathf.Sin(bambolear * 1.6f) * 0.1f;
        }
        transform.position = p;
        if (haloSprite != null) haloSprite.color = new Color(0.9f, 0.9f, 0.95f, 0.35f + 0.12f * Mathf.Sin(Time.time * 3f));

        if (murther == null) return;
        var d = (Vector2)(murther.position + Vector3.up * 1f) - (Vector2)transform.position;
        if (d.magnitude < alcanceRecoger) Recoger();
    }

    void Recoger()
    {
        if (recogidaT >= 0f) return;
        recogidaT = 0f;
        progreso.Recoger();
    }

    // Sube y se desvanece al recogerla.
    void Desvanecer()
    {
        recogidaT += Time.deltaTime;
        float k = Mathf.Clamp01(recogidaT / 0.45f);
        transform.position += Vector3.up * (3f * Time.deltaTime);
        transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.6f, k);
        if (haloSprite != null) haloSprite.color = new Color(0.9f, 0.9f, 0.95f, 0.5f * (1f - k));
        if (halo != null) halo.Rotate(0f, 0f, 540f * Time.deltaTime, Space.Self);
        if (k >= 1f) Destroy(gameObject);
    }
}
