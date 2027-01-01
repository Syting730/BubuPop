using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Tarjeta #076: desde el menu se puede ir a cada pantalla y volver sin quedarse atascado,
// el boton "Salir" pregunta antes de cerrar el juego y las flechas van en linea recta
public class BotonesMenuTests
{
    private const string Escena = "Assets/Scenes/Menu inicio.unity";
    private int tutorialVisto;

    [UnityTearDown]
    public IEnumerator Quitar()
    {
        PlayerPrefs.SetInt("TutorialVisto", tutorialVisto);   // el test no cambia lo que ha visto el jugador
        if (Application.isPlaying)
            yield return new ExitPlayMode();
    }

    // Se llama justo despues de "yield return new EnterPlayMode()" en el propio test
    // (dentro de otra funcion el EnterPlayMode no lo espera el Test Runner)
    private IEnumerator AbrirMenu()
    {
        float espera = Time.realtimeSinceStartup + 10f;
        while (!Application.isPlaying && Time.realtimeSinceStartup < espera)
            yield return null;
        Assert.IsTrue(Application.isPlaying, "el juego está en Play");
        // En los tests de EditMode "yield return" de la carga no espera: se espera a mano
        AsyncOperation carga = EditorSceneManager.LoadSceneAsyncInPlayMode(Escena, new LoadSceneParameters(LoadSceneMode.Single));
        float limite = Time.realtimeSinceStartup + 10f;
        while ((carga == null || !carga.isDone || Object.FindFirstObjectByType<MenuInicio>() == null) &&
               Time.realtimeSinceStartup < limite)
            yield return null;
        // unos frames para que MenuInicio haga su Start (crea Salir, Volver, etc.)
        for (int i = 0; i < 5; i++)
            yield return null;
    }

    private static MenuInicio Menu()
    {
        MenuInicio menu = Object.FindFirstObjectByType<MenuInicio>();
        Assert.IsNotNull(menu, "en la escena del menú está MenuInicio");
        IntroMenu intro = menu.GetComponent<IntroMenu>();
        if (intro != null)
            intro.Terminar();   // sin esperar a la entrada animada
        return menu;
    }

