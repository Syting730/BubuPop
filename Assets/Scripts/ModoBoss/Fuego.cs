using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Fuego del Boss Volcán (tarjeta Lab3 - MB - Fuego)
// Cada cierto tiempo el volcán lanza una cruz de fuego hacia los 4 lados,
// desde el volcán hasta el borde del tablero.
// - Los muros fijos y los obstáculos paran el fuego.
// - Antes de quemar, el suelo se pone rojo 1 s (AvisoSuelo).
// - Solo hace daño en casillas avisadas.
// - Cuánto dura y cada cuánto sale lo decide VidaBoss según la fase
//   (en la fase 2 sale más a menudo).
// - A quien quema le resta puntos (PuntosBoss.RestarDanoBoss).
// - Se ve como ríos de lava que bajan del volcán por la cruz: la lava llega
//   primero a las casillas cercanas y solo quema donde ya ha llegado.
// - En la fase 2 (y 3) la lava es más gorda.
// - Al acabar, la lava se enfría y desaparece (ya no hace daño).
//
// Va en el mismo objeto que VidaBoss (el volcán).
public class Fuego : MonoBehaviour
{
    [Header("Referencias (si se dejan vacías, se buscan solas)")]
    [SerializeField] private VidaBoss boss;
    [SerializeField] private AvisoSuelo aviso;
    [SerializeField] private PuntosBoss puntos;
    [Tooltip("Centro del volcán. Si se deja vacío, se usa el objeto del Boss")]
    [SerializeField] private Transform volcan;
    [Tooltip("Lo que se ve en cada casilla mientras quema (opcional)")]
    [SerializeField] private GameObject prefabFuego;

    [Header("Forma")]
    [Tooltip("Casillas que ocupa el volcán desde su centro hacia cada lado " +
             "(0 = 1 casilla, 1 = volcán de 3x3). El fuego sale desde su borde")]
    [SerializeField, Min(0)] private int radioVolcan = 0;

    [Header("Lava")]
    [Tooltip("Segundos que tarda la lava en bajar una casilla")]
    [SerializeField, Min(0f)] private float avancePorCasilla = 0.2f;
    [Tooltip("Segundos que tarda la lava en enfriarse al acabar (no hace daño)")]
    [SerializeField, Min(0f)] private float tiempoEnfriar = 0.8f;

    private Grid grid;
    private Tilemap muros;
    private Tilemap obstaculos;
    private PartidaManager partida;

    private static readonly Vector3Int[] direcciones =
        { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };

    private void Start()
    {
        if (boss == null)
            boss = GetComponent<VidaBoss>();
        if (boss == null)
            boss = FindAnyObjectByType<VidaBoss>();

        if (aviso == null)
            aviso = FindAnyObjectByType<AvisoSuelo>();

        if (puntos == null)
            puntos = FindAnyObjectByType<PuntosBoss>();

        if (volcan == null)
            volcan = boss != null ? boss.transform : transform;

        grid = FindAnyObjectByType<Grid>();
        muros = BuscarTilemap("MurosFijos");
        obstaculos = BuscarTilemap("ObstaculosDestructibles");
        partida = FindAnyObjectByType<PartidaManager>();

        if (boss == null || aviso == null || grid == null || muros == null)
        {
            Debug.LogError("Fuego: falta VidaBoss, AvisoSuelo, el Grid o los MurosFijos.");
            enabled = false;
            return;
        }

        StartCoroutine(Ciclo());
    }

    // ---------- Ataque ----------

    private IEnumerator Ciclo()
    {
        while (!boss.EstaMuerto())
        {
            // La pausa depende de la fase (en la fase 2 es más corta)
            yield return new WaitForSeconds(boss.PausaFuego());

            if (boss.EstaMuerto())
                break;

            yield return Atacar();
        }
    }

