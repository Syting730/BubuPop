using UnityEngine;

// Animación de un aviso en el suelo (modo Boss Volcán).
// La pone AvisoSuelo en cada casilla avisada. Solo es visual.
//   Grietas  -> fuego en cruz: la grieta se abre a lo largo de la cruz, la lava
//               brilla cada vez más rápido y el suelo tiembla
//   Diana    -> erupción: la diana se cierra, gira y tiembla; al final parpadea
//               rápido y cae la bola
//   Parpadeo -> cambio de fase: el suelo se enciende y se apaga 3 veces
//   Latido   -> aviso que solo late (por si se quiere usar otro dibujo)
public class AnimacionAviso : MonoBehaviour
{
    public enum Modo { Latido, Diana, Parpadeo, Grietas }

    // Cuánto tiembla la baldosa al final del aviso (en casillas)
    private const float TemblorMaximo = 0.06f;

    private Modo modo;
    private float duracion = 1f;
    private float inicio;
    private SpriteRenderer sprite;
    private Vector3 escala;
    private Vector3 posicion;
    private Color colorBase;
    private float desfase;

    public void Iniciar(Modo modoAviso, float segundos)
    {
        modo = modoAviso;
        duracion = Mathf.Max(0.01f, segundos);
        inicio = Time.time;
        sprite = GetComponentInChildren<SpriteRenderer>();
        escala = transform.localScale;
        posicion = transform.position;
        colorBase = sprite != null ? sprite.color : Color.white;
        desfase = Random.Range(0f, 100f);
        Aplicar(0f);
    }

    private void Update()
    {
        Aplicar((Time.time - inicio) / duracion);
    }

    // t va de 0 (empieza el aviso) a 1 (llega el ataque)
    private void Aplicar(float t)
    {
        t = Mathf.Clamp01(t);
        float alfa = 1f;

        switch (modo)
        {
            case Modo.Latido:
                // Late cada vez más rápido y se va haciendo más opaco
                float latido = (Mathf.Sin(t * t * 30f) + 1f) / 2f;
                transform.localScale = escala * (0.92f + 0.08f * latido);
                alfa = Mathf.Lerp(0.85f, 1f, t) * (0.9f + 0.1f * latido);
                Temblar(t);
                break;

            case Modo.Diana:
                // Se cierra desde grande hasta el tamaño de la casilla y gira un poco
                transform.localScale = escala * Mathf.Lerp(1.35f, 0.85f, t);
                transform.rotation = Quaternion.Euler(0f, 0f, t * 90f);
                alfa = Mathf.Lerp(0.6f, 1f, t);

                // Último tercio: parpadea rápido, la bola está a punto de caer
                if (t > 0.65f)
                    alfa *= 0.55f + 0.45f * (Mathf.Sin(Time.time * 40f) + 1f) / 2f;

                Temblar(t);
                break;

            case Modo.Parpadeo:
                // 3 parpadeos
                alfa = (Mathf.Sin(t * Mathf.PI * 6f - Mathf.PI / 2f) + 1f) / 2f;
                break;

            case Modo.Grietas:
                // La grieta se abre a lo largo de la cruz en la primera mitad del aviso
                float abrir = Mathf.Clamp01(t * 2f);
                transform.localScale = new Vector3(
                    escala.x * Mathf.Lerp(0.15f, 1f, abrir),
                    escala.y * Mathf.Lerp(0.6f, 1f, abrir),
                    escala.z);

                // La lava brilla cada vez más rápido según se acerca el fuego
                float brillo = (Mathf.Sin(t * t * 30f) + 1f) / 2f;
                alfa = Mathf.Clamp01(abrir * 1.5f) * (0.75f + 0.25f * brillo);
                Temblar(t);
                break;
        }

        if (sprite != null)
        {
            Color c = colorBase;
            c.a = colorBase.a * alfa;
            sprite.color = c;
        }
    }

    // La baldosa vibra arriba y abajo, más fuerte cuanto más cerca está el ataque
    private void Temblar(float t)
    {
        float fuerza = TemblorMaximo * t * t * escala.y;
        float y = Mathf.Sin((Time.time + desfase) * 55f) * fuerza;
        float x = Mathf.Sin((Time.time + desfase) * 41f) * fuerza * 0.4f;
        transform.position = posicion + new Vector3(x, y, 0f);
    }
}
