using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Test: la barra y el tiempo funcionan y se ven bien en todas las resoluciones
//
// 1. Barra de vida del Boss: empieza llena, se vacía con cada impacto,
//    cambia de color en cada fase y queda vacía al derrotar al Boss.
// 2. Cronómetro: formato m:ss y cambio al fondo de aviso al final.
// 3. Resoluciones: en TableroBoss y TableroAD, la barra y el cronómetro
//    caben en la pantalla, no se tapan entre ellos ni tapan la Pausa,
//    y no quedan demasiado pequeños para leerse.
public class HUDBarraCronometrosTests
{
    // =====================================================================
    // 1. BARRA DE VIDA
    // =====================================================================

    private GameObject objBoss;
    private GameObject objBarra;
    private VidaBoss boss;
    private BarraVidaBoss barra;
    private Image relleno;
    private TextMeshProUGUI textoBarra;

    private void CrearBarra()
    {
        objBoss = new GameObject("Boss_Test");
        boss = objBoss.AddComponent<VidaBoss>();

        objBarra = new GameObject("Barra_Test", typeof(RectTransform));
        barra = objBarra.AddComponent<BarraVidaBoss>();

        GameObject r = new GameObject("Relleno", typeof(RectTransform));
        r.transform.SetParent(objBarra.transform, false);
        relleno = r.AddComponent<Image>();
        relleno.type = Image.Type.Filled;
        relleno.fillMethod = Image.FillMethod.Horizontal;

        GameObject t = new GameObject("Texto", typeof(RectTransform));
        t.transform.SetParent(objBarra.transform, false);
        textoBarra = t.AddComponent<TextMeshProUGUI>();

        SerializedObject datos = new SerializedObject(barra);
        datos.FindProperty("relleno").objectReferenceValue = relleno;
        datos.FindProperty("texto").objectReferenceValue = textoBarra;
        datos.FindProperty("boss").objectReferenceValue = boss;
        datos.ApplyModifiedPropertiesWithoutUndo();

        Llamar(barra, "Start");
    }

    private Color ColorFase(int fase)
    {
        return new SerializedObject(barra).FindProperty("colorFase" + fase).colorValue;
    }

    private void Impactos(int n)
    {
        for (int i = 0; i < n; i++)
            boss.RecibirImpacto(0);
    }

    [TearDown]
    public void Limpiar()
    {
        if (objBarra != null) Object.DestroyImmediate(objBarra);
        if (objBoss != null) Object.DestroyImmediate(objBoss);
        if (objCrono != null) Object.DestroyImmediate(objCrono);
        if (spriteNormal != null) Object.DestroyImmediate(spriteNormal);
        if (spriteAviso != null) Object.DestroyImmediate(spriteAviso);
    }

    [Test]
    public void Barra_EmpiezaLlenaYAmarilla()
    {
        CrearBarra();

        Assert.That(relleno.fillAmount, Is.EqualTo(1f).Within(0.001f));
        Assert.That(textoBarra.text, Is.EqualTo("60 / 60 HP"));
        Assert.That(relleno.color, Is.EqualTo(ColorFase(1)));
    }

    [Test]
    public void Barra_CincoImpactos_QuedaATresCuartos()
    {
        CrearBarra();
        Impactos(5); // 60 - 15 = 45

        Assert.That(relleno.fillAmount, Is.EqualTo(0.75f).Within(0.001f));
        Assert.That(textoBarra.text, Is.EqualTo("45 / 60 HP"));
    }

    [Test]
    public void Barra_CambiaDeColorEnCadaFase()
    {
        CrearBarra();

        Impactos(11); // 27 HP -> fase 2
        Assert.That(boss.GetFase(), Is.EqualTo(2));
        Assert.That(relleno.color, Is.EqualTo(ColorFase(2)));

        Impactos(3); // 18 HP -> fase 3
        Assert.That(boss.GetFase(), Is.EqualTo(3));
        Assert.That(relleno.color, Is.EqualTo(ColorFase(3)));
    }

