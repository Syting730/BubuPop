using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Tarjeta: Arte del diamante y los cristales (modo Asalto al Diamante)
// Test: el diamante se ve siempre, en el centro y encima del jugador
public class DiamanteArteTests
{
    private const float Casilla = 1f;

    private readonly List<Object> creados = new List<Object>();

    private Tilemap suelo;
    private Diamante diamante;
    private SpriteRenderer cuadrado;
    private SpriteRenderer dibujo;
    private SpriteRenderer halo;
    private SpriteRenderer pedestal;
    private BoxCollider2D zona;

    private T Nuevo<T>(T obj) where T : Object
    {
        creados.Add(obj);
        return obj;
    }

    [TearDown]
    public void Limpiar()
    {
        for (int i = creados.Count - 1; i >= 0; i--)
        {
            if (creados[i] != null)
                Object.DestroyImmediate(creados[i]);
        }

        creados.Clear();
    }

    // Sprite de 1x1 unidad
    private Sprite SpriteDePrueba()
    {
        Sprite s = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return Nuevo(s);
    }

    // Tablero de 5x5 lejos del origen, para no chocar con nada de la escena abierta
    private Tilemap CrearTablero(string nombre)
    {
        GameObject grid = Nuevo(new GameObject("Grid_Test"));
        grid.transform.position = new Vector3(1000f, 1000f, 0f);
        grid.AddComponent<Grid>().cellSize = new Vector3(Casilla, Casilla, 0f);

        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(grid.transform, false);
        Tilemap mapa = obj.AddComponent<Tilemap>();
        obj.AddComponent<TilemapRenderer>();
        return mapa;
    }

    private void Rellenar(Tilemap mapa)
    {
        Tile tile = Nuevo(ScriptableObject.CreateInstance<Tile>());
        for (int x = 0; x < 5; x++)
            for (int y = 0; y < 5; y++)
                mapa.SetTile(new Vector3Int(x, y, 0), tile);
    }

    private void CrearDiamante()
    {
        suelo = CrearTablero("Suelo_Test");
        Rellenar(suelo);

        GameObject obj = Nuevo(new GameObject("Diamante_Test"));
        // Como en la escena: girado 45°, a escala 0.6 y con su zona de 1x1
        obj.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
        obj.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        zona = obj.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        cuadrado = obj.AddComponent<SpriteRenderer>(); // el cuadrado azul de antes
        cuadrado.sprite = SpriteDePrueba();

        GameObject d = new GameObject("Dibujo");
        d.transform.SetParent(obj.transform, false);
        dibujo = d.AddComponent<SpriteRenderer>();
        dibujo.sprite = SpriteDePrueba();

        GameObject h = new GameObject("Halo");
        h.transform.SetParent(d.transform, false);
        halo = h.AddComponent<SpriteRenderer>();
        halo.sprite = SpriteDePrueba();

        GameObject p = Nuevo(new GameObject("Pedestal_Test"));
        pedestal = p.AddComponent<SpriteRenderer>();
        pedestal.sprite = SpriteDePrueba();

        diamante = obj.AddComponent<Diamante>();
        SerializedObject datos = new SerializedObject(diamante);
        datos.FindProperty("suelo").objectReferenceValue = suelo;
        datos.FindProperty("dibujo").objectReferenceValue = dibujo;
        datos.FindProperty("pedestal").objectReferenceValue = pedestal;
        datos.ApplyModifiedPropertiesWithoutUndo();

        Llamar(diamante, "Start");
    }

    private float Valor(string campo)
    {
        return new SerializedObject(diamante).FindProperty(campo).floatValue;
    }

    private int Orden(string campo)
    {
        return new SerializedObject(diamante).FindProperty(campo).intValue;
    }

    private static float AnchoVisible(SpriteRenderer sr)
    {
        return sr.sprite.bounds.size.x * sr.transform.lossyScale.x;
    }

