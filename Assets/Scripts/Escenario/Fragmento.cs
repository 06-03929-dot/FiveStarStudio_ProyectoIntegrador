using UnityEngine;

// Pedazo de piedra que sale disparado, cae y desaparece.
public class Fragmento : MonoBehaviour
{
    Vector3 velocidad, giro;
    float vida;

    public static void Esparcir(Bounds zona, Material material, int cantidad, float tamano)
    {
        for (int i = 0; i < cantidad; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = "Fragmento";
            go.transform.position = new Vector3(Random.Range(zona.min.x, zona.max.x), Random.Range(zona.min.y, zona.max.y), 0.2f);
            go.transform.localScale = new Vector3(Random.Range(0.3f, 1f), Random.Range(0.25f, 0.8f), Random.Range(0.3f, 0.6f)) * tamano * 1.6f;
            go.transform.rotation = Random.rotation;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            var f = go.AddComponent<Fragmento>();
            f.velocidad = new Vector3(Random.Range(-3f, 3f), Random.Range(0f, 3.5f), 0f);
            f.giro = Random.insideUnitSphere * 360f;
            f.vida = Random.Range(1.4f, 2.2f);
        }
    }

    void Update()
    {
        velocidad += Vector3.down * 16f * Time.deltaTime;
        transform.position += velocidad * Time.deltaTime;
        transform.Rotate(giro * Time.deltaTime);
        vida -= Time.deltaTime;
        if (vida <= 0f) Destroy(gameObject);
    }
}
