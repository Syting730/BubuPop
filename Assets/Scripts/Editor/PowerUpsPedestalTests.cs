using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Modo Diamante: los power-ups no pueden aparecer encima del pedestal
// (no se podrían coger nunca, porque el pedestal no se puede pisar)
public class PowerUpsPedestalTests
{
    private readonly List<Object> creados = new List<Object>();
    private Grid grid;
    private Tilemap suelo;
    private Diamante diamante;
    private PowerUpSpawner spawner;

    [TearDown]
    public void Limpiar()
    {
        for (int i = creados.Count - 1; i >= 0; i--)
            if (creados[i] != null)
                Object.DestroyImmediate(creados[i]);
        creados.Clear();
    }

    private T Nuevo<T>(T obj) where T : Object
    {
        creados.Add(obj);
        return obj;
    }

    private Sprite SpriteDePrueba()
    {
        return Nuevo(Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f));
    }

    private Tilemap CrearMapa(string nombre)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(grid.transform, false);
        obj.AddComponent<TilemapRenderer>();
        return obj.GetComponent<Tilemap>();
    }

    // Tablero de 5x5 lejos del origen, con el diamante y su pedestal en el centro
    private void Preparar()
    {
        GameObject g = Nuevo(new GameObject("Grid_Test"));
        g.transform.position = new Vector3(2000f, 2000f, 0f);
        grid = g.AddComponent<Grid>();
        grid.cellSize = Vector3.one;

        suelo = CrearMapa("Suelo_Test");
        Tilemap muros = CrearMapa("Muros_Test");
        Tilemap obstaculos = CrearMapa("Obstaculos_Test");

        Tile tile = Nuevo(ScriptableObject.CreateInstance<Tile>());
        for (int x = 0; x < 5; x++)
            for (int y = 0; y < 5; y++)
                suelo.SetTile(new Vector3Int(x, y, 0), tile);

        // Diamante con pedestal
        GameObject d = Nuevo(new GameObject("Diamante_Test"));
        d.AddComponent<BoxCollider2D>().isTrigger = true;
        GameObject dib = new GameObject("Dibujo");
        dib.transform.SetParent(d.transform, false);
        SpriteRenderer dibujo = dib.AddComponent<SpriteRenderer>();
        dibujo.sprite = SpriteDePrueba();
        SpriteRenderer pedestal = Nuevo(new GameObject("Pedestal_Test")).AddComponent<SpriteRenderer>();
        pedestal.sprite = SpriteDePrueba();

        diamante = d.AddComponent<Diamante>();
        SerializedObject datosD = new SerializedObject(diamante);
        datosD.FindProperty("suelo").objectReferenceValue = suelo;
        datosD.FindProperty("dibujo").objectReferenceValue = dibujo;
        datosD.FindProperty("pedestal").objectReferenceValue = pedestal;
        datosD.ApplyModifiedPropertiesWithoutUndo();
        Llamar(diamante, "Start");

        // Spawner de power-ups
        GameObject prefab = Nuevo(new GameObject("PowerUp_Test"));
        spawner = Nuevo(new GameObject("Spawner_Test")).AddComponent<PowerUpSpawner>();
        SerializedObject datosS = new SerializedObject(spawner);
        datosS.FindProperty("prefabPowerUp").objectReferenceValue = prefab;
        datosS.FindProperty("grid").objectReferenceValue = grid;
        datosS.FindProperty("suelo").objectReferenceValue = suelo;
        datosS.FindProperty("murosFijos").objectReferenceValue = muros;
        datosS.FindProperty("obstaculosDestructibles").objectReferenceValue = obstaculos;
        datosS.FindProperty("diamante").objectReferenceValue = diamante;
        datosS.ApplyModifiedPropertiesWithoutUndo();
        Llamar(spawner, "Start");
    }

    [Test]
    public void LaCasillaDelPedestal_NoEstaDisponible()
    {
        Preparar();

        Assert.IsFalse((bool)Llamar(spawner, "CasillaDisponible", diamante.CeldaCentro),
            "En el pedestal no puede salir un power-up");
        Assert.IsTrue((bool)Llamar(spawner, "CasillaDisponible", new Vector3Int(0, 0, 0)),
            "En una casilla normal sí puede salir");
    }

    [Test]
    public void NingunPowerUp_SaleEncimaDelPedestal()
    {
        Preparar();

        List<GameObject> activos = (List<GameObject>)typeof(PowerUpSpawner)
            .GetField("powerUpsActivos", BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(spawner);

        for (int i = 0; i < 60; i++)
            Llamar(spawner, "CrearPowerUpEnCasillaAleatoria");

        Assert.That(activos.Count, Is.GreaterThan(0));
        foreach (GameObject p in activos)
        {
            Nuevo(p);
            Assert.That(grid.WorldToCell(p.transform.position), Is.Not.EqualTo(diamante.CeldaCentro),
                "Ha salido un power-up encima del pedestal");
        }
    }

    private static object Llamar(object objeto, string metodo, params object[] args)
    {
        MethodInfo m = objeto.GetType().GetMethod(metodo,
            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(m, "No encuentro el método " + metodo);
        return m.Invoke(objeto, args.Length == 0 ? null : args);
    }
}