    private PlayerMovement CrearJugador(Vector3 posicion)
    {
        GameObject j = Nuevo(new GameObject("Jugador_Test"));
        j.transform.position = posicion;
        SpriteRenderer sr = j.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 3;
        return j.AddComponent<PlayerMovement>();
    }

    // ---------------------------------------------------------------------

    [Test]
    public void Centro_SeVeGrandeSobreElPedestal()
    {
        CrearDiamante();

        Assert.That(diamante.AspectoActual, Is.EqualTo(Diamante.Aspecto.Centro));
        Assert.IsTrue(dibujo.enabled, "El diamante tiene que verse");
        Assert.IsFalse(cuadrado.enabled, "El cuadrado azul de antes ya no debe verse");

        Assert.That(AnchoVisible(dibujo), Is.EqualTo(Valor("anchoCentro") * Casilla).Within(0.01f));
        Assert.That(dibujo.transform.position.y, Is.GreaterThan(diamante.PosicionCentro.y),
            "En el centro el diamante va encima del pedestal");

        Assert.That(pedestal.transform.position.x, Is.EqualTo(diamante.PosicionCentro.x).Within(0.01f));
        Assert.That(pedestal.transform.position.y, Is.LessThan(dibujo.transform.position.y));
        Assert.That(pedestal.sortingOrder, Is.LessThan(dibujo.sortingOrder),
            "El pedestal se dibuja detrás del diamante");
        Assert.That(halo.sortingOrder, Is.LessThan(dibujo.sortingOrder),
            "El halo se dibuja detrás del diamante");
    }

    [Test]
    public void Centro_CabeEnSuCasilla()
    {
        CrearDiamante();

        Assert.That(AnchoVisible(dibujo), Is.LessThanOrEqualTo(Casilla));
        Assert.That(AnchoVisible(pedestal), Is.LessThanOrEqualTo(Casilla));
    }

    [Test]
    public void Llevado_SeVePequenoEncimaDelJugador()
    {
        CrearDiamante();
        float anchoEnCentro = AnchoVisible(dibujo);

        PlayerMovement jugador = CrearJugador(diamante.PosicionCentro + Vector3.right * 2f);
        Llamar(diamante, "Coger", jugador);
        Llamar(diamante, "Update");
        diamante.ActualizarAspecto();

        Assert.That(diamante.AspectoActual, Is.EqualTo(Diamante.Aspecto.Llevado));
        Assert.IsTrue(dibujo.enabled, "El diamante tiene que verse mientras lo llevan");
        Assert.That(AnchoVisible(dibujo), Is.EqualTo(Valor("anchoLlevado") * Casilla).Within(0.01f));
        Assert.That(AnchoVisible(dibujo), Is.LessThan(anchoEnCentro), "Llevado es más pequeño que en el centro");

        Assert.That(dibujo.transform.position.y, Is.GreaterThan(jugador.transform.position.y),
            "El diamante va encima de la cabeza del jugador");
        Assert.That(dibujo.transform.position.x, Is.EqualTo(jugador.transform.position.x).Within(0.01f));
        Assert.That(dibujo.sortingOrder,
            Is.GreaterThan(jugador.GetComponent<SpriteRenderer>().sortingOrder),
            "El diamante se dibuja por delante del jugador");
    }

    [Test]
    public void Soltado_SeQuedaEnElSueloYSeVe()
    {
        CrearDiamante();

        PlayerMovement jugador = CrearJugador(diamante.PosicionCentro + Vector3.right * 2f);
        Llamar(diamante, "Coger", jugador);
        Llamar(diamante, "Update");
        diamante.SoltarEnSuelo();
        diamante.ActualizarAspecto();

        Assert.That(diamante.AspectoActual, Is.EqualTo(Diamante.Aspecto.Suelo));
        Assert.IsTrue(dibujo.enabled);
        Assert.That(AnchoVisible(dibujo), Is.EqualTo(Valor("anchoSuelo") * Casilla).Within(0.01f));
        Assert.That(dibujo.sortingOrder, Is.EqualTo(Orden("ordenEnSuelo")));
    }

