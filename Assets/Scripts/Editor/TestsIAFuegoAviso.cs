using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

// Tests de las tarjetas de Fei:
//   Lab2 - IA                 -> tras poner una burbuja, la IA sale de su alcance
//   Lab3 - MB - Aviso suelo   -> ningún ataque sale sin aviso previo
//   Lab3 - MB - Fuego         -> el fuego solo cae en casillas avisadas
//

public class TestsIAFuegoAviso
{
    private GameObject gridObj;
    private GameObject avisoObj;
    private Tilemap muros;
    private Tilemap obstaculos;
    private Tile tile;

    // Velocidad de la IA en casillas por segundo (speed 5 × factorVelocidad 0,6)
    private const float VelocidadIA = 5f * 0.6f;
    private const float TiempoExplosion = 2f;

    [SetUp]
    public void Preparar()
    {
        gridObj = new GameObject("Grid");
        gridObj.AddComponent<Grid>();
        muros = CrearTilemap("MurosFijos");
        obstaculos = CrearTilemap("ObstaculosDestructibles");
        tile = ScriptableObject.CreateInstance<Tile>();
    }

    [TearDown]
    public void Limpiar()
    {
        Object.DestroyImmediate(gridObj);
        if (avisoObj != null)
            Object.DestroyImmediate(avisoObj);
        Object.DestroyImmediate(tile);
    }

    // Lab2 - IA
    [Test]
    public void IA_TrasPonerBurbuja_SaleDeSuAlcanceAntesDeQueExplote()
    {
        Sala(5);
        Vector3Int burbuja = Vector3Int.zero;

        int pasos = SimularHuida(burbuja, burbuja);

        Assert.Less(pasos / VelocidadIA, TiempoExplosion,
            "La IA tarda demasiado en salir del alcance (" + pasos + " pasos)");
    }

    [Test]
    public void IA_EnUnPasilloRecto_SeAlejaMasQueElAlcance()
    {
        // Pasillo horizontal de una casilla de ancho, sin giros
        for (int x = -6; x <= 6; x++)
        {
            Muro(x, 1);
            Muro(x, -1);
        }
        Muro(-6, 0);
        Muro(6, 0);

        Vector3Int burbuja = Vector3Int.zero;
        int pasos = SimularHuida(burbuja, burbuja);

        Assert.AreEqual(3, pasos, "Con alcance 2 tiene que alejarse 3 casillas");
        Assert.Less(pasos / VelocidadIA, TiempoExplosion);
    }

    [Test]
    public void IA_HuyePorElCaminoMasCorto()
    {
        // Burbuja a la izquierda de la IA: lo más rápido es girar, no retroceder
        Sala(5);
        Vector3Int burbuja = new Vector3Int(-1, 0, 0);
        Vector3Int ia = Vector3Int.zero;

        int pasos = SimularHuida(burbuja, ia);

        Assert.AreEqual(1, pasos, "Desde (0,0) basta un paso en vertical para salir");
    }

    [Test]
    public void IA_SinSalida_NoSeMueve()
    {
        // La IA encerrada entre muros: no hay casilla segura
        Muro(1, 0); Muro(-1, 0); Muro(0, 1); Muro(0, -1);
        HashSet<Vector3Int> peligro = IA.CruzExplosion(Vector3Int.zero, 2, muros, obstaculos);

        Vector3Int paso = IA.PasoDeHuida(Vector3Int.zero, Libre, peligro);

        Assert.AreEqual(Vector3Int.zero, paso);
    }

    [Test]
    public void IA_LaCruzSeParaEnMurosYObstaculos()
    {
        Muro(2, 0);                                            // a la derecha, muro a 2
        obstaculos.SetTile(new Vector3Int(-1, 0, 0), tile);    // a la izquierda, obstáculo a 1

        HashSet<Vector3Int> cruz = IA.CruzExplosion(Vector3Int.zero, 2, muros, obstaculos);

        Assert.IsTrue(cruz.Contains(new Vector3Int(1, 0, 0)));
        Assert.IsFalse(cruz.Contains(new Vector3Int(2, 0, 0)), "El muro para la explosión");
        Assert.IsTrue(cruz.Contains(new Vector3Int(-1, 0, 0)), "El obstáculo se rompe");
        Assert.IsFalse(cruz.Contains(new Vector3Int(-2, 0, 0)), "Pero la explosión no pasa detrás");
    }

    // Lab3 - MB - Aviso en el suelo
    [Test]
    public void Aviso_DuraUnSegundo()
    {
        AvisoSuelo aviso = CrearAviso();
        Assert.AreEqual(1f, aviso.Duracion, 0.001f);
    }

    [Test]
    public void Aviso_LaCasillaEstaAvisadaDesdeElPrincipioHastaQueTerminaElAtaque()
    {
        AvisoSuelo aviso = CrearAviso();
        List<Vector3Int> casillas = new List<Vector3Int> { new Vector3Int(1, 0, 0) };

        Assert.IsFalse(aviso.EstaAvisada(casillas[0]), "Antes del aviso");

        IEnumerator avisar = aviso.Avisar(casillas);
        avisar.MoveNext();   // empieza el aviso (suelo en rojo)
        Assert.IsTrue(aviso.EstaAvisada(casillas[0]), "Al empezar el aviso");

        avisar.MoveNext();   // pasa el segundo: llega el ataque
        Assert.IsTrue(aviso.EstaAvisada(casillas[0]), "Durante el ataque");

        aviso.QuitarAviso(casillas);
        Assert.IsFalse(aviso.EstaAvisada(casillas[0]), "Al terminar el ataque");
    }