    [Test]
    public void Barra_VeinteImpactos_QuedaVacia()
    {
        CrearBarra();
        Impactos(20);

        Assert.That(relleno.fillAmount, Is.EqualTo(0f).Within(0.001f));
        Assert.That(textoBarra.text, Is.EqualTo("0 / 60 HP"));
    }

    // =====================================================================
    // 2. CRONÓMETRO
    // =====================================================================

    private GameObject objCrono;
    private Temporizador crono;
    private Image fondo;
    private TextMeshProUGUI textoCrono;
    private Sprite spriteNormal;
    private Sprite spriteAviso;

    private void CrearCrono(float duracion, int segundosAviso)
    {
        objCrono = new GameObject("Crono_Test", typeof(RectTransform));
        fondo = objCrono.AddComponent<Image>();

        GameObject t = new GameObject("Tiempo", typeof(RectTransform));
        t.transform.SetParent(objCrono.transform, false);
        textoCrono = t.AddComponent<TextMeshProUGUI>();

        spriteNormal = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        spriteAviso = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        spriteNormal.name = "Normal";
        spriteAviso.name = "Aviso";

        crono = objCrono.AddComponent<Temporizador>();
        SerializedObject datos = new SerializedObject(crono);
        datos.FindProperty("duracion").floatValue = duracion;
        datos.FindProperty("segundosAviso").intValue = segundosAviso;
        datos.FindProperty("texto").objectReferenceValue = textoCrono;
        datos.FindProperty("fondo").objectReferenceValue = fondo;
        datos.FindProperty("fondoNormal").objectReferenceValue = spriteNormal;
        datos.FindProperty("fondoAviso").objectReferenceValue = spriteAviso;
        datos.ApplyModifiedPropertiesWithoutUndo();

        Llamar(crono, "Start");
    }

