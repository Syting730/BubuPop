using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Pantalla "elige cómo jugar" (después de elegir el nº de jugadores), por turnos:
// primero el Jugador 1 pulsa A en su mando o Espacio / Enter en el teclado, luego el Jugador 2...
// Arriba pone a quién le toca, en el medio salen las 3 formas de jugar
// (la del teclado que ya usa otro jugador sale en gris) y abajo un hueco por jugador.
// Cuando todos han elegido se vuelve solo a la pantalla principal.
// Con B / Q / Ctrl der. se quita y vuelve a ser su turno.
public class PanelMandos : MonoBehaviour
{
    private static readonly Color Azul = new Color(0.16f, 0.2f, 0.43f);
    private static readonly Color AzulSuave = new Color(0.3f, 0.33f, 0.55f);
    private static readonly Color Naranja = new Color(1f, 0.55f, 0.15f);
    private static readonly Color Gris = new Color(0.6f, 0.62f, 0.7f);

    private SalaMandos sala;
    private Action alTerminar;
    private Action alVolver;
    private int frameEmpezar = -1;

    [Header("Zona donde se colocan los huecos (un objeto vacío estirado)")]
    [SerializeField] private RectTransform zonaHuecos;

    [Header("Botones de la pantalla (opcionales)")]
    [SerializeField] private Button botonListo;
    [SerializeField] private TMP_Text textoAyuda;

    [Header("Dibujos")]
    [SerializeField] private Sprite hueco;
    [SerializeField] private Sprite iconoMando;
    [SerializeField] private Sprite iconoTecladoWASD;
    [SerializeField] private Sprite iconoTecladoFlechas;
    [SerializeField] private Sprite botonA;
    [SerializeField] private Sprite botonCruz;
    [SerializeField] private Sprite botonB;
    [SerializeField] private Sprite botonCirculo;
    [SerializeField] private TMP_FontAsset fuente;

    [Header("Medidas")]
    [SerializeField] private Vector2 tamanoHueco = new Vector2(260f, 300f);
    [SerializeField, Min(0f)] private float separacion = 30f;

    public SalaMandos Sala { get { return sala; } }

    private RectTransform zona;
    private TextMeshProUGUI titulo;
    private Opcion opMando, opWASD, opFlechas;
    private Plaza[] plazas = new Plaza[0];

    private class Opcion
    {
        public CanvasGroup grupo;
        public Image fondo;
        public TextMeshProUGUI accion;
        public Image a, x;   // solo en la del mando
    }

    private class Plaza
    {
        public Image fondo;
        public TextMeshProUGUI titulo;
        public Image icono;
        public TextMeshProUGUI texto;
        public TextMeshProUGUI pista;
    }

    // Lo llama MenuInicio al elegir el número de jugadores
    public void Empezar(int jugadores, Action terminar, Action volver)
    {
        sala = new SalaMandos(jugadores);
        frameEmpezar = Time.frameCount;   // la pulsación que abrió la pantalla no cuenta
        alTerminar = terminar;
        alVolver = volver;

        OcultarLoAntiguo();
        OcultarVolver();
        Construir();
        Refrescar();
    }

