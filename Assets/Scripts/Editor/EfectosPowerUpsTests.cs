using NUnit.Framework;
using UnityEngine;

// Tarjeta #051: efectos de los power-ups (insignia "+1" de la Burbuja extra, pop, "+1")
public class EfectosPowerUpsTests
{
    [Test]
    public void InsigniaMasUno_EsRosaConElMasUnoBlanco()
    {
        Sprite s = EfectosPowerUp.InsigniaMasUno();
        Assert.IsNotNull(s);
        Assert.AreSame(s, EfectosPowerUp.InsigniaMasUno(), "se crea una vez y se reutiliza");

        Texture2D t = s.texture;
        Color rosa = t.GetPixel(51, 32);    // a la derecha del "1"
        Color blanco = t.GetPixel(20, 32);  // en el "+"
        Assert.Greater(rosa.r, rosa.g + 0.3f, "el fondo es rosa");
        Assert.Greater(blanco.g, 0.9f, "el + es blanco");
        Assert.AreEqual(0f, t.GetPixel(0, 0).a, 0.01f, "las esquinas son transparentes (es un círculo)");
    }

    [Test]
    public void EfectosSinNada_NoDanError()
    {
        Assert.DoesNotThrow(() => EfectosPowerUp.Pop(null));
        Assert.DoesNotThrow(() => EfectosPowerUp.MasUno(null));
        Assert.DoesNotThrow(() => EfectosPowerUp.PonerInsignia(null));
    }
}
