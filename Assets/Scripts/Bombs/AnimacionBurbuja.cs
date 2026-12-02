using UnityEngine;

// Animación de la burbuja (va en el prefab Bomb, junto a Boom).
// - Alterna burbuja_1 y burbuja_2 para que "respire".
// - En los últimos segundos antes de explotar parpadea en rojo (burbuja_3).
// Solo es visual: el tiempo real de la explosión lo sigue llevando Boom.
public class AnimacionBurbuja : MonoBehaviour
{
    [Header("Sprites (en orden: burbuja_1, burbuja_2, burbuja_3)")]
    [SerializeField] private Sprite[] frames = new Sprite[3];

    [Header("Tiempos")]
    [Tooltip("Tiene que ser igual que Explosion Delay de Boom")]
    [SerializeField] private float tiempoExplosion = 2f;
    [Tooltip("Segundos finales en los que parpadea en rojo")]
    [SerializeField] private float avisoFinal = 0.6f;
    [Tooltip("Cambios de frame por segundo")]
    [SerializeField] private float velocidad = 4f;

    private SpriteRenderer sprite;
    private float inicio;

    private void Start()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        inicio = Time.time;
    }

    private void Update()
    {
        if (sprite == null || frames.Length < 3)
            return;

        float t = Time.time - inicio;
        int paso = Mathf.FloorToInt(t * velocidad);

        // Al final, el ritmo se dobla y alterna con el frame rojo
        if (t >= tiempoExplosion - avisoFinal)
        {
            paso = Mathf.FloorToInt(t * velocidad * 2f);
            sprite.sprite = (paso % 2 == 0) ? frames[2] : frames[1];
        }
        else
        {
            sprite.sprite = frames[paso % 2];
        }
    }
}
