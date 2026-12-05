using System.Collections;
using UnityEngine;

// La plataforma del nivel 3 frente al Wendigo: la primera vez que la muerde se cuartea y tiembla; la segunda se
// rompe en pedazos y luego se regenera. Lo agrega el Wendigo a la plataforma al empezar.
public class PlataformaFragil : MonoBehaviour
{
    public float regeneraEn = 3f;               // tarda en volver a estar entera (antes de que llegue la luz de ataque)
    public float olvidarGrietasEn = 25f;        // sin nuevos ataques, las grietas se borran

    public bool Rota { get; private set; }
    public int Golpes { get; private set; }

    Transform modelo;
    Renderer[] renderers;
    Collider2D[] colisiones;
    Bounds zona;
    GameObject grietas;
    Coroutine temblor;
    float ultimoGolpe = -99f;
    Material material;

    void Awake()
    {
        modelo = transform.Find("Modelo");
        renderers = modelo != null ? modelo.GetComponentsInChildren<Renderer>(false) : new Renderer[0];
        colisiones = GetComponents<Collider2D>();
        bool primero = true;
        foreach (var r in renderers)
        {
            if (primero) { zona = r.bounds; primero = false; } else zona.Encapsulate(r.bounds);
            if (material == null) material = r.sharedMaterial;
        }
    }

    public Bounds Zona { get { return zona; } }

    void Update()
    {
        if (!Rota && grietas != null && Time.time - ultimoGolpe > olvidarGrietasEn) { BorrarGrietas(); Golpes = 0; }
    }

    // Ataque del Wendigo sobre la plataforma: la primera vez se cuartea y tiembla.
    public void Agrietar()
    {
        if (Rota) return;
        Golpes++;
        ultimoGolpe = Time.time;
        if (grietas == null) CrearGrietas();
        if (temblor != null) StopCoroutine(temblor);
        temblor = StartCoroutine(Temblar(0.7f));
    }

    // La segunda vez se rompe: sus pedazos caen y vuelve a estar entera pasados unos segundos.
    public void Romper()
    {
        if (Rota) return;
        StartCoroutine(RomperYRegenerar());
    }

    IEnumerator RomperYRegenerar()
    {
        Rota = true;
        Golpes = 0;
        if (grietas == null) CrearGrietas();
        yield return Temblar(0.25f);
        foreach (var r in renderers) if (r != null) r.enabled = false;
        BorrarGrietas();
        foreach (var c in colisiones) c.enabled = false;
        Fragmento.Esparcir(new Bounds(zona.center, new Vector3(zona.size.x, zona.size.y * 0.6f, 0.5f)), material, 16, 0.5f);
        yield return new WaitForSeconds(regeneraEn);
        // Se regenera: reaparece desde abajo con un pequeño temblor.
        foreach (var r in renderers) if (r != null) r.enabled = true;
        foreach (var c in colisiones) c.enabled = true;
        Rota = false;
        yield return Temblar(0.35f);
    }

    IEnumerator Temblar(float segundos)
    {
        Vector3 basePos = modelo != null ? modelo.localPosition : Vector3.zero;
        for (float t = 0f; t < segundos; t += Time.deltaTime)
        {
            float dx = Mathf.Sin(Time.time * 90f) * 0.07f * (1f - t / segundos);
            if (modelo != null) modelo.localPosition = basePos + new Vector3(dx, 0f, 0f);
            if (grietas != null) grietas.transform.localPosition = new Vector3(grietas.transform.localPosition.x, grietas.transform.localPosition.y, grietas.transform.localPosition.z);
            yield return null;
        }
        if (modelo != null) modelo.localPosition = basePos;
    }

    void BorrarGrietas()
    {
        if (grietas != null) Destroy(grietas.gameObject);
        grietas = null;
    }

    // Las mismas grietas que se abren en las columnas del nivel 1 al chocar con el piso (Grietas.png): varias copias
    // repartidas por el cuerpo de la plataforma, creciendo desde su base.
    void CrearGrietas()
    {
        var tex = Resources.Load<Texture2D>("Grietas/GrietasColumna");
        if (tex == null) return;
        var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), 100f);
        grietas = new GameObject("Grietas de la plataforma");
        grietas.transform.SetParent(transform, false);
        float alto = zona.size.y * 0.7f;
        float baseY = zona.max.y - alto;
        float[] xs = { -0.3f, 0f, 0.3f };
        for (int i = 0; i < xs.Length; i++)
        {
            var go = new GameObject("Grieta " + i);
            go.transform.SetParent(grietas.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -70;
            sr.flipX = i == 1;
            float k = alto / (tex.height / 100f);
            go.transform.localScale = new Vector3(k * 2.4f, k, 1f);
            go.transform.position = new Vector3(zona.center.x + xs[i] * zona.size.x, baseY, 0.3f);
        }
    }
}
