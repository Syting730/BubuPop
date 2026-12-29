using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Tarjeta de un jugador en la tabla de puntos (modos Diamante y Boss).
// Tarjeta #062: nuevo diseño de la tabla de puntos con los power-ups de cada jugador.
// - Fondo con el color, el símbolo y el nombre del personaje.
// - Puntos y medalla del puesto (los pone TablaPuntuaciones con Mostrar).
// - Tres huecos de power-ups (escudo, burbuja +1, patín): grises si no los tiene,
//   encendidos si los tiene, y un anillo que se vacía con el tiempo que les queda.
// Va en el mismo objeto que el texto TextoJ1...TextoJ4. Crea sus piezas al empezar.
// Modo Clásico (Mostrar Vidas): en vez de puntos y medalla, enseña los corazones
// y se pone gris con "K.O." cuando el jugador se queda sin vidas.
public class TarjetaJugador : MonoBehaviour
{
    public enum Hueco { Escudo = 0, BurbujaExtra = 1, Patin = 2 }

    [Tooltip("Jugador de esta tarjeta. Si se deja vacío, se coge el del PowerUpsHUD de este objeto")]
    [SerializeField] private GameObject jugador;

    [Header("Dibujos de la tarjeta")]
    [Tooltip("Fondo de cada color, en este orden: Rojo, Amarillo, Azul, Verde")]
    [SerializeField] private Sprite[] fondoPorColor = new Sprite[GameSettings.MaxPlayers];
    [Tooltip("Medallas del 1º al 4º puesto")]
    [SerializeField] private Sprite[] medallas = new Sprite[GameSettings.MaxPlayers];
    [SerializeField] private Sprite ranuraVacia;
    [SerializeField] private Sprite ranuraActiva;
    [SerializeField] private Sprite ranuraBorde;
    [SerializeField] private Sprite anilloTiempo;

    [Header("Iconos de los power-ups (se pueden cambiar por los nuevos)")]
    [SerializeField] private Sprite iconoEscudo;
    [SerializeField] private Sprite iconoBurbujaExtra;
    [SerializeField] private Sprite iconoPatin;

    [Header("Texto de los puntos")]
    [SerializeField] private TMP_FontAsset fuente;
    [SerializeField, Min(1f)] private float tamanoPuntos = 44f;

    [Header("Tamaño de la tarjeta")]
    [SerializeField, Range(0.3f, 2f)] private float escala = 0.85f;

    [Header("Modo Clásico: vidas en vez de puntos")]
    [Tooltip("Marcar en el Tablero clásico. La tarjeta enseña los corazones del jugador")]
    [SerializeField] private bool mostrarVidas = false;
    [SerializeField] private Sprite corazon;
    [SerializeField] private Sprite corazonVacio;
    [SerializeField, Range(1, 5)] private int maxVidas = 3;

    [Header("Posición")]
    [Tooltip("Mueve la tarjeta respecto a este objeto (por ejemplo, para sacarla del borde)")]
    [SerializeField] private Vector2 desplazamiento = Vector2.zero;

    [Header("Duración de los power-ups (la misma que en el jugador)")]
    [SerializeField, Min(0.1f)] private float duracionEscudo = 5f;
    [SerializeField, Min(0.1f)] private float duracionPatin = 5f;

    // Medidas de la tarjeta (en unidades del Canvas, antes de 'escala')
    private const float Ancho = 300f, Alto = 210f;
    private static readonly Vector2 PosMedalla = new Vector2(104f, 61f);
    private static readonly Vector2 TamMedalla = new Vector2(60f, 76f);
    private const float YHuecos = -60f, SeparacionHuecos = 80f, TamHueco = 64f, TamIcono = 36f;

    private RectTransform tarjeta;
    private Image fondo;
    private Image medalla;
    private TextMeshProUGUI textoPuntos;
    private readonly Image[] huecoFondo = new Image[3];
    private readonly Image[] huecoBorde = new Image[3];
    private readonly Image[] huecoAnillo = new Image[3];
    private readonly Image[] huecoIcono = new Image[3];
    private readonly bool[] encendido = new bool[3];
    private readonly float[] inicio = new float[3];

