using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;

public class IABossTests
{
    private const BindingFlags Miembros = BindingFlags.Instance | BindingFlags.NonPublic;
    private readonly List<GameObject> objetos = new List<GameObject>();
    private Grid grid;
    private Tilemap suelo;
    private Tilemap muros;
    private Tilemap obstaculos;
    private Tile tile;

    [SetUp]
    public void PrepararTablero()
    {
        grid = CrearObjeto("Grid de pruebas").AddComponent<Grid>();
        grid.transform.position = new Vector3(1000f, 1000f, 0f);
        suelo = CrearTilemap("Suelo de pruebas");
        muros = CrearTilemap("Muros de pruebas");
        obstaculos = CrearTilemap("Obstáculos de pruebas");
        tile = ScriptableObject.CreateInstance<Tile>();
    }

    [TearDown]
    public void Limpiar()
    {
        for (int i = objetos.Count - 1; i >= 0; i--)
        {
            if (objetos[i] != null)
                Object.DestroyImmediate(objetos[i]);
        }

        objetos.Clear();
        Object.DestroyImmediate(tile);
    }

    [Test]
    public void Spawner_DescartaCasillasDelBossYDeObstaculos()
    {
        Vector3Int bordeBoss = Vector3Int.right;
        Vector3Int bloqueada = Vector3Int.right * 2;
        Vector3Int libre = Vector3Int.right * 3;
        PintarSuelo(bordeBoss, bloqueada, libre);
        obstaculos.SetTile(bloqueada, tile);

        PowerUpSpawner spawner = CrearObjeto("Spawner").AddComponent<PowerUpSpawner>();
        Asignar(spawner, "grid", grid);
        Asignar(spawner, "suelo", suelo);
        Asignar(spawner, "murosFijos", muros);
        Asignar(spawner, "obstaculosDestructibles", obstaculos);
        Asignar(spawner, "boss", CrearBoss(Vector3Int.zero, 1));

        Assert.That(Llamar<bool>(spawner, "CasillaDisponible", bordeBoss), Is.False);
        Assert.That(Llamar<bool>(spawner, "CasillaDisponible", bloqueada), Is.False);
        Assert.That(Llamar<bool>(spawner, "CasillaDisponible", libre), Is.True);
    }

    [Test]
    public void Obstaculo_EsperaAQueSeRecojaElPowerUpAntesDeReaparecer()
    {
        Vector3Int celda = Vector3Int.zero;
        GameObject recogible = CrearObjeto("Power-up en casilla de respawn");
        recogible.transform.position = grid.GetCellCenterWorld(celda);
        recogible.AddComponent<BoxCollider2D>().isTrigger = true;
        recogible.AddComponent<PowerUpPickup>();

        DestructibleTilemap mapa = obstaculos.gameObject.AddComponent<DestructibleTilemap>();
        Asignar(mapa, "grid", grid);
        Asignar(mapa, "tilemap", obstaculos);

        IEnumerator respawn = Llamar<IEnumerator>(mapa, "RespawnBlock", celda, tile);
        Assert.That(respawn.MoveNext(), Is.True);
        Assert.That(respawn.MoveNext(), Is.True);
        Assert.That(obstaculos.HasTile(celda), Is.False);

        Object.DestroyImmediate(recogible);
        Assert.That(respawn.MoveNext(), Is.False);
        Assert.That(obstaculos.HasTile(celda), Is.True);
    }

