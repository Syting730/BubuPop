using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class Boom : MonoBehaviour
{

    [Header("Configuracion de la bomba")]
    [SerializeField] private float explosionDelay = 2f;

    [SerializeField] private int explosionRange = 2;

    internal float TiempoExplosion => explosionDelay;
    internal int AlcanceExplosion => explosionRange;

    [Header("Referencias del mapa")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap destructibleTilemap;
    [SerializeField] private Tilemap fixedWallsTilemap;

    [Header("Aura de peligro")]
    [SerializeField] private GameObject warningPrefab;

    private bool exploded = false;


    private GameObject dueno;

    public void SetDueno(GameObject jugador)
    {
        dueno = jugador;
    }

    private List<GameObject> warningObjects =
        new List<GameObject>();

    private static readonly Vector3Int[] directions =
    {
        Vector3Int.up,
        Vector3Int.down,
        Vector3Int.left,
        Vector3Int.right
    };

    private void Start()
    {
        if (grid == null)
            grid = FindAnyObjectByType<Grid>();

        if (destructibleTilemap == null)
        {
            GameObject obj =
                GameObject.Find("ObstaculosDestructibles");

            if (obj != null)
                destructibleTilemap = obj.GetComponent<Tilemap>();
        }

        if (fixedWallsTilemap == null)
        {
            GameObject obj =
                GameObject.Find("MurosFijos");

            if (obj != null)
                fixedWallsTilemap = obj.GetComponent<Tilemap>();
        }

        if (grid == null ||
            destructibleTilemap == null ||
            fixedWallsTilemap == null)
        {
            Debug.LogError(
                "Boom: faltan referencias del mapa."
            );

            Destroy(gameObject);
            return;
        }

        ShowWarning();

        StartCoroutine(ExplosionTimer());
    }

    private IEnumerator ExplosionTimer()
    {
        yield return new WaitForSeconds(explosionDelay);

        Explode();
    }

    private List<Vector3Int> GetAffectedCells()
    {
        return new List<Vector3Int>(CasillasExplosion(
            grid.WorldToCell(transform.position), explosionRange,
            fixedWallsTilemap, destructibleTilemap, BuscarBoss()));
    }

    internal static IEnumerable<Vector3Int> CasillasExplosion(
        Vector3Int origen, int alcance, Tilemap muros, Tilemap obstaculos, BossEnTablero boss)
    {
        yield return origen;
        foreach (Vector3Int direction in directions)
        {
            for (int i = 1; i <= alcance; i++)
            {
                Vector3Int targetCell = origen + direction * i;
                if (muros.HasTile(targetCell))
                    break;

                yield return targetCell;

                if ((boss != null && boss.Ocupa(targetCell)) || obstaculos.HasTile(targetCell))
                    break;
            }
        }
    }

    private void ShowWarning()
    {
        if (warningPrefab == null)
        {
            Debug.LogWarning(
                "Boom: no se ha asignado ExplosionWarning."
            );
            return;
        }

        foreach (Vector3Int cell in GetAffectedCells())
        {
            CreateWarning(cell);
        }
    }

    private void CreateWarning(Vector3Int cell)
    {
        Vector3 position =
            grid.GetCellCenterWorld(cell);

        position.z = 0f;

        GameObject warning = Instantiate(
            warningPrefab,
            position,
            Quaternion.identity
        );

        Vector3 cellSize = grid.cellSize;

        warning.transform.localScale =
            new Vector3(cellSize.x, cellSize.y, 1f);

        warningObjects.Add(warning);
    }

    public void Explode()
    {
        if (exploded)
            return;

        exploded = true;

        if (grid == null ||
            destructibleTilemap == null ||
            fixedWallsTilemap == null)
        {
            Debug.LogError(
                "Boom: no se puede explotar porque faltan referencias."
            );

            RemoveWarnings();
            Destroy(gameObject);
            return;
        }

        List<Vector3Int> affectedCells =
            GetAffectedCells();

        TriggerChainReactions(affectedCells);

        DamagePlayers(affectedCells);
        // arte
        EfectoExplosion.Mostrar(affectedCells, grid);

        DanarBoss(affectedCells);

        DestructibleTilemap manager =
            destructibleTilemap.GetComponent<DestructibleTilemap>();

        int obstaculosRotos = 0;

        if (manager != null)
        {
            foreach (Vector3Int cell in affectedCells)
            {
                if (destructibleTilemap.HasTile(cell))
                {
                    Vector3 worldPosition =
                        grid.GetCellCenterWorld(cell);

                    if (manager.DestroyBlock(worldPosition))
                        obstaculosRotos++;
                }
            }
        }
        else
        {
            Debug.LogWarning(
                "Boom: falta el componente DestructibleTilemap."
            );
        }

        if (obstaculosRotos > 0)
        {
            PuntosAD puntos = FindAnyObjectByType<PuntosAD>();
            int indiceDueno = IndiceJugador(dueno);

            if (puntos != null && indiceDueno >= 0)
                puntos.SumarObstaculos(indiceDueno, obstaculosRotos);

            PuntosBoss puntosBoss = FindAnyObjectByType<PuntosBoss>();

            if (puntosBoss != null && indiceDueno >= 0)
                puntosBoss.SumarObstaculos(indiceDueno, obstaculosRotos);
        }

        RemoveWarnings();

        Destroy(gameObject);
    }

    private void TriggerChainReactions(
        List<Vector3Int> affectedCells
    )
    {
        Boom[] bombas = FindObjectsByType<Boom>();

        foreach (Boom bomba in bombas)
        {
            if (bomba == null ||
                bomba == this ||
                bomba.exploded)
            {
                continue;
            }

            Vector3Int celdaBomba =
                grid.WorldToCell(bomba.transform.position);

            if (affectedCells.Contains(celdaBomba))
                bomba.Explode();
        }
    }

    private void RemoveWarnings()
    {
        foreach (GameObject warning in warningObjects)
        {
            if (warning != null)
                Destroy(warning);
        }

        warningObjects.Clear();
    }

    private void DamagePlayers(List<Vector3Int> affectedCells)
    {
        PlayerDamage[] players =
            FindObjectsByType<PlayerDamage>();

        PuntosAD puntos = FindAnyObjectByType<PuntosAD>();
        PuntosBoss puntosBoss = FindAnyObjectByType<PuntosBoss>();
        int indiceDueno = IndiceJugador(dueno);

        foreach (PlayerDamage player in players)
        {
            Vector3Int playerCell =
                grid.WorldToCell(player.transform.position);

            if (affectedCells.Contains(playerCell))
            {
                if (player.IsInvulnerable())
                    continue;

                int indiceVictima = IndiceJugador(player.gameObject);

                if (puntos != null && indiceDueno >= 0 &&
                    indiceVictima >= 0 && indiceVictima != indiceDueno)
                {
                    puntos.SumarEliminacion(indiceDueno, indiceVictima);
                }

                if (puntosBoss != null && indiceDueno >= 0 &&
                    indiceVictima >= 0 && indiceVictima != indiceDueno)
                {
                    puntosBoss.SumarEliminacion(indiceDueno, indiceVictima);
                }

                player.TakeDamage();
            }
        }
    }

    // MODO BOSS

    private BossEnTablero bossTablero;
    private bool bossBuscado = false;

    private BossEnTablero BuscarBoss()
    {
        if (!bossBuscado)
        {
            bossTablero = FindAnyObjectByType<BossEnTablero>();
            bossBuscado = true;
        }

        return bossTablero;
    }

    // Una explosión que alcanza al Boss cuenta como 1 impacto (-3 HP),
    // aunque toque varias casillas de un Boss grande
    private void DanarBoss(List<Vector3Int> affectedCells)
    {
        BossEnTablero boss = BuscarBoss();
        if (boss == null)
            return;

        foreach (Vector3Int cell in affectedCells)
        {
            if (!boss.Ocupa(cell))
                continue;

            VidaBoss vida = boss.GetComponent<VidaBoss>();
            if (vida != null)
                vida.RecibirImpacto(IndiceJugador(dueno));

            return;
        }
    }

    private int IndiceJugador(GameObject jugador)
    {
        if (jugador == null)
            return -1;

        PartidaManager partida = FindAnyObjectByType<PartidaManager>();
        if (partida == null)
            return -1;

        return partida.IndiceDe(jugador);
    }

    private void OnDestroy()
    {
        RemoveWarnings();
    }
}