    private Image[] corazones = new Image[0];
    private TextMeshProUGUI textoKO;
    private PlayerDamage vida;
    private int vidasAntes = -1;
    private float latidoCorazon;
    private int corazonQueLate = -1;

    private PlayerShieldPowerUps escudo;
    private BombPlacer colocador;
    private PlayerSkatePowerUp patin;

    private int numeroJugador = -1;
    private GameSettings.PlayerColor colorActual;
    private float latido;

    public int Puntos { get; private set; }
    public int Puesto { get; private set; }
    public GameSettings.PlayerColor ColorTarjeta { get { return colorActual; } }
    public Sprite FondoActual { get { return fondo != null ? fondo.sprite : null; } }
    public Sprite MedallaActual { get { return medalla != null ? medalla.sprite : null; } }
    public string TextoPuntos { get { return textoPuntos != null ? textoPuntos.text : ""; } }
    public bool Encendido(Hueco h) { return encendido[(int)h]; }
    public bool MuestraVidas { get { return mostrarVidas; } }
    public int VidasMostradas { get; private set; }
    public bool Eliminado { get; private set; }
    public float TiempoQueQueda(Hueco h) { return huecoAnillo[(int)h] != null ? huecoAnillo[(int)h].fillAmount : 0f; }

    private void Awake()
    {
        // La tarjeta sustituye a la fila de iconos de antes y al texto
        PowerUpsHUD hud = GetComponent<PowerUpsHUD>();
        if (hud != null)
        {
            if (jugador == null)
            {
                FieldInfo campo = typeof(PowerUpsHUD).GetField("jugador", BindingFlags.NonPublic | BindingFlags.Instance);
                if (campo != null)
                    jugador = campo.GetValue(hud) as GameObject;
            }
            hud.enabled = false;
        }

        TMP_Text textoViejo = GetComponent<TMP_Text>();
        if (textoViejo != null)
            textoViejo.text = "";

        if (jugador != null)
        {
            escudo = jugador.GetComponent<PlayerShieldPowerUps>();
            colocador = jugador.GetComponent<BombPlacer>();
            patin = jugador.GetComponent<PlayerSkatePowerUp>();
            vida = jugador.GetComponent<PlayerDamage>();
        }

        Construir();
    }

    private void Start()
    {
        if (!mostrarVidas)
            return;

        // En el Clásico no hay tabla de puntos: la tarjeta busca sola su jugador y su color
        PartidaManager partida = FindAnyObjectByType<PartidaManager>();
        int indice = partida != null && jugador != null ? partida.IndiceDe(jugador) : -1;
        if (indice >= 0)
        {
            numeroJugador = indice;
            colorActual = GameSettings.ColorDe(indice);
            PintarColor();
        }

        OcultarCorazonesViejos();
    }

    // Los corazones sueltos de antes (LivesUI) se quedan, pero invisibles
    private void OcultarCorazonesViejos()
    {
        LivesUI viejo = GetComponentInParent<LivesUI>();
        if (viejo == null)
            return;

        FieldInfo campo = typeof(LivesUI).GetField("hearts", BindingFlags.NonPublic | BindingFlags.Instance);
        Image[] lista = campo != null ? campo.GetValue(viejo) as Image[] : null;
        if (lista == null)
            return;

        foreach (Image img in lista)
        {
            if (img == null)
                continue;
            Color c = img.color;
            c.a = 0f;
            img.color = c;
        }
    }

    // Modo Clásico: pone las vidas (también se puede llamar desde fuera)
    public void MostrarVidas(int vidas)
    {
        if (tarjeta == null)
            Construir();

        vidas = Mathf.Clamp(vidas, 0, corazones.Length);
        if (vidasAntes >= 0 && vidas < vidasAntes)
        {
            corazonQueLate = vidas; // el corazón que se acaba de perder
            latidoCorazon = 1f;
        }
        vidasAntes = vidas;
        VidasMostradas = vidas;

        for (int i = 0; i < corazones.Length; i++)
            corazones[i].sprite = i < vidas ? corazon : corazonVacio;

        bool fuera = vidas <= 0;
        if (fuera != Eliminado)
        {
            Eliminado = fuera;
            fondo.color = fuera ? new Color(0.55f, 0.55f, 0.6f, 1f) : Color.white;
            textoKO.enabled = fuera;
        }
    }

