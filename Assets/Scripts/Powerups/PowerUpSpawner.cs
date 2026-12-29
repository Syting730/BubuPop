using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Tilemaps;

public class PowerUpSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [FormerlySerializedAs("prefabEscudo")]
    [SerializeField] private GameObject prefabPowerUp;

    [Header("Mapa")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap suelo;
    [SerializeField] private Tilemap murosFijos;
    [SerializeField] private Tilemap obstaculosDestructibles;

    [Tooltip("Modo Diamante: para no poner power-ups en el pedestal. Si se deja vacío, se busca solo")]
    [SerializeField] private Diamante diamante;

    [Header("Aparición de power-ups")]
    [Tooltip("Permite que este tipo de power-up aparezca en la partida.")]
    [SerializeField] private bool activoEnPartida = true;

    [Tooltip("Limita la aparición a las zonas de 3 × 3 casillas en las cuatro esquinas.")]
    [SerializeField] private bool soloEsquinas;

    [SerializeField, Min(1f)] private float intervaloSegundos = 20f;

    [FormerlySerializedAs("escudosPorCiclo")]
    [SerializeField, Min(1)] private int powerUpsPorCiclo = 1;

    [FormerlySerializedAs("maxEscudosEnMapa")]
    [SerializeField, Min(1)] private int maxPowerUpsEnMapa = 3;

    private readonly List<GameObject> powerUpsActivos =
        new List<GameObject>();
    private BossEnTablero boss;
    private float proximaAparicion;
    private int primerFrameDeAparicion;
    private const int TamanoZonaEsquina = 3;

    private void Start()
    {
        if (prefabPowerUp == null ||
            grid == null ||
            suelo == null ||
            murosFijos == null ||
            obstaculosDestructibles == null)
        {
            Debug.LogError(
                "PowerUpSpawner: asigna el prefab, el Grid y los Tilemaps."
            );

            enabled = false;
            return;
        }

        boss = FindAnyObjectByType<BossEnTablero>();
        if (diamante == null)
            diamante = FindAnyObjectByType<Diamante>();
        primerFrameDeAparicion = Time.frameCount + 1;
    }

    private void Update()
    {
        if (!activoEnPartida)
        {
            RetirarPowerUps();
            return;
        }

        if (Time.frameCount < primerFrameDeAparicion || Time.time < proximaAparicion)
            return;

        powerUpsActivos.RemoveAll(powerUp => powerUp == null);
        int espaciosLibres = maxPowerUpsEnMapa - powerUpsActivos.Count;
        int cantidadACrear = Mathf.Min(powerUpsPorCiclo, espaciosLibres);

        proximaAparicion = Time.time + intervaloSegundos;
        for (int i = 0; i < cantidadACrear; i++)
        {
            if (CrearPowerUpEnCasillaAleatoria())
                continue;

            if (soloEsquinas)
                proximaAparicion = Time.time + 1f;

            break;
        }
    }

    private void OnDisable()
    {
        RetirarPowerUps();
    }

    private void RetirarPowerUps()
    {
        foreach (GameObject powerUp in powerUpsActivos)
        {
            if (powerUp != null)
            {
                powerUp.SetActive(false);
                Destroy(powerUp);
            }
        }

        powerUpsActivos.Clear();
        proximaAparicion = 0f;
    }

    private bool CrearPowerUpEnCasillaAleatoria()
    {
        List<Vector3Int> casillasLibres = new List<Vector3Int>();
        HashSet<Vector3Int> casillasOcupadas = new HashSet<Vector3Int>();
        foreach (Boom bomba in FindObjectsByType<Boom>())
            casillasOcupadas.Add(grid.WorldToCell(bomba.transform.position));
        foreach (PowerUpPickup recogible in FindObjectsByType<PowerUpPickup>())
            casillasOcupadas.Add(grid.WorldToCell(recogible.transform.position));

        BoundsInt limites = suelo.cellBounds;
        Physics2D.SyncTransforms();

        foreach (Vector3Int casilla in limites.allPositionsWithin)
        {
            if ((!soloEsquinas || EstaEnUnaEsquina(casilla, limites)) &&
                !casillasOcupadas.Contains(casilla) && CasillaDisponible(casilla))
                casillasLibres.Add(casilla);
        }

        if (casillasLibres.Count == 0)
        {
            if (!soloEsquinas)
                Debug.LogWarning("PowerUpSpawner: no encontró una casilla libre.");

            return false;
        }

        int indice = Random.Range(0, casillasLibres.Count);

        Vector3 posicion =
            grid.GetCellCenterWorld(casillasLibres[indice]);

        posicion.z = 0f;

        GameObject powerUp = Instantiate(
            prefabPowerUp,
            posicion,
            Quaternion.identity
        );

        powerUpsActivos.Add(powerUp);
        return true;
    }

    private static bool EstaEnUnaEsquina(Vector3Int casilla, BoundsInt limites)
    {
        bool cercaDeLado = casilla.x - limites.xMin < TamanoZonaEsquina ||
                           limites.xMax - 1 - casilla.x < TamanoZonaEsquina;
        bool cercaDeExtremo = casilla.y - limites.yMin < TamanoZonaEsquina ||
                              limites.yMax - 1 - casilla.y < TamanoZonaEsquina;
        return cercaDeLado && cercaDeExtremo;
    }

    private bool CasillaDisponible(Vector3Int casilla)
    {
        return suelo.HasTile(casilla) &&
               !murosFijos.HasTile(casilla) &&
               !obstaculosDestructibles.HasTile(casilla) &&
               (boss == null || !boss.Ocupa(casilla)) &&
               (diamante == null || !diamante.EsCasillaDelPedestal(casilla)) &&
               !HayJugador(casilla);
    }

    private bool HayJugador(Vector3Int casilla)
    {
        Vector3 centro = grid.GetCellCenterWorld(casilla);

        Vector2 tamano = new Vector2(
            grid.cellSize.x * 0.8f,
            grid.cellSize.y * 0.8f
        );

        Collider2D[] objetos = Physics2D.OverlapBoxAll(
            centro,
            tamano,
            0f
        );

        foreach (Collider2D objeto in objetos)
        {
            if (objeto.GetComponentInParent<PlayerMovement>() != null)
                return true;
        }

        return false;
    }
}
