using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MenuInicio : MonoBehaviour
{
    [Header("Pantallas")]
    [SerializeField] private GameObject panelPrincipal;
    [SerializeField] private GameObject panelModo;
    [SerializeField] private GameObject panelJugadores;
    [SerializeField] private GameObject panelPersonaje;

    [Tooltip("Pantalla del tutorial (Cómo jugar). Se abre con la burbuja ?")]
    [SerializeField] private GameObject panelTutorial;

    [Tooltip("Pantalla \"Pulsa A para unirte\" (sale después de elegir el nº de jugadores)")]
    [SerializeField] private PanelMandos panelMandos;

    [Header("Textos de los botones de la pantalla principal")]
    [SerializeField] private TMP_Text textoModo;
    [SerializeField] private TMP_Text textoJugadores;
    [SerializeField] private TMP_Text textoPersonaje;

    [Header("Botones de la pantalla principal")]
    [SerializeField] private Button botonPersonaje;
    [SerializeField] private Button botonStart;

    [Header("Pantalla de color")]
    [SerializeField] private TMP_Text tituloColor;
    [SerializeField] private Button[] botonesColor;

    private bool modoElegido = false;
    private bool jugadoresElegidos = false;
    private bool personajeElegido = false;
    private bool mandosElegidos = false;
    private GameObject panelActual;

    // Aviso debajo de START ("Falta: ...") y bocadillo "¿Cómo jugar?" junto a la burbuja ?
    private TMP_Text avisoStart;
    private RectTransform bocadilloAyuda;
    private RectTransform botonAyuda;
    private RectTransform brilloAyuda;
    private Vector2 posBocadillo;

    // Carteles J1 / IA encima de los personajes al terminar de elegir
    private readonly List<GameObject> cartelesPersonaje = new List<GameObject>();
    private bool mostrandoIA = false;

    // Eleccion de personaje por turnos: cada jugador elige con SU mando / lado del teclado
    private int frameAbrirPersonaje = -1;
    private float ultimoX = 0f;

    private int jugadorEligiendo = 0;
    private bool[] colorUsado = new bool[GameSettings.MaxPlayers];
    private Image[] dibujosColor;

    private void Start()
    {
        // Moverse por los botones con flechas / WASD / mando y pulsar con Enter / Espacio / A
        NavegacionMenu nav = gameObject.AddComponent<NavegacionMenu>();
        nav.panelActual = () => panelActual;
        // Pantallas que usan las teclas a su manera: unirse con los mandos, el tutorial
        // (izquierda / derecha pasan de pagina) y elegir personaje por turnos
        nav.ignorar = () => IntroMenu.EnMarcha ||
                            (panelMandos != null && panelActual == panelMandos.gameObject) ||
                            (panelTutorial != null && panelActual == panelTutorial);
        nav.soloMarcar = EligiendoPorTurnos;
        // Al volver al menu principal sale marcado el siguiente paso que falta
        nav.botonAlAbrir = () =>
        {
            if (confirmacion != null && panelActual == confirmacion)
                return botonNoSalir != null ? botonNoSalir.gameObject : null;   // por defecto "No"
            Button b = panelActual == panelPrincipal ? BotonSiguientePaso() : null;
            return b != null ? b.gameObject : null;
        };

        PonerDibujosEnBotones();
        CrearAvisoStart();
        CrearBocadilloAyuda();
        CrearBotonSalir();
        CrearVolverEnModo();

        // Los 4 del fondo se mueven (antes estaban dibujados en el fondo)
        personajesMenu = gameObject.AddComponent<PersonajesMenu>();
        if (!personajesMenu.Montar(BuscarFondoMenu()))
        {
            Destroy(personajesMenu);
            personajesMenu = null;
        }
        MostrarPanel(panelPrincipal);
        ActualizarPrincipal();

        // Entrada animada (#063): solo la primera vez que se abre el juego.
        // Las demas veces todo sale ya en su sitio, pero flotando un poco igual.
        IntroMenu intro = gameObject.AddComponent<IntroMenu>();
        intro.personajes = personajesMenu;
        if (!intro.Preparar(panelPrincipal))
            Destroy(intro);
        else if (IntroMenu.YaVista)
            intro.Terminar();
    }

    public void AbrirModo()
    {
        MostrarPanel(panelModo);
    }

    public void AbrirJugadores()
    {
        MostrarPanel(panelJugadores);
    }

    public void AbrirPersonaje()
    {
        EmpezarEleccionColores();
        MostrarPanel(panelPersonaje);
        frameAbrirPersonaje = Time.frameCount;   // la pulsacion que abrio la pantalla no elige
    }

    // Burbuja "?" de la pantalla principal
    public void AbrirTutorial()
    {
        if (panelTutorial == null)
        {
            Debug.LogWarning("MenuInicio: falta asignar Panel Tutorial");
            return;
        }

        MostrarPanel(panelTutorial);

        // Ya sabe donde esta el tutorial: la burbuja deja de llamar tanto la atencion
        PlayerPrefs.SetInt("TutorialVisto", 1);
        PlayerPrefs.Save();
    }

    public void VolverAlPrincipal()
    {
        MostrarPanel(panelPrincipal);
        ActualizarPrincipal();
    }

    public void PulsarStart()
    {
        string colores = "";
        for (int i = 0; i < GameSettings.MaxPlayers; i++)
            colores += GameSettings.PlayerColors[i] + " ";

        Debug.Log("START: " + GameSettings.SelectedMode + ", " +
                  GameSettings.HumanPlayers + " jugadores + " +
                  GameSettings.AIPlayers + " IAs. Colores: " + colores);

        GameSettings.SettingsChosen = true;

        if (GameSettings.SelectedMode == GameSettings.GameMode.AsaltoDiamante)
            Transiciones.CargarTablero("TableroAD");
        else if (GameSettings.SelectedMode == GameSettings.GameMode.BossVolcan)
            Transiciones.CargarTablero("TableroBoss");
        else
            Transiciones.CargarTablero("Tablero");
    }

    public void ElegirClasico()
    {
        ElegirModo(GameSettings.GameMode.Clasico);
    }

    public void ElegirDiamante()
    {
        ElegirModo(GameSettings.GameMode.AsaltoDiamante);
    }

    public void ElegirBoss()
    {
        ElegirModo(GameSettings.GameMode.BossVolcan);
    }

    private void ElegirModo(GameSettings.GameMode modo)
    {
        GameSettings.SelectedMode = modo;
        modoElegido = true;
        VolverAlPrincipal();
    }

    public void ElegirJugadores(int numero)
    {
        if (numero != GameSettings.HumanPlayers)
            personajeElegido = false;

        GameSettings.HumanPlayers = numero;
        jugadoresElegidos = true;

        // Después de elegir cuántos sois: cada uno elige su mando o su lado del teclado
        ControlesJugador.Limpiar();
        mandosElegidos = false;

        if (panelMandos != null)
        {
            MostrarPanel(panelMandos.gameObject);
            panelMandos.Empezar(numero, MandosListos, AbrirJugadores);
            return;
        }

        VolverAlPrincipal();
    }

    private void MandosListos()
    {
        mandosElegidos = true;
        VolverAlPrincipal();
    }

    // Esc o B / ○ en los menús: volver a la pantalla principal
    private void Update()
    {
        AnimarAyuda();

        if (IntroMenu.EnMarcha)
            return;   // durante la entrada no se puede tocar el menu

        // Cuando eligen personaje por turnos, el EventSystem no mueve ni pulsa botones:
        // asi solo manda el jugador al que le toca
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = !EligiendoPorTurnos();

        // "¿Salir del juego?": Esc / B es "No"
        if (confirmacion != null && panelActual == confirmacion)
        {
            bool escSalir = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (escSalir || ControlesJugador.VolverPulsado())
                NoSalir();
            return;
        }

        if (panelActual == null || panelActual == panelPrincipal)
            return;

        if (panelMandos != null && panelActual == panelMandos.gameObject)
        {
            return; // esa pantalla usa B para quitar un mando (y vuelve sola al terminar)
        }

        if (EligiendoPorTurnos())
            ControlarTurno();

        bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (esc || ControlesJugador.VolverPulsado())
            VolverAlPrincipal();
    }

    // ---------- elegir personaje por turnos ----------

    private bool EligiendoPorTurnos()
    {
        return panelActual == panelPersonaje && ControlesJugador.Elegidos &&
               jugadorEligiendo < GameSettings.HumanPlayers && !mostrandoIA;
    }

    // Solo escucha al dispositivo del jugador al que le toca:
    // izquierda / derecha para cambiar de personaje y A / Espacio / Enter para elegir
    private void ControlarTurno()
    {
        if (Time.frameCount == frameAbrirPersonaje)
            return;

        ControlesJugador.Dispositivo d = ControlesJugador.AsignadoA(jugadorEligiendo);
        if (d.Vacio)
            return;

        // Si juega una sola persona con el teclado, sirven los dos lados (WASD y flechas)
        bool dosLados = GameSettings.HumanPlayers == 1 && d.tipo != ControlesJugador.Tipo.Mando;
        ControlesJugador.Dispositivo otroLado = ControlesJugador.Dispositivo.Teclado(
            d.tipo == ControlesJugador.Tipo.TecladoIzquierda
                ? ControlesJugador.Tipo.TecladoDerecha : ControlesJugador.Tipo.TecladoIzquierda);

        float x = ControlesJugador.Fuente.Movimiento(d).x;
        if (x == 0f && dosLados)
            x = ControlesJugador.Fuente.Movimiento(otroLado).x;
        if (x != 0f && ultimoX == 0f)
            MoverMarcado(x > 0f ? 1 : -1);
        ultimoX = x;

        if (ControlesJugador.Fuente.Pulsado(d, ControlesJugador.Accion.Unirse) ||
            (dosLados && ControlesJugador.Fuente.Pulsado(otroLado, ControlesJugador.Accion.Unirse)))
        {
            int c = ColorMarcado();
            if (c < 0)
                MoverMarcado(1);
            else
                ElegirColor(c);
        }
    }

    // ---------- siguiente paso del menu principal ----------

    private Button BotonSiguientePaso()
    {
        if (!modoElegido)
            return BotonQueLlama("AbrirModo");
        if (!jugadoresElegidos || (panelMandos != null && !mandosElegidos))
            return BotonQueLlama("AbrirJugadores");
        if (!personajeElegido)
            return botonPersonaje;
        return botonStart;
    }

    private Button BotonQueLlama(string metodo)
    {
        if (panelPrincipal == null)
            return null;
        foreach (Button b in panelPrincipal.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                if (b.onClick.GetPersistentMethodName(i) == metodo)
                    return b;
        return null;
    }

    private int ColorMarcado()
    {
        if (EventSystem.current == null)
            return -1;
        GameObject sel = EventSystem.current.currentSelectedGameObject;
        for (int c = 0; c < botonesColor.Length; c++)
            if (botonesColor[c] != null && botonesColor[c].gameObject == sel && botonesColor[c].interactable)
                return c;
        return -1;
    }

    // Marca el siguiente personaje libre hacia la izquierda o la derecha
    private void MoverMarcado(int paso)
    {
        if (EventSystem.current == null)
            return;
        int n = botonesColor.Length;
        int actual = ColorMarcado();
        int c = actual < 0 ? (paso > 0 ? -1 : n) : actual;
        for (int k = 0; k < n; k++)
        {
            c = (c + paso + n) % n;
            if (botonesColor[c] != null && botonesColor[c].interactable)
            {
                EventSystem.current.SetSelectedGameObject(botonesColor[c].gameObject);
                return;
            }
        }
    }

    private void EmpezarEleccionColores()
    {
        QuitarCarteles();
        mostrandoIA = false;
        personajeElegido = false;
        jugadorEligiendo = 0;

        for (int c = 0; c < colorUsado.Length; c++)
        {
            colorUsado[c] = false;
            botonesColor[c].interactable = true;
            AtenuarDibujo(c, false);
        }

        ActualizarTituloColor();
    }

    public void ElegirColor(int color)
    {
        if (colorUsado[color])
            return;

        GameSettings.PlayerColors[jugadorEligiendo] =
            (GameSettings.PlayerColor)color;
        colorUsado[color] = true;

        botonesColor[color].interactable = false;
        AtenuarDibujo(color, true);

        jugadorEligiendo++;

        if (jugadorEligiendo >= GameSettings.HumanPlayers)
        {
            AsignarColoresIA();
            personajeElegido = true;
            StartCoroutine(EnsenarIAyVolver());
        }
        else
        {
            ActualizarTituloColor();
            // El botón pulsado ya no se puede elegir: marca otro para el mando
            PartidaManager.SeleccionarPrimerBoton(panelPersonaje);
        }
    }

    // Pone "J1, J2..." encima de los elegidos y "IA" encima de los que llevara la IA,
    // lo deja un momento y vuelve a la pantalla principal
    private IEnumerator EnsenarIAyVolver()
    {
        mostrandoIA = true;
        foreach (Button b in botonesColor)
            if (b != null) b.interactable = false;

        string ias = "";
        for (int i = 0; i < GameSettings.MaxPlayers; i++)
        {
            int c = (int)GameSettings.PlayerColors[i];
            bool esIA = i >= GameSettings.HumanPlayers;
            if (c < botonesColor.Length && botonesColor[c] != null)
                CrearCartel(botonesColor[c].transform, esIA ? "IA" : "J" + (i + 1),
                            esIA ? new Color(0.45f, 0.35f, 0.8f) : new Color(1f, 0.55f, 0.15f));
            if (esIA)
                ias += (ias == "" ? "" : ", ") + GameSettings.NombrePersonaje(GameSettings.PlayerColors[i]);
        }

        if (ias != "")
        {
            TMP_Text t = CrearTexto(panelPersonaje.transform, "Las IA serán: " + ias, 34f,
                                    new Color(1f, 0.95f, 0.85f), new Color(0.2f, 0.12f, 0.1f));
            t.rectTransform.anchoredPosition = new Vector2(0f, -330f);
            cartelesPersonaje.Add(t.gameObject);
            yield return new WaitForSecondsRealtime(0.4f);
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.2f);
        }

        mostrandoIA = false;
        VolverAlPrincipal();
    }

    private void CrearCartel(Transform boton, string texto, Color color)
    {
        TMP_Text t = CrearTexto(boton, texto, 40f, Color.white, color * 0.7f);
        t.color = color;
        t.outlineColor = Color.white;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, 40f);
        cartelesPersonaje.Add(t.gameObject);
    }

    private void QuitarCarteles()
    {
        foreach (GameObject g in cartelesPersonaje)
            if (g != null) Destroy(g);
        cartelesPersonaje.Clear();
    }

    private TMP_Text CrearTexto(Transform padre, string texto, float tam, Color color, Color borde)
    {
        GameObject obj = new GameObject("Texto", typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(padre, false);
        rt.sizeDelta = new Vector2(900f, tam * 1.4f);
        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        if (textoModo != null)
            t.font = textoModo.font;
        t.text = texto;
        t.fontSize = tam;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.outlineColor = borde;
        t.outlineWidth = 0.25f;
        return t;
    }

    // ---------- aviso debajo de START ----------

    private void CrearAvisoStart()
    {
        if (botonStart == null)
            return;
        RectTransform rs = (RectTransform)botonStart.transform;

        // Barra oscura y redondeada debajo de START, con el texto dentro
        GameObject barra = new GameObject("AvisoStart", typeof(RectTransform));
        RectTransform rb = (RectTransform)barra.transform;
        rb.SetParent(rs.parent, false);
        rb.anchorMin = rs.anchorMin;
        rb.anchorMax = rs.anchorMax;
        rb.pivot = new Vector2(0.5f, 1f);
        rb.sizeDelta = new Vector2(880f, 48f);
        rb.anchoredPosition = rs.anchoredPosition + new Vector2(0f, -rs.rect.height * (1f - rs.pivot.y) - 8f);
        Image ib = barra.AddComponent<Image>();
        ib.sprite = DibujoPastillaLisa();
        ib.type = Image.Type.Sliced;
        ib.color = new Color(0.12f, 0.07f, 0.18f, 0.72f);
        ib.raycastTarget = false;

        avisoStart = CrearTexto(rb, "", 28f, new Color(1f, 0.93f, 0.75f), new Color(0.18f, 0.1f, 0.2f));
        avisoStart.outlineWidth = 0f;
        RectTransform rt = avisoStart.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void ActualizarAvisoStart()
    {
        if (avisoStart == null)
            return;

        List<string> falta = new List<string>();
        if (!modoElegido) falta.Add("modo");
        if (!jugadoresElegidos) falta.Add("jugadores");
        else if (panelMandos != null && !mandosElegidos) falta.Add("mandos");
        if (!personajeElegido) falta.Add("personaje");

        avisoStart.text = falta.Count == 0 ? "¡Todo listo!" : "Falta: " + string.Join(" · ", falta);
        avisoStart.color = falta.Count == 0 ? new Color(0.7f, 1f, 0.6f) : new Color(1f, 0.93f, 0.75f);
    }

    // ---------- bocadillo "¿Cómo jugar?" ----------

    private void CrearBocadilloAyuda()
    {
        if (panelPrincipal == null)
            return;
        Transform b = panelPrincipal.transform.Find("BotonAyuda");
        if (b == null)
            return;
        botonAyuda = (RectTransform)b;

        // Brillo detras de la burbuja ?
        GameObject g = new GameObject("BrilloAyuda", typeof(RectTransform));
        brilloAyuda = (RectTransform)g.transform;
        brilloAyuda.SetParent(botonAyuda.parent, false);
        brilloAyuda.SetSiblingIndex(botonAyuda.GetSiblingIndex());   // justo detras
        brilloAyuda.anchorMin = botonAyuda.anchorMin;
        brilloAyuda.anchorMax = botonAyuda.anchorMax;
        brilloAyuda.pivot = botonAyuda.pivot;
        brilloAyuda.anchoredPosition = botonAyuda.anchoredPosition;
        brilloAyuda.sizeDelta = botonAyuda.rect.size * 1.9f;
        Image ib = g.AddComponent<Image>();
        ib.sprite = DibujoBrillo();
        ib.color = new Color(1f, 0.93f, 0.6f, 0.7f);
        ib.raycastTarget = false;

        // Bocadillo blanco con borde lila y piquito hacia la burbuja
        GameObject o = new GameObject("BocadilloAyuda", typeof(RectTransform));
        bocadilloAyuda = (RectTransform)o.transform;
        bocadilloAyuda.SetParent(botonAyuda.parent, false);
        bocadilloAyuda.anchorMin = botonAyuda.anchorMin;
        bocadilloAyuda.anchorMax = botonAyuda.anchorMax;
        bocadilloAyuda.pivot = new Vector2(1f, 0.5f);
        bocadilloAyuda.sizeDelta = new Vector2(290f, 64f);
        // El piquito va primero (detras) para que su base quede tapada por el bocadillo
        GameObject p = new GameObject("Piquito", typeof(RectTransform));
        RectTransform rp = (RectTransform)p.transform;
        rp.SetParent(bocadilloAyuda, false);
        // sale de abajo a la derecha y se alarga en diagonal hacia la burbuja ?
        rp.anchorMin = rp.anchorMax = new Vector2(0.8f, 0.3f);
        rp.pivot = new Vector2(0f, 0.5f);       // gira desde la base, pegada al bocadillo
        rp.sizeDelta = new Vector2(80f, 34f);   // largo, ancho
        rp.anchoredPosition = Vector2.zero;
        rp.localRotation = Quaternion.Euler(0f, 0f, -50f);
        Image ip = p.AddComponent<Image>();
        ip.sprite = DibujoPiquito();
        ip.raycastTarget = false;

        GameObject f = new GameObject("Fondo", typeof(RectTransform));
        RectTransform rf = (RectTransform)f.transform;
        rf.SetParent(bocadilloAyuda, false);
        rf.anchorMin = Vector2.zero;
        rf.anchorMax = Vector2.one;
        rf.offsetMin = rf.offsetMax = Vector2.zero;
        Image fondoB = f.AddComponent<Image>();
        fondoB.sprite = DibujoPastilla();
        fondoB.type = Image.Type.Sliced;
        fondoB.raycastTarget = false;

        TMP_Text t = CrearTexto(bocadilloAyuda, "¿Cómo jugar?", 34f, new Color(0.45f, 0.3f, 0.7f), Color.white);
        t.outlineWidth = 0f;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        posBocadillo = botonAyuda.anchoredPosition +
                       new Vector2(-botonAyuda.rect.width * botonAyuda.pivot.x + 30f, botonAyuda.rect.height * 1.05f);   // arriba a la izquierda
        bocadilloAyuda.anchoredPosition = posBocadillo;
    }

    // La burbuja ? se mueve un poco y brilla; hasta que se abre el tutorial por primera vez,
    // el bocadillo late para que se vea
    private void AnimarAyuda()
    {
        if (botonAyuda == null || bocadilloAyuda == null)
            return;

        float t = Time.unscaledTime;
        botonAyuda.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2f) * 6f);

        bool primeraVez = PlayerPrefs.GetInt("TutorialVisto", 0) == 0;
        float latido = primeraVez ? 1f + Mathf.Abs(Mathf.Sin(t * 3f)) * 0.1f : 1f;
        bocadilloAyuda.localScale = new Vector3(latido, latido, 1f);
        bocadilloAyuda.anchoredPosition = posBocadillo + new Vector2(0f, Mathf.Sin(t * 2f) * 4f);

        if (botonSalir != null)
            botonSalir.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Sin(t * 2f) * 6f);
        if (bocadilloSalir != null)
        {
            bocadilloSalir.anchoredPosition = posBocadilloSalir + new Vector2(0f, Mathf.Sin(t * 2f + 1f) * 4f);
            bocadilloSalir.gameObject.SetActive(panelActual == panelPrincipal);
        }

        bool visible = panelActual == panelPrincipal;
        bocadilloAyuda.gameObject.SetActive(visible);
        if (brilloAyuda != null)
        {
            brilloAyuda.gameObject.SetActive(visible);
            float b = 0.95f + Mathf.Sin(t * 2.5f) * 0.08f;
            brilloAyuda.localScale = new Vector3(b, b, 1f);
        }
    }

    // ---------- #076 Boton "Salir del juego" ----------

    private RectTransform botonSalir;
    private PersonajesMenu personajesMenu;

    // La imagen de fondo del menu (la de los 4 personajes)
    private Image BuscarFondoMenu()
    {
        if (panelPrincipal == null || panelPrincipal.transform.parent == null)
            return null;
        foreach (Image img in panelPrincipal.transform.parent.GetComponentsInChildren<Image>(true))
            if (img.sprite != null && img.sprite.name.StartsWith("MenuFondo"))
                return img;
        return null;
    }
    private RectTransform bocadilloSalir;
    private Vector2 posBocadilloSalir;
    private GameObject confirmacion;
    private Button botonNoSalir;

    public RectTransform BotonSalir => botonSalir;
    public bool PreguntandoSalir => confirmacion != null && confirmacion.activeSelf;

    // "Elige el modo de juego" no tenia boton Volver (solo Esc): se copia el de "¿Cuántos jugadores?",
    // en el mismo sitio (abajo en el centro), para que todas las pantallas sean iguales
    private void CrearVolverEnModo()
    {
        if (panelModo == null || panelJugadores == null || panelModo.transform.Find("BotonVolver") != null)
            return;
        Transform original = panelJugadores.transform.Find("BotonVolver");
        if (original == null)
            return;

        GameObject copia = Instantiate(original.gameObject, panelModo.transform);
        copia.name = "BotonVolver";
        copia.transform.SetAsLastSibling();   // encima de la consola
        copia.SetActive(true);

        Button b = copia.GetComponent<Button>();
        if (b != null)
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                b.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            b.onClick.AddListener(VolverAlPrincipal);
        }
    }

    // Igual que la burbuja ? pero en la esquina de abajo a la izquierda y con una puerta.
    // En la version web no sale (desde el navegador no se puede cerrar el juego).
    private void CrearBotonSalir()
    {
        if (botonAyuda == null || Application.platform == RuntimePlatform.WebGLPlayer)
            return;

        GameObject copia = Instantiate(botonAyuda.gameObject, botonAyuda.parent);
        copia.name = "BotonSalir";
        botonSalir = (RectTransform)copia.transform;
        botonSalir.SetSiblingIndex(botonAyuda.GetSiblingIndex() + 1);
        // Como en un espejo de la ?
        botonSalir.anchorMin = new Vector2(1f - botonAyuda.anchorMax.x, botonAyuda.anchorMin.y);
        botonSalir.anchorMax = new Vector2(1f - botonAyuda.anchorMin.x, botonAyuda.anchorMax.y);
        botonSalir.pivot = new Vector2(1f - botonAyuda.pivot.x, botonAyuda.pivot.y);
        botonSalir.anchoredPosition = new Vector2(-botonAyuda.anchoredPosition.x, botonAyuda.anchoredPosition.y);
        botonSalir.localRotation = Quaternion.identity;

        ConfigTransiciones config = Resources.Load<ConfigTransiciones>("ConfigTransiciones");
        Image img = copia.GetComponent<Image>();
        if (img != null && config != null && config.botonSalir != null)
            img.sprite = config.botonSalir;
        foreach (TMP_Text texto in copia.GetComponentsInChildren<TMP_Text>(true))
            texto.text = "";   // por si el "?" era un texto

        // La copia traia "AbrirTutorial": se apaga y se pone "¿Salir?"
        Button b = copia.GetComponent<Button>();
        if (b != null)
        {
            for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
                b.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            b.onClick.AddListener(PedirSalir);
        }

        CrearBocadilloSalir();
    }

    // Bocadillo "Salir del juego" como el de "¿Cómo jugar?", pero al otro lado: el piquito baja hacia la puerta
    private void CrearBocadilloSalir()
    {
        GameObject o = new GameObject("BocadilloSalir", typeof(RectTransform));
        bocadilloSalir = (RectTransform)o.transform;
        bocadilloSalir.SetParent(botonSalir.parent, false);
        bocadilloSalir.anchorMin = botonSalir.anchorMin;
        bocadilloSalir.anchorMax = botonSalir.anchorMax;
        bocadilloSalir.pivot = new Vector2(0f, 0.5f);
        bocadilloSalir.sizeDelta = new Vector2(330f, 64f);   // "Salir del juego": distinto de "Menú principal" del juego
        LayoutElement le = o.AddComponent<LayoutElement>();
        le.ignoreLayout = true;

        GameObject p = new GameObject("Piquito", typeof(RectTransform));
        RectTransform rp = (RectTransform)p.transform;
        rp.SetParent(bocadilloSalir, false);
        rp.anchorMin = rp.anchorMax = new Vector2(0.12f, 0.3f);   // cerca del borde izquierdo, encima de la puerta
        rp.pivot = new Vector2(0f, 0.5f);
        rp.sizeDelta = new Vector2(80f, 34f);
        rp.anchoredPosition = Vector2.zero;
        rp.localScale = new Vector3(-1f, 1f, 1f);                // espejo del de la ?
        rp.localRotation = Quaternion.Euler(0f, 0f, 50f);         // hacia abajo a la izquierda
        Image ip = p.AddComponent<Image>();
        ip.sprite = DibujoPiquito();
        ip.raycastTarget = false;

        GameObject f = new GameObject("Fondo", typeof(RectTransform));
        RectTransform rf = (RectTransform)f.transform;
        rf.SetParent(bocadilloSalir, false);
        rf.anchorMin = Vector2.zero;
        rf.anchorMax = Vector2.one;
        rf.offsetMin = rf.offsetMax = Vector2.zero;
        Image fondoB = f.AddComponent<Image>();
        fondoB.sprite = DibujoPastilla();
        fondoB.type = Image.Type.Sliced;
        fondoB.raycastTarget = false;

        TMP_Text t = CrearTexto(bocadilloSalir, "Salir del juego", 34f, new Color(0.45f, 0.3f, 0.7f), Color.white);
        t.outlineWidth = 0f;
        RectTransform rt = t.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        posBocadilloSalir = botonSalir.anchoredPosition +
                            new Vector2(botonSalir.rect.width * (1f - botonSalir.pivot.x) - 30f, botonSalir.rect.height * 1.05f);
        bocadilloSalir.anchoredPosition = posBocadilloSalir;
    }

    // "¿Salir del juego?" Sí / No (para no salir sin querer)
    public void PedirSalir()
    {
        if (confirmacion == null)
            CrearConfirmacion();
        confirmacion.SetActive(true);
        confirmacion.transform.SetAsLastSibling();
        panelActual = confirmacion;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void NoSalir()
    {
        if (confirmacion != null)
            confirmacion.SetActive(false);
        panelActual = panelPrincipal;
        // Se vuelve marcado el boton Salir (donde estaba), no el primero del menu
        if (EventSystem.current != null && botonSalir != null && botonSalir.gameObject.activeInHierarchy)
            EventSystem.current.SetSelectedGameObject(botonSalir.gameObject);
    }

    private void SiSalir()
    {
        if (confirmacion != null)
            confirmacion.SetActive(false);
        Transiciones.SalirDelJuego(personajesMenu);   // los 4 del menu se van andando y se cierra el juego
    }

    private void CrearConfirmacion()
    {
        Transform lienzo = panelPrincipal.transform.parent;

        confirmacion = new GameObject("ConfirmarSalir", typeof(RectTransform));
        RectTransform rc = (RectTransform)confirmacion.transform;
        rc.SetParent(lienzo, false);
        rc.anchorMin = Vector2.zero;
        rc.anchorMax = Vector2.one;
        rc.offsetMin = rc.offsetMax = Vector2.zero;
        Image velo = confirmacion.AddComponent<Image>();
        velo.color = new Color(0.05f, 0.03f, 0.1f, 0.55f);   // oscurece el menu y no deja pulsar detras

        RectTransform caja = CrearRect("Caja", rc, Vector2.zero, new Vector2(920f, 380f));   // ancha: el borde y la flechita del marcado no tocan el otro boton
        Image fondo = caja.gameObject.AddComponent<Image>();
        fondo.sprite = DibujoPastilla();
        fondo.type = Image.Type.Sliced;
        fondo.raycastTarget = false;

        TMP_Text titulo = CrearTexto(caja, "¿Salir del juego?", 60f, new Color(0.38f, 0.24f, 0.62f), Color.white);
        titulo.outlineWidth = 0f;
        titulo.rectTransform.anchoredPosition = new Vector2(0f, 80f);

        // Con el mismo estilo que los demas botones (brillo, burbujas e icono); si faltan los dibujos, los de antes
        ConfigTransiciones config = Resources.Load<ConfigTransiciones>("ConfigTransiciones");
        CrearBotonConfirmar(caja, "Sí", new Vector2(-215f, -80f), new Color(1f, 0.55f, 0.65f), SiSalir,
                            config != null ? config.botonSi : null, new Color(0.47f, 0.16f, 0.31f));
        botonNoSalir = CrearBotonConfirmar(caja, "No", new Vector2(215f, -80f), new Color(0.5f, 0.82f, 0.5f), NoSalir,
                                           config != null ? config.botonNo : null, new Color(0.16f, 0.35f, 0.16f));
        confirmacion.SetActive(false);
    }

    private Button CrearBotonConfirmar(RectTransform padre, string texto, Vector2 pos, Color color,
                                       UnityEngine.Events.UnityAction alPulsar, Sprite dibujo, Color colorTexto)
    {
        // Los dibujos son 760 x 288: el boton tiene esa misma forma
        Vector2 tam = dibujo != null ? new Vector2(330f, 330f * 288f / 760f) : new Vector2(260f, 110f);
        RectTransform rb = CrearRect("Boton" + texto, padre, pos, tam);
        Image img = rb.gameObject.AddComponent<Image>();
        if (dibujo != null)
        {
            img.sprite = dibujo;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        else
        {
            img.sprite = DibujoPastilla();
            img.type = Image.Type.Sliced;
            img.color = color;
        }
        Button b = rb.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(alPulsar);

        TMP_Text t = dibujo != null
            ? CrearTexto(rb, texto, 60f, colorTexto, colorTexto)
            : CrearTexto(rb, texto, 56f, Color.white, new Color(0.3f, 0.2f, 0.45f));
        if (dibujo != null)
            t.outlineWidth = 0f;   // como el texto de los otros botones, sin borde
        t.rectTransform.anchoredPosition = new Vector2(0f, 3f);   // en el centro del boton
        return b;
    }

    private static RectTransform CrearRect(string nombre, Transform padre, Vector2 pos, Vector2 tam)
    {
        GameObject o = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)o.transform;
        rt.SetParent(padre, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    // ---------- dibujos hechos por codigo (no hace falta ningun png) ----------

    private static Sprite pastilla, piquito, brillo;
    private static readonly Color Lila = new Color(0.59f, 0.43f, 0.82f);

    // Rectangulo redondeado blanco con borde lila (se estira con 9-slice)
    private static Sprite DibujoPastilla()
    {
        if (pastilla != null) return pastilla;
        const int w = 96, h = 64, r = 30, borde = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, w - r), cy = Mathf.Clamp(y + 0.5f, r + 1, h - r - 1);
                float d = r + 1 - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)); // dentro > 0
                float a = Mathf.Clamp01(d);
                Color c = d > borde + 0.5f ? Color.white : Color.Lerp(Lila, Color.white, Mathf.Clamp01(d - borde));
                c.a = a;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        pastilla = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                                 SpriteMeshType.FullRect, new Vector4(r + 2, r + 2, r + 2, r + 2));
        return pastilla;
    }

    // Rectangulo redondeado blanco sin borde (se tiñe con el color de la Image)
    private static Sprite pastillaLisa;
    private static Sprite DibujoPastillaLisa()
    {
        if (pastillaLisa != null) return pastillaLisa;
        const int w = 64, h = 48, r = 23;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, w - r), cy = Mathf.Clamp(y + 0.5f, r + 1, h - r - 1);
                float d = r + 1 - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(d)));
            }
        tex.Apply();
        pastillaLisa = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                                     SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
        return pastillaLisa;
    }

    // Triangulo que apunta a la derecha (blanco con borde lila)
    private static Sprite DibujoPiquito()
    {
        if (piquito != null) return piquito;
        const int w = 32, h = 36;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dy = Mathf.Abs(y + 0.5f - h / 2f) / (h / 2f);   // 0 en el centro, 1 arriba/abajo
                float lim = w * (1f - dy);                            // hasta donde llega el triangulo
                float d = lim - (x + 0.5f);
                Color c = d > 5f ? Color.white : Lila;
                if (x < 3) c = Color.white;                           // el lado pegado al bocadillo sin borde
                c.a = Mathf.Clamp01(d);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        piquito = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0f, 0.5f), 100f);
        return piquito;
    }

    // Circulo de luz suave
    private static Sprite DibujoBrillo()
    {
        if (brillo != null) return brillo;
        const int n = 128;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        tex.Apply();
        brillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return brillo;
    }

    private void AsignarColoresIA()
    {
        for (int i = GameSettings.HumanPlayers; i < GameSettings.MaxPlayers; i++)
        {
            for (int c = 0; c < colorUsado.Length; c++)
            {
                if (!colorUsado[c])
                {
                    GameSettings.PlayerColors[i] = (GameSettings.PlayerColor)c;
                    colorUsado[c] = true;
                    break;
                }
            }
        }
    }

    private void ActualizarTituloColor()
    {
        tituloColor.text = "Jugador " + (jugadorEligiendo + 1) +
                           ": elige tu personaje";
    }

    private void ActualizarPrincipal()
    {
        if (modoElegido)
            textoModo.text = "Modo de juego: " +
                             NombreModo(GameSettings.SelectedMode);
        else
            textoModo.text = "Modo de juego: —";

        if (jugadoresElegidos)
        {
            textoJugadores.text = "Nº de jugadores: " +
                                  GameSettings.HumanPlayers;

            if (GameSettings.AIPlayers > 0)
                textoJugadores.text += " (+" + GameSettings.AIPlayers + " IA)";
        }
        else
        {
            textoJugadores.text = "Nº de jugadores: —";
        }

        if (personajeElegido)
        {
            string texto = GameSettings.HumanPlayers > 1 ? "Personajes:" : "Personaje:";
            for (int i = 0; i < GameSettings.HumanPlayers; i++)
            {
                if (i > 0)
                    texto += " ·";
                texto += " " + GameSettings.NombrePersonaje(GameSettings.PlayerColors[i]);
            }
            textoPersonaje.text = texto;
        }
        else
        {
            textoPersonaje.text = jugadoresElegidos ? "Personaje: —" : "Personaje: primero elige jugadores";
        }

        botonPersonaje.interactable = jugadoresElegidos;

        botonStart.interactable =
            modoElegido && jugadoresElegidos && personajeElegido &&
            (mandosElegidos || panelMandos == null);

        ActualizarAvisoStart();
    }

    private string NombreModo(GameSettings.GameMode modo)
    {
        switch (modo)
        {
            case GameSettings.GameMode.AsaltoDiamante:
                return "Asalto al Diamante";
            case GameSettings.GameMode.BossVolcan:
                return "Boss Volcán";
            default:
                return "Clásico";
        }
    }

    private void PonerDibujosEnBotones()
    {
        dibujosColor = new Image[botonesColor.Length];

        for (int c = 0; c < botonesColor.Length; c++)
        {
            Sprite dibujo = AspectoPersonaje.Cargar((GameSettings.PlayerColor)c, "frente", 1);

            if (dibujo == null)
                continue;

            TMP_Text etiqueta = botonesColor[c].GetComponentInChildren<TMP_Text>();

            if (etiqueta != null)
            {
                // En el cartel sale el nombre del personaje, no el color
                etiqueta.text = GameSettings.NombrePersonaje((GameSettings.PlayerColor)c);
                etiqueta.color = GameSettings.ColorTexto((GameSettings.PlayerColor)c);
                // Letras mas gordas y con borde negro grueso para que se lea
                etiqueta.fontSize *= 1.25f;
                etiqueta.outlineColor = new Color(0.05f, 0.05f, 0.08f, 1f);
                etiqueta.outlineWidth = 0.28f;
                etiqueta.fontMaterial.SetFloat("_FaceDilate", 0.1f);

                RectTransform rtTexto = etiqueta.rectTransform;
                rtTexto.anchorMin = new Vector2(0f, 0f);
                rtTexto.anchorMax = new Vector2(1f, 0.25f);
                rtTexto.offsetMin = Vector2.zero;
                rtTexto.offsetMax = Vector2.zero;
                etiqueta.fontSizeMax = etiqueta.fontSize;
                etiqueta.enableAutoSizing = true;
            }

            GameObject obj = new GameObject("Personaje", typeof(RectTransform), typeof(Image));
            RectTransform rt = obj.GetComponent<RectTransform>();
            rt.SetParent(botonesColor[c].transform, false);
            rt.SetAsFirstSibling();
            rt.anchorMin = new Vector2(0.1f, 0.22f);
            rt.anchorMax = new Vector2(0.9f, 0.98f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image imagen = obj.GetComponent<Image>();
            imagen.sprite = dibujo;
            imagen.preserveAspect = true;
            imagen.raycastTarget = false;

            dibujosColor[c] = imagen;
        }
    }

    private void AtenuarDibujo(int c, bool atenuar)
    {
        if (dibujosColor == null || c >= dibujosColor.Length || dibujosColor[c] == null)
            return;

        dibujosColor[c].color = atenuar ? new Color(1f, 1f, 1f, 0.3f) : Color.white;
    }

    private void MostrarPanel(GameObject panel)
    {
        panelPrincipal.SetActive(panel == panelPrincipal);
        panelModo.SetActive(panel == panelModo);
        panelJugadores.SetActive(panel == panelJugadores);
        panelPersonaje.SetActive(panel == panelPersonaje);

        if (panelTutorial != null)
            panelTutorial.SetActive(panel == panelTutorial);

        if (panelMandos != null)
            panelMandos.gameObject.SetActive(panel == panelMandos.gameObject);

        panelActual = panel;

        // Elegir personaje por turnos: deja marcado el primero para el mando / teclado.
        // En las demas pantallas lo hace NavegacionMenu (y solo si no se esta usando el raton,
        // para que al volver al menu no se marque Modo de juego sin haberlo elegido)
        if (panel == panelPersonaje)
            PartidaManager.SeleccionarPrimerBoton(panel);
    }
}