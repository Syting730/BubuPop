using System.Collections;
using UnityEngine;

// Base de un jugador en el modo Asalto al Diamante.
// - En el suelo se dibuja el símbolo de su personaje (llama, rayo, gota, brote)
//   con el color del jugador. Si en el menú se elige otro color, la base cambia sola.
// - Se dibuja por debajo de los jugadores y de los power-ups.
// - Al entregar el diamante hace un efecto (salto + anillo de luz).
public class Base : MonoBehaviour
{
    [Header("Jugador dueño de la base (0 = J1, 1 = J2, 2 = J3, 3 = J4)")]
    [SerializeField, Range(0, 3)] private int jugador;

    [Header("Transparencia del color (solo para el cuadrado de antes)")]
    [SerializeField, Range(0f, 1f)] private float transparencia = 0.4f;

    [Header("Arte de la base")]
    [Tooltip("Hijo donde se dibuja la base. Si se deja vacío, sale el cuadrado de color de antes")]
    [SerializeField] private SpriteRenderer dibujo;

    [Tooltip("Dibujo de cada color, en este orden: Rojo (Flami), Amarillo (Chispi), Azul (Gotti), Verde (Broti)")]
    [SerializeField] private Sprite[] dibujoPorColor = new Sprite[GameSettings.MaxPlayers];

    [Tooltip("Orden de dibujo. Los jugadores usan 3 y los power-ups 4-5: la base va por debajo")]
    [SerializeField] private int ordenDibujo = 1;

    [Header("Efecto al entregar el diamante")]
    [Tooltip("Anillo de luz que se expande (AnilloEntrega)")]
    [SerializeField] private Sprite anillo;
    [SerializeField, Min(0.1f)] private float duracionEfecto = 0.7f;
    [Tooltip("Cuánto crece la base en el salto (0.25 = un 25 %)")]
    [SerializeField, Range(0f, 1f)] private float salto = 0.25f;

    private Vector3 escalaDibujo = Vector3.one;
    private bool pintada = false;

    public int Jugador
    {
        get { return jugador; }
    }

    public GameSettings.PlayerColor ColorBase { get; private set; }

    public bool Celebrando { get; private set; }

    public int OrdenDibujo
    {
        get { return ordenDibujo; }
    }

    private void Start()
    {
        Pintar();
    }

    // Pone el dibujo y el color del jugador dueño de la base
    public void Pintar()
    {
        ColorBase = GameSettings.ColorDe(jugador);
        SpriteRenderer cuadrado = GetComponent<SpriteRenderer>();
        Sprite sprite = SpriteDeColor(ColorBase);

        if (dibujo != null && sprite != null)
        {
            if (cuadrado != null && cuadrado != dibujo)
                cuadrado.enabled = false;

            dibujo.enabled = true;
            dibujo.sprite = sprite;
            dibujo.color = Color.white;
            dibujo.sortingOrder = ordenDibujo;
            dibujo.transform.localPosition = Vector3.zero;
            dibujo.transform.localRotation = Quaternion.identity;
            dibujo.transform.localScale = EscalaParaLlenar(sprite);

            escalaDibujo = dibujo.transform.localScale;
            pintada = true;
            return;
        }

        // Sin dibujo nuevo: el cuadrado de color de antes
        if (cuadrado == null)
            return;

        Color color = GameSettings.ToUnityColor(ColorBase);
        color.a = transparencia;
        cuadrado.color = color;
        cuadrado.sortingOrder = ordenDibujo;
    }

    private Sprite SpriteDeColor(GameSettings.PlayerColor color)
    {
        int i = (int)color;
        if (dibujoPorColor == null || i < 0 || i >= dibujoPorColor.Length)
            return null;

        return dibujoPorColor[i];
    }

    // Escala local para que un sprite ocupe la zona de la base (su collider)
    private Vector3 EscalaParaLlenar(Sprite sprite)
    {
        Vector2 zona = Vector2.one;
        BoxCollider2D col = GetComponent<BoxCollider2D>();
        if (col != null)
            zona = col.size;

        Vector2 tam = sprite.bounds.size;
        if (tam.x <= 0f || tam.y <= 0f)
            return Vector3.one;

        return new Vector3(zona.x / tam.x, zona.y / tam.y, 1f);
    }

    // Efecto al entregar el diamante en esta base
    public void Celebrar()
    {
        if (!isActiveAndEnabled)
            return;

        if (!pintada)
            Pintar();

        StopAllCoroutines();
        LimpiarAnillos();
        StartCoroutine(Efecto());
    }

    private IEnumerator Efecto()
    {
        Celebrando = true;

        SpriteRenderer aro = null;
        Vector3 escalaAro = Vector3.one;
        Color colorAro = Color.Lerp(GameSettings.ToUnityColor(ColorBase), Color.white, 0.4f);

        if (anillo != null)
        {
            GameObject obj = new GameObject("AnilloEntrega");
            obj.transform.SetParent(transform, false);
            aro = obj.AddComponent<SpriteRenderer>();
            aro.sprite = anillo;
            aro.color = colorAro;
            aro.sortingOrder = ordenDibujo + 1; // encima de la base, debajo de los jugadores
            escalaAro = EscalaParaLlenar(anillo);
        }

        float t = 0f;
        while (t < duracionEfecto)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / duracionEfecto);

            if (dibujo != null && pintada)
                dibujo.transform.localScale = escalaDibujo * (1f + salto * Mathf.Sin(p * Mathf.PI));

            if (aro != null)
            {
                aro.transform.localScale = escalaAro * Mathf.Lerp(0.6f, 1.8f, p);
                Color c = colorAro;
                c.a = 1f - p;
                aro.color = c;
            }

            yield return null;
        }

        if (dibujo != null && pintada)
            dibujo.transform.localScale = escalaDibujo;

        if (aro != null)
            Destroy(aro.gameObject);

        Celebrando = false;
    }

    private void LimpiarAnillos()
    {
        if (dibujo != null && pintada)
            dibujo.transform.localScale = escalaDibujo;

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform hijo = transform.GetChild(i);
            if (hijo.name == "AnilloEntrega")
                Destroy(hijo.gameObject);
        }
    }
}
