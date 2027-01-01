using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Moverse por los menus sin raton:
// flechas / WASD / cruceta / stick para cambiar de boton y Enter / Espacio / A para pulsarlo.
// El boton marcado se ve igual que cuando pasas el raton por encima (sube un poco) y, si se usa
// Con teclado / mando, y tambien con el raton encima, sale un borde amarillo que brilla y una flechita al lado.
// La añaden MenuInicio (menus) y PartidaManager (pausa y pantalla final).
public class NavegacionMenu : MonoBehaviour
{
    public Func<GameObject> panelActual;   // pantalla que se ve ahora
    public Func<bool> ignorar;             // pantallas que usan el mando a su manera (unirse)
    public Func<bool> soloMarcar;          // otro script mueve la seleccion: aqui solo se ve cual esta marcado
    public Func<GameObject> botonAlAbrir;  // boton que sale marcado al abrir una pantalla (si no, el primero)

    [SerializeField] private float escalaMarcado = 1f;   // el marcado no crece (solo sube un poco, como con el raton)

    [SerializeField] private float esperaAlAbrir = 0.2f;   // al salir una pantalla, no se pulsa nada sin querer
    [SerializeField] private float esperaRepetir = 0.3f;   // al dejar pulsada una flecha, cuanto tarda en repetir
    [SerializeField] private float ratonParaQuitar = 40f;  // pixeles que hay que mover el raton para que mande el raton

    private GameObject marcado;
    private const float VelocidadEscala = 10f;   // el boton marcado crece / vuelve poco a poco, sin saltos
    private readonly System.Collections.Generic.Dictionary<Transform, Vector3> volviendo =
        new System.Collections.Generic.Dictionary<Transform, Vector3>();
    private GameObject marcadoAntes;   // el ultimo boton marcado (para volver a el)
    private Vector3 escalaOriginal = Vector3.one;
    private GameObject antesDeEspacio;
    private GameObject ultimoPanel;
    private float abiertoEn;
    private float siguienteAjuste;
    private bool marcarAlAbrir;
    private float ratonMovido;
    private float ultimoRaton = -10f;
    private bool usandoTeclado;   // teclado / mando: el borde va al boton marcado; raton: al que tiene el raton encima
    private GameObject bajoRaton;
    private static readonly List<RaycastResult> tocados = new List<RaycastResult>();

    // Borde amarillo + flechita del boton marcado
    private RectTransform marco;
    private RectTransform marcoLuz, marcoBorde, marcoFlecha;
    private Image imgLuz;
    private static Sprite spriteAro, spriteLuz, spriteFlecha;
    private const float Margen = 8f;   // separacion entre el boton y el borde

    private void Start()
    {
        // Al dejar pulsada una flecha, que empiece a repetir antes (antes 0,5 s)
        InputSystemUIInputModule modulo = FindFirstObjectByType<InputSystemUIInputModule>();
        if (modulo != null)
        {
            modulo.moveRepeatDelay = esperaRepetir;
            modulo.moveRepeatRate = 0.1f;
        }
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null)
            return;

        // Con que se esta manejando ahora: teclado / mando (sale el borde) o raton (no sale)
        if (SePulsoDireccion() || SePulsoAceptar())
            usandoTeclado = true;
        if (Mouse.current != null &&
            (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))
            usandoTeclado = false;

        bajoRaton = null;
        if (ignorar != null && ignorar())
        {
            Marcar(null);
            return;
        }

        // Elegir personaje por turnos: lo mueve MenuInicio, aqui solo se ensena el marcado
        if (soloMarcar != null && soloMarcar())
        {
            // Aqui el raton tambien marca (p. ej. el boton Volver)
            GameObject pantalla = panelActual != null ? panelActual() : null;
            if (!usandoTeclado && pantalla != null)
                bajoRaton = BotonBajoRaton(es, pantalla);
            Marcar(Valido(es.currentSelectedGameObject) ? es.currentSelectedGameObject : null);
            return;
        }

        GameObject panel = panelActual != null ? panelActual() : null;

