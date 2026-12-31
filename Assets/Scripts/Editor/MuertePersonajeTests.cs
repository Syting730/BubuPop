using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class MuertePersonajeTests
{
    private static readonly string[] colores = { "Rojo", "Amarillo", "Azul", "Verde" };

    private readonly List<Object> creados = new List<Object>();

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

    private static Sprite[] Fotos(string nombre)
    {
        List<Sprite> fotos = new List<Sprite>();
        for (int i = 1; i < 100; i++)
        {
            Sprite s = Resources.Load<Sprite>("Muertes/" + nombre + "/" + nombre + "_" + i.ToString("00"));
            if (s == null)
                break;
            fotos.Add(s);
        }
        return fotos.ToArray();
    }

    private static int Esperadas(TipoMuerte tipo)
    {
        if (tipo == TipoMuerte.Burbuja)
            return 12;
        if (tipo == TipoMuerte.Congelado)
            return 13;
        return 11;
    }

    private static IEnumerable<string> Nombres()
    {
        foreach (TipoMuerte tipo in System.Enum.GetValues(typeof(TipoMuerte)))
            foreach (string c in colores)
                yield return "muerte_" + tipo.ToString().ToLower() + "_" + c;
    }

    [Test]
    public void LasTresMuertesExistenParaLosCuatroColores()
    {
        foreach (TipoMuerte tipo in System.Enum.GetValues(typeof(TipoMuerte)))
        {
            foreach (string c in colores)
            {
                string nombre = "muerte_" + tipo.ToString().ToLower() + "_" + c;
                Assert.AreEqual(Esperadas(tipo), Fotos(nombre).Length, nombre);
            }
        }
    }

    [Test]
    public void LosFotogramasTienenLaMismaEscalaQueElPersonaje()
    {
        Sprite personaje = Resources.Load<Sprite>("Personajes/Rojo_frente_1");
        Assert.IsNotNull(personaje);

        foreach (string nombre in Nombres())
        {
            foreach (Sprite s in Fotos(nombre))
            {
                Assert.AreEqual(personaje.pixelsPerUnit, s.pixelsPerUnit, s.name);
                Assert.AreEqual(new Vector2(800f, 800f), s.rect.size, s.name);
                Assert.AreEqual(s.rect.size / 2f, s.pivot, s.name);
            }
        }
    }

    [Test]
    public void LaMuerteEsRapida()
    {
        float porFoto = (float)typeof(EfectoMuerte)
            .GetField("TiempoPorFoto", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        foreach (string nombre in Nombres())
            Assert.LessOrEqual(Fotos(nombre).Length * porFoto, 0.6f, nombre);
    }

    [Test]
    public void MarcarQuemadoSoloValeParaElSiguienteGolpe()
    {
        GameObject obj = new GameObject("JugadorTest");
        creados.Add(obj);
        PlayerDamage dano = obj.AddComponent<PlayerDamage>();

        FieldInfo quemado = typeof(PlayerDamage).GetField("quemado", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo muerto = typeof(PlayerDamage).GetField("isDead", BindingFlags.Instance | BindingFlags.NonPublic);
        muerto.SetValue(dano, true);

        Assert.IsFalse((bool)quemado.GetValue(dano));

        dano.MarcarQuemado();
        Assert.IsTrue((bool)quemado.GetValue(dano));

        dano.TakeDamage();
        Assert.IsFalse((bool)quemado.GetValue(dano));
    }

    [Test]
    public void FueraDelJuegoNoSeCreaNingunEfecto()
    {
        GameObject obj = new GameObject("JugadorTest");
        creados.Add(obj);

        EfectoMuerte.Mostrar(obj, TipoMuerte.Burbuja);

        Assert.IsNull(GameObject.Find("EfectoMuerte"));
    }
}
