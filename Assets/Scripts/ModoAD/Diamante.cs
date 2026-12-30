using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

public class Diamante : MonoBehaviour
{
    [Header("Tilemap del suelo (para calcular el centro)")]
    [SerializeField] private Tilemap suelo;

    [Header("Jugadores (en orden: J1, J2, J3, J4)")]
    [SerializeField] private GameObject[] jugadores = new GameObject[4];

    [Header("Posicion del diamante encima del portador")]
    [SerializeField] private Vector3 desplazamiento = new Vector3(0f, 0.5f, 0f);

    [Header("Reaparicion tras entregarlo en la base")]
    [Tooltip("Segundos que tarda en volver al centro (0 = al instante)")]
    [SerializeField, Min(0f)] private float tiempoReaparicion = 10f;

    [Header("Efecto sobre el portador")]
    [Tooltip("Multiplica la velocidad del portador (0.5 = va a la mitad)")]
    [SerializeField, Range(0.1f, 1f)] private float factorVelocidad = 0.5f;

    [Header("Soltar el diamante (en orden: J1, J2, J3, J4)")]
    [Tooltip("Tecla para soltar. En un teclado caben 2 jugadores: " +
             "J1 (WASD + Espacio) usa Q y J2 (flechas + Enter) usa Ctrl derecho")]
    [SerializeField] private Key[] teclaSoltar =
        { Key.Q, Key.RightCtrl, Key.None, Key.None };

    [Tooltip("Numero de mando de cada jugador (0 = primer mando " +
             "conectado). -1 = ese jugador no usa mando")]
    [SerializeField] private int[] mandoDeJugador = { 0, 1, 2, 3 };

    // ---------- Arte (tarjeta: arte del diamante y los cristales) ----------
    public enum Aspecto { Centro, Llevado, Suelo }

    [Header("Arte del diamante")]
    [Tooltip("Hijo con el dibujo del diamante. Dentro lleva el Halo")]
    [SerializeField] private SpriteRenderer dibujo;

    [Tooltip("Pedestal de hielo. Se queda siempre en la casilla central")]
    [SerializeField] private SpriteRenderer pedestal;

    [Tooltip("Ancho del dibujo, en casillas, según dónde esté el diamante")]
    [SerializeField, Range(0.1f, 2f)] private float anchoCentro = 0.95f;
    [SerializeField, Range(0.1f, 2f)] private float anchoLlevado = 0.6f;
    [SerializeField, Range(0.1f, 2f)] private float anchoSuelo = 0.75f;
    [SerializeField, Range(0.1f, 2f)] private float anchoPedestal = 0.8f;

    [Tooltip("Altura (en casillas) del diamante sobre el centro de la casilla cuando está en el pedestal")]
    [SerializeField] private float alturaEnPedestal = 0.28f;

    [Tooltip("Altura (en casillas) del centro del pedestal respecto al centro de la casilla")]
    [SerializeField] private float alturaPedestal = -0.2f;

    [Header("Pedestal sólido")]
    [Tooltip("El pedestal no se puede atravesar (lleva un muro del tamaño de la casilla)")]
    [SerializeField] private bool bloquearPedestal = true;

    [Tooltip("Tamaño (en casillas) de la zona para coger el diamante del pedestal. " +
             "Más de 1 = se coge desde la casilla de al lado")]
    [SerializeField, Range(1f, 3f)] private float zonaCogerEnCentro = 1.6f;

    [Header("Orden de dibujo (los jugadores usan 3)")]
    [SerializeField] private int ordenPedestal = 2;
    [SerializeField] private int ordenEnSuelo = 6;
    [SerializeField] private int ordenLlevado = 10;

    private SpriteRenderer cuadradoViejo;
    private Aspecto aspectoActual = Aspecto.Centro;
    private BoxCollider2D zonaCoger;
    private Vector2 tamanoZonaOriginal = Vector2.one;
    private Vector3Int celdaCentro;
    private bool centroColocado = false;

    public Vector3Int CeldaCentro
    {
        get { return celdaCentro; }
    }