    [Test]
    public void Reaparece_SinQueVuelvaElCuadradoViejo()
    {
        CrearDiamante();

        Llamar(diamante, "Mostrar", false);
        Assert.IsFalse(dibujo.enabled);

        Llamar(diamante, "Mostrar", true);
        Assert.IsTrue(dibujo.enabled, "Al reaparecer el diamante se vuelve a ver");
        Assert.IsTrue(halo.enabled);
        Assert.IsFalse(cuadrado.enabled, "El cuadrado de antes no vuelve a salir");
    }

    [Test]
    public void Cristales_UsanElDibujoNuevo()
    {
        Tilemap sueloCristales = CrearTablero("Suelo_Cristales_Test");
        Rellenar(sueloCristales);
        Tilemap muros = CrearTablero("Muros_Test");
        Tilemap obstaculos = CrearTablero("Obstaculos_Test");

        Sprite dibujoCristal = SpriteDePrueba();

        GameObject obj = Nuevo(new GameObject("GeneradorCristales_Test"));
        GeneradorCristales generador = obj.AddComponent<GeneradorCristales>();
        SerializedObject datos = new SerializedObject(generador);
        datos.FindProperty("suelo").objectReferenceValue = sueloCristales;
        datos.FindProperty("murosFijos").objectReferenceValue = muros;
        datos.FindProperty("obstaculos").objectReferenceValue = obstaculos;
        datos.FindProperty("spriteCristal").objectReferenceValue = dibujoCristal;
        datos.FindProperty("tamano").floatValue = 0.45f;
        datos.ApplyModifiedPropertiesWithoutUndo();

        Llamar(generador, "Start");
        Llamar(generador, "CrearCristal");

        List<Cristal> lista = (List<Cristal>)typeof(GeneradorCristales)
            .GetField("cristales", BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(generador);

        Assert.That(lista.Count, Is.EqualTo(1), "Tiene que aparecer un cristal");
        GameObject cristal = Nuevo(lista[0].gameObject);

        SpriteRenderer sr = cristal.GetComponent<SpriteRenderer>();
        Assert.That(sr.sprite, Is.SameAs(dibujoCristal));
        Assert.That(sr.color, Is.EqualTo(Color.white));
        Assert.That(cristal.transform.rotation, Is.EqualTo(Quaternion.identity), "El cristal va derecho");
        Assert.That(AnchoVisible(sr), Is.EqualTo(0.45f * Casilla).Within(0.01f), "Pequeño: menos de media casilla");
        Assert.IsNotNull(cristal.GetComponent<BrilloPulso>(), "El cristal brilla");
        Assert.IsTrue(cristal.GetComponent<BoxCollider2D>().isTrigger, "Se puede coger pasando por encima");
    }

    [Test]
    public void SiempreDerecho_EnElCentroYLlevado()
    {
        CrearDiamante();
        Assert.That(Quaternion.Angle(dibujo.transform.rotation, Quaternion.identity), Is.LessThan(0.1f),
            "En el centro el diamante no puede salir torcido");

        PlayerMovement jugador = CrearJugador(diamante.PosicionCentro + Vector3.right * 2f);
        Llamar(diamante, "Coger", jugador);
        Llamar(diamante, "Update");
        diamante.ActualizarAspecto();

        Assert.That(Quaternion.Angle(dibujo.transform.rotation, Quaternion.identity), Is.LessThan(0.1f),
            "Llevado por el jugador tampoco puede salir torcido");
    }

    [Test]
    public void Pedestal_NoSePuedeAtravesar()
    {
        CrearDiamante();

        BoxCollider2D muro = pedestal.GetComponent<BoxCollider2D>();
        Assert.IsNotNull(muro, "El pedestal necesita un muro");
        Assert.IsTrue(muro.enabled);
        Assert.IsFalse(muro.isTrigger, "El muro no puede ser un trigger, si no se atraviesa");

        Vector2 tam = Vector2.Scale(muro.size, (Vector2)pedestal.transform.lossyScale);
        Assert.That(tam.x, Is.EqualTo(Casilla).Within(0.05f), "El muro ocupa la casilla entera");
        Assert.That(tam.y, Is.EqualTo(Casilla).Within(0.05f));

        Vector2 centroMuro = (Vector2)pedestal.transform.position +
                             Vector2.Scale(muro.offset, (Vector2)pedestal.transform.lossyScale);
        Assert.That(Vector2.Distance(centroMuro, diamante.PosicionCentro), Is.LessThan(0.01f),
            "El muro está justo en la casilla central");

        Assert.IsTrue(diamante.BloqueaCasilla(diamante.CeldaCentro), "La IA no puede pisar el pedestal");
        Assert.IsFalse(diamante.BloqueaCasilla(diamante.CeldaCentro + Vector3Int.right));
    }

    [Test]
    public void Centro_SeCogeDesdeLaCasillaDeAlLado()
    {
        CrearDiamante();

        float zonaEnCentro = zona.size.x * Mathf.Abs(zona.transform.lossyScale.x);
        Assert.That(zonaEnCentro, Is.GreaterThan(1.2f * Casilla),
            "La zona para cogerlo tiene que llegar a las casillas de al lado");

        PlayerMovement jugador = CrearJugador(diamante.PosicionCentro + Vector3.right * 2f);
        Llamar(diamante, "Coger", jugador);
        Llamar(diamante, "Update");
        diamante.ActualizarAspecto();

        float zonaLlevado = zona.size.x * Mathf.Abs(zona.transform.lossyScale.x);
        Assert.That(zonaLlevado, Is.LessThan(zonaEnCentro), "Llevado vuelve a su zona normal");
    }

    [Test]
    public void Cristales_NoSalenEncimaDelPedestal()
    {
        CrearDiamante();
        Tilemap muros = CrearTablero("Muros_Test");
        Tilemap obstaculos = CrearTablero("Obstaculos_Test");

        GameObject obj = Nuevo(new GameObject("GeneradorCristales_Test"));
        GeneradorCristales generador = obj.AddComponent<GeneradorCristales>();
        SerializedObject datos = new SerializedObject(generador);
        datos.FindProperty("suelo").objectReferenceValue = suelo;
        datos.FindProperty("murosFijos").objectReferenceValue = muros;
        datos.FindProperty("obstaculos").objectReferenceValue = obstaculos;
        datos.FindProperty("diamante").objectReferenceValue = diamante;
        datos.ApplyModifiedPropertiesWithoutUndo();
        Llamar(generador, "Start");

        MethodInfo libre = typeof(GeneradorCristales).GetMethod("CasillaLibre",
            BindingFlags.NonPublic | BindingFlags.Instance);

        bool enPedestal = (bool)libre.Invoke(generador, new object[] { diamante.CeldaCentro });
        Assert.IsFalse(enPedestal, "No puede salir un cristal encima del pedestal");

        // Aunque alguien se lleve el diamante, el pedestal sigue ahí
        PlayerMovement jugador = CrearJugador(diamante.PosicionCentro + Vector3.right * 2f);
        Llamar(diamante, "Coger", jugador);
        Llamar(diamante, "Update");

        enPedestal = (bool)libre.Invoke(generador, new object[] { diamante.CeldaCentro });
        Assert.IsFalse(enPedestal, "Con el pedestal vacío tampoco salen cristales encima");
    }

    // ---------------------------------------------------------------------

    private static void Llamar(object objeto, string metodo, params object[] args)
    {
        MethodInfo m = objeto.GetType().GetMethod(metodo,
            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(m, "No encuentro el método " + metodo);
        m.Invoke(objeto, args.Length == 0 ? null : args);
    }
}
