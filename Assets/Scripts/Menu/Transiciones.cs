using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Cambios de escena con animacion (tarjeta #063):
//  - CargarTablero: pantalla de carga de ese tablero (su fondo, su logo dentro de una
//    burbuja que se va llenando, los 4 corriendo y un consejo). Dura al menos 1,5 s.
//  - IrAlMenu: la pantalla se cierra en una burbuja, se carga el menu y se abre otra vez.
// Vive en un objeto que no se borra al cambiar de escena y se borra solo al terminar.
public class Transiciones : MonoBehaviour
{
    public const float TiempoMinimoCarga = 1.5f;
    private const float TiempoFundido = 0.3f;
    private const float TiempoBurbuja = 1.1f;     // cerrarse (y otra vez abrirse) la burbuja
    private const float PausaCerrada = 0.3f;      // un momento todo oscuro entre las dos
    private const float TiempoAbrir = 2.2f;       // abrirse en el menu: lo que se ve crece siempre al mismo ritmo
    private static readonly Color Oscuro = new Color(0.12f, 0.09f, 0.2f, 1f);

    // true mientras la pantalla esta tapada (la cuenta atras espera a que termine)
    public static bool Tapando { get; private set; }

    private static Transiciones actual;

    // Cada Play en el editor empieza de cero (el proyecto no recarga el codigo al dar a Play)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        actual = null;
        Tapando = false;
    }

    private ConfigTransiciones config;
    private Image imagenAro;
    private RectTransform raiz;
    private CanvasGroup grupo;

    // ---------- Lo que llaman los demas scripts ----------

    public static void CargarTablero(string escena)
    {
        if (actual != null)
            return;
        Crear().StartCoroutine(actual.RutinaCarga(escena));
    }

    public static void IrAlMenu(string escena)
    {
        if (actual != null)
            return;
        Crear().StartCoroutine(actual.RutinaMenu(escena));
    }

    private static Transiciones Crear()
    {
        GameObject obj = new GameObject("Transiciones", typeof(RectTransform));
        DontDestroyOnLoad(obj);
        actual = obj.AddComponent<Transiciones>();
        actual.Montar();
        Tapando = true;
        return actual;
    }

    private void Montar()
    {
        config = Resources.Load<ConfigTransiciones>("ConfigTransiciones");

        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;   // encima de todo
        CanvasScaler escala = gameObject.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();   // mientras tapa, no se puede pulsar lo de detras

        raiz = (RectTransform)transform;
        grupo = gameObject.AddComponent<CanvasGroup>();
    }

    private void OnDestroy()
    {
        if (actual == this)
        {
            actual = null;
            Tapando = false;
        }
    }

    // ---------- Pantalla de carga ----------

    public enum Modo { Clasico, Diamante, Volcan }

    // Que pantalla de carga sale para cada escena
    public static Modo ModoDe(string escena)
    {
        if (escena == "TableroAD") return Modo.Diamante;
        if (escena == "TableroBoss") return Modo.Volcan;
        return Modo.Clasico;
    }

    private IEnumerator RutinaCarga(string escena)
    {
        Image relleno = MontarCarga(ModoDe(escena), out RectTransform[] personajes, out TextMeshProUGUI porcentaje);

        // Aparece
        yield return Fundir(0f, 1f);

        AsyncOperation op = SceneManager.LoadSceneAsync(escena);
        op.allowSceneActivation = false;
        float inicio = Time.unscaledTime;
        float mostrado = 0f;

        while (true)
        {
            float t = Time.unscaledTime - inicio;
            // La burbuja se llena con lo que va cargando, pero nunca mas rapido que 1,5 s
            float objetivo = Mathf.Min(t / TiempoMinimoCarga, Mathf.Clamp01(op.progress / 0.9f));
            mostrado = Mathf.MoveTowards(mostrado, objetivo, Time.unscaledDeltaTime * 1.5f);
            relleno.fillAmount = mostrado;
            porcentaje.text = "Cargando... " + Mathf.RoundToInt(mostrado * 100f) + " %";
            Saltitos(personajes, t);

            if (mostrado >= 1f && op.progress >= 0.9f)
                break;
            yield return null;
        }

        // El tiempo vuelve a la normalidad justo antes de entrar en la escena nueva
        // (la cuenta atras del tablero lo vuelve a parar en su Start)
        Time.timeScale = 1f;
        op.allowSceneActivation = true;
        while (!op.isDone)
            yield return null;
        yield return null;   // un fotograma para que la escena nueva se coloque

        // Desaparece
        yield return Fundir(1f, 0f);
        Destroy(gameObject);
    }

    private IEnumerator Fundir(float desde, float hasta)
    {
        for (float t = 0f; t < TiempoFundido; t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f))
        {
            grupo.alpha = Mathf.Lerp(desde, hasta, t / TiempoFundido);
            yield return null;
        }
        grupo.alpha = hasta;
    }

    private static void Saltitos(RectTransform[] personajes, float t)
    {
        for (int i = 0; i < personajes.Length; i++)
        {
            if (personajes[i] == null)
                continue;
            float salto = Mathf.Abs(Mathf.Sin(t * 7f + i * 0.9f)) * 26f;
            Vector2 p = personajes[i].anchoredPosition;
            p.y = -380f + salto;
            personajes[i].anchoredPosition = p;
        }
    }

    private Image MontarCarga(Modo modo, out RectTransform[] personajes, out TextMeshProUGUI porcentaje)
    {
        string nombre, objetivo;
        Color colorNombre, liquido;
        Sprite fondo, logo;
        string[] consejos;
        switch (modo)
        {
            case Modo.Diamante:
                nombre = "ASALTO AL DIAMANTE";
                objetivo = "¡Lleva el diamante a tu base!";
                colorNombre = new Color(0.2f, 0.43f, 0.78f);
                liquido = new Color(0.43f, 0.75f, 0.98f, 0.85f);
                fondo = config != null ? config.fondoDiamante : null;
                logo = config != null ? config.logoDiamante : null;
                consejos = new[]
                {
                    "Consejo: con el diamante vas más lento",
                    "Consejo: quien lleva el diamante se ve más grande",
                    "Consejo: si te dan, se te cae el diamante"
                };
                break;
            case Modo.Volcan:
                nombre = "BOSS VOLCÁN";
                objetivo = "¡Derrota al volcán!";
                colorNombre = new Color(0.78f, 0.27f, 0.12f);
                liquido = new Color(1f, 0.47f, 0.16f, 0.85f);
                fondo = config != null ? config.fondoVolcan : null;
                logo = config != null ? config.logoVolcan : null;
                consejos = new[]
                {
                    "Consejo: cuando el suelo avisa, ¡apártate!",
                    "Consejo: el escudo te salva de un golpe",
                    "Consejo: con el patín vas 1,5 veces más rápido"
                };
                break;
            default:
                nombre = "CLÁSICO";
                objetivo = "¡El último en pie gana!";
                colorNombre = new Color(0.27f, 0.55f, 0.23f);
                liquido = new Color(0.43f, 0.78f, 0.35f, 0.85f);
                fondo = config != null ? config.fondoClasico : null;
                logo = config != null ? config.logoClasico : null;
                consejos = new[]
                {
                    "Consejo: las cajas pueden esconder power-ups",
                    "Consejo: la Burbuja +1 te deja poner una burbuja más",
                    "Consejo: con el patín vas 1,5 veces más rápido"
                };
                break;
        }

        // Fondo del tablero, un poco oscuro para que se lea bien
        Image bg = Imagen("Fondo", raiz, Vector2.zero, Vector2.zero, fondo);
        Estirar(bg.rectTransform);
        bg.color = fondo != null ? new Color(0.55f, 0.55f, 0.6f, 1f) : Oscuro;
        bg.preserveAspect = false;

        // Nombre del modo y lo que hay que hacer
        Texto("Nombre", nombre, new Vector2(0f, 420f), new Vector2(1600f, 120f), 96f, Color.white, true, colorNombre);
        Pastilla(new Vector2(0f, 330f), new Vector2(720f, 64f), new Color(0.1f, 0.07f, 0.16f, 0.72f));
        Texto("Objetivo", objetivo, new Vector2(0f, 330f), new Vector2(700f, 60f), 40f, Color.white, false, Color.clear);

        // Burbuja con el logo dentro, que se llena del color del tablero
        Vector2 centro = new Vector2(0f, 60f);
        Image rellenoImg = Imagen("Relleno", raiz, centro, Vector2.one * 300f, Circulo());
        rellenoImg.color = liquido;
        rellenoImg.type = Image.Type.Filled;
        rellenoImg.fillMethod = Image.FillMethod.Vertical;
        rellenoImg.fillOrigin = (int)Image.OriginVertical.Bottom;
        rellenoImg.fillAmount = 0f;

        if (modo == Modo.Clasico)
        {
            // Tres corazones, como en la carta del modo
            Imagen("Logo", raiz, centro + new Vector2(-42f, 26f), Vector2.one * 96f, logo).preserveAspect = true;
            Imagen("Logo", raiz, centro + new Vector2(42f, 26f), Vector2.one * 96f, logo).preserveAspect = true;
            Imagen("Logo", raiz, centro + new Vector2(0f, -40f), Vector2.one * 96f, logo).preserveAspect = true;
        }
        else
        {
            Imagen("Logo", raiz, centro, Vector2.one * 170f, logo).preserveAspect = true;
        }

        Image burbuja = Imagen("Burbuja", raiz, centro, Vector2.one * 330f, config != null ? config.burbuja : null);
        burbuja.preserveAspect = true;
        if (burbuja.sprite == null)
            burbuja.enabled = false;

        porcentaje = Texto("Cargando", "Cargando... 0 %", new Vector2(0f, -170f), new Vector2(700f, 60f), 42f,
                           Color.white, true, new Color(0.1f, 0.07f, 0.16f));

        // Los 4 corriendo
        GameSettings.PlayerColor[] colores =
            { GameSettings.PlayerColor.Rojo, GameSettings.PlayerColor.Amarillo, GameSettings.PlayerColor.Azul, GameSettings.PlayerColor.Verde };
        personajes = new RectTransform[colores.Length];
        for (int i = 0; i < colores.Length; i++)
        {
            Image p = Imagen("Personaje", raiz, new Vector2(-240f + i * 160f, -380f), Vector2.one * 120f,
                             AspectoPersonaje.Cargar(colores[i], "derecha", 1));
            p.preserveAspect = true;
            if (p.sprite == null)
                p.enabled = false;
            personajes[i] = p.rectTransform;
        }

        // Consejo (cambia cada vez)
        Pastilla(new Vector2(0f, -490f), new Vector2(1000f, 58f), new Color(0.1f, 0.07f, 0.16f, 0.7f));
        Texto("Consejo", consejos[Random.Range(0, consejos.Length)], new Vector2(0f, -490f), new Vector2(980f, 54f), 32f,
              new Color(1f, 0.94f, 0.78f), false, Color.clear);

        grupo.alpha = 0f;
        return rellenoImg;
    }

    // ---------- Ir al menu: se cierra en una burbuja y se abre ----------

    private IEnumerator RutinaMenu(string escena)
    {
        RectTransform hueco = MontarBurbujaQueTapa(out RectTransform[] tapas, out RectTransform aro);
        float grande = Diagonal() * 1.15f;

        yield return CambiarHueco(hueco, tapas, aro, grande, 0f, true);
        yield return new WaitForSecondsRealtime(PausaCerrada);

        Time.timeScale = 1f;   // el menu va con el tiempo normal
        AsyncOperation op = SceneManager.LoadSceneAsync(escena);
        while (!op.isDone)
            yield return null;
        // Unos fotogramas para que el menu termine de colocarse (el primero suele ir a tirones)
        for (int i = 0; i < 3; i++)
            yield return null;

        yield return CambiarHueco(hueco, tapas, aro, 0f, grande, false);
        Destroy(gameObject);
    }

    private float Diagonal()
    {
        Rect r = raiz.rect;
        float w = r.width > 0f ? r.width : 1920f;
        float h = r.height > 0f ? r.height : 1080f;
        return Mathf.Sqrt(w * w + h * h);
    }

    private IEnumerator CambiarHueco(RectTransform hueco, RectTransform[] tapas, RectTransform aro,
                                     float desde, float hasta, bool cerrando)
    {
        float duracion = cerrando ? TiempoBurbuja : TiempoAbrir;
        // El paso de tiempo se limita: si un fotograma va lento (al cargar la escena)
        // la burbuja no da un salto, sigue abriendose poco a poco
        for (float t = 0f; t < duracion; t += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f))
        {
            float p = t / duracion;
            // Al cerrar acelera. Al abrir, lo que se ve de la pantalla crece al mismo ritmo
            // (la raiz cuadrada hace que al final, cuando solo quedan las esquinas, no vaya de golpe)
            p = cerrando ? p * p : Mathf.Sqrt(p);
            PonerHueco(hueco, tapas, aro, Mathf.Lerp(desde, hasta, p));
            // La burbuja se va haciendo transparente mientras se abre, sin desaparecer de golpe
            if (!cerrando && imagenAro != null)
                imagenAro.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - p * 1.2f));
            yield return null;
        }
        PonerHueco(hueco, tapas, aro, hasta);
    }

    // El hueco redondo deja ver la escena; lo de alrededor queda oscuro
    private static void PonerHueco(RectTransform hueco, RectTransform[] tapas, RectTransform aro, float tam)
    {
        const float lejos = 6000f;
        hueco.sizeDelta = Vector2.one * tam;
        tapas[0].anchoredPosition = new Vector2(-tam / 2f - lejos / 2f, 0f);   // izquierda
        tapas[0].sizeDelta = new Vector2(lejos, lejos * 2f);
        tapas[1].anchoredPosition = new Vector2(tam / 2f + lejos / 2f, 0f);    // derecha
        tapas[1].sizeDelta = new Vector2(lejos, lejos * 2f);
        tapas[2].anchoredPosition = new Vector2(0f, tam / 2f + lejos / 2f);    // arriba
        tapas[2].sizeDelta = new Vector2(tam, lejos);
        tapas[3].anchoredPosition = new Vector2(0f, -tam / 2f - lejos / 2f);   // abajo
        tapas[3].sizeDelta = new Vector2(tam, lejos);
        aro.sizeDelta = Vector2.one * tam * 1.04f;
        aro.gameObject.SetActive(tam > 8f);
    }

    private RectTransform MontarBurbujaQueTapa(out RectTransform[] tapas, out RectTransform aro)
    {
        Image hueco = Imagen("Hueco", raiz, Vector2.zero, Vector2.zero, Hueco());
        hueco.color = Oscuro;
        tapas = new RectTransform[4];
        for (int i = 0; i < 4; i++)
        {
            Image tapa = Imagen("Tapa", raiz, Vector2.zero, Vector2.zero, null);
            tapa.color = Oscuro;
            tapas[i] = tapa.rectTransform;
        }
        Image borde = Imagen("Aro", raiz, Vector2.zero, Vector2.zero, config != null ? config.burbuja : null);
        if (borde.sprite == null)
        {
            borde.sprite = Hueco();
            borde.color = new Color(1f, 1f, 1f, 0f);
        }
        aro = borde.rectTransform;
        imagenAro = config != null && config.burbuja != null ? borde : null;   // sin dibujo de burbuja no hay que tocarla
        PonerHueco(hueco.rectTransform, tapas, aro, Diagonal() * 1.15f);
        return hueco.rectTransform;
    }

    // ---------- Ayudas para montar la interfaz ----------

    private Image Imagen(string nombre, Transform padre, Vector2 pos, Vector2 tam, Sprite sprite)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = true;
        return img;
    }

    private static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void Pastilla(Vector2 pos, Vector2 tam, Color color)
    {
        Image img = Imagen("Pastilla", raiz, pos, tam, Pildora());
        img.type = Image.Type.Sliced;
        img.color = color;
    }

    private TextMeshProUGUI Texto(string nombre, string texto, Vector2 pos, Vector2 tam, float tamLetra,
                                  Color color, bool titulo, Color borde)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(raiz, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset fuente = config == null ? null : (titulo ? config.fuenteTitulo : config.fuenteTexto);
        if (fuente != null)
            t.font = fuente;
        t.text = texto;
        t.fontSize = tamLetra;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = tamLetra * 0.5f;
        t.fontSizeMax = tamLetra;
        t.raycastTarget = false;
        if (borde.a > 0f && Application.isPlaying)
        {
            t.outlineColor = borde;
            t.outlineWidth = 0.28f;
        }
        return t;
    }

    private static Sprite circulo, hueco, pildora;

    // Circulo blanco relleno (para el liquido de la burbuja)
    private static Sprite Circulo()
    {
        if (circulo != null)
            return circulo;
        const int n = 128;
        Texture2D tex = NuevaTextura(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(n / 2f - 3f - d)));
            }
        tex.Apply();
        circulo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return circulo;
    }

    // Cuadrado blanco con un agujero redondo (las esquinas tapan, el centro deja ver)
    private static Sprite Hueco()
    {
        if (hueco != null)
            return hueco;
        const int n = 256;
        Texture2D tex = NuevaTextura(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(d - n / 2f + 1f)));
            }
        tex.Apply();
        hueco = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return hueco;
    }

    // Rectangulo con las puntas redondas (se estira sin deformar)
    private static Sprite Pildora()
    {
        if (pildora != null)
            return pildora;
        const int n = 64;
        const float r = 30f;
        Texture2D tex = NuevaTextura(n, n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, r, n - r);
                float cy = Mathf.Clamp(y + 0.5f, r, n - r);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f)));
            }
        tex.Apply();
        pildora = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                                SpriteMeshType.FullRect, new Vector4(31f, 31f, 31f, 31f));
        return pildora;
    }

    private static Texture2D NuevaTextura(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }
}
