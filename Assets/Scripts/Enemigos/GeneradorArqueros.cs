using UnityEngine;

// Mantiene Arqueros en la parte alta del nivel 2. Aparecen alternando de lado (izquierda, derecha,
// izquierda...) igual que los Corredores del nivel 1 salen por los lados; si uno muere o desaparece,
// al poco sale otro por el lado que le toca.
public class GeneradorArqueros : MonoBehaviour
{
    public GameObject prefab;
    public MurtherController murther;
    public float primeraAparicion = 3f;        // segundos tras el primer paso de Murther
    public float intervalo = 3f;
    public int maximoVivos = 2;
    public float intervaloIntercambio = 9f;    // cada cuánto los arqueros cambian de lugar (en V)
    public float altura = 5f;
    public float profundidadZ = 0.5f;
    public float escala = 1f;
    public Material materialSprite;

    bool iniciado;
    float temporizador, proximoIntercambio;
    int lado;                                  // lado por el que sale el siguiente (alterna)
    Camera cam;

    void Start()
    {
        cam = Camera.main;
        temporizador = primeraAparicion;
        lado = Random.value < 0.5f ? -1 : 1;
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

        RevisarIntercambio();
        temporizador -= Time.deltaTime;
        if (temporizador > 0f) return;
        float centro = 0f;
        var fondoGo = GameObject.Find("Fondo");
        if (fondoGo != null && fondoGo.GetComponent<SpriteRenderer>() != null) centro = fondoGo.GetComponent<SpriteRenderer>().bounds.center.x;
        int vivos = 0;
        bool izquierdaOcupada = false, derechaOcupada = false;
        foreach (var a in FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None))
        {
            if (a.Muerto) continue;
            vivos++;
            if (a.transform.position.x < centro) izquierdaOcupada = true; else derechaOcupada = true;
        }
        if (vivos >= maximoVivos) { temporizador = 0.5f; return; }
        // Un arquero en cada extremo: si uno ya está en un lado, el nuevo sale por el otro.
        if (izquierdaOcupada && !derechaOcupada) lado = 1;
        else if (derechaOcupada && !izquierdaOcupada) lado = -1;
        temporizador = intervalo;
        Generar();
    }

    // Los arqueros vivos cambian de lugar a la vez: cada uno cruza al extremo contrario describiendo una V.
    void RevisarIntercambio()
    {
        if (proximoIntercambio <= 0f) proximoIntercambio = Time.time + intervaloIntercambio;
        if (Time.time < proximoIntercambio) return;
        var arqueros = FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None);
        bool algunoOcupado = false;
        int vivos = 0;
        foreach (var a in arqueros) { if (a.Muerto) continue; vivos++; if (a.Ocupado) algunoOcupado = true; }
        if (vivos == 0 || algunoOcupado) return;
        foreach (var a in arqueros) a.Intercambiar();
        proximoIntercambio = Time.time + intervaloIntercambio;
    }

    void Generar()
    {
        if (cam == null) cam = Camera.main;
        float mitad = cam.orthographicSize * cam.aspect;
        float x = cam.transform.position.x + lado * (mitad + 2f);
        var go = Instantiate(prefab, new Vector3(x, altura, profundidadZ), Quaternion.identity);
        go.name = prefab.name;
        go.transform.localScale = Vector3.one * escala;
        if (materialSprite != null)
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) sr.sharedMaterial = materialSprite;
        var a = go.GetComponent<EnemigoArquero>();
        if (a == null) a = go.AddComponent<EnemigoArquero>();
        a.altura = altura;
        a.Iniciar(lado);
        lado = -lado;                          // el siguiente sale por el otro lado
    }
}
