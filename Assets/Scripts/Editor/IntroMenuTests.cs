using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

// Tarjeta #063: despues de la entrada animada todo queda en su sitio y los botones funcionan
public class IntroMenuTests
{
    private GameObject canvas;
    private RectTransform panel;
    private RectTransform tituloImg;
    private Button[] botones;
    private RectTransform[] visuales;

    [SetUp]
    public void Montar()
    {
        IntroMenu.YaVista = false;

        canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
        panel = Rect("PanelPrincipal", canvas.transform, Vector2.zero, new Vector2(1920f, 1080f));

        RectTransform titulo = Rect("Titulo", panel, new Vector2(0f, 300f), new Vector2(1500f, 440f));
        tituloImg = Rect("TituloImg", titulo, Vector2.zero, new Vector2(1500f, 440f));
        tituloImg.gameObject.AddComponent<Image>();

        botones = new Button[3];
        visuales = new RectTransform[3];
        for (int i = 0; i < 3; i++)
        {
            RectTransform b = Rect("Boton" + i, panel, new Vector2(0f, -i * 150f), new Vector2(900f, 140f));
            b.gameObject.AddComponent<Image>();
            botones[i] = b.gameObject.AddComponent<Button>();
            // Como el "Visual" que crea BotonFlotante
            visuales[i] = Rect("Visual", b, Vector2.zero, Vector2.zero);
        }
    }

    [TearDown]
    public void Quitar()
    {
        Object.DestroyImmediate(canvas);
        IntroMenu.YaVista = false;
    }

    private static RectTransform Rect(string nombre, Transform padre, Vector2 pos, Vector2 tam)
    {
        GameObject o = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)o.transform;
        rt.SetParent(padre, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    [Test]
    public void AlEmpezar_ElMenuNoSePuedeTocar()
    {
        IntroMenu intro = canvas.AddComponent<IntroMenu>();
        Assert.IsTrue(intro.Preparar(panel.gameObject));

        Assert.IsTrue(IntroMenu.EnMarcha, "la entrada esta en marcha");
        foreach (Button b in botones)
        {
            CanvasGroup g = b.GetComponent<CanvasGroup>();
            Assert.IsNotNull(g);
            Assert.IsFalse(g.interactable, "mientras sale la entrada no se pueden pulsar los botones");
            Assert.AreEqual(0f, g.alpha, 0.001f, "los botones aun no se ven");
        }
        Assert.AreNotEqual(Vector3.one, tituloImg.localScale, "el titulo empieza gigante");

        intro.Terminar();
    }

    [Test]
    public void AlTerminar_TodoQuedaEnSuSitio()
    {
        Vector3 tituloPos = tituloImg.localPosition;
        Vector3 tituloEscala = tituloImg.localScale;
        Vector3[] botonPos = new Vector3[3];
        Vector2[] visualPos = new Vector2[3];
        for (int i = 0; i < 3; i++)
        {
            botonPos[i] = botones[i].transform.localPosition;
            visualPos[i] = visuales[i].anchoredPosition;
        }

        IntroMenu intro = canvas.AddComponent<IntroMenu>();
        intro.Preparar(panel.gameObject);
        intro.Terminar();

        Assert.AreEqual(tituloPos, tituloImg.localPosition, "el titulo vuelve a su sitio");
        Assert.AreEqual(tituloEscala, tituloImg.localScale, "el titulo vuelve a su tamano");
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(botonPos[i], botones[i].transform.localPosition, "el boton " + i + " no se ha movido");
            Assert.AreEqual(visualPos[i].x, visuales[i].anchoredPosition.x, 0.001f, "el dibujo del boton " + i + " esta en su sitio");
            Assert.AreEqual(Vector3.one, botones[i].transform.localScale, "el boton " + i + " tiene su tamano");
        }
        Assert.IsFalse(IntroMenu.EnMarcha);
        Assert.IsTrue(IntroMenu.YaVista, "la entrada ya no sale otra vez");
    }

    [Test]
    public void AlTerminar_LosBotonesFuncionan()
    {
        IntroMenu intro = canvas.AddComponent<IntroMenu>();
        intro.Preparar(panel.gameObject);
        intro.Terminar();

        foreach (Button b in botones)
        {
            Assert.IsTrue(b.interactable);
            CanvasGroup g = b.GetComponent<CanvasGroup>();
            // El CanvasGroup que puso la entrada se quita; si queda, tiene que dejar pulsar
            if (g != null)
            {
                Assert.IsTrue(g.interactable);
                Assert.IsTrue(g.blocksRaycasts);
                Assert.AreEqual(1f, g.alpha, 0.001f);
            }

            int pulsado = 0;
            b.onClick.AddListener(() => pulsado++);
            b.onClick.Invoke();
            Assert.AreEqual(1, pulsado, "el boton responde");
        }

        // No queda nada de la entrada tapando el menu
        Assert.IsNull(panel.Find("VeloIntro"));
        Assert.IsNull(panel.Find("PulsaIntro"));
        Assert.IsNull(panel.Find("SaludaIntro"));
    }
}
