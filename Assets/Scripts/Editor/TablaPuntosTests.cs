using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Tarjeta #062: nuevo diseño de la tabla de puntos con los power-ups de cada jugador
// Test: se actualiza al ganar puntos y al coger un power-up (modos Diamante y Boss)
public class TablaPuntosTests
{
    private static readonly string[] Colores = { "Rojo", "Amarillo", "Azul", "Verde" };
    private readonly List<Object> creados = new List<Object>();
    private bool eleccionGuardada;
    private GameSettings.PlayerColor[] coloresGuardados;

    [SetUp]
    public void Guardar()
    {
        eleccionGuardada = GameSettings.SettingsChosen;
        coloresGuardados = (GameSettings.PlayerColor[])GameSettings.PlayerColors.Clone();
    }

    [TearDown]
    public void Limpiar()
    {
        for (int i = creados.Count - 1; i >= 0; i--)
            if (creados[i] != null)
                Object.DestroyImmediate(creados[i]);
        creados.Clear();
        Fondos = null;
        Medallas = null;
        GameSettings.SettingsChosen = eleccionGuardada;
        GameSettings.PlayerColors = coloresGuardados;
    }

    [UnityTearDown]
    public IEnumerator SalirDePlay()
    {
        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }

    // ---------- ayudas ----------

