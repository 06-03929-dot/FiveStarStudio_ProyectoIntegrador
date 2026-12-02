using System.Collections.Generic;
using UnityEngine;

// Daño de los puñetazos de Murther. Las animaciones son las de Puñetazo.fbx y PuñetazoAlternado.fbx,
// tal cual vienen; este componente solo decide a qué enemigos les llega el golpe: a los Corredores que
// Murther tiene enfrente, una vez por golpe (5 % cada uno).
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
    readonly HashSet<EnemigoCorredor> golpeados = new HashSet<EnemigoCorredor>();

    void Awake() { control = GetComponent<MurtherController>(); }

    // "alterno" es el segundo golpe del combo (la segunda mitad de PuñetazoAlternado).
    public void Lanzar(bool alterno)
    {
        direccion = control.Direccion >= 0f ? 1f : -1f;
        t = 0f;
        desde = alterno ? golpeDesde + 0.04f : golpeDesde;
        hasta = alterno ? golpeHasta + 0.12f : golpeHasta;
        golpeados.Clear();
    }

    void Update()
    {
        if (t > hasta) return;
        t += Time.deltaTime;
        if (t >= desde && t <= hasta && control.enabled) Golpear();
    }

    void Golpear()
    {
        foreach (var enemigo in FindObjectsByType<EnemigoCorredor>(FindObjectsSortMode.None))
        {
            if (golpeados.Contains(enemigo) || enemigo.Muerto) continue;
            Vector3 d = enemigo.transform.position - transform.position;
            float delante = d.x * direccion;
            if (delante < -0.6f || delante > alcance || Mathf.Abs(d.y) > 2.2f) continue;
            golpeados.Add(enemigo);
            float hecho = Mathf.Min(danio, enemigo.Vida);
            enemigo.RecibirDanio(danio, direccion);
            var frasco = GetComponent<FrascoDeTinta>();
            if (frasco != null) frasco.Ganar(hecho);       // el daño hecho llena el frasco de tinta
        }
    }
}