    private static GameObject Panel(MenuInicio menu, string campo)
    {
        FieldInfo f = typeof(MenuInicio).GetField(campo, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(f, "MenuInicio tiene " + campo);
        return (GameObject)f.GetValue(menu);
    }

    [UnityTest]
    public IEnumerator SeVaYSeVuelveDeCadaPantalla()
    {
        tutorialVisto = PlayerPrefs.GetInt("TutorialVisto", 0);
        yield return new EnterPlayMode();
        yield return AbrirMenu();
        MenuInicio menu = Menu();
        GameObject principal = Panel(menu, "panelPrincipal");
        Assert.IsTrue(principal.activeSelf, "empieza en el menú principal");

        string[] pantallas = { "panelModo", "panelJugadores", "panelPersonaje", "panelTutorial" };
        for (int i = 0; i < pantallas.Length; i++)
        {
            if (i == 0) menu.AbrirModo();
            else if (i == 1) menu.AbrirJugadores();
            else if (i == 2) menu.AbrirPersonaje();
            else menu.AbrirTutorial();
            yield return null;

            Assert.IsTrue(Panel(menu, pantallas[i]).activeSelf, "se abre " + pantallas[i]);
            if (i < 3)
            {
                Transform volver = Panel(menu, pantallas[i]).transform.Find("BotonVolver");
                Assert.IsNotNull(volver, pantallas[i] + " tiene botón Volver");
                Assert.IsTrue(volver.gameObject.activeInHierarchy, "y se ve");
            }
            Assert.IsFalse(principal.activeSelf, "con " + pantallas[i] + " el menú principal no se ve");

            menu.VolverAlPrincipal();
            yield return null;
            Assert.IsTrue(principal.activeSelf, "desde " + pantallas[i] + " se vuelve al menú");
            Assert.IsFalse(Panel(menu, pantallas[i]).activeSelf);
        }
    }

    [UnityTest]
    public IEnumerator BotonSalir_TieneSuBocadilloYPreguntaAntes()
    {
        tutorialVisto = PlayerPrefs.GetInt("TutorialVisto", 0);
        yield return new EnterPlayMode();
        yield return AbrirMenu();
        MenuInicio menu = Menu();

        Assert.IsNotNull(menu.BotonSalir, "hay botón Salir (menos en la versión web)");
        Assert.IsNotNull(menu.BotonSalir.parent.Find("BocadilloSalir"), "con su bocadillo \"Salir del juego\"");

        menu.PedirSalir();
        yield return null;
        Assert.IsTrue(menu.PreguntandoSalir, "pregunta \"¿Salir del juego?\"");

        // Sí / No con el mismo estilo que los demás botones
        FieldInfo fc = typeof(MenuInicio).GetField("confirmacion", BindingFlags.Instance | BindingFlags.NonPublic);
        Transform pregunta = ((GameObject)fc.GetValue(menu)).transform;
        foreach (string nombre in new[] { "BotonSí", "BotonNo" })
        {
            Transform b = pregunta.Find("Caja/" + nombre);
            Assert.IsNotNull(b, "la pregunta tiene " + nombre);
            Sprite dibujo = b.GetComponent<Image>().sprite;
            Assert.IsNotNull(dibujo);
            Assert.AreEqual(nombre == "BotonSí" ? "BotonDisSi" : "BotonDisNo", dibujo.name, nombre + " con su dibujo");
        }

        menu.NoSalir();
        yield return null;
        Assert.IsFalse(menu.PreguntandoSalir, "con No se cierra la pregunta");
        Assert.IsTrue(Panel(menu, "panelPrincipal").activeSelf, "y se queda en el menú");
    }

    private static Vector2 Centro(Selectable s)
    {
        Vector3[] c = new Vector3[4];
        ((RectTransform)s.transform).GetWorldCorners(c);
        return (c[0] + c[2]) * 0.5f;
    }

    // Izquierda / derecha solo a la misma fila, arriba / abajo solo hacia arriba / abajo,
    // y nunca a un boton de otra pantalla
    private static void RevisarFlechas(GameObject panel)
    {
        NavegacionMenu.AjustarNavegacion(panel);
        foreach (Selectable s in panel.GetComponentsInChildren<Selectable>())
        {
            Navigation n = s.navigation;
            Vector2 c = Centro(s);
            Selectable[] destinos = { n.selectOnLeft, n.selectOnRight, n.selectOnUp, n.selectOnDown };
            foreach (Selectable d in destinos)
                if (d != null)
                    Assert.IsTrue(d.transform.IsChildOf(panel.transform), s.name + " no salta a otra pantalla");
            if (n.selectOnLeft != null)
                Assert.Less(Centro(n.selectOnLeft).x, c.x, s.name + ": izquierda va a la izquierda");
            if (n.selectOnRight != null)
                Assert.Greater(Centro(n.selectOnRight).x, c.x, s.name + ": derecha va a la derecha");
            if (n.selectOnLeft != null && n.selectOnUp == n.selectOnLeft)
                Assert.Fail(s.name + ": lo de su fila no sale con arriba / abajo");
            if (n.selectOnUp != null)
                Assert.Greater(Centro(n.selectOnUp).y, c.y, s.name + ": arriba va hacia arriba");
            if (n.selectOnDown != null)
                Assert.Less(Centro(n.selectOnDown).y, c.y, s.name + ": abajo va hacia abajo");
        }
    }

    [UnityTest]
    public IEnumerator Flechas_EnLineaRecta_TambienEnSalir()
    {
        tutorialVisto = PlayerPrefs.GetInt("TutorialVisto", 0);
        yield return new EnterPlayMode();
        yield return AbrirMenu();
        MenuInicio menu = Menu();
        yield return null;
        RevisarFlechas(Panel(menu, "panelPrincipal"));

        menu.PedirSalir();
        yield return null;
        GameObject pregunta = Panel(menu, "confirmacion");
        RevisarFlechas(pregunta);

        FieldInfo f = typeof(MenuInicio).GetField("botonNoSalir", BindingFlags.Instance | BindingFlags.NonPublic);
        Button no = (Button)f.GetValue(menu);
        Assert.IsNotNull(no.navigation.selectOnLeft, "desde No, a la izquierda está Sí");
        Assert.AreEqual("BotonSí", no.navigation.selectOnLeft.name);
        Assert.IsNull(no.navigation.selectOnRight, "a la derecha de No no hay nada");
        Assert.IsNull(no.navigation.selectOnUp, "arriba no se va al menú de detrás");
        menu.NoSalir();
    }

    // En los 3 tableros: "Menú principal" en la pausa y en la pantalla final, y lleva al menú
    [Test]
    public void EnLosTableros_HayMenuPrincipalEnPausaYEnElFinal()
    {
        string[] tableros = { "Assets/Scenes/Tablero.unity", "Assets/Scenes/TableroAD.unity", "Assets/Scenes/TableroBoss.unity" };
        foreach (string ruta in tableros)
        {
            Scene escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
            try
            {
                foreach (string panel in new[] { "PanelPausa", "PanelFin" })
                {
                    Button boton = null;
                    foreach (GameObject raiz in escena.GetRootGameObjects())
                    {
                        Transform t = raiz.transform.Find(panel + "/BotonMenu");
                        if (t != null)
                            boton = t.GetComponent<Button>();
                    }
                    Assert.IsNotNull(boton, ruta + ": " + panel + " tiene el botón Menú principal");
                    Image dibujo = boton.GetComponentInChildren<Image>(true);
                    Assert.IsTrue(dibujo != null && dibujo.sprite != null, ruta + ": " + panel + " con su dibujo");

                    bool vaAlMenu = false;
                    for (int i = 0; i < boton.onClick.GetPersistentEventCount(); i++)
                        if (boton.onClick.GetPersistentMethodName(i) == "MenuPrincipal")
                            vaAlMenu = true;
                    Assert.IsTrue(vaAlMenu, ruta + ": " + panel + " lleva al menú");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(escena, true);
            }
        }
    }
}