        // Durante la partida (sin menu en pantalla) no hay ningun boton marcado:
        // asi Espacio / Enter (burbuja) no pulsan la pausa sin querer
        if (panel == null)
        {
            if (es.currentSelectedGameObject != null)
                es.SetSelectedGameObject(null);
            ultimoPanel = null;
            antesDeEspacio = null;
            Marcar(null);
            return;
        }

        if (panel != ultimoPanel)
        {
            ultimoPanel = panel;
            abiertoEn = Time.unscaledTime;
            marcarAlAbrir = true;
            siguienteAjuste = 0f;

            // Si lo marcado es de la pantalla de antes (p. ej. el boton Salir al abrir "¿Salir?"),
            // se quita: asi las flechas no se van a botones que estan detras
            GameObject sel = es.currentSelectedGameObject;
            if (sel != null && !sel.transform.IsChildOf(panel.transform))
            {
                es.SetSelectedGameObject(null);
                marcadoAntes = null;
            }
        }

        if (!usandoTeclado)
            bajoRaton = BotonBajoRaton(es, panel);

        // Las flechas van solo a los botones de esta pantalla, en linea recta (se revisa a menudo
        // porque los botones se activan / desactivan)
        if (Time.unscaledTime >= siguienteAjuste)
        {
            siguienteAjuste = Time.unscaledTime + 0.25f;
            AjustarNavegacion(panel);
        }

