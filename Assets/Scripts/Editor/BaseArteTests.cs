using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Tarjeta: arte de las bases (modo Asalto al Diamante)
// - Test: cada base muestra el personaje y el color de su jugador
// - Test: en escala de grises se sabe de quién es cada base
public class BaseArteTests
{
    private const string Carpeta = "Assets/Sprites/ModoAD/";
    private static readonly string[] Colores = { "Rojo", "Amarillo", "Azul", "Verde" };

    private readonly List<Object> creados = new List<Object>();
    private bool eleccionGuardada;
    private GameSettings.PlayerColor[] coloresGuardados;

    [SetUp]
    public void GuardarAjustes()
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

    private Sprite SpriteDePrueba(string nombre)
    {
        Sprite s = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        s.name = nombre;
        creados.Add(s);
        return s;
    }

    private Sprite[] SpritesDePrueba()
    {
        Sprite[] s = new Sprite[4];
        for (int i = 0; i < 4; i++)
            s[i] = SpriteDePrueba("Base" + Colores[i]);
        return s;
    }

    // Igual que en la escena: objeto a escala 2 (2x2 casillas), cuadrado y zona de 1x1
    private Base CrearBase(int jugador, Sprite[] dibujos, out SpriteRenderer cuadrado, out SpriteRenderer dibujo,
                           Sprite anillo = null, bool guardar = true)
    {
        GameObject obj = new GameObject("Base_Test_" + jugador);
        if (guardar) creados.Add(obj);
        obj.transform.position = new Vector3(1000f + jugador * 10f, 1000f, 0f);
        obj.transform.localScale = new Vector3(2f, 2f, 1f);
        cuadrado = obj.AddComponent<SpriteRenderer>();
        cuadrado.sprite = SpriteDePrueba("Cuadrado"); // como el Square de la escena (1x1)
        BoxCollider2D zona = obj.AddComponent<BoxCollider2D>();
        zona.isTrigger = true;
        zona.size = Vector2.one; // la zona de la base: 1x1 local = 2x2 casillas
        zona.offset = Vector2.zero;

        GameObject hijo = new GameObject("Dibujo");
        hijo.transform.SetParent(obj.transform, false);
        dibujo = hijo.AddComponent<SpriteRenderer>();

        Base b = obj.AddComponent<Base>();
        SerializedObject datos = new SerializedObject(b);
        datos.FindProperty("jugador").intValue = jugador;
        datos.FindProperty("dibujo").objectReferenceValue = dibujo;
        SerializedProperty lista = datos.FindProperty("dibujoPorColor");
        lista.arraySize = 4;
        for (int i = 0; i < 4; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = dibujos[i];
        datos.FindProperty("anillo").objectReferenceValue = anillo;
        datos.FindProperty("duracionEfecto").floatValue = 0.3f;
        datos.ApplyModifiedPropertiesWithoutUndo();

        b.Pintar();
        return b;
    }

    // ---------- 1. Cada base muestra el símbolo y el color de su jugador ----------

    [Test]
    public void CadaBase_TieneElSimboloYElColorDeSuJugador()
    {
        GameSettings.SettingsChosen = false; // J1 rojo, J2 amarillo, J3 azul, J4 verde
        Sprite[] dibujos = SpritesDePrueba();

        for (int j = 0; j < 4; j++)
        {
            SpriteRenderer cuadrado, dibujo;
            Base b = CrearBase(j, dibujos, out cuadrado, out dibujo);

            Assert.That(b.ColorBase, Is.EqualTo((GameSettings.PlayerColor)j));
            Assert.That(dibujo.sprite, Is.SameAs(dibujos[j]), "La base de J" + (j + 1) + " tiene su símbolo");
            Assert.IsTrue(dibujo.enabled);
            Assert.IsFalse(cuadrado.enabled, "El cuadrado de color de antes ya no se ve");
        }
    }

    [Test]
    public void SiElJugadorEligeOtroColor_LaBaseCambia()
    {
        GameSettings.SettingsChosen = true;
        GameSettings.PlayerColors = new[]
        {
            GameSettings.PlayerColor.Verde, GameSettings.PlayerColor.Rojo,
            GameSettings.PlayerColor.Azul, GameSettings.PlayerColor.Amarillo
        };
        Sprite[] dibujos = SpritesDePrueba();

        SpriteRenderer cuadrado, dibujo;
        Base b = CrearBase(0, dibujos, out cuadrado, out dibujo);

        Assert.That(b.ColorBase, Is.EqualTo(GameSettings.PlayerColor.Verde));
        Assert.That(dibujo.sprite, Is.SameAs(dibujos[(int)GameSettings.PlayerColor.Verde]),
            "J1 eligió verde: su base es la de Broti");
    }

    [Test]
    public void LaBaseOcupaSusDosPorDosCasillas()
    {
        SpriteRenderer cuadrado, dibujo;
        CrearBase(0, SpritesDePrueba(), out cuadrado, out dibujo);

        Vector3 tam = Vector3.Scale(dibujo.sprite.bounds.size, dibujo.transform.lossyScale);
        Assert.That(tam.x, Is.EqualTo(2f).Within(0.01f));
        Assert.That(tam.y, Is.EqualTo(2f).Within(0.01f));
    }

    // ---------- 2. Por debajo de jugadores y power-ups ----------

    [Test]
    public void LaBaseSeDibujaDebajoDeJugadoresYPowerUps()
    {
        SpriteRenderer cuadrado, dibujo;
        CrearBase(0, SpritesDePrueba(), out cuadrado, out dibujo);

        List<string> prefabs = new List<string> { "Assets/Prefabs/Player.prefab" };
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/PowerUps" }))
            prefabs.Add(AssetDatabase.GUIDToAssetPath(guid));

        foreach (string ruta in prefabs)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (prefab == null)
                continue;

            foreach (SpriteRenderer sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                Assert.That(dibujo.sortingOrder, Is.LessThan(sr.sortingOrder),
                    "La base tiene que ir por debajo de " + ruta + " (" + sr.name + ")");
        }
    }

    // ---------- 3. En gris se distinguen ----------

    [Test]
    public void EnGris_SeSabeDeQuienEsCadaBase()
    {
        bool[][] formas = new bool[4][];
        for (int i = 0; i < 4; i++)
        {
            string ruta = Carpeta + "Base" + Colores[i] + ".png";
            Assert.IsTrue(File.Exists(ruta), "Falta la imagen " + ruta);
            formas[i] = SimboloEnGris(ruta);
        }

        for (int a = 0; a < 4; a++)
        {
            for (int b = a + 1; b < 4; b++)
            {
                float distinto = Diferencia(formas[a], formas[b]);
                Assert.That(distinto, Is.GreaterThan(0.25f),
                    "En gris, las bases " + Colores[a] + " y " + Colores[b] + " se parecen demasiado");
            }
        }
    }

    // Píxeles blancos (el símbolo) dentro del círculo central, a 64x64 y en gris
    private static bool[] SimboloEnGris(string ruta)
    {
        Texture2D tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(ruta));

        const int N = 64;
        bool[] forma = new bool[N * N];
        for (int y = 0; y < N; y++)
        {
            for (int x = 0; x < N; x++)
            {
                Color c = tex.GetPixelBilinear((x + 0.5f) / N, (y + 0.5f) / N);
                float gris = c.grayscale;
                float dx = x - (N - 1) / 2f, dy = y - (N - 1) / 2f;
                bool dentro = dx * dx + dy * dy < (N * 0.3f) * (N * 0.3f);
                forma[y * N + x] = dentro && gris > 0.9f && c.a > 0.9f;
            }
        }

        Object.DestroyImmediate(tex);
        return forma;
    }