    // Un ataque completo: aviso rojo -> fuego -> se apaga
    public IEnumerator Atacar()
    {
        List<Vector3Int> casillas = CasillasDeFuego();

        // 1. Aviso en el suelo (1 s), con el dibujo del fuego
        AspectoBoss aspecto = FindAnyObjectByType<AspectoBoss>();
        if (aspecto != null)
            aspecto.Lanzar();

        yield return aviso.Avisar(casillas, TipoAviso.Fuego);

        // 2. Lava: baja por la cruz y quema a quien esté donde ya ha llegado
        //    (a cada jugador solo una vez por ataque)
        Vector3Int centro = grid.WorldToCell(volcan.position);
        List<GameObject> llamas = MostrarFuego(casillas);
        HashSet<PlayerDamage> quemados = new HashSet<PlayerDamage>();

        float inicio = Time.time;
        float fin = inicio + TiempoLlegada(casillas, centro, radioVolcan, avancePorCasilla) + boss.DuracionFuego();
        while (Time.time < fin)
        {
            Quemar(casillas, quemados, centro, Time.time - inicio);
            yield return null; // siguiente frame
        }

        // 3. Se enfría y desaparece (ya no quema)
        aviso.QuitarAviso(casillas);
        foreach (GameObject llama in llamas)
        {
            if (llama == null)
                continue;
            LlamaFuego lava = llama.GetComponent<LlamaFuego>();
            if (lava != null)
                lava.Enfriar(tiempoEnfriar);
            else
                Destroy(llama);
        }
    }

    // Cruz desde el borde del volcán hasta que choca con un muro o un obstáculo
       public List<Vector3Int> CasillasDeFuego()
    {
        return CruzDeFuego(grid.WorldToCell(volcan.position), radioVolcan, muros, obstaculos);
    }

    // Cruz desde el borde del volcán hasta un muro o un obstáculo (static para los tests)
    public static List<Vector3Int> CruzDeFuego(Vector3Int centro, int radioVolcan,
                                               Tilemap muros, Tilemap obstaculos)
    {
        List<Vector3Int> casillas = new List<Vector3Int>();

        foreach (Vector3Int d in direcciones)
        {
            for (int i = radioVolcan + 1; i < 50; i++)
            {
                Vector3Int c = centro + d * i;
                if (muros.HasTile(c)) break;
                if (obstaculos != null && obstaculos.HasTile(c)) break;
                casillas.Add(c);
            }
        }
        return casillas;
    }

    // Una casilla quema solo si está en el fuego Y está avisada
    public static bool Quema(Vector3Int casilla, List<Vector3Int> fuego, AvisoSuelo aviso)
    {
        return fuego.Contains(casilla) && aviso.EstaAvisada(casilla);
    }

    // Quita una vida (y puntos) a los jugadores que estén en el fuego.
    // Solo en casillas avisadas: ningún ataque sin aviso.
    private void Quemar(List<Vector3Int> casillas, HashSet<PlayerDamage> quemados,
                        Vector3Int centro, float segundos)
    {
        foreach (PlayerDamage jugador in FindObjectsByType<PlayerDamage>())
        {
            if (quemados.Contains(jugador))
                continue;

            Vector3Int c = grid.WorldToCell(jugador.transform.position);
            if (!Quema(c, casillas, aviso))
                continue;

            // La lava todavía no ha llegado a esa casilla
            if (!LavaHaLlegado(c, centro, radioVolcan, segundos, avancePorCasilla))
                continue;

            // Con el escudo activo no le pasa nada
            PlayerShieldPowerUps escudo = jugador.GetComponentInParent<PlayerShieldPowerUps>();
            if (escudo != null && escudo.EscudoActivo)
                continue;

            jugador.MarcarQuemado();
            jugador.TakeDamage();
            quemados.Add(jugador);
            RestarPuntos(jugador);
        }
    }

    private void RestarPuntos(PlayerDamage jugador)
    {
        if (puntos == null || partida == null)
            return;

        PlayerMovement movimiento = jugador.GetComponentInParent<PlayerMovement>();
        if (movimiento == null)
            return;

        int indice = partida.IndiceDe(movimiento.gameObject);
        if (indice >= 0)
            puntos.RestarDanoBoss(indice);
    }

