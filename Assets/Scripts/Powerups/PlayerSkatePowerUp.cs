using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerSkatePowerUp : MonoBehaviour
{
    [Header("Patín")]
    [SerializeField, Min(0.1f)] private float duracionPatin = 5f;
    [Tooltip("1,5 equivale a un 50 % más de velocidad.")]
    [SerializeField, Min(1f)] private float multiplicadorVelocidad = 1.5f;
    [SerializeField] private Sprite spritePatin;

    private const float EscalaTabla = 0.64f;
    private static readonly Vector3 PosicionTabla = new Vector3(0f, -0.26f, 0f);
    private static readonly Quaternion GiroTabla = Quaternion.Euler(0f, 0f, 31f);

    // Tarjeta #051
    //  - Mientras va en patin, el personaje brilla de su color (por detras)
    //  - Al lado de la cabeza sale un relojito con el patin dentro que se vacia
    //  - El ultimo segundo y medio el patin parpadea
    private const float TiempoParpadeo = 1.5f;
    private const float RitmoParpadeo = 0.15f;
    private const float TamBrillo = 1.25f;                                   // 1 = una casilla
    private static readonly Vector3 PosicionBrillo = new Vector3(0f, -0.08f, 0f);
    private static readonly Vector3 PosicionReloj = new Vector3(0.48f, 0.3f, 0f);
    private const float TamReloj = 0.34f;
    private const int PasosReloj = 32;
    private const int OrdenReloj = 45;                                       // encima del tablero, debajo de los nombres

    private static Sprite brillo;
    private static Sprite circulo;
    private static readonly Sprite[] aros = new Sprite[PasosReloj + 1];

    private PlayerMovement movimiento;
    private SpriteRenderer personaje;
    private SpriteRenderer patin;
    private SpriteRenderer halo;
    private Transform reloj;
    private SpriteRenderer relojFondo;
    private SpriteRenderer relojAro;
    private SpriteRenderer relojPatin;
    private Coroutine temporizador;
    private float inicio;
    private Color colorPersonaje = Color.white;

    public bool PatinActivo => temporizador != null;

    private void Awake()
    {
        movimiento = GetComponent<PlayerMovement>();
    }

    public bool ActivarPatin()
    {
        if (PatinActivo || !isActiveAndEnabled)
            return false;

        movimiento.MultiplicadorPatin = Mathf.Max(1f, multiplicadorVelocidad);
        inicio = Time.time;
        MostrarPatin();
        temporizador = StartCoroutine(TemporizadorDelPatin());
        return true;
    }

    private IEnumerator TemporizadorDelPatin()
    {
        yield return new WaitForSeconds(duracionPatin);
        DesactivarPatin();
    }

    private void MostrarPatin()
    {
        if (spritePatin == null)
            return;

        if (patin == null)
        {
            personaje = GetComponent<SpriteRenderer>();
            int orden = personaje != null ? personaje.sortingOrder : 0;

            // La tabla va bajo los pies, delante del personaje
            patin = CrearSprite("Patín", transform, spritePatin, orden + 1);
            patin.transform.localPosition = PosicionTabla;
            patin.transform.localScale = Vector3.one * EscalaTabla;
            patin.transform.localRotation = GiroTabla;

            // Brillo de su color detras del personaje
            halo = CrearSprite("Brillo del patín", transform, Brillo(), orden - 1);
            halo.transform.localPosition = PosicionBrillo;
            halo.transform.localScale = Vector3.one * TamBrillo;

            // Relojito al lado de la cabeza
            reloj = new GameObject("Reloj del patín").transform;
            reloj.SetParent(transform, false);
            reloj.localPosition = PosicionReloj;
            reloj.localScale = Vector3.one * TamReloj;
            relojFondo = CrearSprite("Fondo", reloj, Circulo(), OrdenReloj);
            relojAro = CrearSprite("Tiempo", reloj, Aro(PasosReloj), OrdenReloj + 1);
            relojPatin = CrearSprite("Patín", reloj, spritePatin, OrdenReloj + 2);
            relojPatin.transform.localScale = Vector3.one * (0.62f / TamanoSprite(spritePatin));
        }

        // El color se mira cada vez, por si el personaje ha cambiado
        colorPersonaje = ColorDelPersonaje();
        relojAro.color = colorPersonaje;
        Mostrar(true);
    }

    private SpriteRenderer CrearSprite(string nombre, Transform padre, Sprite sprite, int orden)
    {
        GameObject visual = new GameObject(nombre);
        visual.transform.SetParent(padre, false);

        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (personaje != null)
        {
            renderer.sharedMaterial = personaje.sharedMaterial;
            renderer.sortingLayerID = personaje.sortingLayerID;
        }
        renderer.sortingOrder = orden;

        return renderer;
    }

    private static float TamanoSprite(Sprite s)
    {
        return s != null ? Mathf.Max(0.01f, Mathf.Max(s.bounds.size.x, s.bounds.size.y)) : 1f;
    }

    // Color del personaje sacado del nombre de su dibujo (Rojo_..., Amarillo_..., Azul_..., Verde_...)
    private Color ColorDelPersonaje()
    {
        string nombre = personaje != null && personaje.sprite != null ? personaje.sprite.name : "";
        foreach (GameSettings.PlayerColor c in System.Enum.GetValues(typeof(GameSettings.PlayerColor)))
        {
            if (nombre.StartsWith(c + "_"))
                return GameSettings.ToUnityColor(c);
        }

        return new Color(1f, 0.88f, 0.5f);   // si no se sabe, amarillo claro
    }

    private void LateUpdate()
    {
        if (!PatinActivo || patin == null)
            return;

        // Lo que le queda (1 = recien cogido, 0 = se acaba)
        float queda = Mathf.Clamp01(1f - (Time.time - inicio) / duracionPatin);
        relojAro.sprite = Aro(Mathf.CeilToInt(queda * PasosReloj));

        // El ultimo segundo y medio el patin parpadea (el de los pies y el del reloj)
        float segundos = queda * duracionPatin;
        bool visible = segundos > TiempoParpadeo ||
                       Mathf.FloorToInt((TiempoParpadeo - segundos) / RitmoParpadeo) % 2 == 1;
        patin.enabled = visible;
        relojPatin.enabled = visible;

        // El brillo late despacio
        Color c = colorPersonaje;
        c.a = 0.55f + 0.2f * Mathf.Sin(Time.time * 6f);
        halo.color = c;
    }

    private void OnDisable()
    {
        if (temporizador != null)
            StopCoroutine(temporizador);

        DesactivarPatin();
    }

    private void DesactivarPatin()
    {
        temporizador = null;
        if (movimiento != null)
            movimiento.MultiplicadorPatin = 1f;

        if (patin != null)
            Mostrar(false);
    }

    private void Mostrar(bool visible)
    {
        patin.enabled = visible;
        halo.enabled = visible;
        reloj.gameObject.SetActive(visible);
    }

    // ---------- Dibujos hechos por codigo ----------

    // Mancha de luz redonda y suave (blanca: se tine con el color del personaje). Mide 1 unidad.
    private static Sprite Brillo()
    {
        if (brillo != null)
            return brillo;

        const int n = 128;
        Texture2D tex = NuevaTextura(n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        brillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return brillo;
    }

    // Circulo blanco con un borde lila suave (fondo del reloj). Mide 1 unidad.
    private static Sprite Circulo()
    {
        if (circulo != null)
            return circulo;

        const int n = 96;
        Texture2D tex = NuevaTextura(n);
        Color borde = new Color(0.8f, 0.78f, 0.88f, 1f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                float a = Mathf.Clamp01(n / 2f - d);
                Color c = d > n / 2f - 4f ? borde : Color.white;
                c.a = a;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        circulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return circulo;
    }

    // Aro del reloj: 'pasos' trozos de PasosReloj encendidos, empezando arriba y
    // vaciandose como un reloj. Blanco: se tine con el color del personaje. Mide 1 unidad.
    private static Sprite Aro(int pasos)
    {
        pasos = Mathf.Clamp(pasos, 0, PasosReloj);
        if (aros[pasos] != null)
            return aros[pasos];

        const int n = 96;
        float fraccion = pasos / (float)PasosReloj;
        Texture2D tex = NuevaTextura(n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f);
                float d = p.magnitude / (n / 2f);
                // angulo desde arriba, en el sentido del reloj (0..1)
                float ang = Mathf.Atan2(p.x, p.y) / (2f * Mathf.PI);
                if (ang < 0f) ang += 1f;
                bool dentro = d > 0.62f && d < 0.86f && ang <= fraccion;
                float borde = Mathf.Clamp01(Mathf.Min(d - 0.62f, 0.86f - d) * n * 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, dentro ? borde : 0f));
            }
        tex.Apply();
        aros[pasos] = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return aros[pasos];
    }

    private static Texture2D NuevaTextura(int n)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }
}
