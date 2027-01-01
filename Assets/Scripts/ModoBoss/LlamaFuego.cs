using UnityEngine;

// Lava de una casilla del ataque en cruz (modo Boss Volcán).
// Va en el prefab LlamaFuego. Solo es visual: el daño lo hace Fuego.cs.
// - Fuego.cs la gira para que la lava vaya hacia fuera del Boss.
// - Sale un poco más tarde cuanto más lejos está, así se ve la lava bajar del volcán.
// - Tramo o punta: la última casilla de cada brazo usa los dibujos de la punta.
// - Todas las casillas usan el mismo dibujo a la vez, así el río se ve seguido.
// - Al acabar el ataque se enfría (se oscurece) y desaparece.
public class LlamaFuego : MonoBehaviour
{
    [Header("Dibujos de la lava (Lava_tramo_1..3 y Lava_punta_1..3)")]
    [SerializeField] private Sprite[] framesTramo;
    [SerializeField] private Sprite[] framesPunta;
    [Tooltip("Cambios de dibujo por segundo (más bajo = la lava fluye más lenta)")]
    [SerializeField, Min(0.5f)] private float framesPorSegundo = 6f;

    [Header("Aparecer y enfriarse")]
    [Tooltip("Segundos que tarda la lava en llenar la casilla al llegar")]
    [SerializeField, Min(0.01f)] private float tiempoLlenar = 0.2f;
    [Tooltip("Cuánto se solapa con la casilla siguiente (evita cortes entre casillas)")]
    [SerializeField, Range(1f, 1.2f)] private float solape = 1.06f;
    [Tooltip("Color de la lava fría")]
    [SerializeField] private Color colorFrio = new Color(0.35f, 0.2f, 0.15f, 1f);

    private SpriteRenderer sprite;
    private Vector3 escalaInicial;
    private Vector3 posicionFinal;
    private float aparece;
    private float inicioEnfriar = -1f;
    private float tiempoEnfriar = 0.8f;

    public bool EsPunta { get; private set; }
    public float Grosor { get; private set; } = 1f;
    public float Retraso { get; private set; }

    private void Awake()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        escalaInicial = transform.localScale;
        posicionFinal = transform.position;
        aparece = Time.time;
        if (sprite != null)
            sprite.color = Color.white;   // el dibujo ya lleva sus colores
    }

    // Lo llama Fuego.cs al crearla:
    // retraso = cuándo llega la lava, grosor = más gorda en la fase 2, punta = última casilla del brazo
    public void Configurar(float retraso, float grosor, bool esPunta)
    {
        Retraso = retraso;
        Grosor = grosor;
        EsPunta = esPunta;
        aparece = Time.time + retraso;
        posicionFinal = transform.position;
        transform.localScale = Vector3.zero;
        PonerDibujo();
    }

    // La lava se enfría y desaparece en 'segundos' (lo llama Fuego.cs al acabar)
    public void Enfriar(float segundos)
    {
        tiempoEnfriar = Mathf.Max(0.01f, segundos);
        inicioEnfriar = Time.time;
        Destroy(gameObject, tiempoEnfriar);
    }

    private void Update()
    {
        // Aún no ha llegado la lava a esta casilla
        if (Time.time < aparece)
        {
            transform.localScale = Vector3.zero;
            return;
        }

        // Llena la casilla desde el lado del volcán hacia fuera (eje Y del dibujo),
        // así la lava entra seguida desde la casilla anterior sin cortes
        float llenar = Mathf.Clamp01((Time.time - aparece) / tiempoLlenar);
        float largo = escalaInicial.y * solape;
        transform.localScale = new Vector3(escalaInicial.x * Grosor, largo * llenar, escalaInicial.z);
        transform.position = posicionFinal - transform.up * (largo * (1f - llenar) * 0.5f);

        PonerDibujo();

        if (sprite != null && inicioEnfriar >= 0f)
        {
            float q = Mathf.Clamp01((Time.time - inicioEnfriar) / tiempoEnfriar);
            Color c = Color.Lerp(Color.white, colorFrio, q);
            c.a = 1f - q;
            sprite.color = c;
        }
    }

    private void PonerDibujo()
    {
        if (sprite == null)
            return;

        Sprite[] frames = EsPunta && framesPunta != null && framesPunta.Length > 0 ? framesPunta : framesTramo;
        if (frames == null || frames.Length == 0)
            return;

        // Sin desfase: todas las casillas a la vez para que el río encaje
        int i = (int)(Time.time * framesPorSegundo) % frames.Length;
        sprite.sprite = frames[i];
    }
}
