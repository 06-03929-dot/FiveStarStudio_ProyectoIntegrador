using UnityEngine;

// Cámara del nivel: altura de mundo fija (así Murther y el fondo conservan su escala),
// sigue a Murther en horizontal y nunca sale de la imagen de fondo (sin bordes vacíos).
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CamaraNivel : MonoBehaviour
{
    public SpriteRenderer fondo;
    public Transform objetivo;
    public float alturaMundo = 12f;
    public float suavizado = 8f;
    public float distanciaZ = 10f;
    // Lo más bajo que se ve: apenas debajo del piso (y = 0). Si la imagen baja más, los pies se ven flotando.
    public float bordeInferior = -0.04f;

    // Acercamiento temporal (animación de la llave): la cámara se acerca a un punto del mundo.
    public static float Zoom = 1f;            // 1 = normal
    public static float Mezcla = 0f;          // 0 = sigue a Murther, 1 = centrada en "Foco"
    public static Vector2 Foco;
    public static void Restablecer() { Zoom = 1f; Mezcla = 0f; }

    void LateUpdate() { Actualizar(!Application.isPlaying); }

    public void Actualizar(bool inmediato = true)
    {
        if (fondo == null || fondo.sprite == null) return;
        var cam = GetComponent<Camera>();
        cam.orthographic = true;

        var b = fondo.bounds;
        float aspecto = cam.aspect;
        float abajo = Mathf.Max(b.min.y, bordeInferior);
        float tam = Mathf.Min(alturaMundo * 0.5f, (b.max.y - abajo) * 0.5f, b.extents.x / aspecto);
        float zoom = Application.isPlaying ? Mathf.Max(1f, Zoom) : 1f;
        float mezcla = Application.isPlaying ? Mathf.Clamp01(Mezcla) : 0f;
        float tamBase = tam;
        tam = tamBase / zoom;
        cam.orthographicSize = tam;

        float mitadAncho = tam * aspecto;
        float x = objetivo != null ? objetivo.position.x : b.center.x;
        x = Mathf.Lerp(x, Foco.x, mezcla);
        x = Mathf.Clamp(x, b.min.x + mitadAncho, b.max.x - mitadAncho);
        // Anclada abajo: el piso siempre se ve; si sobra alto, se recorta por arriba.
        float y = abajo + tamBase;
        y = Mathf.Lerp(y - tamBase + tam, Foco.y, mezcla);          // al acercar, mantiene el piso hasta ir al foco
        y = Mathf.Clamp(y, abajo + tam, Mathf.Max(abajo + tam, b.max.y - tam));

        var p = transform.position;
        float nx = inmediato || mezcla > 0f ? x : Mathf.Lerp(p.x, x, 1f - Mathf.Exp(-suavizado * Time.deltaTime));
        transform.position = new Vector3(nx, y, -distanciaZ);      // delante del plano de juego (z = 0)
        transform.rotation = Quaternion.identity;
    }
}
