using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PanelMandos : MonoBehaviour
{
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

    private static readonly Color ColorLibre = Color.white;
    private static readonly Color ColorOcupado = new Color(0.86f, 0.8f, 1f);

    private SalaMandos sala;
    private Action alTerminar;
    private Action alVolver;
    private Hueco[] huecos = new Hueco[0];
    private int frameEmpezar = -1;

    public SalaMandos Sala { get { return sala; } }

    private class Hueco
    {
        public Image fondo;
        public TextMeshProUGUI titulo;
        public Image icono;
        public Image pulsaA;
        public Image pulsaCruz;
        public TextMeshProUGUI texto;
        public TextMeshProUGUI salir;
    }

    // Lo llama MenuInicio al elegir el número de jugadores
    public void Empezar(int jugadores, Action terminar, Action volver)
    {
        sala = new SalaMandos(jugadores);
        frameEmpezar = Time.frameCount; // la pulsación que abrió la pantalla no cuenta
        alTerminar = terminar;
        alVolver = volver;

        Construir();
        Refrescar();

        // Que A / Enter no pulse los botones de la pantalla: aquí sirven para unirse
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void Update()
    {
        if (sala == null || Time.frameCount == frameEmpezar)
            return;

        foreach (ControlesJugador.Dispositivo d in ControlesJugador.Fuente.Conectados())
        {
            if (ControlesJugador.Fuente.Pulsado(d, ControlesJugador.Accion.Unirse))
            {
                if (sala.Unirse(d))
                    Refrescar();
                else if (sala.Contiene(d) && sala.Completa)
                {
                    Listo(); // A otra vez cuando ya están todos: empezar
                    return;
                }
            }
            else if (ControlesJugador.Fuente.Pulsado(d, ControlesJugador.Accion.Salir))
            {
                if (sala.Quitar(d))
                    Refrescar();
                else if (sala.Vacia)
                {
                    Volver(); // B sin nadie unido: volver atrás
                    return;
                }
            }
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            Volver();
    }

    // Botón "Listo"
    public void Listo()
    {
        if (sala == null || !sala.Completa)
            return;

        ControlesJugador.Limpiar();
        for (int i = 0; i < sala.Plazas; i++)
            ControlesJugador.Asignar(i, sala.En(i));

        Debug.Log("Mandos elegidos: " + sala);
        sala = null;

        if (alTerminar != null)
            alTerminar();
    }

    // Botón "Volver"
    public void Volver()
    {
        sala = null;
        if (alVolver != null)
            alVolver();
    }

    // ---------- pantalla ----------

    private void Refrescar()
    {
        if (sala == null)
            return;

        for (int i = 0; i < huecos.Length; i++)
        {
            Hueco h = huecos[i];
            ControlesJugador.Dispositivo d = sala.En(i);
            bool ocupado = !d.Vacio;

            h.fondo.color = ocupado ? ColorOcupado : ColorLibre;
            h.icono.enabled = ocupado;
            h.pulsaA.enabled = !ocupado && botonA != null;
            h.pulsaCruz.enabled = !ocupado && botonCruz != null;

            if (ocupado)
            {
                h.icono.sprite = d.tipo == ControlesJugador.Tipo.Mando ? iconoMando
                               : d.tipo == ControlesJugador.Tipo.TecladoIzquierda ? iconoTecladoWASD
                               : iconoTecladoFlechas;
                h.texto.text = ControlesJugador.Nombre(d);
                h.salir.text = d.tipo == ControlesJugador.Tipo.Mando ? "B / O para salir"
                             : d.tipo == ControlesJugador.Tipo.TecladoIzquierda ? "Q para salir"
                             : "Ctrl der. para salir";
            }
            else
            {
                h.texto.text = "para unirte\n<size=70%>o Espacio / Enter</size>";
                h.salir.text = "";
            }
        }

        if (botonListo != null)
            botonListo.interactable = sala.Completa;

        if (textoAyuda != null)
            textoAyuda.text = sala.Completa
                ? "¡Listos! Pulsa A / X otra vez para seguir"
                : "Cada jugador pulsa A / X en su mando, o Espacio / Enter en el teclado";
    }

    private void Construir()
    {
        RectTransform zona = zonaHuecos != null ? zonaHuecos : (RectTransform)transform;

        foreach (Hueco h in huecos)
            if (h != null && h.fondo != null)
                Destroy(h.fondo.gameObject);

        huecos = new Hueco[sala.Plazas];
        float paso = tamanoHueco.x + separacion;

        // Si no caben (por ejemplo, 4 jugadores en la pantalla de la consola), se encogen
        float ancho = huecos.Length * tamanoHueco.x + (huecos.Length - 1) * separacion;
        float escala = 1f;
        if (zona.rect.width > 1f && ancho > zona.rect.width)
            escala = zona.rect.width / ancho;
        if (zona.rect.height > 1f && tamanoHueco.y * escala > zona.rect.height)
            escala = zona.rect.height / tamanoHueco.y;

        for (int i = 0; i < huecos.Length; i++)
        {
            Hueco h = new Hueco();
            float x = (i - (huecos.Length - 1) / 2f) * paso;

            h.fondo = Imagen("HuecoJ" + (i + 1), zona, new Vector2(x * escala, 0f), tamanoHueco, hueco);
            RectTransform r = h.fondo.rectTransform;
            r.localScale = Vector3.one * escala;

            h.titulo = Texto("Jugador", r, new Vector2(0f, 118f), new Vector2(240f, 50f), 34f);
            h.titulo.text = "J" + (i + 1);

            h.icono = Imagen("Icono", r, new Vector2(0f, 30f), new Vector2(190f, 120f), null);
            h.icono.preserveAspect = true;

            h.pulsaA = Imagen("BotonA", r, new Vector2(-40f, 30f), new Vector2(70f, 70f), botonA);
            h.pulsaCruz = Imagen("BotonCruz", r, new Vector2(40f, 30f), new Vector2(70f, 70f), botonCruz);

            h.texto = Texto("Texto", r, new Vector2(0f, -65f), new Vector2(240f, 70f), 30f);
            h.salir = Texto("Salir", r, new Vector2(0f, -122f), new Vector2(240f, 34f), 20f);
            h.salir.color = new Color(0.45f, 0.42f, 0.6f);

            huecos[i] = h;
        }
    }

    private Image Imagen(string nombre, Transform padre, Vector2 pos, Vector2 tam, Sprite sprite)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(padre, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private TextMeshProUGUI Texto(string nombre, Transform padre, Vector2 pos, Vector2 tam, float tamano)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = (RectTransform)obj.transform;
        rt.SetParent(padre, false);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        TextMeshProUGUI t = obj.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            t.font = fuente;
        t.fontSize = tamano;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(0.25f, 0.2f, 0.45f);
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