    // La casilla del pedestal (solo si hay pedestal y ya está colocado)
    public bool EsCasillaDelPedestal(Vector3Int celda)
    {
        return pedestal != null && centroColocado && celda == celdaCentro;
    }

    // Casilla que no se puede pisar (para la IA)
    public bool BloqueaCasilla(Vector3Int celda)
    {
        return bloquearPedestal && EsCasillaDelPedestal(celda);
    }

    public Aspecto AspectoActual
    {
        get { return aspectoActual; }
    }

    private Vector3 posicionCentro;
    private GameObject portador;
    private int indicePortador = -1;
    private Base[] bases;
    private PuntosAD puntos;

    private PlayerMovement movimientoPortador;
    private BombPlacer bombasPortador;
    private PlayerDamage vidaPortador;
    private float velocidadOriginal;
    private int vidasAlCoger;

    private GameObject ignorarHastaQueSalga;

    public Vector3 PosicionCentro
    {
        get { return posicionCentro; }
    }

    public GameObject Portador
    {
        get { return portador; }
    }

    public int IndicePortador
    {
        get { return indicePortador; }
    }

    private void Start()
    {
        bases = FindObjectsByType<Base>();
        puntos = FindAnyObjectByType<PuntosAD>();

        // El cuadrado azul de antes deja de verse si ya hay dibujo nuevo
        cuadradoViejo = GetComponent<SpriteRenderer>();
        if (cuadradoViejo == dibujo)
            cuadradoViejo = null;
        if (dibujo != null && cuadradoViejo != null)
            cuadradoViejo.enabled = false;

        // El objeto estaba girado 45° (cuando era un cuadrado puesto de rombo):
        // con el dibujo nuevo tiene que ir derecho
        if (dibujo != null)
            transform.rotation = Quaternion.identity;

        zonaCoger = GetComponent<BoxCollider2D>();
        if (zonaCoger != null)
            tamanoZonaOriginal = zonaCoger.size;

        ColocarEnCentro();
    }

    private void LateUpdate()
    {
        ActualizarAspecto();
    }

    private float TamanoCasilla()
    {
        if (suelo != null && suelo.layoutGrid != null)
            return suelo.layoutGrid.cellSize.x;

        return 1f;
    }

    // Cambia el tamaño, la altura y el orden del dibujo según dónde esté
    public void ActualizarAspecto()
    {
        if (dibujo == null)
            return;

        float casilla = TamanoCasilla();
        float ancho;
        float altura = 0f;
        int orden;

        if (portador != null)
        {
            aspectoActual = Aspecto.Llevado;
            ancho = anchoLlevado;
            orden = ordenLlevado;
        }
        else if ((transform.position - posicionCentro).sqrMagnitude < 0.0001f)
        {
            aspectoActual = Aspecto.Centro;
            ancho = anchoCentro;
            altura = alturaEnPedestal;
            orden = ordenEnSuelo;
        }
        else
        {
            aspectoActual = Aspecto.Suelo;
            ancho = anchoSuelo;
            orden = ordenEnSuelo;
        }

        Escalar(dibujo.transform, dibujo.sprite, ancho * casilla);
        dibujo.transform.rotation = Quaternion.identity; // siempre derecho

        // En el pedestal se coge desde la casilla de al lado
        if (zonaCoger != null)
        {
            bool enPedestal = aspectoActual == Aspecto.Centro && pedestal != null && bloquearPedestal;
            zonaCoger.size = enPedestal
                ? EnLocal(Vector2.one * zonaCogerEnCentro * casilla, transform)
                : tamanoZonaOriginal;
        }

        float escalaY = Mathf.Approximately(transform.lossyScale.y, 0f) ? 1f : transform.lossyScale.y;
        dibujo.transform.localPosition = new Vector3(0f, altura * casilla / escalaY, 0f);

        dibujo.sortingOrder = orden;
        foreach (SpriteRenderer hijo in dibujo.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (hijo != dibujo)
                hijo.sortingOrder = orden - 1; // el halo, detrás del diamante
        }
    }

