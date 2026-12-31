using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ArteBossTests
{
    private static readonly string[] fases = { "fase1", "fase2", "fase3" };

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
            Sprite s = Resources.Load<Sprite>("Boss/" + nombre + "/" + nombre + "_" + i.ToString("00"));
            if (s == null)
                break;
            fotos.Add(s);
        }
        return fotos.ToArray();
    }

    private static Dictionary<string, int> Esperadas()
    {
        Dictionary<string, int> esperadas = new Dictionary<string, int>();
        foreach (string f in fases)
        {
            esperadas["quieto_" + f] = 12;
            esperadas["lanzar_fuego_" + f] = 9;
            esperadas["golpe_" + f] = 6;
        }
        esperadas["cambio_fase1_a_fase2"] = 16;
        esperadas["cambio_fase2_a_fase3"] = 16;
        esperadas["derrota"] = 13;
        return esperadas;
    }

    [Test]
    public void CadaAnimacionTieneTodosSusFotogramas()
    {
        foreach (KeyValuePair<string, int> par in Esperadas())
            Assert.AreEqual(par.Value, Fotos(par.Key).Length, par.Key);
    }

    [Test]
    public void TodosLosFotogramasMidenLoMismo()
    {
        Sprite referencia = Fotos("quieto_fase1")[0];

        foreach (string nombre in Esperadas().Keys)
        {
            foreach (Sprite s in Fotos(nombre))
            {
                Assert.AreEqual(referencia.rect.size, s.rect.size, s.name);
                Assert.AreEqual(referencia.pixelsPerUnit, s.pixelsPerUnit, s.name);
                Assert.AreEqual(referencia.pivot, s.pivot, s.name);
            }
        }
    }

    [Test]
    public void ExistenLosIconosDeLaBarraDeFase2YFase3()
    {
        Assert.IsNotNull(Resources.Load<Sprite>("Boss/barra_icono_fase2"));
        Assert.IsNotNull(Resources.Load<Sprite>("Boss/barra_icono_fase3"));
    }

    [Test]
    public void AspectoBossPoneElSpriteEnBlancoYCargaLasAnimaciones()
    {
        GameObject obj = new GameObject("BossTest");
        creados.Add(obj);
        SpriteRenderer render = obj.AddComponent<SpriteRenderer>();
        render.color = Color.red;
        AspectoBoss aspecto = obj.AddComponent<AspectoBoss>();

        typeof(AspectoBoss).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(aspecto, null);

        Assert.AreEqual(Color.white, render.color);

        IDictionary<string, Sprite[]> animaciones = (IDictionary<string, Sprite[]>)typeof(AspectoBoss)
            .GetField("animaciones", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(aspecto);

        foreach (KeyValuePair<string, int> par in Esperadas())
        {
            Assert.IsTrue(animaciones.ContainsKey(par.Key), par.Key);
            Assert.AreEqual(par.Value, animaciones[par.Key].Length, par.Key);
        }
    }
}
