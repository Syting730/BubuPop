using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Tarjeta #064: la informacion no va solo por el color.
// Se miran los dibujos como los veria alguien que no distingue colores (en escala de grises)
// y se comprueba que cada jugador y cada aviso se siguen distinguiendo por su forma.
public class AccesibilidadTests
{
    private static readonly string[] Colores = { "Rojo", "Amarillo", "Azul", "Verde" };
    private const int Lado = 64;

    // Lee un png del proyecto (sin tocar su importacion)
    private static Texture2D Leer(string ruta)
    {
        Assert.IsTrue(File.Exists(ruta), "existe " + ruta);
        Texture2D tex = new Texture2D(2, 2);
        Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(ruta)), "se puede leer " + ruta);
        return tex;
    }

    // Gris de cada punto (como se veria sin colores); lo transparente cuenta como gris medio
    private static float[] Gris(Texture2D tex)
    {
        float[] g = new float[Lado * Lado];
        for (int y = 0; y < Lado; y++)
            for (int x = 0; x < Lado; x++)
            {
                Color c = tex.GetPixelBilinear((x + 0.5f) / Lado, (y + 0.5f) / Lado);
                float l = c.grayscale;
                g[y * Lado + x] = l * c.a + 0.5f * (1f - c.a);
            }
        return g;
    }

    // Los puntos casi blancos dentro del circulo del centro: la forma del simbolo (fuego, rayo...)
    private static bool[] Simbolo(Texture2D tex, float radio)
    {
        bool[] m = new bool[Lado * Lado];
        for (int y = 0; y < Lado; y++)
            for (int x = 0; x < Lado; x++)
            {
                Color c = tex.GetPixelBilinear((x + 0.5f) / Lado, (y + 0.5f) / Lado);
                float dx = x + 0.5f - Lado * 0.5f, dy = y + 0.5f - Lado * 0.5f;
                m[y * Lado + x] = c.a > 0.5f && c.grayscale > 0.85f && dx * dx + dy * dy < radio * radio;
            }
        return m;
    }

    // Cuanto se parecen dos formas: 1 = iguales, 0 = nada que ver
    private static float Parecido(bool[] a, bool[] b)
    {
        int juntos = 0, alguno = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] && b[i]) juntos++;
            if (a[i] || b[i]) alguno++;
        }
        return alguno == 0 ? 1f : (float)juntos / alguno;
    }

    private static float Diferencia(float[] a, float[] b)
    {
        float s = 0f;
        for (int i = 0; i < a.Length; i++)
            s += Mathf.Abs(a[i] - b[i]);
        return s / a.Length;
    }

    private static void FormasDistintas(string carpeta, string prefijo, float radio, string que)
    {
        bool[][] formas = new bool[Colores.Length][];
        for (int i = 0; i < Colores.Length; i++)
        {
            formas[i] = Simbolo(Leer(carpeta + prefijo + Colores[i] + ".png"), radio);
            int puntos = 0;
            foreach (bool b in formas[i]) if (b) puntos++;
            Assert.Greater(puntos, 20, que + " " + Colores[i] + " tiene su símbolo");
        }
        for (int i = 0; i < Colores.Length; i++)
            for (int j = i + 1; j < Colores.Length; j++)
                Assert.Less(Parecido(formas[i], formas[j]), 0.8f,
                    que + ": " + Colores[i] + " y " + Colores[j] + " se distinguen en gris por su forma");
    }

    [Test]
    public void EnGris_CadaJugadorTieneSuIcono()
    {
        FormasDistintas("Assets/Resources/IconosPersonajes/", "Icono_", 26f, "el icono encima del personaje");
    }

    [Test]
    public void EnGris_CadaBaseTieneSuSimbolo()
    {
        FormasDistintas("Assets/Sprites/ModoAD/", "Base", 17f, "la base");
    }

    [Test]
    public void EncimaDeCadaJugador_SaleSuIconoYSuNombre()
    {
        Sprite[] vistos = new Sprite[Colores.Length];
        GameSettings.PlayerColor[] colores =
        {
            GameSettings.PlayerColor.Rojo, GameSettings.PlayerColor.Amarillo,
            GameSettings.PlayerColor.Azul, GameSettings.PlayerColor.Verde
        };
        for (int i = 0; i < colores.Length; i++)
        {
            GameObject jugador = new GameObject("Jugador_Test", typeof(SpriteRenderer));
            try
            {
                EtiquetaJugador.Poner(jugador, colores[i], null, null);
                Transform icono = jugador.transform.Find("Etiqueta/Icono");
                Assert.IsNotNull(icono, colores[i] + " lleva icono encima");
                Sprite s = icono.GetComponent<SpriteRenderer>().sprite;
                Assert.IsNotNull(s);
                for (int j = 0; j < i; j++)
                    Assert.AreNotSame(vistos[j], s, colores[i] + " tiene un icono distinto de los demás");
                vistos[i] = s;

                Transform nombre = jugador.transform.Find("Etiqueta/Nombre");
                Assert.IsNotNull(nombre, colores[i] + " lleva su nombre");
                Assert.Less(icono.localPosition.x, nombre.localPosition.x, "el icono va a la izquierda del nombre");
            }
            finally
            {
                Object.DestroyImmediate(jugador);
            }
        }
    }

    [Test]
    public void EnGris_LosAvisosDelBossSeDistinguen()
    {
        float[] fuego = Gris(Leer("Assets/Sprites/AvisosVolcan/AvisoFuego.png"));
        float[] erupcion = Gris(Leer("Assets/Sprites/AvisosVolcan/AvisoErupcion.png"));
        Assert.Greater(Diferencia(fuego, erupcion), 0.05f, "grietas y diana se ven distintas en gris");
    }

    // El aviso rojo de la burbuja lleva rayas, borde y señal de peligro (no solo rojo)
    [Test]
    public void AvisoDeLaBurbuja_TieneSenalNoSoloRojo()
    {
        GameObject bomba = new GameObject("Bomba_Test");
        GameObject centro = new GameObject("Aviso_Centro", typeof(SpriteRenderer));
        GameObject lado = new GameObject("Aviso_Lado", typeof(SpriteRenderer));
        GameObject gestor = new GameObject("Avisos_Test");
        try
        {
            Boom boom = bomba.AddComponent<Boom>();   // en EditMode no hace su Start: no explota
            lado.transform.position = new Vector3(1f, 0f, 0f);
            FieldInfo campo = typeof(Boom).GetField("warningObjects", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(campo, "Boom guarda sus avisos en warningObjects");
            List<GameObject> lista = (List<GameObject>)campo.GetValue(boom);
            lista.Add(centro);
            lista.Add(lado);

            AvisosPartida avisos = gestor.AddComponent<AvisosPartida>();
            MethodInfo poner = typeof(AvisosPartida).GetMethod("SenalesEnAvisos", BindingFlags.Instance | BindingFlags.NonPublic);
            poner.Invoke(avisos, null);

            Assert.IsNotNull(lado.transform.Find("RayasAviso"), "la casilla avisada lleva rayas y borde");
            Assert.IsNotNull(lado.transform.Find("RayasAviso/SenalPeligro"), "y la señal de peligro");
            Assert.IsNotNull(centro.transform.Find("RayasAviso"), "la casilla de la burbuja también lleva rayas");
            Assert.IsNull(centro.transform.Find("RayasAviso/SenalPeligro"), "pero sin triángulo (ya se ve la burbuja)");

            poner.Invoke(avisos, null);
            Assert.AreEqual(1, CuantosHijos(lado.transform, "RayasAviso"), "no se pone dos veces");

            SpriteRenderer senal = lado.transform.Find("RayasAviso/SenalPeligro").GetComponent<SpriteRenderer>();
            Assert.Less(senal.sortingOrder, 3, "queda en el suelo, por debajo de los personajes");
        }
        finally
        {
            Object.DestroyImmediate(bomba);
            Object.DestroyImmediate(centro);
            Object.DestroyImmediate(lado);
            Object.DestroyImmediate(gestor);
        }
    }

    private static int CuantosHijos(Transform t, string nombre)
    {
        int n = 0;
        foreach (Transform h in t)
            if (h.name == nombre) n++;
        return n;
    }
}