    private Sprite Sprite(string nombre)
    {
        Sprite s = UnityEngine.Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f, 4f);
        s.name = nombre;
        if (!Application.isPlaying) creados.Add(s);
        return s;
    }

    private Sprite[] Fondos;
    private Sprite[] Medallas;

    // Crea una tarjeta desactivada, le pone los dibujos y la activa (así su Awake ya los tiene)
    private Sprite corazonLleno, corazonVacio;

    private TarjetaJugador CrearTarjeta(string nombre, GameObject jugador = null, float duracion = 5f,
                                        bool vidas = false)
    {
        if (Fondos == null)
        {
            Fondos = new Sprite[4];
            Medallas = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                Fondos[i] = Sprite("Tarjeta" + Colores[i]);
                Medallas[i] = Sprite("Medalla" + (i + 1));
            }
        }

        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        if (!Application.isPlaying) creados.Add(obj);
        obj.SetActive(false);
        obj.AddComponent<TextMeshProUGUI>();
        TarjetaJugador t = obj.AddComponent<TarjetaJugador>();

        SerializedObject datos = new SerializedObject(t);
        datos.FindProperty("jugador").objectReferenceValue = jugador;
        Lista(datos, "fondoPorColor", Fondos);
        Lista(datos, "medallas", Medallas);
        datos.FindProperty("ranuraVacia").objectReferenceValue = Sprite("RanuraVacia");
        datos.FindProperty("ranuraActiva").objectReferenceValue = Sprite("RanuraActiva");
        datos.FindProperty("ranuraBorde").objectReferenceValue = Sprite("RanuraBorde");
        datos.FindProperty("anilloTiempo").objectReferenceValue = Sprite("AnilloTiempo");
        datos.FindProperty("iconoEscudo").objectReferenceValue = Sprite("escudo");
        datos.FindProperty("iconoBurbujaExtra").objectReferenceValue = Sprite("DobleBomba");
        datos.FindProperty("iconoPatin").objectReferenceValue = Sprite("patin");
        datos.FindProperty("duracionEscudo").floatValue = duracion;
        datos.FindProperty("duracionPatin").floatValue = duracion;
        if (vidas)
        {
            corazonLleno = Sprite("Corazon");
            corazonVacio = Sprite("CorazonVacio");
            datos.FindProperty("mostrarVidas").boolValue = true;
            datos.FindProperty("corazon").objectReferenceValue = corazonLleno;
            datos.FindProperty("corazonVacio").objectReferenceValue = corazonVacio;
            datos.FindProperty("maxVidas").intValue = 3;
        }
        datos.ApplyModifiedPropertiesWithoutUndo();

        obj.SetActive(true);
        if (!Application.isPlaying)
            Llamar(t, "Awake"); // fuera de Play, Unity no llama a Awake solo
        return t;
    }

    private static void Lista(SerializedObject datos, string campo, Sprite[] sprites)
    {
        SerializedProperty p = datos.FindProperty(campo);
        p.arraySize = sprites.Length;
        for (int i = 0; i < sprites.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
    }

    // Espera (frame a frame) hasta que se cumpla la condición, como mucho 'segundos' de reloj real.
    // Así el test no depende de lo rápido que vaya el ordenador.
    private static IEnumerator EsperarHasta(System.Func<bool> condicion, float segundos = 10f)
    {
        float limite = Time.realtimeSinceStartup + segundos;
        while (!condicion() && Time.realtimeSinceStartup < limite)
            yield return null;
    }

    private static object Llamar(object objeto, string metodo, params object[] args)
    {
        MethodInfo m = objeto.GetType().GetMethod(metodo,
            BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
        Assert.IsNotNull(m, "No encuentro el método " + metodo);
        return m.Invoke(objeto, args.Length == 0 ? null : args);
    }

    // ---------- 1. Puntos, medalla y color ----------

    [Test]
    public void Tarjeta_MuestraLosPuntosYLaMedallaDelPuesto()
    {
        GameSettings.SettingsChosen = false;
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test");

        t.Mostrar(0, 32, 1);
        Assert.That(t.Puntos, Is.EqualTo(32));
        StringAssert.StartsWith("32", t.TextoPuntos);
        Assert.That(t.MedallaActual, Is.SameAs(Medallas[0]), "1º puesto: medalla de oro");

        t.Mostrar(0, 17, 3);
        StringAssert.StartsWith("17", t.TextoPuntos);
        Assert.That(t.MedallaActual, Is.SameAs(Medallas[2]), "3º puesto: medalla de bronce");
    }

    [Test]
    public void Tarjeta_TieneElColorYElPersonajeDeSuJugador()
    {
        GameSettings.SettingsChosen = true;
        GameSettings.PlayerColors = new[]
        {
            GameSettings.PlayerColor.Azul, GameSettings.PlayerColor.Verde,
            GameSettings.PlayerColor.Rojo, GameSettings.PlayerColor.Amarillo
        };
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test");

        t.Mostrar(2, 0, 1);
        Assert.That(t.ColorTarjeta, Is.EqualTo(GameSettings.PlayerColor.Rojo));
        Assert.That(t.FondoActual, Is.SameAs(Fondos[0]), "J3 eligió rojo: tarjeta de Flami");
    }

    [Test]
    public void SinPowerUps_LosTresHuecosEstanApagados()
    {
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test");
        Llamar(t, "LateUpdate");

        Assert.IsFalse(t.Encendido(TarjetaJugador.Hueco.Escudo));
        Assert.IsFalse(t.Encendido(TarjetaJugador.Hueco.BurbujaExtra));
        Assert.IsFalse(t.Encendido(TarjetaJugador.Hueco.Patin));
    }

    // ---------- Modo Clásico: vidas ----------

    private static UnityEngine.UI.Image Corazon(TarjetaJugador t, int n)
    {
        Transform c = t.transform.Find("Tarjeta/Corazon" + n);
        Assert.IsNotNull(c, "Falta el corazón " + n);
        return c.GetComponent<UnityEngine.UI.Image>();
    }

    [Test]
    public void Clasico_MuestraLosCorazonesQueLeQuedan()
    {
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test", null, 5f, true);

        t.MostrarVidas(3);
        Assert.That(t.VidasMostradas, Is.EqualTo(3));
        for (int i = 1; i <= 3; i++)
            Assert.That(Corazon(t, i).sprite, Is.SameAs(corazonLleno));

        t.MostrarVidas(2);
        Assert.That(Corazon(t, 1).sprite, Is.SameAs(corazonLleno));
        Assert.That(Corazon(t, 2).sprite, Is.SameAs(corazonLleno));
        Assert.That(Corazon(t, 3).sprite, Is.SameAs(corazonVacio), "Al perder una vida, el 3º corazón se vacía");
        Assert.IsFalse(t.Eliminado);
    }

    [Test]
    public void Clasico_SinVidas_LaTarjetaSePoneKO()
    {
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test", null, 5f, true);
        t.MostrarVidas(3);
        t.MostrarVidas(0);

        Assert.IsTrue(t.Eliminado);
        TMP_Text ko = t.transform.Find("Tarjeta/KO").GetComponent<TMP_Text>();
        Assert.IsTrue(ko.enabled, "Sale K.O. cuando se queda sin vidas");
    }

    [Test]
    public void Clasico_NoEnsenaPuntosNiMedalla()
    {
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test", null, 5f, true);
        t.Mostrar(0, 30, 1);

        Assert.IsFalse(t.transform.Find("Tarjeta/Puntos").GetComponent<TMP_Text>().enabled);
        Assert.IsFalse(t.transform.Find("Tarjeta/Medalla").GetComponent<UnityEngine.UI.Image>().enabled);
    }

    [UnityTest]
    public IEnumerator Clasico_AlRecibirDano_PierdeUnCorazon()
    {
        yield return new EnterPlayMode();

        Scene escena = SceneManager.CreateScene("Vidas_Test");
        SceneManager.SetActiveScene(escena);

        GameObject jugador = new GameObject("Jugador_Test");
        PlayerDamage dano = jugador.AddComponent<PlayerDamage>();

        GameObject canvas = new GameObject("Canvas_Test", typeof(Canvas));
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test", jugador, 5f, true);
        t.transform.SetParent(canvas.transform, false);

        yield return EsperarHasta(() => t.VidasMostradas == 3);
        Assert.That(t.VidasMostradas, Is.EqualTo(3), "Empieza con 3 corazones");

        dano.TakeDamage();
        yield return EsperarHasta(() => t.VidasMostradas == 2);

        Assert.That(t.VidasMostradas, Is.EqualTo(2), "Al recibir daño pierde un corazón");
    }

    // ---------- 2. Se actualiza al ganar puntos ----------

    [Test]
    public void AlGanarPuntos_LasTarjetasSeActualizanYSeOrdenan()
    {
        GameSettings.SettingsChosen = false;

        GameObject obj = new GameObject("Puntos_Test");
        creados.Add(obj);
        PuntosAD puntos = obj.AddComponent<PuntosAD>();
        TablaPuntuaciones tabla = obj.AddComponent<TablaPuntuaciones>();

        TarjetaJugador[] tarjetas = new TarjetaJugador[4];
        SerializedObject datos = new SerializedObject(tabla);
        SerializedProperty textos = datos.FindProperty("textosJugador");
        textos.arraySize = 4;
        for (int i = 0; i < 4; i++)
        {
            tarjetas[i] = CrearTarjeta("TextoJ" + (i + 1) + "_Test");
            textos.GetArrayElementAtIndex(i).objectReferenceValue = tarjetas[i].GetComponent<TMP_Text>();
        }
        datos.FindProperty("puntos").objectReferenceValue = puntos;
        datos.ApplyModifiedPropertiesWithoutUndo();
        Llamar(tabla, "Start");

        // Al empezar: todos con 0 y empatados en el 1º
        for (int i = 0; i < 4; i++)
        {
            Assert.That(tarjetas[i].Puntos, Is.EqualTo(0));
            Assert.That(tarjetas[i].Puesto, Is.EqualTo(1));
        }

        puntos.SumarPunto(1);   // J2 lleva el diamante a su base
        puntos.SumarCristal(0); // J1 coge un cristal

        Assert.That(tarjetas[1].Puntos, Is.EqualTo(15));
        Assert.That(tarjetas[1].Puesto, Is.EqualTo(1), "J2 va primero");
        Assert.That(tarjetas[0].Puntos, Is.EqualTo(PuntosAD.PuntosCristal));
        Assert.That(tarjetas[0].Puesto, Is.EqualTo(2), "J1 va segundo");
        Assert.That(tarjetas[2].Puesto, Is.EqualTo(3), "J3 y J4 empatan en el 3º");
        Assert.That(tarjetas[3].Puesto, Is.EqualTo(3));

        Assert.That(tarjetas[0].GetComponent<TMP_Text>().text, Is.Empty,
            "El texto de antes ya no se ve: lo sustituye la tarjeta");
    }

    // ---------- 3. Se actualiza al coger un power-up ----------

    [UnityTest]
    public IEnumerator AlCogerPowerUps_SeEncienden_YSeApaganAlAcabar()
    {
        yield return new EnterPlayMode();

        Scene escena = SceneManager.CreateScene("TablaPuntos_Test",
            new CreateSceneParameters(LocalPhysicsMode.Physics2D));
        SceneManager.SetActiveScene(escena);

        GameObject jugador = new GameObject("Jugador_Test");
        jugador.AddComponent<BoxCollider2D>();
        jugador.AddComponent<Rigidbody2D>().gravityScale = 0f;
        PlayerMovement movimiento = jugador.AddComponent<PlayerMovement>();
        movimiento.grid = new GameObject("Grid_Test").AddComponent<Grid>();
        movimiento.controls = PlayerMovement.ControlScheme.SoloMando;

        PlayerShieldPowerUps escudo = jugador.AddComponent<PlayerShieldPowerUps>();
        SerializedObject datosEscudo = new SerializedObject(escudo);
        datosEscudo.FindProperty("duracionEscudo").floatValue = 3f;
        datosEscudo.ApplyModifiedPropertiesWithoutUndo();

        PlayerSkatePowerUp patin = jugador.AddComponent<PlayerSkatePowerUp>();
        SerializedObject datosPatin = new SerializedObject(patin);
        datosPatin.FindProperty("duracionPatin").floatValue = 3f;
        datosPatin.ApplyModifiedPropertiesWithoutUndo();

        BombPlacer colocador = jugador.AddComponent<BombPlacer>();
        colocador.usarTeclado = false;
        PlayerExtraBombPowerUp burbujaExtra = jugador.AddComponent<PlayerExtraBombPowerUp>();
        SerializedObject datosColocador = new SerializedObject(colocador);
        datosColocador.FindProperty("grid").objectReferenceValue = movimiento.grid;
        datosColocador.FindProperty("bombPrefab").objectReferenceValue = new GameObject("Burbuja_Test");
        datosColocador.ApplyModifiedPropertiesWithoutUndo();

        GameObject canvas = new GameObject("Canvas_Test", typeof(Canvas));
        TarjetaJugador t = CrearTarjeta("Tarjeta_Test", jugador, 3f);
        t.transform.SetParent(canvas.transform, false);
        yield return null;

        Assert.IsFalse(t.Encendido(TarjetaJugador.Hueco.Escudo));

        // Escudo: se enciende y su anillo de tiempo va bajando
        Assert.IsTrue(escudo.ActivarEscudo());
        yield return EsperarHasta(() => t.Encendido(TarjetaJugador.Hueco.Escudo));
        Assert.IsTrue(t.Encendido(TarjetaJugador.Hueco.Escudo), "Al coger el escudo se enciende");

        yield return EsperarHasta(() => t.TiempoQueQueda(TarjetaJugador.Hueco.Escudo) < 0.99f);
        float queda = t.TiempoQueQueda(TarjetaJugador.Hueco.Escudo);
        Assert.That(queda, Is.GreaterThan(0f).And.LessThan(1f), "El anillo baja con el tiempo");

        // Patín
        Assert.IsTrue(patin.ActivarPatin());
        yield return EsperarHasta(() => t.Encendido(TarjetaJugador.Hueco.Patin));
        Assert.IsTrue(t.Encendido(TarjetaJugador.Hueco.Patin), "Al coger el patín se enciende");

        // Burbuja +1
        Assert.IsTrue(burbujaExtra.RecogerBombaExtra());
        yield return EsperarHasta(() => t.Encendido(TarjetaJugador.Hueco.BurbujaExtra));
        Assert.IsTrue(t.Encendido(TarjetaJugador.Hueco.BurbujaExtra), "Al coger la burbuja +1 se enciende");

        // Al acabar el tiempo, el escudo y el patín se apagan (como mucho 30 s de reloj real)
        yield return EsperarHasta(() => !t.Encendido(TarjetaJugador.Hueco.Escudo) &&
                                        !t.Encendido(TarjetaJugador.Hueco.Patin), 30f);

        Assert.IsFalse(t.Encendido(TarjetaJugador.Hueco.Escudo), "Se apaga al acabar el escudo");
        Assert.IsFalse(t.Encendido(TarjetaJugador.Hueco.Patin), "Se apaga al acabar el patín");
    }

    // ---------- 4. Montado en las escenas de Diamante y Boss ----------

    [TestCase("Assets/Scenes/TableroAD.unity", false)]
    [TestCase("Assets/Scenes/TableroBoss.unity", false)]
    [TestCase("Assets/Scenes/Tablero.unity", true)]
    public void EnLaEscena_LasCuatroTarjetasEstanMontadas(string ruta, bool clasico)
    {
        Scene escena = SceneManager.GetSceneByPath(ruta);
        bool abierta = false;
        if (!escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
            abierta = true;
        }

        try
        {
            List<TarjetaJugador> tarjetas = new List<TarjetaJugador>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
                tarjetas.AddRange(raiz.GetComponentsInChildren<TarjetaJugador>(true));

            Assert.That(tarjetas.Count, Is.EqualTo(4), escena.name + (clasico
                ? ": tiene que haber 4 tarjetas (en el Heart2 de cada GameHUD)"
                : ": tiene que haber 4 tarjetas (TextoJ1...TextoJ4)"));

            foreach (TarjetaJugador t in tarjetas)
            {
                SerializedObject d = new SerializedObject(t);
                string donde = escena.name + " / " + t.name + ": ";

                SerializedProperty fondos = d.FindProperty("fondoPorColor");
                Assert.That(fondos.arraySize, Is.EqualTo(4), donde + "Fondo Por Color tiene que tener 4");
                for (int i = 0; i < 4; i++)
                {
                    Object s = fondos.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsNotNull(s, donde + "falta el fondo " + Colores[i]);
                    StringAssert.Contains(Colores[i], s.name, donde + "en la posición " + i + " va Tarjeta" + Colores[i]);
                }

                SerializedProperty medallas = d.FindProperty("medallas");
                if (!clasico)
                {
                    Assert.That(medallas.arraySize, Is.EqualTo(4), donde + "Medallas tiene que tener 4");
                    for (int i = 0; i < 4; i++)
                        Assert.IsNotNull(medallas.GetArrayElementAtIndex(i).objectReferenceValue, donde + "falta la medalla " + (i + 1));
                }

                foreach (string campo in new[] { "ranuraVacia", "ranuraActiva", "ranuraBorde", "anilloTiempo",
                                                 "iconoEscudo", "iconoBurbujaExtra", "iconoPatin" })
                    Assert.IsNotNull(d.FindProperty(campo).objectReferenceValue, donde + "falta " + campo);

                Assert.That(d.FindProperty("mostrarVidas").boolValue, Is.EqualTo(clasico),
                    clasico ? donde + "en el Clásico hay que marcar Mostrar Vidas"
                            : donde + "en este modo Mostrar Vidas va desmarcado");
                if (clasico)
                {
                    Assert.IsNotNull(d.FindProperty("corazon").objectReferenceValue, donde + "falta el Corazon");
                    Assert.IsNotNull(d.FindProperty("corazonVacio").objectReferenceValue, donde + "falta el CorazonVacio");
                }
            }
        }
        finally
        {
            if (abierta)
                EditorSceneManager.CloseScene(escena, true);
        }
    }
}