    [Test]
    public void Aviso_DosAtaquesEnLaMismaCasilla_SigueAvisadaHastaQueTerminanLosDos()
    {
        AvisoSuelo aviso = CrearAviso();
        List<Vector3Int> casillas = new List<Vector3Int> { new Vector3Int(1, 0, 0) };

        aviso.Avisar(casillas).MoveNext();   // fuego
        aviso.Avisar(casillas).MoveNext();   // erupción

        aviso.QuitarAviso(casillas);
        Assert.IsTrue(aviso.EstaAvisada(casillas[0]), "Aún queda un ataque");

        aviso.QuitarAviso(casillas);
        Assert.IsFalse(aviso.EstaAvisada(casillas[0]));
    }

    // Lab3 - MB - Fuego
    [Test]
    public void Fuego_LaCruzLlegaHastaLosMuros()
    {
        Sala(3);   // muros a 3 casillas: 2 casillas de fuego por lado

        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        Assert.AreEqual(8, fuego.Count);
        CollectionAssert.DoesNotContain(fuego, new Vector3Int(3, 0, 0), "El muro para el fuego");
        CollectionAssert.DoesNotContain(fuego, Vector3Int.zero, "El volcán no se quema");
    }

    [Test]
    public void Fuego_LosObstaculosParanElFuego()
    {
        Sala(5);
        obstaculos.SetTile(new Vector3Int(2, 0, 0), tile);

        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        Assert.Contains(new Vector3Int(1, 0, 0), fuego);
        CollectionAssert.DoesNotContain(fuego, new Vector3Int(2, 0, 0));
        CollectionAssert.DoesNotContain(fuego, new Vector3Int(3, 0, 0));
    }

    [Test]
    public void Fuego_SaleDesdeElBordeDeUnVolcanGrande()
    {
        Sala(5);

        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 1, muros, obstaculos);

        CollectionAssert.DoesNotContain(fuego, new Vector3Int(1, 0, 0), "Es parte del volcán");
        Assert.Contains(new Vector3Int(2, 0, 0), fuego);
    }

    [Test]
    public void Fuego_SoloQuemaEnCasillasAvisadas()
    {
        Sala(3);
        AvisoSuelo aviso = CrearAviso();
        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        // Sin aviso no quema nada
        foreach (Vector3Int c in fuego)
            Assert.IsFalse(Fuego.Quema(c, fuego, aviso), "Quema sin aviso en " + c);

        // Con el aviso puesto quema toda la cruz
        aviso.Avisar(fuego).MoveNext();
        foreach (Vector3Int c in fuego)
            Assert.IsTrue(Fuego.Quema(c, fuego, aviso), "No quema en " + c);

        // Fuera de la cruz nunca quema
        Assert.IsFalse(Fuego.Quema(new Vector3Int(1, 1, 0), fuego, aviso));
    }


    // Utilidades
    private Tilemap CrearTilemap(string nombre)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(gridObj.transform);
        return obj.AddComponent<Tilemap>();
    }

    private AvisoSuelo CrearAviso()
    {
        avisoObj = new GameObject("AvisoSuelo");
        return avisoObj.AddComponent<AvisoSuelo>();
    }

    private void Muro(int x, int y)
    {
        muros.SetTile(new Vector3Int(x, y, 0), tile);
    }

    // Sala cuadrada cerrada por muros a 'borde' casillas del centro
    private void Sala(int borde)
    {
        for (int i = -borde; i <= borde; i++)
        {
            Muro(i, borde); Muro(i, -borde);
            Muro(borde, i); Muro(-borde, i);
        }
    }

    private bool Libre(Vector3Int c)
    {
        return !muros.HasTile(c) && !obstaculos.HasTile(c);
    }

    // Mueve la IA paso a paso con PasoDeHuida hasta que está a salvo.
    // Devuelve cuántos pasos ha dado.
    private int SimularHuida(Vector3Int burbuja, Vector3Int inicio)
    {
        HashSet<Vector3Int> peligro = IA.CruzExplosion(burbuja, 2, muros, obstaculos);
        System.Func<Vector3Int, bool> libre = c => Libre(c) && c != burbuja;

        Vector3Int ia = inicio;
        int pasos = 0;

        while (peligro.Contains(ia))
        {
            Vector3Int paso = IA.PasoDeHuida(ia, libre, peligro);
            Assert.AreNotEqual(Vector3Int.zero, paso, "La IA no encuentra salida desde " + ia);

            ia += paso;
            pasos++;
            Assert.Less(pasos, 20, "La IA da vueltas sin salir del peligro");
        }

        Assert.IsFalse(peligro.Contains(ia), "La IA sigue en el alcance");
        return pasos;
    }
}