    private void Update()
    {
        if (sala == null || Time.frameCount == frameEmpezar)
            return;

        foreach (ControlesJugador.Dispositivo d in ControlesJugador.Fuente.Conectados())
        {
            if (ControlesJugador.Fuente.Pulsado(d, ControlesJugador.Accion.Unirse))
            {
                // El que tiene el turno se queda con el primer hueco libre
                if (sala.Unirse(d))
                {
                    if (sala.Completa)
                    {
                        Terminar();
                        return;
                    }
                    Refrescar();
                }
            }
            else if (ControlesJugador.Fuente.Pulsado(d, ControlesJugador.Accion.Salir))
            {
                if (sala.Quitar(d))
                    Refrescar();              // se quita y vuelve a ser su turno
                else
                {
                    Volver();                 // B / Q / Ctrl der. de alguien que no se ha unido: volver atrás
                    return;
                }
            }
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Volver();
    }

    // Botón "Listo" (si lo hay): termina cuando ya están todos
    public void Listo()
    {
        if (sala != null && sala.Completa)
            Terminar();
    }

    private void Terminar()
    {
        ControlesJugador.Limpiar();
        for (int i = 0; i < sala.Plazas; i++)
            ControlesJugador.Asignar(i, sala.En(i));

        Debug.Log("Mandos elegidos: " + sala);
        sala = null;

        if (alTerminar != null)
            alTerminar();
    }

    public void Volver()
    {
        if (sala == null)
            return;
        sala = null;
        if (alVolver != null)
            alVolver();
    }

    // ---------- pantalla ----------

    private int Turno()
    {
        for (int i = 0; i < sala.Plazas; i++)
            if (sala.En(i).Vacio)
                return i;
        return sala.Plazas - 1;
    }

    private bool TecladoUsado(ControlesJugador.Tipo tipo)
    {
        for (int i = 0; i < sala.Plazas; i++)
            if (sala.En(i).tipo == tipo)
                return true;
        return false;
    }

    private void Refrescar()
    {
        if (sala == null || titulo == null)
            return;

        int turno = Turno();
        titulo.text = "Jugador " + (turno + 1) + ": elige cómo jugar";

        bool hayMando = Gamepad.all.Count > 0;
        PonerOpcion(opMando, hayMando, hayMando ? "Pulsa A / X" : "Conecta un mando");
        PonerOpcion(opWASD, !TecladoUsado(ControlesJugador.Tipo.TecladoIzquierda), "Pulsa Espacio");
        PonerOpcion(opFlechas, !TecladoUsado(ControlesJugador.Tipo.TecladoDerecha), "Pulsa Enter");

        for (int i = 0; i < plazas.Length; i++)
        {
            Plaza p = plazas[i];
            ControlesJugador.Dispositivo d = sala.En(i);
            bool elegido = !d.Vacio;
            bool leToca = !elegido && i == turno;

            p.fondo.color = leToca ? new Color(1f, 0.93f, 0.82f) : elegido ? Color.white : new Color(1f, 1f, 1f, 0.6f);
            p.titulo.color = leToca ? Naranja : Azul;
            p.icono.enabled = elegido;

            if (elegido)
            {
                p.icono.sprite = d.tipo == ControlesJugador.Tipo.Mando ? iconoMando
                               : d.tipo == ControlesJugador.Tipo.TecladoIzquierda ? iconoTecladoWASD
                               : iconoTecladoFlechas;
                p.texto.text = ControlesJugador.Nombre(d);
                p.texto.color = Azul;
                p.texto.fontSize = 24f;
                p.texto.rectTransform.anchoredPosition = new Vector2(0f, -55f);
                p.pista.text = d.tipo == ControlesJugador.Tipo.Mando ? "B: cambiar"
                             : d.tipo == ControlesJugador.Tipo.TecladoIzquierda ? "Q: cambiar"
                             : "Ctrl der.: cambiar";
            }
            else
            {
                p.texto.text = leToca ? "¡Te toca!" : "espera";
                p.texto.color = leToca ? Naranja : Gris;
                p.texto.fontSize = leToca ? 36f : 28f;
                p.texto.rectTransform.anchoredPosition = new Vector2(0f, -5f);
                p.pista.text = leToca ? "eligiendo..." : "";
            }
        }
    }

    private void PonerOpcion(Opcion o, bool libre, string accion)
    {
        o.grupo.alpha = libre ? 1f : 0.55f;
        o.fondo.color = libre ? Color.white : new Color(0.88f, 0.89f, 0.93f);
        o.accion.text = libre ? accion : (accion.StartsWith("Conecta") ? accion : "Ya lo usa otro jugador");
        o.accion.color = libre ? AzulSuave : Gris;

        // Sin mando conectado no salen los botones A / X, solo el aviso
        if (o.a != null)
        {
            o.a.enabled = libre;
            o.x.enabled = libre;
            o.accion.rectTransform.anchoredPosition = new Vector2(libre ? 40f : 0f, -92f);
        }
    }

    private void Construir()
    {
        if (zona != null)
            Destroy(zona.gameObject);

        // Capa encima de todo el panel (sin que la mueva el VerticalLayoutGroup del panel)
        zona = NuevoRect("ElegirComoJugar", transform);
        zona.anchorMin = Vector2.zero;
        zona.anchorMax = Vector2.one;
        zona.offsetMin = Vector2.zero;
        zona.offsetMax = Vector2.zero;
        zona.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        zona.SetAsFirstSibling();   // detras del boton VOLVER

        bool claro = GameSettings.SelectedMode == GameSettings.GameMode.AsaltoDiamante;

        titulo = Texto("Titulo", zona, new Vector2(0f, 400f), new Vector2(1700f, 130f), 96f);
        titulo.color = claro ? Azul : Color.white;
        titulo.outlineColor = claro ? Color.white : Azul;
        titulo.outlineWidth = 0.25f;

        TextMeshProUGUI sub = Texto("Subtitulo", zona, new Vector2(0f, 305f), new Vector2(1500f, 60f), 40f);
        sub.text = "Pulsa el botón del mando o la tecla que vas a usar";
        sub.color = claro ? AzulSuave : new Color(1f, 0.95f, 0.85f);
        sub.outlineColor = claro ? Color.white : Azul;
        sub.outlineWidth = 0.2f;

        TextMeshProUGUI volver = Texto("ComoVolver", zona, new Vector2(0f, -420f), new Vector2(1400f, 50f), 34f);
        volver.text = "Para volver: Esc, o B / O en un mando que no se ha unido";
        volver.color = claro ? AzulSuave : new Color(1f, 0.95f, 0.85f);
        volver.outlineColor = claro ? Color.white : Azul;
        volver.outlineWidth = 0.2f;

        // Las 3 formas de jugar
        opMando = CrearOpcion("Mando", iconoMando, true, new Vector2(-440f, 90f));
        opWASD = CrearOpcion("Teclado izquierda", iconoTecladoWASD, false, new Vector2(0f, 90f));
        opFlechas = CrearOpcion("Teclado derecha", iconoTecladoFlechas, false, new Vector2(440f, 90f));

        // Un hueco por jugador
        int n = sala.Plazas;
        plazas = new Plaza[n];
        float paso = n <= 2 ? 330f : 300f;
        for (int i = 0; i < n; i++)
        {
            Plaza p = new Plaza();
            float x = (i - (n - 1) / 2f) * paso;
            p.fondo = Imagen("HuecoJ" + (i + 1), zona, new Vector2(x, -235f), new Vector2(260f, 200f), hueco);
            p.fondo.type = Image.Type.Sliced;
            RectTransform r = p.fondo.rectTransform;
            p.titulo = Texto("J", r, new Vector2(0f, 68f), new Vector2(240f, 50f), 42f);
            p.titulo.text = "J" + (i + 1);
            p.icono = Imagen("Icono", r, new Vector2(0f, 8f), new Vector2(120f, 76f), null);
            p.icono.preserveAspect = true;
            p.texto = Texto("Texto", r, new Vector2(0f, -5f), new Vector2(240f, 50f), 28f);
            p.pista = Texto("Pista", r, new Vector2(0f, -82f), new Vector2(240f, 30f), 20f);
            p.pista.color = AzulSuave;
            plazas[i] = p;
        }

    }

    private Opcion CrearOpcion(string nombre, Sprite icono, bool esMando, Vector2 pos)
    {
        Opcion o = new Opcion();
        o.fondo = Imagen("Opcion" + nombre, zona, pos, new Vector2(380f, 290f), hueco);
        o.fondo.type = Image.Type.Sliced;
        o.grupo = o.fondo.gameObject.AddComponent<CanvasGroup>();
        RectTransform r = o.fondo.rectTransform;

        Image ic = Imagen("Icono", r, new Vector2(0f, 62f), new Vector2(160f, 100f), icono);
        ic.preserveAspect = true;

        TextMeshProUGUI t = Texto("Nombre", r, new Vector2(0f, -22f), new Vector2(360f, 50f), 36f);
        t.text = nombre;
        t.color = Azul;

        o.accion = Texto("Accion", r, new Vector2(esMando ? 40f : 0f, -92f), new Vector2(300f, 50f), 30f);

        if (esMando)
        {
            o.a = Imagen("A", r, new Vector2(-125f, -92f), new Vector2(48f, 48f), botonA);
            o.a.preserveAspect = true;
            o.x = Imagen("X", r, new Vector2(-72f, -92f), new Vector2(48f, 48f), botonCruz);
            o.x.preserveAspect = true;
        }
        return o;
    }

    // En esta pantalla no hay boton VOLVER: se vuelve con Esc o B (lo pone abajo)
    private void OcultarVolver()
    {
        foreach (Transform hijo in transform)
            if (hijo.name == "BotonVolver")
                hijo.gameObject.SetActive(false);
    }

    // Los títulos de antes ("Pulsa A o Espacio / Enter") se esconden: ahora el título dice a quién le toca
    private void OcultarLoAntiguo()
    {
        foreach (Transform hijo in transform)
        {
            // Solo se dejan de dibujar (no se apagan) para que el boton VOLVER no cambie de sitio
            if (hijo.name == "Titulo" || hijo.name == "Subtitulo")
                foreach (Graphic g in hijo.GetComponentsInChildren<Graphic>(true))
                    g.enabled = false;
        }
    }

    private RectTransform NuevoRect(string nombre, Transform padre)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(padre, false);
        return rt;
    }