    // La llama TablaPuntuaciones cada vez que cambian los puntos
    public void Mostrar(int jugadorIndice, int puntos, int puesto)
    {
        if (tarjeta == null)
            Construir();

        if (mostrarVidas)
            return; // en el Clásico no hay puntos

        if (jugadorIndice != numeroJugador || GameSettings.ColorDe(jugadorIndice) != colorActual)
        {
            numeroJugador = jugadorIndice;
            colorActual = GameSettings.ColorDe(jugadorIndice);
            PintarColor();
        }

        if (puntos != Puntos)
            latido = 1f;

        Puntos = puntos;
        Puesto = puesto;

        textoPuntos.text = puntos + "<size=55%> pts</size>";

        int m = Mathf.Clamp(puesto, 1, medallas.Length) - 1;
        medalla.sprite = medallas.Length > 0 ? medallas[m] : null;
        medalla.enabled = medalla.sprite != null;
    }

    private void LateUpdate()
    {
        bool vivo = jugador != null && jugador.activeInHierarchy;

        if (mostrarVidas)
        {
            int vidas = vida != null ? vida.GetCurrentLives() : maxVidas;
            if (vida != null && vida.IsDead())
                vidas = 0;
            if (vidas != VidasMostradas || vidasAntes < 0)
                MostrarVidas(vidas);

            if (latidoCorazon > 0f && corazonQueLate >= 0 && corazonQueLate < corazones.Length)
            {
                latidoCorazon = Mathf.Max(0f, latidoCorazon - Time.unscaledDeltaTime * 2.5f);
                corazones[corazonQueLate].rectTransform.localScale =
                    Vector3.one * (1f + 0.5f * Mathf.Sin(latidoCorazon * Mathf.PI));
            }
        }

        Actualizar(Hueco.Escudo, vivo && escudo != null && escudo.EscudoActivo, duracionEscudo);
        Actualizar(Hueco.BurbujaExtra, vivo && colocador != null && colocador.BombaExtraPendiente, 0f);
        Actualizar(Hueco.Patin, vivo && patin != null && patin.PatinActivo, duracionPatin);

        // Los puntos dan un saltito al cambiar
        if (latido > 0f && textoPuntos != null)
        {
            latido = Mathf.Max(0f, latido - Time.unscaledDeltaTime * 3f);
            textoPuntos.rectTransform.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(latido * Mathf.PI));
        }
    }

    // Enciende o apaga un hueco. 'duracion' = 0 si no tiene tiempo
    public void Actualizar(Hueco h, bool activo, float duracion)
    {
        int i = (int)h;
        if (huecoFondo[i] == null)
            return;

        if (activo && !encendido[i])
            inicio[i] = Time.time;

        encendido[i] = activo;

        huecoFondo[i].sprite = activo ? ranuraActiva : ranuraVacia;
        huecoBorde[i].enabled = activo && ranuraBorde != null;
        huecoIcono[i].color = activo ? Color.white : new Color(0.55f, 0.55f, 0.62f, 0.45f);

        bool conTiempo = activo && duracion > 0f && anilloTiempo != null;
        huecoAnillo[i].enabled = conTiempo;
        if (conTiempo)
            huecoAnillo[i].fillAmount = Mathf.Clamp01(1f - (Time.time - inicio[i]) / duracion);
    }

    // ---------- construir las piezas ----------

    private void Construir()
    {
        if (tarjeta != null)
            return;

        tarjeta = Crear("Tarjeta", transform, desplazamiento, new Vector2(Ancho, Alto));
        tarjeta.localScale = Vector3.one * escala;

        fondo = tarjeta.gameObject.AddComponent<Image>();
        fondo.raycastTarget = false;

        medalla = Imagen("Medalla", tarjeta, PosMedalla, TamMedalla, null);

        RectTransform rt = Crear("Puntos", tarjeta, new Vector2(0f, 2f), new Vector2(260f, 64f));
        textoPuntos = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            textoPuntos.font = fuente;
        textoPuntos.fontSize = tamanoPuntos;
        textoPuntos.alignment = TextAlignmentOptions.Center;
        textoPuntos.textWrappingMode = TextWrappingModes.NoWrap;
        textoPuntos.raycastTarget = false;
        textoPuntos.outlineWidth = 0.25f;
        textoPuntos.outlineColor = Color.white;
        textoPuntos.text = "0<size=55%> pts</size>";

        // Modo Clásico: corazones en vez de puntos y medalla
        corazones = new Image[mostrarVidas ? maxVidas : 0];
        for (int i = 0; i < corazones.Length; i++)
        {
            float x = (i - (corazones.Length - 1) / 2f) * 62f;
            corazones[i] = Imagen("Corazon" + (i + 1), tarjeta, new Vector2(x, 2f), new Vector2(56f, 56f), corazon);
            corazones[i].preserveAspect = true;
        }

        RectTransform ko = Crear("KO", tarjeta, new Vector2(0f, 2f), new Vector2(260f, 70f));
        textoKO = ko.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            textoKO.font = fuente;
        textoKO.text = "K.O.";
        textoKO.fontSize = 54f;
        textoKO.alignment = TextAlignmentOptions.Center;
        textoKO.textWrappingMode = TextWrappingModes.NoWrap;
        textoKO.raycastTarget = false;
        textoKO.color = Color.white;
        textoKO.outlineWidth = 0.3f;
        textoKO.outlineColor = new Color(0.25f, 0.25f, 0.3f, 1f);
        textoKO.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 8f);
        textoKO.enabled = false;

        if (mostrarVidas)
        {
            textoPuntos.enabled = false;
            medalla.enabled = false;
        }

        Sprite[] iconos = { iconoEscudo, iconoBurbujaExtra, iconoPatin };
        string[] nombres = { "Escudo", "BurbujaExtra", "Patin" };
        for (int i = 0; i < 3; i++)
        {
            Vector2 pos = new Vector2((i - 1) * SeparacionHuecos, YHuecos);
            huecoFondo[i] = Imagen("Hueco" + nombres[i], tarjeta, pos, Vector2.one * TamHueco, ranuraVacia);
            RectTransform hueco = huecoFondo[i].rectTransform;

            huecoBorde[i] = Imagen("Borde", hueco, Vector2.zero, Vector2.one * TamHueco, ranuraBorde);
            huecoBorde[i].enabled = false;

            huecoAnillo[i] = Imagen("Tiempo", hueco, Vector2.zero, Vector2.one * TamHueco, anilloTiempo);
            huecoAnillo[i].type = Image.Type.Filled;
            huecoAnillo[i].fillMethod = Image.FillMethod.Radial360;
            huecoAnillo[i].fillOrigin = (int)Image.Origin360.Top;
            huecoAnillo[i].fillClockwise = false;
            huecoAnillo[i].enabled = false;

            huecoIcono[i] = Imagen("Icono", hueco, Vector2.zero, Vector2.one * TamIcono, iconos[i]);
            huecoIcono[i].preserveAspect = true;
            huecoIcono[i].enabled = iconos[i] != null;
            huecoIcono[i].color = new Color(0.55f, 0.55f, 0.62f, 0.45f);
        }

        colorActual = GameSettings.ColorDe(0);
        PintarColor();
    }

    private void PintarColor()
    {
        if (fondo == null)
            return;

        int c = (int)colorActual;
        fondo.sprite = c < fondoPorColor.Length ? fondoPorColor[c] : null;
        fondo.enabled = fondo.sprite != null;

        Color color = GameSettings.ToUnityColor(colorActual);
        Color oscuro = Color.Lerp(color, Color.black, 0.45f);

        textoPuntos.color = GameSettings.ColorTexto(colorActual);
        for (int i = 0; i < 3; i++)
        {
            if (huecoBorde[i] != null) huecoBorde[i].color = color;
            if (huecoAnillo[i] != null) huecoAnillo[i].color = oscuro;
        }
    }

    private static RectTransform Crear(string nombre, Transform padre, Vector2 pos, Vector2 tam)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    private static Image Imagen(string nombre, Transform padre, Vector2 pos, Vector2 tam, Sprite sprite)
    {
        Image img = Crear(nombre, padre, pos, tam).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }
}
