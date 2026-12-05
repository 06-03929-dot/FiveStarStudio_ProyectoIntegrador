using UnityEngine;

// Mantiene un Wendigo en el nivel 3. Aparece tras el primer paso de Murther; si muere, vuelve a salir al poco.
public class GeneradorWendigo : MonoBehaviour
{
    public GameObject prefab;
    public MurtherController murther;
    public float primeraAparicion = 8f;
    public float esperaTrasMuerte = 8f;       // aparece cada 8 s
    public float escala = 3.0f;
    public float alturaRonda = 6.3f;
    public Vector2 ventana = new Vector2(-0.5f, 6.2f);
    public Material materialSprite;

    bool iniciado;
    float temporizador;
    EnemigoWendigo actual;

    void Start()
    {
        temporizador = primeraAparicion;
        if (murther == null) murther = FindFirstObjectByType<MurtherController>();
    }

    void Update()
    {
        if (prefab == null || murther == null) return;
        if (!iniciado)
        {
            if (Mathf.Abs(murther.VelocidadX) > 0.5f) iniciado = true;
            return;
        }
        if (actual != null && !actual.Muerto) return;
        if (LuzAtaqueNivel2.Ejecutando) return;          // no sale mientras se ejecuta la luz de ataque
        if (actual != null) { actual = null; temporizador = esperaTrasMuerte; }
        temporizador -= Time.deltaTime;
        if (temporizador > 0f) return;
        Generar();
    }

    void Generar()
    {
        var go = Instantiate(prefab, new Vector3(0f, 0f, 12f), Quaternion.identity);
        go.name = prefab.name;
        if (materialSprite != null)
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) sr.sharedMaterial = materialSprite;
        var e = go.GetComponent<EnemigoWendigo>();
        if (e == null) e = go.AddComponent<EnemigoWendigo>();
        e.escala = escala;
        e.alturaRonda = alturaRonda;
        e.ventana = ventana;
        actual = e;
    }
}
