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
// - Las llamas apuntan hacia fuera del volcán y salen primero las más
//   cercanas, para que se vea que el fuego sale del Boss.
// - En la fase 2 (y 3) hay más llamas en cada casilla.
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

    [Header("Llamas")]
    [Tooltip("Segundos que tarda el fuego en avanzar una casilla (solo visual)")]
    [SerializeField, Min(0f)] private float retrasoPorCasilla = 0.03f;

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

        // 2. Fuego: mientras dura, quema a quien esté dentro
        //    (a cada jugador solo una vez por ataque)
        List<GameObject> llamas = MostrarFuego(casillas);
        HashSet<PlayerDamage> quemados = new HashSet<PlayerDamage>();

        float fin = Time.time + boss.DuracionFuego();
        while (Time.time < fin)
        {
            Quemar(casillas, quemados);
            yield return null; // siguiente frame
        }

        // 3. Se apaga
        foreach (GameObject llama in llamas)
        {
            if (llama != null)
                Destroy(llama);
        }

        aviso.QuitarAviso(casillas);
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
    private void Quemar(List<Vector3Int> casillas, HashSet<PlayerDamage> quemados)
    {
        foreach (PlayerDamage jugador in FindObjectsByType<PlayerDamage>())
        {
            if (quemados.Contains(jugador))
                continue;

            Vector3Int c = grid.WorldToCell(jugador.transform.position);
            if (!Quema(c, casillas, aviso))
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
                           prefabFuego, grid, retrasoPorCasilla);
    }

    // Crea las llamas de un ataque (static para los tests):
    // - una por casilla (dos desde la fase 2)
    // - giradas para que apunten hacia fuera del volcán
    // - las más lejanas salen un poco más tarde
    public static List<GameObject> CrearLlamas(List<Vector3Int> casillas, Vector3Int centro,
                                               int fase, GameObject prefab, Grid grid,
                                               float retrasoPorCasilla = 0.03f)
    {
        List<GameObject> llamas = new List<GameObject>();
        if (prefab == null || grid == null)
            return llamas;

        int porCasilla = LlamasPorCasilla(fase);

        foreach (Vector3Int c in casillas)
        {
            Vector3Int d = c - centro;
            int distancia = Mathf.Abs(d.x) + Mathf.Abs(d.y);
            Quaternion giro = Quaternion.Euler(0f, 0f, AnguloHacia(centro, c));

            // De lado (perpendicular a la cruz), para separar las llamas extra
            Vector3 lado = giro * Vector3.right;

            for (int i = 0; i < porCasilla; i++)
            {
                Vector3 posicion = grid.GetCellCenterWorld(c);
                posicion.z = 0f;

                float tamano = 1f;
                if (i > 0)
                {
                    // Llamas extra: más pequeñas, a un lado y a otro y por detrás
                    float signo = (i % 2 == 1) ? 1f : -1f;
                    posicion += lado * signo * 0.26f * grid.cellSize.x;
                    tamano = 0.6f;
                }

                GameObject llama = Instantiate(prefab, posicion, giro);

                if (i > 0)
                {
                    SpriteRenderer sr = llama.GetComponentInChildren<SpriteRenderer>();
                    if (sr != null)
                        sr.sortingOrder -= 1;   // detrás de la llama principal
                }

                LlamaFuego efecto = llama.GetComponent<LlamaFuego>();
                if (efecto != null)
                    efecto.Configurar(distancia * retrasoPorCasilla, tamano);

                llamas.Add(llama);
            }
        }
        return llamas;
    }

    // Más llamas en cada casilla a partir de la fase 2
    public static int LlamasPorCasilla(int fase)
    {
        return fase >= 2 ? 3 : 1;
    }

    // Giro para que una llama (dibujada hacia arriba) apunte hacia fuera del volcán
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
