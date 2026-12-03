using UnityEngine;

// Quita la barra negra que se veía debajo de Murther (los pies y la sombra de contacto, que se dibujaban como
// una tira negra plana separada del cuerpo al moverse y saltar). No toca el cuerpo, las manos ni los puños.
[DefaultExecutionOrder(600)]
public class SinBarraDePies : MonoBehaviour
{
    void LateUpdate()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            if (r.enabled && (r.name.StartsWith("pie_") || r.name == "SombraPies")) r.enabled = false;
    }
}