    [Test]
    public void IA_EsquivaLasCasillasMarcadasHastaQueTerminanTodosLosAtaques()
    {
        Vector3Int origen = Vector3Int.zero;
        Vector3Int refugio = Vector3Int.right;
        PintarSuelo(origen, refugio, Vector3Int.up);
        IA ia = CrearIA(CrearBoss(Vector3Int.right * 6));
        AvisoSuelo aviso = CrearObjeto("Aviso").AddComponent<AvisoSuelo>();
        Asignar(ia, "avisoBoss", aviso);

        List<Vector3Int> fuego = new List<Vector3Int> { origen, Vector3Int.up };
        List<Vector3Int> erupcion = new List<Vector3Int> { origen };
        IniciarAviso(aviso, fuego);
        IniciarAviso(aviso, erupcion);

        Llamar<object>(ia, "ActualizarPeligroBoss");
        Llamar<object>(ia, "DecidirModoBoss", origen);
        Assert.That(ia.estado, Is.EqualTo("Esquivando ataques"));
        Assert.That(ia.CasillaDestino, Is.EqualTo(refugio));

        aviso.QuitarAviso(fuego);
        Assert.That(aviso.EstaAvisada(origen), Is.True);
        aviso.QuitarAviso(erupcion);
        Llamar<object>(ia, "ActualizarMapa");
        Assert.That(Leer<HashSet<Vector3Int>>(ia, "peligroBoss"), Is.Empty);
    }

    [Test]
    public void IA_CalculaSiLaBurbujaAlcanzaAlBossYTieneEnCuentaLosObstaculos()
    {
        IA ia = CrearIA(CrearBoss(Vector3Int.right * 2));
        ia.alcanceExplosion = 3;

        HashSet<Vector3Int> explosion = Llamar<HashSet<Vector3Int>>(ia, "ExplosionBoss", Vector3Int.zero);
        Assert.That(Llamar<bool>(ia, "AlcanzaBoss", explosion), Is.True);
        Assert.That(explosion.Contains(Vector3Int.right * 3), Is.False);

        obstaculos.SetTile(Vector3Int.right, tile);
        explosion = Llamar<HashSet<Vector3Int>>(ia, "ExplosionBoss", Vector3Int.zero);
        Assert.That(explosion.Contains(Vector3Int.right), Is.True);
        Assert.That(Llamar<bool>(ia, "AlcanzaBoss", explosion), Is.False);
    }

    [Test]
    public void IA_ExigeUnaRutaDeEscapeAntesDeQueExploteLaBurbuja()
    {
        Vector3Int origen = Vector3Int.zero;
        Vector3Int paso = Vector3Int.up;
        PintarSuelo(origen, paso, paso + Vector3Int.right);
        IA ia = CrearIA(CrearBoss(Vector3Int.right * 6));

        ia.tiempoExplosion = 0.55f;
        Assert.That(Llamar<bool>(ia, "PuedeEscaparDeBurbuja", origen), Is.False);

        ia.tiempoExplosion = 1.1f;
        Assert.That(Llamar<bool>(ia, "PuedeEscaparDeBurbuja", origen), Is.True);

        Leer<HashSet<Vector3Int>>(ia, "peligro").Add(paso);
        Assert.That(Llamar<bool>(ia, "PuedeEscaparDeBurbuja", origen), Is.False);
    }

    [Test]
    public void IA_SeAcercaAUnObstaculoCuandoBloqueaElCaminoAlBoss()
    {
        Vector3Int origen = Vector3Int.zero;
        Vector3Int posicionDeBomba = Vector3Int.right;
        Vector3Int obstaculo = Vector3Int.right * 2;
        PintarSuelo(origen, posicionDeBomba, obstaculo, Vector3Int.right * 3,
            Vector3Int.up, Vector3Int.up + posicionDeBomba);
        obstaculos.SetTile(obstaculo, tile);
        IA ia = CrearIA(CrearBoss(Vector3Int.right * 4));

        Llamar<object>(ia, "DecidirModoBoss", origen);

        Assert.That(ia.estado, Is.EqualTo("Abriendo paso entre los obstáculos"));
        Assert.That(ia.CasillaDestino, Is.EqualTo(posicionDeBomba));
    }

