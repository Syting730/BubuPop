using NUnit.Framework;
using UnityEngine;

// Tarjeta #063: pantallas de carga de cada tablero (Transiciones)
public class PantallasCargaTests
{
    [Test]
    public void CadaTablero_TieneSuPantallaDeCarga()
    {
        Assert.AreEqual(Transiciones.Modo.Clasico, Transiciones.ModoDe("Tablero"));
        Assert.AreEqual(Transiciones.Modo.Diamante, Transiciones.ModoDe("TableroAD"));
        Assert.AreEqual(Transiciones.Modo.Volcan, Transiciones.ModoDe("TableroBoss"));
    }

    [Test]
    public void LaCarga_DuraAlMenosSegundoYMedio()
    {
        Assert.GreaterOrEqual(Transiciones.TiempoMinimoCarga, 1.5f, "da tiempo a leer el consejo");
    }

    [Test]
    public void LaConfigDeTransiciones_TieneTodosLosDibujos()
    {
        ConfigTransiciones c = Resources.Load<ConfigTransiciones>("ConfigTransiciones");
        Assert.IsNotNull(c, "tiene que estar en Resources/ConfigTransiciones");
        Assert.IsNotNull(c.fondoClasico, "fondo Clásico");
        Assert.IsNotNull(c.fondoDiamante, "fondo Diamante");
        Assert.IsNotNull(c.fondoVolcan, "fondo Volcán");
        Assert.IsNotNull(c.logoClasico, "logo Clásico (corazón)");
        Assert.IsNotNull(c.logoDiamante, "logo Diamante");
        Assert.IsNotNull(c.logoVolcan, "logo Volcán");
        Assert.IsNotNull(c.burbuja, "burbuja");
        Assert.IsNotNull(c.fuenteTitulo, "letra del título");
        Assert.IsNotNull(c.fuenteTexto, "letra del texto");
    }

    [Test]
    public void LosPersonajesDeLaCarga_TienenDibujo()
    {
        foreach (GameSettings.PlayerColor c in System.Enum.GetValues(typeof(GameSettings.PlayerColor)))
            Assert.IsNotNull(AspectoPersonaje.Cargar(c, "derecha", 1), c + " corriendo");
    }
}