    private void ColocarPedestal()
    {
        if (pedestal == null)
            return;

        float casilla = TamanoCasilla();
        pedestal.transform.position = posicionCentro + new Vector3(0f, alturaPedestal * casilla, 0f);
        Escalar(pedestal.transform, pedestal.sprite, anchoPedestal * casilla);
        pedestal.transform.rotation = Quaternion.identity;
        pedestal.sortingOrder = ordenPedestal;

        // Muro: ocupa justo la casilla central
        BoxCollider2D muro = pedestal.GetComponent<BoxCollider2D>();
        if (!bloquearPedestal)
        {
            if (muro != null)
                muro.enabled = false;
            return;
        }

        if (muro == null)
            muro = pedestal.gameObject.AddComponent<BoxCollider2D>();

        muro.enabled = true;
        muro.isTrigger = false;
        muro.size = EnLocal(new Vector2(casilla * 0.98f, casilla * 0.98f), pedestal.transform);
        muro.offset = EnLocal(new Vector2(0f, -alturaPedestal * casilla), pedestal.transform);
    }

    // Pasa un tamaño en unidades del mundo a unidades locales del objeto
    private static Vector2 EnLocal(Vector2 mundo, Transform t)
    {
        Vector3 e = t.lossyScale;
        float x = Mathf.Approximately(e.x, 0f) ? 1f : Mathf.Abs(e.x);
        float y = Mathf.Approximately(e.y, 0f) ? 1f : Mathf.Abs(e.y);
        return new Vector2(mundo.x / x, mundo.y / y);
    }

    // Escala el objeto para que su dibujo mida 'ancho' unidades de ancho
    private static void Escalar(Transform t, Sprite sprite, float ancho)
    {
        if (sprite == null || sprite.bounds.size.x <= 0f)
            return;

        float k = ancho / sprite.bounds.size.x;
        Vector3 padre = t.parent != null ? t.parent.lossyScale : Vector3.one;
        float px = Mathf.Approximately(padre.x, 0f) ? 1f : padre.x;
        float py = Mathf.Approximately(padre.y, 0f) ? 1f : padre.y;
        t.localScale = new Vector3(k / px, k / py, 1f);
    }

    public void ColocarEnCentro()
    {
        BoundsInt limites = suelo.cellBounds;

        Vector3Int centro = new Vector3Int(
            limites.xMin + limites.size.x / 2,
            limites.yMin + limites.size.y / 2,
            0);

        posicionCentro = suelo.GetCellCenterWorld(centro);
        celdaCentro = centro;
        centroColocado = true;
        transform.position = posicionCentro;
        ColocarPedestal();
        ActualizarAspecto();

        Debug.Log("Diamante colocado en la casilla central " + centro);
    }

    private void OnTriggerStay2D(Collider2D otro)
    {
        if (portador != null)
            return;

        PlayerMovement jugador = otro.GetComponentInParent<PlayerMovement>();
        if (jugador == null)
            return;

        if (jugador.gameObject == ignorarHastaQueSalga)
            return;

        Coger(jugador);
    }

    private void OnTriggerExit2D(Collider2D otro)
    {
        PlayerMovement jugador = otro.GetComponentInParent<PlayerMovement>();
        if (jugador != null && jugador.gameObject == ignorarHastaQueSalga)
            ignorarHastaQueSalga = null;
    }

    private void Coger(PlayerMovement jugador)
    {
        ignorarHastaQueSalga = null;
        portador = jugador.gameObject;
        indicePortador = System.Array.IndexOf(jugadores, portador);

        movimientoPortador = jugador;
        velocidadOriginal = jugador.speed;
        jugador.speed = velocidadOriginal * factorVelocidad;

        bombasPortador = portador.GetComponentInChildren<BombPlacer>();
        if (bombasPortador != null)
            bombasPortador.enabled = false;

        vidaPortador = portador.GetComponentInChildren<PlayerDamage>();
        if (vidaPortador != null)
            vidasAlCoger = vidaPortador.GetCurrentLives();

        Debug.Log("Jugador " + (indicePortador + 1) + " ha cogido el diamante");
    }

