using UnityEngine;

// Temblor de pantalla para los ataques del Boss Volcán.
// No hace falta ponerlo en ningún objeto: AvisoSuelo llama a
//     TemblorCamara.Temblar(fuerza, segundos);
// y el script se añade solo a la cámara principal.
// Si se ponen varios temblores a la vez, se queda el más fuerte.
public class TemblorCamara : MonoBehaviour
{
    // Para poder quitar el temblor (por ejemplo, desde los ajustes de accesibilidad)
    public static bool Activado = true;

    private Vector3 posicionBase;
    private float fuerza;
    private float fin;
    private float duracion = 1f;
    private bool temblando;

    public static void Temblar(float fuerzaTemblor, float segundos)
    {
        // Solo jugando: en el editor y en los tests no se toca la cámara
        if (!Application.isPlaying || !Activado)
            return;

        Camera camara = Camera.main;
        if (camara == null)
            return;

        TemblorCamara temblor = camara.GetComponent<TemblorCamara>();
        if (temblor == null)
            temblor = camara.gameObject.AddComponent<TemblorCamara>();

        temblor.Empezar(fuerzaTemblor, segundos);
    }

    private void Empezar(float fuerzaTemblor, float segundos)
    {
        if (!temblando)
        {
            posicionBase = transform.localPosition;
            temblando = true;
        }

        // Si ya estaba temblando, se queda con el más fuerte y el que dura más
        float queda = Mathf.Max(0f, fin - Time.time);
        fuerza = Mathf.Max(fuerza * (queda / duracion), fuerzaTemblor);
        duracion = Mathf.Max(queda, segundos);
        fin = Time.time + duracion;
    }

    private void LateUpdate()
    {
        if (!temblando)
            return;

        // En pausa no tiembla
        if (Time.timeScale == 0f)
        {
            transform.localPosition = posicionBase;
            return;
        }

        float queda = fin - Time.time;
        if (queda <= 0f)
        {
            transform.localPosition = posicionBase;
            temblando = false;
            fuerza = 0f;
            return;
        }

        // Cada vez más suave hasta pararse
        float f = fuerza * (queda / duracion);
        Vector2 desplazamiento = Random.insideUnitCircle * f;
        transform.localPosition = posicionBase + new Vector3(desplazamiento.x, desplazamiento.y, 0f);
    }
}
