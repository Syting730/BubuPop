using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Entrada animada del menu principal (tarjeta #063). Solo la primera vez que se abre el juego.
//  1. Fondo un poco oscuro, el titulo gigante en el centro que cae y bota, los 4 saludan
//     y "Pulsa cualquier tecla para empezar" parpadea
//  2. Al pulsar: el titulo se hace pequeno y sube a su sitio; los botones entran
//     deslizando (uno por la izquierda, otro por la derecha...) y botan al llegar
//  3. Despues el titulo y los botones se mueven un poquito (no se quedan quietos)
//  Pulsar otra vez durante la animacion la salta: todo queda ya en su sitio.
// Los botones estan en un Layout Group, asi que no se mueve el boton sino su "Visual"
// (lo crea BotonFlotante): el sitio del boton no cambia nunca.
public class IntroMenu : MonoBehaviour
{
    public static bool YaVista;                 // en esta partida ya se vio la entrada
    public PersonajesMenu personajes;           // los 4 del fondo: los que saludan saltan a su sitio
    public static bool EnMarcha { get; private set; }

    // En el editor el proyecto no recarga el codigo al pulsar Play (Enter Play Mode Options):
    // asi cada Play empieza de cero y la entrada vuelve a salir
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        YaVista = false;
        EnMarcha = false;
    }

    private const float EsperaInicial = 0.3f;   // para no coger la tecla que abrio el juego
    // Al pulsar dura unos 3 segundos en total
    private const float TiempoCaer = 0.9f;
    private const float TiempoTitulo = 1.2f;
    private const float RetrasoBotones = 0.6f;
    private const float EntreBotones = 0.35f;
    private const float TiempoBoton = 0.8f;
    private const float TiempoResto = 0.8f;     // la burbuja ?, el aviso de START...
    private const float EscalaMaxima = 1.5f;      // el titulo grande, como mucho 1,5 veces
    private float EscalaGrande = 1.5f;           // se ajusta para que quepa entero en la pantalla

    private enum Fase { Nada, Esperando, Animando, Terminada }
    private Fase fase = Fase.Nada;
    private float inicioFase;

    private RectTransform titulo;             // lo que se mueve del titulo (la imagen)
    private Vector3 tituloPos;
    private Vector3 tituloEscala;
    private Vector3 deltaCentro;              // de su sitio al centro de la pantalla

    private readonly List<RectTransform> elementos = new List<RectTransform>();
    private readonly List<CanvasGroup> grupos = new List<CanvasGroup>();
    private readonly List<bool> grupoNuevo = new List<bool>();
    private readonly List<RectTransform> visuales = new List<RectTransform>();
    private readonly List<Vector2> visualPos = new List<Vector2>();
    private readonly List<Vector3> escalas = new List<Vector3>();

    private Image oscuro;
    private TextMeshProUGUI pulsa;
    private readonly List<RectTransform> saludan = new List<RectTransform>();
    private readonly List<int> colorSaluda = new List<int>();     // que personaje es cada uno
    private readonly List<Vector3> inicioSalto = new List<Vector3>();
    private readonly List<bool> llego = new List<bool>();
    private const float TiempoSalto = 0.9f;
    private const float EntreSaltos = 0.15f;

    // ---------- Montar ----------

    // Lo llama MenuInicio al empezar. Devuelve false si no hay nada que animar.
    public bool Preparar(GameObject panel)
    {
        if (panel == null)
            return false;

        RectTransform rtPanel = (RectTransform)panel.transform;
        Transform t = panel.transform.Find("Titulo");
        if (t != null)
        {
            Transform img = t.Find("TituloImg");
            titulo = (RectTransform)(img != null ? img : t);
        }

        foreach (Transform hijo in panel.transform)
        {
            if (titulo != null && (hijo == titulo || titulo.IsChildOf(hijo)))
                continue;
            RectTransform rt = hijo as RectTransform;
            if (rt == null || !hijo.gameObject.activeSelf)
                continue;

            CanvasGroup g = hijo.GetComponent<CanvasGroup>();
            grupoNuevo.Add(g == null);
            if (g == null)
                g = hijo.gameObject.AddComponent<CanvasGroup>();
            elementos.Add(rt);
            escalas.Add(rt.localScale);
            grupos.Add(g);

            RectTransform visual = hijo.Find("Visual") as RectTransform;
            visuales.Add(visual);
            visualPos.Add(visual != null ? visual.anchoredPosition : Vector2.zero);
        }

        if (titulo != null)
        {
            // Que el titulo gigante se vea entero (antes se cortaban los lados)
            float anchoTitulo = titulo.rect.width * titulo.localScale.x;
            if (anchoTitulo > 0f && rtPanel.rect.width > 0f)
                EscalaGrande = Mathf.Clamp(0.92f * rtPanel.rect.width / anchoTitulo, 1.05f, EscalaMaxima);

            tituloPos = titulo.localPosition;
            tituloEscala = titulo.localScale;
            // Centro de la pantalla visto desde el padre del titulo
            Vector3 centroMundo = rtPanel.TransformPoint(rtPanel.rect.center);
            Vector3 centro = titulo.parent.InverseTransformPoint(centroMundo);
            deltaCentro = new Vector3(0f, centro.y - tituloPos.y + 40f, 0f);
        }

        CrearPantallaEspera(rtPanel);
        // Los del fondo se esconden: los que saludan abajo saltaran a su sitio
        if (personajes != null)
            for (int i = 0; i < 4; i++)
                personajes.Mostrar(i, false);
        PonerEspera(0f);
        fase = Fase.Esperando;
        inicioFase = Time.unscaledTime;
        EnMarcha = true;
        return true;
    }

    private void CrearPantallaEspera(RectTransform panel)
    {
        // Velo oscuro detras del titulo (el primero del panel = el de mas atras)
        GameObject o = new GameObject("VeloIntro", typeof(RectTransform));
        RectTransform rt = (RectTransform)o.transform;
        rt.SetParent(panel, false);
        rt.SetAsFirstSibling();
        rt.anchorMin = new Vector2(-1f, -1f);
        rt.anchorMax = new Vector2(2f, 2f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        LayoutElement le = o.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        oscuro = o.AddComponent<Image>();
        oscuro.color = new Color(0.05f, 0.03f, 0.1f, 0.35f);
        oscuro.raycastTarget = true;   // mientras tanto no se pulsa nada de detras

        // "Pulsa cualquier tecla para empezar"
        GameObject p = new GameObject("PulsaIntro", typeof(RectTransform));
        RectTransform rp = (RectTransform)p.transform;
        rp.SetParent(panel, false);
        p.AddComponent<LayoutElement>().ignoreLayout = true;
        rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0.5f);
        rp.anchoredPosition = new Vector2(0f, -250f);   // debajo del titulo grande
        rp.sizeDelta = new Vector2(1300f, 90f);
        pulsa = p.AddComponent<TextMeshProUGUI>();
        // La misma letra que los titulos del juego (TitanOne)
        ConfigTransiciones config = Resources.Load<ConfigTransiciones>("ConfigTransiciones");
        if (config != null && config.fuenteTitulo != null)
            pulsa.font = config.fuenteTitulo;
        pulsa.text = "Pulsa cualquier tecla para empezar";
        pulsa.fontSize = 56f;
        pulsa.enableVertexGradient = false;
        pulsa.alignment = TextAlignmentOptions.Center;
        pulsa.color = Color.white;
        pulsa.raycastTarget = false;
        if (Application.isPlaying)
        {
            pulsa.outlineColor = new Color(0.1f, 0.07f, 0.16f);
            pulsa.outlineWidth = 0.25f;
        }

        // Los 4 abajo, saludando
        GameSettings.PlayerColor[] colores =
            { GameSettings.PlayerColor.Rojo, GameSettings.PlayerColor.Amarillo, GameSettings.PlayerColor.Azul, GameSettings.PlayerColor.Verde };
        float[] xs = { -560f, -200f, 200f, 560f };
        for (int i = 0; i < colores.Length; i++)
        {
            Sprite s = AspectoPersonaje.Cargar(colores[i], "frente", 1);
            if (s == null)
                continue;
            GameObject c = new GameObject("SaludaIntro", typeof(RectTransform));
            RectTransform rc = (RectTransform)c.transform;
            rc.SetParent(panel, false);
            c.AddComponent<LayoutElement>().ignoreLayout = true;
            rc.anchorMin = rc.anchorMax = new Vector2(0.5f, 0f);
            rc.anchoredPosition = new Vector2(xs[i], 150f);
            rc.sizeDelta = Vector2.one * 190f;
            Image img = c.AddComponent<Image>();
            img.sprite = s;
            img.preserveAspect = true;
            img.raycastTarget = false;
            saludan.Add(rc);
            colorSaluda.Add(i);
            llego.Add(false);
        }
    }

    // ---------- Cada fotograma ----------

    private void Update()
    {
        if (fase == Fase.Nada)
            return;

        float t = Time.unscaledTime - inicioFase;

        if (fase == Fase.Esperando)
        {
            PonerEspera(t);
            if (t > EsperaInicial && SePulsoAlgo())
            {
                fase = Fase.Animando;
                inicioFase = Time.unscaledTime;
                inicioSalto.Clear();
                foreach (RectTransform s in saludan)
                    inicioSalto.Add(s.position);
            }
        }
        else if (fase == Fase.Animando)
        {
            if (SePulsoAlgo() && t > 0.1f)
            {
                Terminar();   // pulsar otra vez salta la animacion
                return;
            }
            PonerAnimacion(t);
            if (t >= DuracionAnimacion())
                Terminar();
        }
        else if (fase == Fase.Terminada)
        {
            Flotar(Time.unscaledTime);
        }
    }

    // Los botones (los que tienen "Visual") entran uno detras de otro; el resto aparece al final
    private int NumeroBotones()
    {
        int n = 0;
        foreach (RectTransform v in visuales)
            if (v != null) n++;
        return n;
    }

    private float InicioResto()
    {
        return RetrasoBotones + EntreBotones * Mathf.Max(0, NumeroBotones() - 1) + 0.3f;
    }

    private float DuracionAnimacion()
    {
        float saltos = personajes != null ? 0.1f + EntreSaltos * Mathf.Max(0, saludan.Count - 1) + TiempoSalto + 0.05f : 0f;
        float botones = RetrasoBotones + EntreBotones * Mathf.Max(0, NumeroBotones() - 1) + TiempoBoton;
        return Mathf.Max(Mathf.Max(TiempoTitulo, saltos), Mathf.Max(botones, InicioResto() + TiempoResto));
    }

    // Fase 1: titulo grande que cae y bota; botones escondidos
    private void PonerEspera(float t)
    {
        if (titulo != null)
        {
            float caer = Mathf.Clamp01(t / TiempoCaer);
            float alto = (1f - Bote(caer)) * 500f;           // viene desde arriba
            float flota = Mathf.Sin(t * 2f) * 8f * caer;      // y luego flota
            titulo.localPosition = tituloPos + deltaCentro + new Vector3(0f, alto + flota, 0f);
            titulo.localScale = tituloEscala * EscalaGrande;
        }

        for (int i = 0; i < grupos.Count; i++)
        {
            grupos[i].alpha = 0f;
            grupos[i].interactable = false;
            grupos[i].blocksRaycasts = false;
        }

        if (pulsa != null)
            pulsa.alpha = 0.55f + 0.45f * Mathf.Sin(t * 4f);

        for (int i = 0; i < saludan.Count; i++)
        {
            float salto = Mathf.Abs(Mathf.Sin(t * 3.2f + i * 0.8f)) * 22f;
            saludan[i].anchoredPosition = new Vector2(saludan[i].anchoredPosition.x, 150f + salto);
            saludan[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 5f + i) * 8f);
        }
    }

    // Fase 2: el titulo sube a su sitio y los botones entran
    private void PonerAnimacion(float t)
    {
        if (titulo != null)
        {
            float p = Mathf.Clamp01(t / TiempoTitulo);
            float e = 1f - (1f - p) * (1f - p) * (1f - p);
            titulo.localPosition = Vector3.Lerp(tituloPos + deltaCentro, tituloPos, e);
            titulo.localScale = tituloEscala * Mathf.Lerp(EscalaGrande, 1f, e);
        }

        int boton = 0;
        for (int i = 0; i < elementos.Count; i++)
        {
            float p = visuales[i] != null
                ? Mathf.Clamp01((t - RetrasoBotones - EntreBotones * boton) / TiempoBoton)
                : Mathf.Clamp01((t - InicioResto()) / TiempoResto);
            grupos[i].alpha = Mathf.Clamp01(p * 2.5f);
            if (visuales[i] != null)
            {
                // uno por la izquierda, otro por la derecha; al llegar se pasa un poco y vuelve
                float lado = boton % 2 == 0 ? -1f : 1f;
                boton++;
                Vector2 pos = visuales[i].anchoredPosition;
                pos.x = visualPos[i].x + lado * 900f * (1f - Bote(p));
                visuales[i].anchoredPosition = pos;
            }
            else
            {
                elementos[i].localScale = escalas[i] * Mathf.Lerp(0.6f, 1f, Bote(p));
            }
        }

        // Se va el velo, el texto y los 4 bajan saltando fuera de la pantalla
        float fuera = Mathf.Clamp01(t / 0.7f);
        if (oscuro != null)
            oscuro.color = new Color(0.05f, 0.03f, 0.1f, 0.35f * (1f - fuera));
        if (pulsa != null)
            pulsa.alpha = 1f - fuera;
        if (personajes == null)
        {
            for (int i = 0; i < saludan.Count; i++)
                saludan[i].anchoredPosition = new Vector2(saludan[i].anchoredPosition.x, 150f - 400f * fuera * fuera);
            return;
        }

        // Cada uno salta a su sitio del fondo, haciendose pequeño; al llegar pone su cara
        for (int i = 0; i < saludan.Count; i++)
        {
            if (llego[i] || saludan[i] == null)
                continue;
            float p = Mathf.Clamp01((t - 0.1f - EntreSaltos * i) / TiempoSalto);
            RectTransform destino = personajes.Rects[colorSaluda[i]];
            if (p >= 1f)
            {
                llego[i] = true;
                saludan[i].gameObject.SetActive(false);
                personajes.Aterrizar(colorSaluda[i]);
                continue;
            }
            if (p <= 0f || destino == null || i >= inicioSalto.Count)
                continue;

            float e = p * p * (3f - 2f * p);
            Vector3 llegada = destino.TransformPoint(destino.rect.center);
            float alto = 300f * saludan[i].lossyScale.y / Mathf.Max(saludan[i].localScale.y, 0.0001f);
            saludan[i].position = Vector3.Lerp(inicioSalto[i], llegada, e) + Vector3.up * Mathf.Sin(p * Mathf.PI) * alto;

            // Tamaño: del grande de abajo al de su sitio
            float hDestino = destino.rect.height * destino.lossyScale.y;
            float hSaluda = saludan[i].rect.height * saludan[i].lossyScale.y / Mathf.Max(saludan[i].localScale.y, 0.0001f);
            float k = Mathf.Lerp(1f, hSaluda > 0f ? hDestino / hSaluda : 1f, e);
            saludan[i].localScale = Vector3.one * k;
            saludan[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 2f) * 12f * (1f - p));
        }
    }

    // Todo en su sitio y los botones funcionando (tambien al saltar la animacion)
    public void Terminar()
    {
        if (titulo != null)
        {
            titulo.localPosition = tituloPos;
            titulo.localScale = tituloEscala;
        }

        for (int i = 0; i < elementos.Count; i++)
        {
            if (elementos[i] == null)
                continue;
            if (visuales[i] == null)
                elementos[i].localScale = escalas[i];
            else
            {
                Vector2 pos = visuales[i].anchoredPosition;
                pos.x = visualPos[i].x;
                visuales[i].anchoredPosition = pos;
            }
            grupos[i].alpha = 1f;
            grupos[i].interactable = true;
            grupos[i].blocksRaycasts = true;
            if (grupoNuevo[i])
                DestroyImmediateOrNot(grupos[i]);
        }

        if (personajes != null)
            for (int i = 0; i < 4; i++)
                personajes.Mostrar(i, true);

        if (oscuro != null) DestroyImmediateOrNot(oscuro.gameObject);
        if (pulsa != null) DestroyImmediateOrNot(pulsa.gameObject);
        foreach (RectTransform s in saludan)
            if (s != null) DestroyImmediateOrNot(s.gameObject);
        saludan.Clear();

        fase = Fase.Terminada;
        inicioFase = Time.unscaledTime;
        EnMarcha = false;
        YaVista = true;
    }

    // Fase 3: el titulo sube y baja y los botones "respiran" un poquito
    private void Flotar(float t)
    {
        if (titulo != null)
            titulo.localPosition = tituloPos + new Vector3(0f, Mathf.Sin(t * 1.6f) * 6f, 0f);

        for (int i = 0; i < visuales.Count; i++)
            if (visuales[i] != null)
                visuales[i].localScale = Vector3.one * (1f + Mathf.Sin(t * 2f + i * 0.7f) * 0.012f);
    }

    private void OnDestroy()
    {
        if (fase == Fase.Esperando || fase == Fase.Animando)
            EnMarcha = false;
    }

    // ---------- Ayudas ----------

    // 0 -> 1 pasandose un poco y volviendo (como un rebote)
    private static float Bote(float p)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float x = p - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private static bool SePulsoAlgo()
    {
        Keyboard k = Keyboard.current;
        if (k != null && k.anyKey.wasPressedThisFrame)
            return true;
        Mouse m = Mouse.current;
        if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame))
            return true;
        foreach (Gamepad g in Gamepad.all)
            if (g.buttonSouth.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame ||
                g.buttonNorth.wasPressedThisFrame || g.buttonWest.wasPressedThisFrame ||
                g.startButton.wasPressedThisFrame)
                return true;
        return false;
    }

    private static void DestroyImmediateOrNot(Object o)
    {
        if (Application.isPlaying)
            Destroy(o);
        else
            DestroyImmediate(o);
    }
}
