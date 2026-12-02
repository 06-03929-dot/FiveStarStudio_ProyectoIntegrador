using UnityEngine;

// Genera Corredores después de que Murther da su primer paso: en momentos y por lados aleatorios.
// Corren hacia Murther.
public class GeneradorCorredores : MonoBehaviour
{
    public GameObject prefab;
    public MurtherController murther;
    public float primeraAparicion = 3f;     // segundos tras el primer paso
    public float intervaloMinimo = 3f;
    public float intervaloMaximo = 3f;
    public int maximoVivos = 3;
    public float profundidadZ = 0.5f;     // detrás del plano de Murther
    public Material materialSprite;       // si se asigna, reemplaza el material del sprite (p. ej. uno iluminado)
<<<<<<< HEAD
    public float escala = 1f;             // tamaño del Corredor respecto a su prefab
    // El sprite tiene su pivote en el punto más bajo de todos los cuadros (la cola de uno solo), pero en
    // casi todos el cuerpo termina unos 56 píxeles más arriba: se baja para que corra pegado al piso.
    public float pixelesBajarPies = 56f;
    public float velocidadEnemigo = 0f;     // 0 = la del prefab (Corredor); otros enemigos corren más lento
=======
>>>>>>> 9df3e86d9f47b3e1d215ba669e4784007a3cd755

    bool iniciado;
    float temporizador;
    Camera cam;

    void Start()
    {
        cam = Camera.main;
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

        temporizador -= Time.deltaTime;
        if (temporizador > 0f) return;
        temporizador = Random.Range(intervaloMinimo, intervaloMaximo);
        if (FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None).Length >= maximoVivos) return;
        Generar();
    }

    void Generar()
    {
        if (cam == null) cam = Camera.main;
        float mitad = cam.orthographicSize * cam.aspect;
        int lado = Random.value < 0.5f ? -1 : 1;          // izquierda o derecha, al azar
        float x = cam.transform.position.x + lado * (mitad + 2f);
<<<<<<< HEAD
        // Con la cámara pegada a una orilla, que no aparezca encima de Murther.
        if (lado * (x - murther.transform.position.x) < 7f) x = murther.transform.position.x + lado * 7f;
        var sprite = prefab.GetComponent<SpriteRenderer>();
        float ppu = sprite != null && sprite.sprite != null ? sprite.sprite.pixelsPerUnit : 226f;
        float bajar = pixelesBajarPies / ppu * escala;
        var go = Instantiate(prefab, new Vector3(x, -bajar, profundidadZ), Quaternion.identity);
        go.name = prefab.name;
        go.transform.localScale = Vector3.one * escala;
=======
        var go = Instantiate(prefab, new Vector3(x, 0f, profundidadZ), Quaternion.identity);
        go.name = "Corredor";
>>>>>>> 9df3e86d9f47b3e1d215ba669e4784007a3cd755
        if (materialSprite != null)
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) sr.sharedMaterial = materialSprite;
        var c = go.GetComponent<EnemigoCorredor>();
        if (c == null) c = go.AddComponent<EnemigoCorredor>();
        if (velocidadEnemigo > 0f) c.velocidad = velocidadEnemigo;
        c.Iniciar(-lado);                 // corre hacia Murther
    }
}
