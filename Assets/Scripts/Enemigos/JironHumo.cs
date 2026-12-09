using UnityEngine;

// Jirón de humo que va de un punto a otro y se borra solo: con muchos de ellos el Wendigo se materializa
// (el humo se junta en él) y se desvanece (el humo se le escapa).
public class JironHumo : MonoBehaviour
{
    Vector3 desde, hasta;
    float edad, duracion, tamano;
    Color color;
    SpriteRenderer sprite;

    public static void Soltar(Vector3 desde, Vector3 hasta, float duracion, float tamano, int orden)
    {
        var go = new GameObject("Jiron de humo");
        var j = go.AddComponent<JironHumo>();
        j.desde = desde;
        j.hasta = hasta;
        j.duracion = duracion;
        j.tamano = tamano;
        j.color = Color.Lerp(new Color(0.16f, 0.14f, 0.2f), new Color(0.55f, 0.52f, 0.64f), Random.value);
        j.sprite = go.AddComponent<SpriteRenderer>();
        j.sprite.sprite = AlmaEnemigo.Jiron;
        j.sprite.sortingOrder = orden;
        j.sprite.color = Color.clear;
        go.transform.position = desde;
        Vector3 rumbo = hasta - desde;
        if (rumbo.sqrMagnitude > 0.001f) go.transform.rotation = Quaternion.FromToRotation(Vector3.up, rumbo.normalized);
    }

    void Update()
    {
        edad += Time.deltaTime / duracion;
        if (edad >= 1f) { Destroy(gameObject); return; }
        transform.position = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, edad));
        float forma = Mathf.Sin(edad * Mathf.PI);
        transform.localScale = new Vector3(tamano * (0.5f + 0.5f * forma), tamano * (1f + 1.1f * forma), 1f);
        color.a = 0.75f * forma;
        sprite.color = color;
    }
}
