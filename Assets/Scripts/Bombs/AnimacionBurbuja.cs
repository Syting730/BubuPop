using UnityEngine;

// Animación de la burbuja (va en el prefab Bomb, junto a Boom).
// - Alterna burbuja_1 y burbuja_2 y se mueve un poco, como una pompa que flota.
// - En los últimos segundos antes de explotar se hincha y tiembla cada vez más
//   (burbuja_3 es la pompa muy fina, a punto de romperse). Luego EfectoExplosion
//   la hace reventar.
// Solo es visual: el tiempo real de la explosión lo sigue llevando Boom.
public class AnimacionBurbuja : MonoBehaviour
{
    [Header("Sprites (en orden: burbuja_1, burbuja_2, burbuja_3)")]
    [SerializeField] private Sprite[] frames = new Sprite[3];

    [Header("Tiempos")]
    [Tooltip("Tiene que ser igual que Explosion Delay de Boom")]
    [SerializeField] private float tiempoExplosion = 2f;
    [Tooltip("Segundos finales en los que se hincha antes de reventar")]
    [SerializeField] private float avisoFinal = 0.6f;
    [Tooltip("Cambios de frame por segundo")]
    [SerializeField] private float velocidad = 4f;

    [Header("Hincharse")]
    [Tooltip("Cuánto crece justo antes de explotar (1.25 = un 25 % más)")]
    [SerializeField] private float hinchado = 1.25f;

    private SpriteRenderer sprite;
    private float inicio;
    private Vector3 escalaBase;

    private void Start()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        inicio = Time.time;
        escalaBase = transform.localScale;
    }

    private void Update()
    {
        if (sprite == null || frames.Length < 3)
            return;

        float t = Time.time - inicio;
        float antes = tiempoExplosion - avisoFinal;

        if (t < antes)
        {
            // Flota: cambia de dibujo y "respira" un poco
            sprite.sprite = frames[Mathf.FloorToInt(t * velocidad) % 2];
            float respira = 1f + 0.03f * Mathf.Sin(t * 6f);
            transform.localScale = new Vector3(escalaBase.x * respira, escalaBase.y / respira, escalaBase.z);
        }
        else
        {
            // Se hincha y se deforma cada vez más rápido, a punto de reventar
            float q = Mathf.Clamp01((t - antes) / avisoFinal);
            sprite.sprite = frames[2];
            float crece = Mathf.Lerp(1f, hinchado, q * q);
            float tiembla = 0.08f * q * Mathf.Sin(t * Mathf.Lerp(20f, 60f, q));
            transform.localScale = new Vector3(escalaBase.x * crece * (1f + tiembla),
                                               escalaBase.y * crece * (1f - tiembla),
                                               escalaBase.z);
        }
    }
}