    private Image Imagen(string nombre, Transform padre, Vector2 pos, Vector2 tam, Sprite sprite)
    {
        RectTransform rt = NuevoRect(nombre, padre);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private TextMeshProUGUI Texto(string nombre, Transform padre, Vector2 pos, Vector2 tam, float tamano)
    {
        RectTransform rt = NuevoRect(nombre, padre);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            t.font = fuente;
        t.fontSize = tamano;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Azul;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        return t;
    }
}

// Quién se ha unido a cada hueco (sin pantalla: así se puede probar en los tests)
public class SalaMandos
{
    private readonly ControlesJugador.Dispositivo[] plazas;

    public SalaMandos(int jugadores)
    {
        plazas = new ControlesJugador.Dispositivo[Mathf.Clamp(jugadores, 1, GameSettings.MaxPlayers)];
    }

    public int Plazas { get { return plazas.Length; } }

    public ControlesJugador.Dispositivo En(int i) { return plazas[i]; }

    public int Indice(ControlesJugador.Dispositivo d)
    {
        for (int i = 0; i < plazas.Length; i++)
            if (!plazas[i].Vacio && plazas[i].Equals(d))
                return i;
        return -1;
    }

    public bool Contiene(ControlesJugador.Dispositivo d) { return Indice(d) >= 0; }

    // Se queda con el primer hueco libre. Un mando no puede estar en dos huecos.
    public bool Unirse(ControlesJugador.Dispositivo d)
    {
        if (d.Vacio || Contiene(d))
            return false;

        for (int i = 0; i < plazas.Length; i++)
        {
            if (plazas[i].Vacio)
            {
                plazas[i] = d;
                return true;
            }
        }
        return false;
    }

    public bool Quitar(ControlesJugador.Dispositivo d)
    {
        int i = Indice(d);
        if (i < 0)
            return false;

        plazas[i] = default(ControlesJugador.Dispositivo);
        return true;
    }

    public bool Completa
    {
        get
        {
            foreach (ControlesJugador.Dispositivo d in plazas)
                if (d.Vacio) return false;
            return true;
        }
    }

    public bool Vacia
    {
        get
        {
            foreach (ControlesJugador.Dispositivo d in plazas)
                if (!d.Vacio) return false;
            return true;
        }
    }

    public override string ToString()
    {
        string s = "";
        for (int i = 0; i < plazas.Length; i++)
            s += (i > 0 ? ", " : "") + "J" + (i + 1) + " = " + ControlesJugador.Nombre(plazas[i]);
        return s;
    }
}