        // Si se mueve el raton de verdad (no un temblor) o se hace clic, manda el raton
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)
                ultimoRaton = Time.unscaledTime;

            ratonMovido = Mathf.Max(0f, ratonMovido - 60f * Time.unscaledDeltaTime) +
                          Mouse.current.delta.ReadValue().magnitude;
            if (ratonMovido > ratonParaQuitar)
            {
                ratonMovido = 0f;
                ultimoRaton = Time.unscaledTime;
                usandoTeclado = false;
                es.SetSelectedGameObject(null);
            }
        }

        // Al abrir una pantalla ya sale marcado el primer boton (si no se esta usando el raton),
        // asi la primera flecha ya mueve y no hay que pulsar una vez "para nada"
        if (marcarAlAbrir && Time.unscaledTime - abiertoEn > esperaAlAbrir)
        {
            marcarAlAbrir = false;
            if (!Valido(es.currentSelectedGameObject) && Time.unscaledTime - ultimoRaton > 1f)
            {
                MarcarAlAbrir(es, panel);
                antesDeEspacio = null;
                usandoTeclado = true;
                Marcar(es.currentSelectedGameObject);
                return;
            }
        }

        // Si no hay ningun boton marcado y se pulsa una direccion o Enter / Espacio / A,
        // se marca el primero (esa pulsacion solo marca, no pulsa)
        if (!Valido(es.currentSelectedGameObject) && Time.unscaledTime - abiertoEn > esperaAlAbrir &&
            (SePulsoDireccion() || SePulsoAceptar()))
        {
            // Vuelve al ultimo boton que estaba marcado en esta pantalla (no al primero)
            if (Valido(marcadoAntes) && marcadoAntes.transform.IsChildOf(panel.transform))
                es.SetSelectedGameObject(marcadoAntes);
            else
                MarcarAlAbrir(es, panel);
            antesDeEspacio = null;   // que este Espacio no pulse el boton
            ratonMovido = 0f;
            Marcar(es.currentSelectedGameObject);
            return;
        }

        antesDeEspacio = es.currentSelectedGameObject;
        Marcar(es.currentSelectedGameObject);
    }

    // Espacio tambien pulsa el boton (Enter y A ya los hace el EventSystem).
    // Se hace aqui para no pulsar dos veces si el EventSystem ya cambio de pantalla.
    private void LateUpdate()
    {
        AnimarEscalas();
        ActualizarMarco();

        EventSystem es = EventSystem.current;
        if (es == null || !es.sendNavigationEvents || (ignorar != null && ignorar()))
            return;

        GameObject sel = es.currentSelectedGameObject;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame &&
            Valido(sel) && sel == antesDeEspacio && antesDeEspacio != null)
            ExecuteEvents.Execute(sel, new BaseEventData(es), ExecuteEvents.submitHandler);
    }

    // ---------- Flechas estrictas ----------
    // Izquierda / derecha: solo a los botones de la MISMA FILA.
    // Arriba / abajo: solo a los que estan mas arriba / mas abajo (el mas cercano, mejor si esta en su columna).
    // Nunca a botones de otra pantalla ni a los que estan apagados.

    private struct Caja
    {
        public Selectable s;
        public Vector2 centro;
        public Vector2 tam;
    }

    private static readonly List<Caja> cajas = new List<Caja>();
    private static readonly Vector3[] esquinas = new Vector3[4];

    public static void AjustarNavegacion(GameObject panel)
    {
        if (panel == null)
            return;

        cajas.Clear();
        foreach (Selectable s in panel.GetComponentsInChildren<Selectable>())
        {
            if (!s.gameObject.activeInHierarchy || !s.IsInteractable() || s is Scrollbar)
                continue;
            RectTransform rt = s.transform as RectTransform;
            if (rt == null)
                continue;
            rt.GetWorldCorners(esquinas);
            cajas.Add(new Caja
            {
                s = s,
                centro = (esquinas[0] + esquinas[2]) * 0.5f,
                tam = new Vector2(Mathf.Abs(esquinas[2].x - esquinas[0].x), Mathf.Abs(esquinas[2].y - esquinas[0].y))
            });
        }

        foreach (Caja c in cajas)
        {
            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                wrapAround = false,
                selectOnLeft = EnFila(c, -1f),
                selectOnRight = EnFila(c, 1f),
                selectOnUp = EnColumna(c, 1f),
                selectOnDown = EnColumna(c, -1f)
            };
            c.s.navigation = nav;
        }
    }

    // El mas cercano a la izquierda (lado = -1) o derecha (lado = 1) que este en la misma fila
    private static Selectable EnFila(Caja c, float lado)
    {
        Selectable mejor = null;
        float distMejor = float.MaxValue;
        foreach (Caja o in cajas)
        {
            if (o.s == c.s)
                continue;
            float dx = (o.centro.x - c.centro.x) * lado;
            bool mismaFila = MismaFila(c, o);
            if (dx > 1f && mismaFila && dx < distMejor)
            {
                distMejor = dx;
                mejor = o.s;
            }
        }
        return mejor;
    }

    // Misma fila: sus centros estan casi a la misma altura (Salir / START / ¿Como jugar? no estan
    // exactamente alineados, por eso hay margen)
    private static bool MismaFila(Caja a, Caja b)
    {
        return Mathf.Abs(a.centro.y - b.centro.y) < Mathf.Max(a.tam.y, b.tam.y) * 0.75f;
    }

    // El mas cercano arriba (lado = 1) o abajo (lado = -1); si hay alguno en su columna, ese
    private static Selectable EnColumna(Caja c, float lado)
    {
        Selectable mejor = null;
        float puntosMejor = float.MaxValue;
        foreach (Caja o in cajas)
        {
            if (o.s == c.s)
                continue;
            float dy = (o.centro.y - c.centro.y) * lado;
            if (dy <= 0f || MismaFila(c, o))
                continue;   // no esta arriba / abajo (o esta en la misma fila: eso es izquierda / derecha)
            float dx = Mathf.Abs(o.centro.x - c.centro.x);
            bool enColumna = dx < Mathf.Max(c.tam.x, o.tam.x) * 0.5f;
            float puntos = dy + dx * 0.5f - (enColumna ? 100000f : 0f);
            if (puntos < puntosMejor)
            {
                puntosMejor = puntos;
                mejor = o.s;
            }
        }
        return mejor;
    }

    // El boton que pide la pantalla (p. ej. el siguiente paso del menu) o, si no, el primero
    private void MarcarAlAbrir(EventSystem es, GameObject panel)
    {
        GameObject preferido = botonAlAbrir != null ? botonAlAbrir() : null;
        if (Valido(preferido) && preferido.transform.IsChildOf(panel.transform))
            es.SetSelectedGameObject(preferido);
        else
            PartidaManager.SeleccionarPrimerBoton(panel);
    }

    private static bool Valido(GameObject go)
    {
        if (go == null || !go.activeInHierarchy)
            return false;
        Selectable s = go.GetComponent<Selectable>();
        return s != null && s.IsInteractable();
    }

    private static bool SePulsoAceptar()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame ||
                          k.spaceKey.wasPressedThisFrame))
            return true;
        foreach (Gamepad m in Gamepad.all)
            if (m.buttonSouth.wasPressedThisFrame)
                return true;
        return false;
    }

    private static bool SePulsoDireccion()
    {
        Keyboard k = Keyboard.current;
        if (k != null && (k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame ||
                          k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame ||
                          k.wKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame ||
                          k.sKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame ||
                          k.tabKey.wasPressedThisFrame))
            return true;

        foreach (Gamepad m in Gamepad.all)
        {
            if (m.dpad.up.wasPressedThisFrame || m.dpad.down.wasPressedThisFrame ||
                m.dpad.left.wasPressedThisFrame || m.dpad.right.wasPressedThisFrame ||
                m.leftStick.ReadValue().sqrMagnitude > 0.25f)
                return true;
        }
        return false;
    }

    // Hace que el boton marcado se vea "encima": avisa a BotonFlotante / LuzPersonaje
    // como si pasara el raton, y lo agranda un poco
    private void Marcar(GameObject nuevo)
    {
        if (nuevo == marcado)
            return;

        EventSystem es = EventSystem.current;
        if (marcado != null)
        {
            volviendo[marcado.transform] = escalaOriginal;   // vuelve a su tamano poco a poco
            if (es != null)
                ExecuteEvents.Execute(marcado, new PointerEventData(es), ExecuteEvents.pointerExitHandler);
        }

        marcado = nuevo;
        if (nuevo != null)
            marcadoAntes = nuevo;

        if (marcado != null)
        {
            // Si estaba volviendo a su tamano, su tamano de verdad es el que se guardo
            if (volviendo.TryGetValue(marcado.transform, out Vector3 guardada))
            {
                escalaOriginal = guardada;
                volviendo.Remove(marcado.transform);
            }
            else
            {
                escalaOriginal = marcado.transform.localScale;
            }
            if (es != null)
                ExecuteEvents.Execute(marcado, new PointerEventData(es), ExecuteEvents.pointerEnterHandler);
        }
    }

    // El marcado va creciendo hasta su tamano "marcado" y los demas vuelven al suyo
    private void AnimarEscalas()
    {
        float k = 1f - Mathf.Exp(-VelocidadEscala * Time.unscaledDeltaTime);
        if (marcado != null)
            marcado.transform.localScale = Vector3.Lerp(marcado.transform.localScale, escalaOriginal * escalaMarcado, k);

        if (volviendo.Count == 0)
            return;
        var listos = new System.Collections.Generic.List<Transform>();
        foreach (var par in volviendo)
        {
            if (par.Key == null) { listos.Add(par.Key); continue; }
            par.Key.localScale = Vector3.Lerp(par.Key.localScale, par.Value, k);
            if ((par.Key.localScale - par.Value).sqrMagnitude < 0.00001f)
            {
                par.Key.localScale = par.Value;
                listos.Add(par.Key);
            }
        }
        foreach (Transform t in listos)
            volviendo.Remove(t);
    }

    // ---------- Borde amarillo + flechita ----------

    // El boton de esta pantalla que tiene el raton encima (si algo lo tapa, p. ej. el velo de "¿Salir?", ninguno)
    private static GameObject BotonBajoRaton(EventSystem es, GameObject panel)
    {
        if (Mouse.current == null)
            return null;
        PointerEventData ped = new PointerEventData(es) { position = Mouse.current.position.ReadValue() };
        tocados.Clear();
        es.RaycastAll(ped, tocados);
        if (tocados.Count == 0 || tocados[0].gameObject == null)
            return null;
        Selectable s = tocados[0].gameObject.GetComponentInParent<Selectable>();
        if (s == null || !s.IsInteractable() || !s.transform.IsChildOf(panel.transform))
            return null;
        return s.gameObject;
    }

    private void ActualizarMarco()
    {
        GameObject boton = usandoTeclado ? marcado : bajoRaton;
        bool ver = boton != null && boton.activeInHierarchy &&
                   boton.GetComponent("LuzPersonaje") == null;   // los personajes ya tienen su luz
        Canvas lienzo = ver ? boton.GetComponentInParent<Canvas>() : null;
        if (lienzo == null)
        {
            if (marco != null)
                marco.gameObject.SetActive(false);
            return;
        }
        lienzo = lienzo.rootCanvas;
        RectTransform rl = (RectTransform)lienzo.transform;

        if (marco == null)
            CrearMarco();
        if (marco.parent != rl)
            marco.SetParent(rl, false);
        marco.gameObject.SetActive(true);
        if (marco.GetSiblingIndex() != rl.childCount - 1)
            marco.SetAsLastSibling();   // encima de todo (tambien del "¿Salir?")

        // Sigue a la parte que se ve del boton ("Visual" sube con BotonFlotante)
        RectTransform objetivo = boton.transform.Find("Visual") as RectTransform;
        if (objetivo == null)
            objetivo = (RectTransform)boton.transform;
        objetivo.GetWorldCorners(esquinas);
        Vector3 a = rl.InverseTransformPoint(esquinas[0]);
        Vector3 b = rl.InverseTransformPoint(esquinas[2]);
        Vector2 centro = (a + b) * 0.5f;
        float ancho = Mathf.Abs(b.x - a.x), alto = Mathf.Abs(b.y - a.y);

        // Las tarjetas altas (modo de juego, n de jugadores) ya tienen su propio efecto:
        // ahi el borde quedaria como un ovalo raro
        if (alto > ancho * 1.15f)
        {
            marco.gameObject.SetActive(false);
            return;
        }

        float t = Time.unscaledTime;
        float latido = Mathf.Sin(t * 5f);
        float margen = Margen + 2f * latido;

        marco.localPosition = new Vector3(centro.x, centro.y, 0f);
        marco.localRotation = Quaternion.identity;
        marco.localScale = Vector3.one;

        float ppu = lienzo.referencePixelsPerUnit / 100f;
        Vector2 tamBorde = new Vector2(ancho, alto) + Vector2.one * (2f * margen);
        marcoBorde.sizeDelta = tamBorde;
        marcoBorde.GetComponent<Image>().pixelsPerUnitMultiplier = 126f * ppu / Mathf.Max(1f, tamBorde.y);

        Vector2 tamLuz = tamBorde + Vector2.one * 28f;
        marcoLuz.sizeDelta = tamLuz;
        imgLuz.pixelsPerUnitMultiplier = 126f * ppu / Mathf.Max(1f, tamLuz.y);
        imgLuz.color = new Color(1f, 0.9f, 0.35f, 0.55f + 0.3f * latido);

        // Flechita a la izquierda (si no cabe, a la derecha mirando al boton)
        float lado = Mathf.Clamp(alto * 0.5f, 24f, 44f);
        float vaiven = 5f * (0.5f + 0.5f * Mathf.Sin(t * 6f));
        float xIzq = -tamBorde.x * 0.5f - lado * 0.6f - vaiven;
        bool izquierda = centro.x + xIzq - lado * 0.5f > rl.rect.xMin + 4f;
        marcoFlecha.sizeDelta = new Vector2(lado, lado);
        marcoFlecha.anchoredPosition = new Vector2(izquierda ? xIzq : -xIzq, 0f);
        marcoFlecha.localScale = new Vector3(izquierda ? 1f : -1f, 1f, 1f);
    }

    private void CrearMarco()
    {
        GameObject o = new GameObject("MarcoMarcado", typeof(RectTransform), typeof(CanvasGroup));
        marco = (RectTransform)o.transform;
        marco.sizeDelta = Vector2.zero;
        CanvasGroup cg = o.GetComponent<CanvasGroup>();
        cg.blocksRaycasts = false;   // no molesta al raton
        cg.interactable = false;

        marcoLuz = CrearParte("Luz", SpriteLuz(), true, out imgLuz);
        marcoBorde = CrearParte("Borde", SpriteAro(), true, out _);
        marcoFlecha = CrearParte("Flecha", SpriteFlecha(), false, out _);
    }

    private RectTransform CrearParte(string nombre, Sprite sprite, bool estirar, out Image img)
    {
        GameObject o = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        RectTransform rt = (RectTransform)o.transform;
        rt.SetParent(marco, false);
        img = o.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.type = estirar ? Image.Type.Sliced : Image.Type.Simple;
        img.fillCenter = true;
        return rt;
    }

    // Aro amarillo (se estira con 9-slice: los lados quedan redondos, asi vale para pastillas y circulos)
    private static Sprite SpriteAro()
    {
        if (spriteAro != null) return spriteAro;
        const int n = 128;
        const float r = 63.5f, grosor = 14f;
        Color amarillo = new Color(1f, 0.92f, 0.4f), naranja = new Color(0.85f, 0.5f, 0.1f);
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float dentro = Mathf.Clamp01(r - d) * Mathf.Clamp01(d - (r - grosor));
                float bordeOscuro = Mathf.Abs(d - (r - grosor * 0.5f)) / (grosor * 0.5f);   // 0 centro, 1 orillas
                Color c = Color.Lerp(amarillo, naranja, Mathf.SmoothStep(0.55f, 1f, bordeOscuro));
                c.a = dentro;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        spriteAro = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                                  SpriteMeshType.FullRect, new Vector4(63, 63, 63, 63));
        return spriteAro;
    }

    // Brillo suave alrededor del aro (se tiñe con el color de la Image y late)
    private static Sprite SpriteLuz()
    {
        if (spriteLuz != null) return spriteLuz;
        const int n = 128;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float k = (d - 48f) / 9f;   // el brillo esta sobre el aro y se apaga hacia fuera y dentro
                float a = Mathf.Exp(-k * k) * Mathf.Clamp01(63.5f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        spriteLuz = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f, 0,
                                  SpriteMeshType.FullRect, new Vector4(63, 63, 63, 63));
        return spriteLuz;
    }

    // Flechita amarilla que apunta a la derecha (con borde naranja)
    private static Sprite SpriteFlecha()
    {
        if (spriteFlecha != null) return spriteFlecha;
        const int n = 64;
        Vector2 p0 = new Vector2(8f, 6f), p1 = new Vector2(8f, 58f), p2 = new Vector2(58f, 32f);
        Color amarillo = new Color(1f, 0.92f, 0.4f), naranja = new Color(0.8f, 0.45f, 0.1f);
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(Lado(p, p0, p1), Mathf.Min(Lado(p, p1, p2), Lado(p, p2, p0)));  // >0 dentro
                Color c = d > 5f ? amarillo : naranja;
                c.a = Mathf.Clamp01(d + 0.5f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        spriteFlecha = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        return spriteFlecha;
    }

    // Distancia con signo de p a la recta a-b (positiva hacia dentro del triangulo p0 p1 p2)
    private static float Lado(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 dir = (b - a).normalized;
        return -(dir.x * (p.y - a.y) - dir.y * (p.x - a.x));
    }

    private void OnDestroy()
    {
        if (marco != null)
            Destroy(marco.gameObject);
    }

    private void OnDisable()
    {
        if (marco != null)
            marco.gameObject.SetActive(false);
        Marcar(null);
        foreach (var par in volviendo)
            if (par.Key != null)
                par.Key.localScale = par.Value;
        volviendo.Clear();
    }
}