    private static float Diferencia(bool[] a, bool[] b)
    {
        int union = 0, comun = 0;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] || b[i]) union++;
            if (a[i] && b[i]) comun++;
        }
        return union == 0 ? 0f : 1f - (float)comun / union;
    }

    // ---------- 4. La escena TableroAD está bien montada ----------

    [Test]
    public void EnTableroAD_LasCuatroBasesTienenSuDibujo()
    {
        const string ruta = "Assets/Scenes/TableroAD.unity";
        Scene escena = SceneManager.GetSceneByPath(ruta);
        bool abiertaPorElTest = false;
        if (!escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
            abiertaPorElTest = true;
        }

        try
        {
            List<Base> bases = new List<Base>();
            foreach (GameObject raiz in escena.GetRootGameObjects())
                bases.AddRange(raiz.GetComponentsInChildren<Base>(true));

            Assert.That(bases.Count, Is.EqualTo(4), "Tiene que haber 4 bases");

            HashSet<int> duenos = new HashSet<int>();
            foreach (Base b in bases)
            {
                Assert.IsTrue(duenos.Add(b.Jugador), "Dos bases tienen el mismo jugador: " + b.name);

                SerializedObject datos = new SerializedObject(b);
                Assert.IsNotNull(datos.FindProperty("dibujo").objectReferenceValue,
                    b.name + ": falta arrastrar su hijo Dibujo");

                SerializedProperty lista = datos.FindProperty("dibujoPorColor");
                Assert.That(lista.arraySize, Is.EqualTo(4), b.name + ": Dibujo Por Color tiene que tener 4");
                HashSet<Object> distintos = new HashSet<Object>();
                for (int i = 0; i < 4; i++)
                {
                    Object s = lista.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsNotNull(s, b.name + ": falta el dibujo " + Colores[i]);
                    StringAssert.Contains(Colores[i], s.name,
                        b.name + ": en la posición " + i + " va la base " + Colores[i]);
                    distintos.Add(s);
                }
                Assert.That(distintos.Count, Is.EqualTo(4), b.name + ": los 4 dibujos tienen que ser distintos");

                Assert.That(b.OrdenDibujo, Is.LessThan(3), b.name + ": tiene que ir por debajo de los jugadores");
            }
        }
        finally
        {
            if (abiertaPorElTest)
                EditorSceneManager.CloseScene(escena, true);
        }
    }

    // ---------- 5. Efecto al entregar el diamante ----------

    [UnityTest]
    public IEnumerator AlEntregarElDiamante_LaBaseHaceElEfecto()
    {
        yield return new EnterPlayMode();

        SpriteRenderer cuadrado, dibujo;
        Base b = CrearBase(0, SpritesDePrueba(), out cuadrado, out dibujo, SpriteDePrueba("Anillo"), false);
        Vector3 escalaNormal = dibujo.transform.localScale;

        b.Celebrar();
        yield return null;
        yield return null;

        Assert.IsTrue(b.Celebrando, "La base hace el efecto");
        Assert.IsNotNull(b.transform.Find("AnilloEntrega"), "Sale el anillo de luz");

        float limite = Time.realtimeSinceStartup + 3f;
        while (b.Celebrando && Time.realtimeSinceStartup < limite)
            yield return null;
        yield return null;

        Assert.IsFalse(b.Celebrando, "El efecto termina");
        Assert.IsNull(b.transform.Find("AnilloEntrega"), "El anillo desaparece");
        Assert.That(dibujo.transform.localScale.x, Is.EqualTo(escalaNormal.x).Within(0.001f),
            "La base vuelve a su tamaño");
    }
}
