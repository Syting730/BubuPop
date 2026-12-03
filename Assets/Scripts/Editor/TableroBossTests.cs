using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Tests de la tarjeta "Lab3 - MB - Tablero nuevo":
// el Boss ocupa el centro del tablero y las esquinas quedan libres
// para que cada jugador empiece en la suya.
public class TableroBossTests
{
    // Tablero del modo Boss: 15 x 13 casillas
    private readonly BoundsInt tablero =
        new BoundsInt(new Vector3Int(0, 0, 0), new Vector3Int(15, 13, 1));

    [Test]
    public void ElBoss_EstaEnElCentroDelTablero()
    {
        Vector3Int centro = BossEnTablero.CentroDelSuelo(tablero);

        Assert.AreEqual(new Vector3Int(7, 6, 0), centro);
    }

    [Test]
    public void ElCentro_FuncionaAunqueElTableroNoEmpieceEnCero()
    {
        BoundsInt movido = new BoundsInt(new Vector3Int(-7, -6, 0), new Vector3Int(15, 13, 1));

        Assert.AreEqual(new Vector3Int(0, 0, 0), BossEnTablero.CentroDelSuelo(movido));
    }

    [Test]
    public void BossDeRadio0_Ocupa1Casilla()
    {
        List<Vector3Int> casillas = BossEnTablero.CalcularCasillas(new Vector3Int(7, 6, 0), 0);

        Assert.AreEqual(1, casillas.Count);
        Assert.Contains(new Vector3Int(7, 6, 0), casillas);
    }

    [Test]
    public void BossDeRadio1_Ocupa3x3Casillas()
    {
        List<Vector3Int> casillas = BossEnTablero.CalcularCasillas(new Vector3Int(7, 6, 0), 1);

        Assert.AreEqual(9, casillas.Count);
    }

    [Test]
    public void LasEsquinas_QuedanLibresParaLosJugadores()
    {
        Vector3Int centro = BossEnTablero.CentroDelSuelo(tablero);
        List<Vector3Int> boss = BossEnTablero.CalcularCasillas(centro, 1);

        // Casilla de salida de cada jugador (dentro de los muros del borde)
        Vector3Int[] esquinas =
        {
            new Vector3Int(1, 11, 0),   // J1 arriba izquierda
            new Vector3Int(13, 11, 0),  // J2 arriba derecha
            new Vector3Int(1, 1, 0),    // J3 abajo izquierda
            new Vector3Int(13, 1, 0)    // J4 abajo derecha
        };

        foreach (Vector3Int esquina in esquinas)
            Assert.IsFalse(boss.Contains(esquina), "El Boss tapa la esquina " + esquina);
    }

    [Test]
    public void ConUnJugadorReal_HayTresIAs()
    {
        int antes = GameSettings.HumanPlayers;

        GameSettings.HumanPlayers = 1;
        Assert.AreEqual(3, GameSettings.AIPlayers);

        GameSettings.HumanPlayers = antes;
    }
}
