using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using UnityEngine;

// Tests de la tarjeta "#054 Lab4 - Nombres de los personajes":
// cada color tiene su nombre y en ningun sitio sale el color en vez del nombre.
public class NombresPersonajesTests
{
    private bool elegidoAntes;
    private GameSettings.PlayerColor[] coloresAntes;

    [SetUp]
    public void GuardarAjustes()
    {
        elegidoAntes = GameSettings.SettingsChosen;
        coloresAntes = (GameSettings.PlayerColor[])GameSettings.PlayerColors.Clone();
    }

    [TearDown]
    public void DejarAjustesComoEstaban()
    {
        GameSettings.SettingsChosen = elegidoAntes;
        GameSettings.PlayerColors = coloresAntes;
    }

    [Test]
    public void CadaColor_TieneSuNombre()
    {
        Assert.AreEqual("Flami", GameSettings.NombrePersonaje(GameSettings.PlayerColor.Rojo));
        Assert.AreEqual("Chispi", GameSettings.NombrePersonaje(GameSettings.PlayerColor.Amarillo));
        Assert.AreEqual("Gotti", GameSettings.NombrePersonaje(GameSettings.PlayerColor.Azul));
        Assert.AreEqual("Broti", GameSettings.NombrePersonaje(GameSettings.PlayerColor.Verde));
    }

    [Test]
    public void NoSaleElColor_EnVezDelNombre()
    {
        string[] colores = { "Rojo", "Amarillo", "Azul", "Verde" };

        for (int c = 0; c < GameSettings.MaxPlayers; c++)
        {
            string nombre = GameSettings.NombrePersonaje((GameSettings.PlayerColor)c);
            foreach (string color in colores)
                StringAssert.DoesNotContain(color, nombre);
        }
    }

    [Test]
    public void LosCuatroNombres_SonDistintos()
    {
        HashSet<string> nombres = new HashSet<string>();
        for (int c = 0; c < GameSettings.MaxPlayers; c++)
            nombres.Add(GameSettings.NombrePersonaje((GameSettings.PlayerColor)c));

        Assert.AreEqual(4, nombres.Count);
    }

    [Test]
    public void SinElegirEnElMenu_J1EsFlamiYJ4EsBroti()
    {
        GameSettings.SettingsChosen = false;

        Assert.AreEqual("Flami", GameSettings.NombrePersonaje(GameSettings.ColorDe(0)));
        Assert.AreEqual("Broti", GameSettings.NombrePersonaje(GameSettings.ColorDe(3)));
    }

    [Test]
    public void SiJ1EligeAzul_SeLlamaGotti()
    {
        GameSettings.SettingsChosen = true;
        GameSettings.PlayerColors[0] = GameSettings.PlayerColor.Azul;

        Assert.AreEqual("Gotti", GameSettings.NombrePersonaje(GameSettings.ColorDe(0)));
    }

    [Test]
    public void EncimaDelJugador_SaleSuNombre()
    {
        GameObject jugador = new GameObject("Jugador de prueba");
        jugador.AddComponent<SpriteRenderer>();

        EtiquetaJugador.Poner(jugador, GameSettings.PlayerColor.Verde, null, null);

        TextMeshPro texto = jugador.GetComponentInChildren<TextMeshPro>();
        Assert.IsNotNull(texto);
        Assert.AreEqual("Broti", texto.text);
        Assert.Greater(texto.transform.position.y, jugador.transform.position.y);   // esta encima

        Object.DestroyImmediate(jugador);
    }
}
