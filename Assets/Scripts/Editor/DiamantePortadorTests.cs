using NUnit.Framework;
using UnityEngine;

// Asalto al Diamante: quien lleva el diamante se ve mas grande, pero choca igual (AvisosPartida)
public class DiamantePortadorTests
{
    private GameObject obj;

    [TearDown]
    public void Quitar()
    {
        if (obj != null)
            Object.DestroyImmediate(obj);
    }

    [Test]
    public void ElQueLlevaElDiamante_SeVeGrandePeroChocaIgual()
    {
        obj = new GameObject("Avisos");
        AvisosPartida avisos = obj.AddComponent<AvisosPartida>();

        GameObject jugador = new GameObject("Jugador");
        jugador.transform.SetParent(obj.transform);
        BoxCollider2D caja = jugador.AddComponent<BoxCollider2D>();
        caja.size = new Vector2(0.8f, 0.8f);
        caja.offset = new Vector2(0f, 0.1f);

        avisos.Agrandar(jugador);
        avisos.PonerFactor(1.3f);

        Assert.AreEqual(1.3f, jugador.transform.localScale.x, 0.001f, "se ve más grande");
        // Tamaño del colisionador en el mundo = tamaño * escala: tiene que seguir igual
        Assert.AreEqual(0.8f, caja.size.x * jugador.transform.localScale.x, 0.001f, "choca igual que antes");
        Assert.AreEqual(0.1f, caja.offset.y * jugador.transform.localScale.y, 0.001f);

        avisos.Restaurar();
        Assert.AreEqual(1f, jugador.transform.localScale.x, 0.001f, "al soltarlo vuelve a su tamaño");
        Assert.AreEqual(0.8f, caja.size.x, 0.001f);
        Assert.AreEqual(0.1f, caja.offset.y, 0.001f);
    }
}