    private void Update()
    {
        if (portador == null)
            return;

        if (PortadorHaSidoAlcanzado())
        {
            Debug.Log("Jugador " + (indicePortador + 1) +
                      " ha sido alcanzado y suelta el diamante");
            SoltarEnSuelo();
            return;
        }

        if (SoltarPulsado())
        {
            Debug.Log("Jugador " + (indicePortador + 1) + " suelta el diamante");
            ignorarHastaQueSalga = portador;
            transform.position = portador.transform.position + desplazamiento;
            SoltarEnSuelo();
            return;
        }

        transform.position = portador.transform.position + desplazamiento;

        foreach (Base b in bases)
        {
            if (b.Jugador != indicePortador)
                continue;

            Collider2D zona = b.GetComponent<Collider2D>();
            if (zona != null && zona.OverlapPoint(portador.transform.position))
            {
                Debug.Log("¡Jugador " + (indicePortador + 1) +
                          " ha llevado el diamante a su base!");

                if (puntos != null)
                    puntos.SumarPunto(indicePortador);

                b.Celebrar(); // efecto en la base al entregar

                QuitarEfectos();
                StartCoroutine(Reaparecer());
                return;
            }
        }
    }

    private bool PortadorHaSidoAlcanzado()
    {
        if (!portador.activeInHierarchy)
            return true;

        if (vidaPortador == null)
            return false;

        return vidaPortador.IsDead() ||
               vidaPortador.GetCurrentLives() < vidasAlCoger;
    }

    private bool SoltarPulsado()
    {
        if (Time.timeScale == 0f)
            return false;

        if (indicePortador < 0)
            return false;

        // En una partida: el botón de soltar del dispositivo del portador
        // (Q / Ctrl derecho / B del mando), elegido en el menú
        if (FindAnyObjectByType<PartidaManager>() != null)
            return ControlesJugador.SoltarPulsado(indicePortador);

        if (Keyboard.current != null &&
            indicePortador < teclaSoltar.Length &&
            teclaSoltar[indicePortador] != Key.None &&
            Keyboard.current[teclaSoltar[indicePortador]].wasPressedThisFrame)
        {
            return true;
        }

        Gamepad mando = MandoDelPortador();
        return mando != null && mando.rightShoulder.wasPressedThisFrame;
    }

    private Gamepad MandoDelPortador()
    {
        PlayerInput input = portador.GetComponent<PlayerInput>();
        if (input != null && input.enabled)
        {
            foreach (InputDevice dispositivo in input.devices)
            {
                if (dispositivo is Gamepad mandoPropio)
                    return mandoPropio;
            }
        }

        if (indicePortador >= mandoDeJugador.Length)
            return null;

        int numero = mandoDeJugador[indicePortador];
        if (numero < 0 || numero >= Gamepad.all.Count)
            return null;

        return Gamepad.all[numero];
    }

    public bool Esperando
    {
        get { return esperando; }
    }

    private bool esperando = false;

    private IEnumerator Reaparecer()
    {
        esperando = true;
        Mostrar(false);
        transform.position = posicionCentro;

        Debug.Log("El diamante reaparecera en " + tiempoReaparicion + " s");

        yield return new WaitForSeconds(tiempoReaparicion);

        Mostrar(true);
        esperando = false;

        Debug.Log("El diamante ha vuelto al centro");
    }

    private void Mostrar(bool visible)
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
            r.enabled = visible;

        foreach (Collider2D c in GetComponentsInChildren<Collider2D>())
            c.enabled = visible;

        // El cuadrado de antes no vuelve a salir
        if (dibujo != null && cuadradoViejo != null)
            cuadradoViejo.enabled = false;
    }

    public void Soltar()
    {
        QuitarEfectos();
        transform.position = posicionCentro;
    }

    public void SoltarEnSuelo()
    {
        QuitarEfectos();

        Vector3Int casilla = suelo.WorldToCell(transform.position - desplazamiento);
        transform.position = suelo.GetCellCenterWorld(casilla);
    }

    private void QuitarEfectos()
    {
        if (movimientoPortador != null)
            movimientoPortador.speed = velocidadOriginal;

        if (bombasPortador != null)
            bombasPortador.enabled = true;

        portador = null;
        indicePortador = -1;
        movimientoPortador = null;
        bombasPortador = null;
        vidaPortador = null;
    }
}
