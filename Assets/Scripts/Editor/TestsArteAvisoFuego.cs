using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Tests de las tarjetas de Fei de la Iteración 4:
//   #067 Lab4 - Arte aviso en el suelo (modo Volcán)
//        -> cada ataque sale con su propio aviso 1 s antes
//        -> el aviso sale en las mismas casillas donde cae el ataque
//   #074 Lab4 - Arte fuego en cruz
//        -> el fuego se ve en todas las casillas del ataque
public class TestsArteAvisoFuego
{
    private GameObject gridObj;
    private Grid grid;
    private Tilemap muros;
    private Tilemap obstaculos;
    private Tile tile;
    private GameObject avisoObj;
    private GameObject bossObj;
    private AvisoSuelo aviso;
    private GameObject prefabAviso;
    private GameObject prefabLlama;
    private Sprite spriteFuego;
    private Sprite spriteErupcion;
    private Sprite spriteFase;
    private readonly List<GameObject> creados = new List<GameObject>();

    [SetUp]
    public void Preparar()
    {
        gridObj = new GameObject("Grid");
        grid = gridObj.AddComponent<Grid>();
        muros = CrearTilemap("MurosFijos");
        obstaculos = CrearTilemap("ObstaculosDestructibles");
        tile = ScriptableObject.CreateInstance<Tile>();

        spriteFuego = CrearSprite("AvisoFuego");
        spriteErupcion = CrearSprite("AvisoErupcion");
        spriteFase = CrearSprite("AvisoFase");

        prefabAviso = new GameObject("PrefabAviso");
        prefabAviso.AddComponent<SpriteRenderer>();

        prefabLlama = new GameObject("PrefabLlama");
        prefabLlama.AddComponent<SpriteRenderer>();
        prefabLlama.AddComponent<LlamaFuego>();

        // Boss del test en la casilla (0, 0), para no usar el de la escena abierta
        bossObj = new GameObject("Boss_Test");
        VidaBoss boss = bossObj.AddComponent<VidaBoss>();

        avisoObj = new GameObject("AvisoSuelo");
        aviso = avisoObj.AddComponent<AvisoSuelo>();

        // Igual que arrastrarlo en el Inspector
        SerializedObject so = new SerializedObject(aviso);
        so.FindProperty("prefabAviso").objectReferenceValue = prefabAviso;
        so.FindProperty("spriteFuego").objectReferenceValue = spriteFuego;
        so.FindProperty("spriteErupcion").objectReferenceValue = spriteErupcion;
        so.FindProperty("spriteFase").objectReferenceValue = spriteFase;
        so.FindProperty("grid").objectReferenceValue = grid;
        so.FindProperty("muros").objectReferenceValue = muros;
        so.FindProperty("boss").objectReferenceValue = boss;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void Limpiar()
    {
        foreach (GameObject cuadro in new List<GameObject>(aviso.CuadrosActivos))
            if (cuadro != null) Object.DestroyImmediate(cuadro);
        foreach (GameObject obj in creados)
            if (obj != null) Object.DestroyImmediate(obj);
        creados.Clear();

        Object.DestroyImmediate(avisoObj);
        Object.DestroyImmediate(bossObj);
        Object.DestroyImmediate(prefabAviso);
        Object.DestroyImmediate(prefabLlama);
        Object.DestroyImmediate(gridObj);
        Object.DestroyImmediate(tile);
        Object.DestroyImmediate(spriteFuego.texture);
        Object.DestroyImmediate(spriteErupcion.texture);
        Object.DestroyImmediate(spriteFase.texture);
        Object.DestroyImmediate(spriteFuego);
        Object.DestroyImmediate(spriteErupcion);
        Object.DestroyImmediate(spriteFase);
    }

    // ---------- #067 Arte aviso en el suelo ----------

    [Test]
    public void Aviso_FuegoYErupcion_TienenCadaUnoSuDibujo()
    {
        Vector3Int casillaFuego = new Vector3Int(1, 0, 0);
        Vector3Int casillaBola = new Vector3Int(-2, 3, 0);

        aviso.Avisar(new List<Vector3Int> { casillaFuego }, TipoAviso.Fuego).MoveNext();
        aviso.Avisar(new List<Vector3Int> { casillaBola }, TipoAviso.Erupcion).MoveNext();

        Assert.AreEqual(2, aviso.CuadrosActivos.Count);
        Assert.AreEqual(spriteFuego, DibujoEn(casillaFuego), "El fuego lleva el aviso de la llama");
        Assert.AreEqual(spriteErupcion, DibujoEn(casillaBola), "La erupción lleva la diana");
        Assert.AreNotEqual(DibujoEn(casillaFuego), DibujoEn(casillaBola));

        Assert.AreEqual(TipoAviso.Fuego, aviso.TipoEn(casillaFuego));
        Assert.AreEqual(TipoAviso.Erupcion, aviso.TipoEn(casillaBola));
    }

    [Test]
    public void Aviso_CadaAtaqueSaleConSuPropioAvisoUnSegundoAntes()
    {
        foreach (TipoAviso tipo in new[] { TipoAviso.Fuego, TipoAviso.Erupcion })
        {
            Vector3Int casilla = tipo == TipoAviso.Fuego ? new Vector3Int(2, 0, 0) : new Vector3Int(0, 2, 0);
            IEnumerator avisar = aviso.Avisar(new List<Vector3Int> { casilla }, tipo);

            Assert.IsTrue(avisar.MoveNext(), tipo + ": el aviso tiene que esperar antes del ataque");
            Assert.IsTrue(aviso.EstaAvisada(casilla), tipo + ": la casilla ya está avisada");
            Assert.AreEqual(1f, Segundos(avisar.Current), 0.001f, tipo + ": el aviso dura 1 s");
            Assert.AreEqual(aviso.SpriteDe(tipo), DibujoEn(casilla), tipo + ": con su propio dibujo");
        }
    }

    [Test]
    public void Aviso_DelFuego_SaleEnLasMismasCasillasDondeQuema()
    {
        Sala(4);
        obstaculos.SetTile(new Vector3Int(2, 0, 0), tile);
        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        aviso.Avisar(fuego, TipoAviso.Fuego).MoveNext();

        CollectionAssert.AreEquivalent(fuego, CasillasConAviso());
    }

    [Test]
    public void Aviso_DeLaErupcion_SaleEnLasMismasCasillasDondeCaeLaBola()
    {
        List<Vector3Int> jugadores = new List<Vector3Int> { new Vector3Int(1, 1, 0), new Vector3Int(-3, 2, 0) };
        List<Vector3Int> bolas = Erupcion.ElegirCasillas(jugadores, new List<Vector3Int>(), 4);

        aviso.Avisar(bolas, TipoAviso.Erupcion).MoveNext();

        CollectionAssert.AreEquivalent(bolas, CasillasConAviso());
        foreach (Vector3Int c in bolas)
            Assert.IsTrue(Erupcion.DebeDanar(c, bolas, aviso), "La bola hace daño donde está la diana");
    }

    [Test]
    public void Aviso_CambioDeFase_ParpadeaTodoElSueloSinHacerDano()
    {
        Tilemap suelo = CrearTilemap("Suelo");
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                suelo.SetTile(new Vector3Int(x, y, 0), tile);
        Muro(1, 1);   // en los muros no se pinta

        // El suelo del test (no el de la escena que esté abierta)
        SerializedObject so = new SerializedObject(aviso);
        so.FindProperty("suelo").objectReferenceValue = suelo;
        so.ApplyModifiedPropertiesWithoutUndo();

        IEnumerator fase = aviso.AvisarCambioFase();
        fase.MoveNext();

        Assert.AreEqual(8, aviso.CuadrosActivos.Count, "Todo el suelo menos el muro");
        foreach (GameObject cuadro in aviso.CuadrosActivos)
        {
            Assert.AreEqual(spriteFase, cuadro.GetComponent<SpriteRenderer>().sprite);
            Assert.IsFalse(aviso.EstaAvisada(grid.WorldToCell(cuadro.transform.position)),
                "El cambio de fase no es un ataque: no hace daño");
        }
    }

    [Test]
    public void Aviso_DelFuego_LasGrietasSiguenLaLineaDeLaCruz()
    {
        Sala(4);
        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        aviso.Avisar(fuego, TipoAviso.Fuego).MoveNext();

        foreach (GameObject cuadro in aviso.CuadrosActivos)
        {
            Vector3Int c = grid.WorldToCell(cuadro.transform.position);
            float giro = cuadro.transform.rotation.eulerAngles.z;
            if (c.x == 0)
                Assert.AreEqual(90f, giro, 0.1f, "Brazo vertical: grieta en vertical " + c);
            else
                Assert.AreEqual(0f, giro, 0.1f, "Brazo horizontal: grieta en horizontal " + c);
        }

        // Un brazo de una sola casilla (pegado a un muro) también sale bien
        List<Vector3Int> cruzCorta = new List<Vector3Int>
            { new Vector3Int(0, 1, 0), new Vector3Int(1, 0, 0), new Vector3Int(2, 0, 0) };
        Assert.IsTrue(AvisoSuelo.EsVertical(new Vector3Int(0, 1, 0), cruzCorta, Vector3Int.zero));
        Assert.IsFalse(AvisoSuelo.EsVertical(new Vector3Int(1, 0, 0), cruzCorta, Vector3Int.zero));
    }

    // ---------- #074 Arte fuego en cruz ----------

    [Test]
    public void Fuego_SeVeEnTodasLasCasillasDelAtaque()
    {
        Sala(4);
        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        List<GameObject> llamas = Llamas(fuego, 1);

        Assert.AreEqual(fuego.Count, llamas.Count, "Una llama por casilla en la fase 1");
        foreach (Vector3Int c in fuego)
            Assert.IsTrue(HayLlamaEn(llamas, c), "Falta la llama en " + c);
    }

    [Test]
    public void Fuego_EnLaFase2LaLavaEsMasGordaYSigueEnSuCasilla()
    {
        Sala(4);
        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        List<GameObject> fase2 = Llamas(fuego, 2);

        Assert.Greater(Fuego.GrosorLava(2), Fuego.GrosorLava(1), "En la fase 2 la lava es más gorda");
        Assert.AreEqual(fuego.Count, fase2.Count, "Una pieza de lava por casilla");
        foreach (GameObject llama in fase2)
        {
            Assert.AreEqual(Fuego.GrosorLava(2), llama.GetComponent<LlamaFuego>().Grosor);
            CollectionAssert.Contains(fuego, grid.WorldToCell(llama.transform.position),
                "La lava no se sale de las casillas del ataque");
        }
    }

    [Test]
    public void Fuego_LaPuntaSoloAlFinalDeCadaBrazo()
    {
        Sala(4);
        List<Vector3Int> fuego = Fuego.CruzDeFuego(Vector3Int.zero, 0, muros, obstaculos);

        List<GameObject> lava = Llamas(fuego, 1);

        int puntas = 0;
        foreach (GameObject pieza in lava)
        {
            Vector3Int c = grid.WorldToCell(pieza.transform.position);
            bool esFinal = Mathf.Abs(c.x) == 3 || Mathf.Abs(c.y) == 3;
            Assert.AreEqual(esFinal, pieza.GetComponent<LlamaFuego>().EsPunta, "Casilla " + c);
            if (esFinal) puntas++;
        }
        Assert.AreEqual(4, puntas, "Una punta por brazo");
    }

    [Test]
    public void Fuego_LaLavaBajaDelVolcanYSoloQuemaDondeHaLlegado()
    {
        Vector3Int boss = Vector3Int.zero;
        float avance = 0.2f;

        // La casilla de al lado del volcán quema desde el principio
        Assert.IsTrue(Fuego.LavaHaLlegado(new Vector3Int(1, 0, 0), boss, 0, 0f, avance));

        // A la tercera casilla la lava llega 0,4 s después
        Assert.IsFalse(Fuego.LavaHaLlegado(new Vector3Int(0, 3, 0), boss, 0, 0.3f, avance));
        Assert.IsTrue(Fuego.LavaHaLlegado(new Vector3Int(0, 3, 0), boss, 0, 0.4f, avance));

        // Las piezas lejanas aparecen más tarde que las cercanas
        List<GameObject> lava = Llamas(new List<Vector3Int> { new Vector3Int(1, 0, 0), new Vector3Int(3, 0, 0) }, 1);
        Assert.Less(lava[0].GetComponent<LlamaFuego>().Retraso, lava[1].GetComponent<LlamaFuego>().Retraso);

        // El ataque dura hasta que la lava llega a la más lejana
        List<Vector3Int> cruz = new List<Vector3Int> { new Vector3Int(1, 0, 0), new Vector3Int(4, 0, 0) };
        Assert.AreEqual(0.6f, Fuego.TiempoLlegada(cruz, boss, 0, avance), 0.001f);
    }

    [Test]
    public void Fuego_LasLlamasApuntanHaciaFueraDelBoss()
    {
        Vector3Int boss = Vector3Int.zero;
        Assert.AreEqual(0f, Fuego.AnguloHacia(boss, new Vector3Int(0, 2, 0)), "Arriba");
        Assert.AreEqual(180f, Fuego.AnguloHacia(boss, new Vector3Int(0, -2, 0)), "Abajo");
        Assert.AreEqual(-90f, Fuego.AnguloHacia(boss, new Vector3Int(3, 0, 0)), "Derecha");
        Assert.AreEqual(90f, Fuego.AnguloHacia(boss, new Vector3Int(-3, 0, 0)), "Izquierda");

        // La llama de la derecha apunta hacia la derecha
        List<GameObject> llamas = Llamas(new List<Vector3Int> { new Vector3Int(2, 0, 0) }, 1);
        Vector3 punta = llamas[0].transform.rotation * Vector3.up;
        Assert.AreEqual(1f, punta.x, 0.01f);
    }

    // ---------- Ayudas ----------

    private List<GameObject> Llamas(List<Vector3Int> casillas, int fase)
    {
        List<GameObject> llamas = Fuego.CrearLlamas(casillas, Vector3Int.zero, fase, prefabLlama, grid);
        creados.AddRange(llamas);
        return llamas;
    }

    private bool HayLlamaEn(List<GameObject> llamas, Vector3Int casilla)
    {
        foreach (GameObject llama in llamas)
            if (grid.WorldToCell(llama.transform.position) == casilla)
                return true;
        return false;
    }

    private List<Vector3Int> CasillasConAviso()
    {
        List<Vector3Int> casillas = new List<Vector3Int>();
        foreach (GameObject cuadro in aviso.CuadrosActivos)
            casillas.Add(grid.WorldToCell(cuadro.transform.position));
        return casillas;
    }

    private Sprite DibujoEn(Vector3Int casilla)
    {
        foreach (GameObject cuadro in aviso.CuadrosActivos)
            if (grid.WorldToCell(cuadro.transform.position) == casilla)
                return cuadro.GetComponent<SpriteRenderer>().sprite;
        return null;
    }

    // Segundos de un WaitForSeconds
    private static float Segundos(object espera)
    {
        Assert.IsInstanceOf<WaitForSeconds>(espera);
        FieldInfo campo = typeof(WaitForSeconds).GetField("m_Seconds",
            BindingFlags.NonPublic | BindingFlags.Instance);
        return (float)campo.GetValue(espera);
    }

    private static Sprite CrearSprite(string nombre)
    {
        Texture2D tex = new Texture2D(4, 4);
        Sprite s = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4);
        s.name = nombre;
        return s;
    }

    private Tilemap CrearTilemap(string nombre)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(gridObj.transform);
        return obj.AddComponent<Tilemap>();
    }

    private void Muro(int x, int y)
    {
        muros.SetTile(new Vector3Int(x, y, 0), tile);
    }

    // Sala cuadrada cerrada por muros a 'borde' casillas del centro
    private void Sala(int borde)
    {
        for (int i = -borde; i <= borde; i++)
        {
            Muro(i, borde);
            Muro(i, -borde);
            Muro(borde, i);
            Muro(-borde, i);
        }
    }
}