    private List<GameObject> MostrarFuego(List<Vector3Int> casillas)
    {
        if (prefabFuego == null)
            return new List<GameObject>();

        return CrearLlamas(casillas, grid.WorldToCell(volcan.position), boss.GetFase(),
                           prefabFuego, grid, avancePorCasilla, radioVolcan);
    }

    // Crea la lava de un ataque (static para los tests):
    // - una pieza por casilla, girada hacia fuera del volcán
    // - la última casilla de cada brazo es la punta
    // - las más lejanas aparecen más tarde (la lava baja del volcán)
    // - más gorda desde la fase 2
    public static List<GameObject> CrearLlamas(List<Vector3Int> casillas, Vector3Int centro,
                                               int fase, GameObject prefab, Grid grid,
                                               float avancePorCasilla = 0.2f, int radioVolcan = 0)
    {
        List<GameObject> llamas = new List<GameObject>();
        if (prefab == null || grid == null)
            return llamas;

        foreach (Vector3Int c in casillas)
        {
            Vector3Int d = c - centro;
            Vector3Int dir = new Vector3Int(System.Math.Sign(d.x), System.Math.Sign(d.y), 0);
            bool esPunta = !casillas.Contains(c + dir);

            Vector3 posicion = grid.GetCellCenterWorld(c);
            posicion.z = 0f;
            Quaternion giro = Quaternion.Euler(0f, 0f, AnguloHacia(centro, c));

            GameObject llama = Instantiate(prefab, posicion, giro);

            LlamaFuego lava = llama.GetComponent<LlamaFuego>();
            if (lava != null)
                lava.Configurar(SegundosHastaLlegar(c, centro, radioVolcan, avancePorCasilla),
                                GrosorLava(fase), esPunta);

            llamas.Add(llama);
        }
        return llamas;
    }

    // La lava es más gorda a partir de la fase 2
    public static float GrosorLava(int fase)
    {
        return fase >= 2 ? 1.25f : 1f;
    }

    // Segundos que tarda la lava en llegar a una casilla desde el borde del volcán
    public static float SegundosHastaLlegar(Vector3Int casilla, Vector3Int centro, int radioVolcan,
                                            float avancePorCasilla)
    {
        Vector3Int d = casilla - centro;
        int distancia = Mathf.Max(Mathf.Abs(d.x), Mathf.Abs(d.y)) - radioVolcan - 1;
        return Mathf.Max(0, distancia) * avancePorCasilla;
    }

    // ¿Ha llegado ya la lava a esta casilla? (solo quema donde ya hay lava)
    public static bool LavaHaLlegado(Vector3Int casilla, Vector3Int centro, int radioVolcan,
                                     float segundosDesdeInicio, float avancePorCasilla)
    {
        return segundosDesdeInicio >= SegundosHastaLlegar(casilla, centro, radioVolcan, avancePorCasilla);
    }

    // Lo que tarda la lava en llegar a la casilla más lejana
    public static float TiempoLlegada(List<Vector3Int> casillas, Vector3Int centro, int radioVolcan,
                                      float avancePorCasilla)
    {
        float max = 0f;
        foreach (Vector3Int c in casillas)
            max = Mathf.Max(max, SegundosHastaLlegar(c, centro, radioVolcan, avancePorCasilla));
        return max;
    }

    // Giro para que la lava (dibujada hacia arriba) vaya hacia fuera del volcán
    public static float AnguloHacia(Vector3Int centro, Vector3Int casilla)
    {
        Vector3Int d = casilla - centro;

        if (Mathf.Abs(d.x) > Mathf.Abs(d.y))
            return d.x > 0 ? -90f : 90f;   // derecha / izquierda

        return d.y >= 0 ? 0f : 180f;       // arriba / abajo
    }

    private Tilemap BuscarTilemap(string nombre)
    {
        GameObject obj = GameObject.Find(nombre);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }
}