    private void PonerTiempo(float segundos)
    {
        typeof(Temporizador)
            .GetField("tiempoRestante", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(crono, segundos);
        Llamar(crono, "MostrarTiempo");
    }

    [Test]
    public void Crono_Boss_EmpiezaEnCincoMinutos()
    {
        CrearCrono(300f, 30);
        Assert.That(textoCrono.text, Is.EqualTo("5:00"));
        Assert.That(fondo.sprite, Is.SameAs(spriteNormal));
    }

    [Test]
    public void Crono_Diamante_EmpiezaEnTresMinutos()
    {
        CrearCrono(180f, 30);
        Assert.That(textoCrono.text, Is.EqualTo("3:00"));
    }

    [Test]
    public void Crono_FormatoMinutosYSegundos()
    {
        CrearCrono(300f, 30);

        PonerTiempo(165f);
        Assert.That(textoCrono.text, Is.EqualTo("2:45"));

        PonerTiempo(9.2f); // se redondea hacia arriba
        Assert.That(textoCrono.text, Is.EqualTo("0:10"));
    }

    [Test]
    public void Crono_CambiaAlFondoDeAvisoEnLosUltimosSegundos()
    {
        CrearCrono(300f, 30);

        PonerTiempo(45f);
        Assert.That(fondo.sprite, Is.SameAs(spriteNormal), "Con 45 s todavía no debe avisar");

        PonerTiempo(30f);
        Assert.That(fondo.sprite, Is.SameAs(spriteAviso), "Con 30 s debe ponerse el fondo rojo");

        PonerTiempo(1f);
        Assert.That(fondo.sprite, Is.SameAs(spriteAviso));
    }

    // =====================================================================
    // 3. RESOLUCIONES
    // =====================================================================

    private static readonly Vector2Int[] Resoluciones =
    {
        new Vector2Int(1920, 1080), // Full HD 16:9
        new Vector2Int(1280, 720),  // HD 16:9
        new Vector2Int(1366, 768),  // portátil
        new Vector2Int(2560, 1440), // 2K
        new Vector2Int(1280, 800),  // 16:10
        new Vector2Int(1024, 768),  // 4:3
        new Vector2Int(2560, 1080), // ultrapanorámica 21:9
    };

    private const float AltoMinimoBarraPx = 20f;
    private const float AltoMinimoTextoPx = 16f;

    [TestCase("Assets/Scenes/TableroBoss.unity", true)]
    [TestCase("Assets/Scenes/TableroAD.unity", false)]
    public void HUD_SeVeBienEnTodasLasResoluciones(string ruta, bool conBarra)
    {
        Scene escena = SceneManager.GetSceneByPath(ruta);
        bool abiertaPorElTest = false;

        if (!escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
            abiertaPorElTest = true;
        }

        try
        {
            RectTransform cronoRt = Buscar(escena, "Cronometro");
            RectTransform pausaRt = Buscar(escena, "BotonPausa");
            RectTransform barraRt = conBarra ? Buscar(escena, "Barra") : null;

            Canvas lienzoRaiz = cronoRt.GetComponentInParent<Canvas>(true).rootCanvas;
            CanvasScaler escalador = lienzoRaiz.GetComponent<CanvasScaler>();
            Transform raiz = lienzoRaiz.transform;

            TMP_Text tiempo = cronoRt.GetComponentInChildren<TMP_Text>(true);
            Assert.IsNotNull(tiempo, escena.name + ": el texto del tiempo tiene que estar dentro de Cronometro");

            foreach (Vector2Int res in Resoluciones)
            {
                float factor = Factor(escalador, res);
                Vector2 lienzo = new Vector2(res.x, res.y) / factor;
                string donde = escena.name + " en " + res.x + "x" + res.y + ": ";

                Rect crono = Caja(cronoRt, raiz, lienzo);
                Rect pausa = Caja(pausaRt, raiz, lienzo);

                Assert.IsTrue(Dentro(crono, lienzo),
                    donde + "el Cronometro se sale de la pantalla. Ajusta su Pos X / Pos Y o su Scale");
                Assert.IsFalse(crono.Overlaps(pausa),
                    donde + "el Cronometro tapa el BotonPausa. Sube o baja su Pos Y");

                float altoTexto = RectEnLienzo(tiempo.rectTransform, raiz, lienzo).height * factor;
                Assert.That(altoTexto, Is.GreaterThanOrEqualTo(AltoMinimoTextoPx),
                    donde + "los números del cronómetro son demasiado pequeños. Sube la Scale de Cronometro");

                if (!conBarra)
                    continue;

                Rect barraCaja = Caja(barraRt, raiz, lienzo);
                Assert.IsTrue(Dentro(barraCaja, lienzo),
                    donde + "la barra de vida se sale de la pantalla. Ajusta la Pos Y o la Scale de Barra");
                Assert.IsFalse(barraCaja.Overlaps(crono),
                    donde + "la barra de vida y el cronómetro se tapan");
                Assert.IsFalse(barraCaja.Overlaps(pausa),
                    donde + "la barra de vida tapa el BotonPausa");

                float altoBarra = RectEnLienzo(barraRt, raiz, lienzo).height * factor;
                Assert.That(altoBarra, Is.GreaterThanOrEqualTo(AltoMinimoBarraPx),
                    donde + "la barra de vida es demasiado pequeña. Sube la Scale de Barra");
            }
        }
        finally
        {
            if (abiertaPorElTest)
                EditorSceneManager.CloseScene(escena, true);
        }
    }

    // ---------- Ayudas ----------

    private static void Llamar(object objeto, string metodo)
    {
        objeto.GetType()
            .GetMethod(metodo, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)
            .Invoke(objeto, null);
    }

    private static RectTransform Buscar(Scene escena, string nombre)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (RectTransform rt in raiz.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == nombre)
                    return rt;

        Assert.Fail("No encuentro el objeto '" + nombre + "' en " + escena.name +
                    ". Comprueba que se llama exactamente así en el Hierarchy");
        return null;
    }