    [TestCase(true, true)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    public void IA_GastaElGuanteSiPuedeAtacarAlBoss(bool caminoLibre, bool bossDisponible)
    {
        IA ia = CrearIA(CrearBoss(Vector3Int.right * 7));
        ia.gameObject.AddComponent<BombPlacer>();
        PlayerGlovePowerUp guante = ia.gameObject.AddComponent<PlayerGlovePowerUp>();
        Asignar(guante, "colocadorBombas", ia.GetComponent<BombPlacer>());
        Asignar(ia, "guanteBoss", guante);
        Assert.That(guante.RecogerGuante(), Is.True);

        Boom bomba = CrearObjeto("Bomba").AddComponent<Boom>();
        Vector3Int origenBomba = Vector3Int.right * 3;
        bomba.transform.position = grid.GetCellCenterWorld(origenBomba);
        Asignar(bomba, "grid", grid);
        Asignar(bomba, "fixedWallsTilemap", muros);
        Asignar(bomba, "destructibleTilemap", obstaculos);
        Asignar(bomba, "bossBuscado", true);
        Asignar(bomba, "bossTablero", Leer<BossEnTablero>(ia, "bossTablero"));
        Asignar(ia, "proximoAtaqueBoss", bossDisponible ? float.NegativeInfinity : float.PositiveInfinity);

        PintarSuelo(Vector3Int.right, Vector3Int.right * 2, origenBomba);
        if (!caminoLibre)
            muros.SetTile(Vector3Int.right * 4, tile);

        bool debeEmpujar = caminoLibre && bossDisponible;
        if (debeEmpujar)
            LogAssert.Expect(LogType.Warning, "Boom: no se ha asignado ExplosionWarning.");

        Assert.That(Llamar<bool>(ia, "IntentarUsarGuanteBoss", Vector3Int.zero, null), Is.EqualTo(debeEmpujar));
        Assert.That(guante.GuantesDisponibles, Is.EqualTo(debeEmpujar ? 0 : 1));
        Assert.That(grid.WorldToCell(bomba.transform.position),
            Is.EqualTo(debeEmpujar ? Vector3Int.right * 5 : origenBomba));
    }

    [TestCase(true, true, true, "Atacando al Boss")]
    [TestCase(true, false, true, null)]
    [TestCase(false, true, false, null)]
    [TestCase(false, false, true, "Atacando a otra IA")]
    public void IA_RespetaLosIntervalosAlColocarUnaBomba(
        bool bossAlAlcance, bool bossDisponible, bool rivalDisponible, string ataqueEsperado)
    {
        Vector3Int origen = Vector3Int.zero;
        PintarSuelo(origen, Vector3Int.up, Vector3Int.up + Vector3Int.right);
        Vector3Int posicionBoss = Vector3Int.left * (bossAlAlcance ? 2 : 6);
        IA ia = CrearIA(CrearBoss(posicionBoss));
        BombPlacer colocador = ia.gameObject.AddComponent<BombPlacer>();
        GameObject prefab = CrearObjeto("Prefab de prueba");
        prefab.transform.position = grid.GetCellCenterWorld(Vector3Int.right * 20);
        ia.transform.position = grid.GetCellCenterWorld(origen);
        Asignar(colocador, "bombPrefab", prefab);
        Asignar(colocador, "grid", grid);
        Asignar(ia, "bombPlacer", colocador);
        Asignar(ia, "proximoAtaqueBoss", bossDisponible ? float.NegativeInfinity : float.PositiveInfinity);
        Asignar(ia, "proximoAtaqueRival", rivalDisponible ? float.NegativeInfinity : float.PositiveInfinity);

        GameObject rival = CrearObjeto("IA rival");
        rival.transform.position = grid.GetCellCenterWorld(Vector3Int.right);
        rival.AddComponent<PlayerMovement>();
        rival.AddComponent<IA>();

        List<GameObject> bombas = Leer<List<GameObject>>(colocador, "bombasActivas");

        try
        {
            Llamar<object>(ia, "DecidirModoBoss", origen);
            Assert.That(bombas.Count, Is.EqualTo(ataqueEsperado == null ? 0 : 1));
            if (ataqueEsperado != null)
            {
                Assert.That(ia.estado, Is.EqualTo(ataqueEsperado));
                string temporizador = bossAlAlcance ? "proximoAtaqueBoss" : "proximoAtaqueRival";
                Assert.That(Leer<float>(ia, temporizador), Is.GreaterThan(Time.time));
            }
        }
        finally
        {
            objetos.AddRange(bombas);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void IA_PersigueAOtraIAMientrasEsperaParaVolverAAtacarAlBoss(bool rivalEsIA)
    {
        Vector3Int origen = Vector3Int.zero;
        Vector3Int derecha = Vector3Int.right;
        PintarSuelo(origen, derecha, derecha * 2, derecha * 3, derecha * 4, derecha + Vector3Int.up);
        IA ia = CrearIA(CrearBoss(Vector3Int.left * 2));
        ia.transform.position = grid.GetCellCenterWorld(origen);
        Asignar(ia, "proximoAtaqueBoss", float.PositiveInfinity);

        GameObject rival = CrearObjeto("Rival");
        rival.transform.position = grid.GetCellCenterWorld(derecha * 4);
        rival.AddComponent<PlayerMovement>();
        if (rivalEsIA)
        {
            IA otraIA = rival.AddComponent<IA>();
            Asignar(otraIA, "casillaDestino", derecha * 4);
        }

        Llamar<object>(ia, "ActualizarMapa");
        Llamar<object>(ia, "DecidirModoBoss", origen);
        Assert.That(ia.estado, Is.EqualTo(rivalEsIA ? "Persiguiendo a otra IA" : "Persiguiendo al jugador"));
        if (rivalEsIA)
            Assert.That(ia.CasillaDestino, Is.EqualTo(derecha));
    }

    private void PintarSuelo(params Vector3Int[] celdas)
    {
        foreach (Vector3Int celda in celdas)
            suelo.SetTile(celda, tile);
    }

    private Tilemap CrearTilemap(string nombre)
    {
        GameObject mapa = CrearObjeto(nombre);
        mapa.transform.SetParent(grid.transform, false);
        return mapa.AddComponent<Tilemap>();
    }

    private BossEnTablero CrearBoss(Vector3Int centro, int radio = 0)
    {
        BossEnTablero boss = CrearObjeto("Boss").AddComponent<BossEnTablero>();
        Asignar(boss, "casillaCentral", centro);
        Asignar(boss, "ocupadas", new HashSet<Vector3Int>(BossEnTablero.CalcularCasillas(centro, radio)));
        return boss;
    }

    private IA CrearIA(BossEnTablero boss)
    {
        GameObject jugador = CrearObjeto("IA");
        PlayerMovement movimiento = jugador.AddComponent<PlayerMovement>();
        movimiento.speed = 2f;
        IA ia = jugador.AddComponent<IA>();
        ia.factorVelocidad = 1f;
        Asignar(ia, "grid", grid);
        Asignar(ia, "muros", muros);
        Asignar(ia, "obstaculos", obstaculos);
        Asignar(ia, "sueloBoss", suelo);
        Asignar(ia, "bossTablero", boss);
        Asignar(ia, "movimiento", movimiento);
        return ia;
    }

    private GameObject CrearObjeto(string nombre)
    {
        GameObject objeto = new GameObject(nombre);
        objetos.Add(objeto);
        return objeto;
    }

    private static void IniciarAviso(AvisoSuelo aviso, List<Vector3Int> celdas)
    {
        foreach (Vector3Int celda in celdas)
            LogAssert.Expect(LogType.Warning, "AvisoSuelo: falta asignar Prefab Aviso.");

        Assert.That(aviso.Avisar(celdas).MoveNext(), Is.True);
    }

    private static T Llamar<T>(object instancia, string metodo, params object[] argumentos)
    {
        return (T)instancia.GetType().GetMethod(metodo, Miembros).Invoke(instancia, argumentos);
    }

    private static T Leer<T>(object instancia, string campo)
    {
        return (T)instancia.GetType().GetField(campo, Miembros).GetValue(instancia);
    }

    private static void Asignar(object instancia, string campo, object valor)
    {
        instancia.GetType().GetField(campo, Miembros).SetValue(instancia, valor);
    }
}
