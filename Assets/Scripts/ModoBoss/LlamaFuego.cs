using UnityEngine;

// Efecto visual de una casilla de fuego (modo Boss Volcán).
// Va en el prefab del fuego. Solo es visual: el daño lo hace Fuego.cs.
// - Cambia entre los dibujos de la llama (animación).
// - Late un poco y cada casilla va a su ritmo, así no se mueven todas a la vez.
// - Fuego.cs la gira para que apunte hacia fuera del Boss y la hace aparecer
//   un poco más tarde cuanto más lejos está, para que se vea que sale del volcán.
public class LlamaFuego : MonoBehaviour
{
    [Header("Dibujos de la llama (Llama_1, Llama_2, Llama_3)")]
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float framesPorSegundo = 12f;

    [Header("Colores (el dibujo ya lleva los suyos, esto solo lo aviva)")]
    [SerializeField] private Color colorA = Color.white;
    [SerializeField] private Color colorB = new Color(1f, 0.85f, 0.6f);

    // Cambia de color
    private float velocidad = 8f;
    [Tooltip("Cuánto crece y encoge (0.1 = un 10 %)")]
    [SerializeField, Range(0f, 0.3f)] private float latido = 0.1f;

    [Tooltip("Segundos que tarda en crecer al aparecer")]
    [SerializeField, Min(0.01f)] private float tiempoCrecer = 0.12f;

    private SpriteRenderer sprite;
    private Vector3 escalaInicial;
    private float desfase;
    private float aparece;

    private void Awake()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        escalaInicial = transform.localScale;

        // Cada casilla empieza en un momento distinto, así no parpadean todas a la vez
        desfase = Random.Range(0f, 10f);
        aparece = Time.time;

        if (sprite != null && frames != null && frames.Length > 0)
        {
            sprite.sprite = frames[0];
            sprite.color = colorA;
        }
    }

    // La llama sale 'retraso' segundos más tarde y con este tamaño
    // (lo llama Fuego.cs al crearla)
    public void Configurar(float retraso, float tamano)
    {
        escalaInicial *= tamano;
        aparece = Time.time + retraso;
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        // Aún no ha llegado el fuego a esta casilla
        if (Time.time < aparece)
        {
            transform.localScale = Vector3.zero;
            return;
        }

        float crecer = Mathf.Clamp01((Time.time - aparece) / tiempoCrecer);

        // Valor que va de 0 a 1 y vuelve, una y otra vez
        float t = (Mathf.Sin((Time.time + desfase) * velocidad) + 1f) / 2f;

        if (sprite != null)
        {
            sprite.color = Color.Lerp(colorA, colorB, t);

            if (frames != null && frames.Length > 0)
            {
                int i = (int)((Time.time + desfase) * framesPorSegundo) % frames.Length;
                sprite.sprite = frames[i];
            }
        }

        transform.localScale = escalaInicial * crecer * (1f + latido * t);
    }
}