    // Factor de escala del Canvas para una resolución (igual que CanvasScaler)
    private static float Factor(CanvasScaler e, Vector2Int res)
    {
        if (e == null)
            return 1f;

        if (e.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
            return e.scaleFactor;

        if (e.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize)
            return 1f;

        Vector2 r = e.referenceResolution;
        float fx = res.x / r.x;
        float fy = res.y / r.y;

        switch (e.screenMatchMode)
        {
            case CanvasScaler.ScreenMatchMode.Expand:
                return Mathf.Min(fx, fy);
            case CanvasScaler.ScreenMatchMode.Shrink:
                return Mathf.Max(fx, fy);
            default:
                float l = Mathf.Lerp(Mathf.Log(fx, 2f), Mathf.Log(fy, 2f), e.matchWidthOrHeight);
                return Mathf.Pow(2f, l);
        }
    }

    // Caja que ocupa un objeto y todas sus imágenes y textos visibles
    private static Rect Caja(RectTransform rt, Transform raiz, Vector2 lienzo)
    {
        Rect caja = RectEnLienzo(rt, raiz, lienzo);
        bool hayGrafico = false;

        foreach (Graphic g in rt.GetComponentsInChildren<Graphic>(true))
        {
            if (!g.enabled || !g.gameObject.activeInHierarchy)
                continue;

            Rect r = RectEnLienzo(g.rectTransform, raiz, lienzo);
            caja = hayGrafico ? Unir(caja, r) : r;
            hayGrafico = true;
        }

        return caja;
    }

    private static Rect Unir(Rect a, Rect b)
    {
        return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin),
                               Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
    }

    private static bool Dentro(Rect r, Vector2 lienzo)
    {
        const float margen = 1f;
        return r.xMin >= -margen && r.yMin >= -margen &&
               r.xMax <= lienzo.x + margen && r.yMax <= lienzo.y + margen;
    }

    // Rectángulo del objeto en coordenadas del Canvas (0,0 = abajo a la izquierda)
    private static Rect RectEnLienzo(RectTransform rt, Transform raiz, Vector2 lienzo)
    {
        Vector2 tam = Tamano(rt, raiz, lienzo);
        Vector2 min = -Vector2.Scale(rt.pivot, tam);
        Vector2 a = ALienzo(rt, min, raiz, lienzo);
        Vector2 b = ALienzo(rt, min + tam, raiz, lienzo);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y),
                               Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    private static Vector2 Tamano(RectTransform rt, Transform raiz, Vector2 lienzo)
    {
        if (rt.transform == raiz)
            return lienzo;

        Vector2 padre = Tamano((RectTransform)rt.parent, raiz, lienzo);
        return Vector2.Scale(rt.anchorMax - rt.anchorMin, padre) + rt.sizeDelta;
    }

    private static Vector2 ALienzo(RectTransform rt, Vector2 punto, Transform raiz, Vector2 lienzo)
    {
        if (rt.transform == raiz)
            return punto + Vector2.Scale(rt.pivot, lienzo);

        RectTransform padre = (RectTransform)rt.parent;
        Vector2 tamPadre = Tamano(padre, raiz, lienzo);
        Vector2 minPadre = -Vector2.Scale(padre.pivot, tamPadre);
        Vector2 anclaMin = minPadre + Vector2.Scale(rt.anchorMin, tamPadre);
        Vector2 anclaMax = minPadre + Vector2.Scale(rt.anchorMax, tamPadre);
        Vector2 referencia = anclaMin + Vector2.Scale(anclaMax - anclaMin, rt.pivot);
        Vector2 enPadre = referencia + rt.anchoredPosition + Vector2.Scale((Vector2)rt.localScale, punto);

        return ALienzo(padre, enPadre, raiz, lienzo);
    }
}