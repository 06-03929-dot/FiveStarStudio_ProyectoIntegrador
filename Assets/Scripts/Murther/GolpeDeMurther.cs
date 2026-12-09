using System.Collections.Generic;
using UnityEngine;

// Daño de los ataques de Murther. Las animaciones son las de los FBX; este componente solo decide a qué
// enemigos les llega cada golpe, una vez por golpe:
//  - puñetazos: 5 % a los que tiene enfrente;
//  - con la plumilla (estocada frontal, estocada hacia arriba y caída con estocada): 30 %;
//  - puño proyectil: 20 % a los que atraviesa (lo hace ProyectilPuno con AplicarDanio).
[RequireComponent(typeof(MurtherController))]
public class GolpeDeMurther : MonoBehaviour
{
    public float danio = 5f;
    public float alcance = 3.8f;                  // metros hacia delante desde el centro de Murther
    public float golpeDesde = 0.08f;              // segundos desde que empieza el golpe
    public float golpeHasta = 0.32f;

    MurtherController control;
    float t = 99f, direccion = 1f;
    float desde, hasta;
    readonly HashSet<IEnemigoGolpeable> golpeados = new HashSet<IEnemigoGolpeable>();

    // Zona de golpe de las estocadas (respecto a Murther: x hacia delante, y hacia arriba).
    bool conZona;
    float xMin, xMax, yMin, yMax, danioZona;

    void Awake() { control = GetComponent<MurtherController>(); }

    // "alterno" es el segundo golpe del combo (la segunda mitad de PuñetazoAlternado).
    public void Lanzar(bool alterno)
    {
        direccion = control.Direccion >= 0f ? 1f : -1f;
        conZona = false;
        t = 0f;
        desde = alterno ? golpeDesde + 0.04f : golpeDesde;
        hasta = alterno ? golpeHasta + 0.12f : golpeHasta;
        golpeados.Clear();
    }

    // Estocadas con la plumilla: golpean una zona (x delante, y relativa a Murther) durante un tiempo.
    public void LanzarZona(float desdeS, float hastaS, float xMinimo, float xMaximo, float yMinimo, float yMaximo, float danioDelGolpe)
    {
        direccion = control.Direccion >= 0f ? 1f : -1f;
        conZona = true;
        xMin = xMinimo; xMax = xMaximo; yMin = yMinimo; yMax = yMaximo; danioZona = danioDelGolpe;
        t = 0f;
        desde = desdeS;
        hasta = hastaS;
        golpeados.Clear();
    }

    // Termina un golpe de zona (p. ej. al aterrizar la caída con estocada).
    public void Terminar() { t = hasta + 1f; }

    void Update()
    {
        if (t > hasta) return;
        t += Time.deltaTime;
        if (t >= desde && t <= hasta && control.enabled) Golpear();
    }

    void Golpear()
    {
        foreach (var corredor in FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None)) Intentar(corredor);
        foreach (var arquero in FindObjectsByType<EnemigoArquero>(FindObjectsSortMode.None)) Intentar(arquero);
        foreach (var wendigo in FindObjectsByType<EnemigoWendigo>(FindObjectsSortMode.None)) Intentar(wendigo);
    }

    void Intentar(IEnemigoGolpeable enemigo)
    {
        if (golpeados.Contains(enemigo) || enemigo.Muerto) return;
        Vector3 d = enemigo.transform.position - transform.position;
        float delante = d.x * direccion;
        float cantidad = danio;
        if (conZona)
        {
            // Zona: se mide contra el centro del enemigo (los arqueros quedan arriba, los corredores a ras de piso).
            if (delante < xMin || delante > xMax || d.y < yMin || d.y > yMax) return;
            cantidad = danioZona;
        }
        else if (delante < -0.6f || delante > alcance || Mathf.Abs(d.y) > enemigo.ToleranciaVertical) return;
        Aplicar(enemigo, cantidad);
    }

    // Daño de un golpe de Murther a un enemigo (una vez por golpe); la tinta sube lo que de verdad se le quitó.
    void Aplicar(IEnemigoGolpeable enemigo, float cantidad)
    {
        golpeados.Add(enemigo);
        float vidaAntes = enemigo.Vida;
        AplicarDanio(enemigo, cantidad, direccion);
        if (!conZona && enemigo.Vida < vidaAntes)               // el puñetazo conectó: el puño crece un instante
        {
            var punos = GetComponent<PunosDeTinta>();
            if (punos != null) punos.Impacto();
        }
    }

    // También lo usa el puño proyectil (cada proyectil lleva su propia lista de golpeados).
    public void AplicarDanio(IEnemigoGolpeable enemigo, float cantidad, float sentido)
    {
        if (enemigo == null || enemigo.Muerto) return;
        float hecho = Mathf.Min(cantidad, enemigo.Vida);
        enemigo.RecibirDanio(cantidad, sentido);
        var frasco = GetComponent<FrascoDeTinta>();
        if (frasco != null) frasco.Ganar(hecho);       // el daño hecho llena el frasco de tinta
    }
}
