using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
public class PartidaManager : MonoBehaviour
{
    [Header("Jugadores (en orden: J1, J2, J3, J4)")]
    [SerializeField]
    private GameObject[] jugadores =
        new GameObject[GameSettings.MaxPlayers];

    [Header("Pantalla de fin de partida")]
    [SerializeField] private GameObject panelFin;
    [SerializeField] private TMP_Text textoGanador;
    [SerializeField] private CelebracionFin celebracion;

    [Header("Flecha y nombre encima de cada jugador")]
    [SerializeField] private Sprite flechaJugador;
    [SerializeField] private TMP_FontAsset fuenteNombres;

    [Header("Pausa")]
    [SerializeField] private GameObject panelPausa;
    [SerializeField] private GameObject botonPausa;

    private bool partidaTerminada = false;
    private bool enPausa = false;

    private void Awake()
    {
        Time.timeScale = 1f;

        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == null)
                continue;

            PonerColor(i);

            if (EsIA(i))
                ConvertirEnIA(i);
        }
    }

    private void Start()
    {
        if (panelFin != null)
            panelFin.SetActive(false);

        if (panelPausa != null)
            panelPausa.SetActive(false);

        if (botonPausa != null)
            botonPausa.SetActive(true);

        // Pausa y pantalla final: moverse con flechas / WASD / mando y pulsar con Enter / Espacio / A
        NavegacionMenu nav = gameObject.AddComponent<NavegacionMenu>();
        nav.panelActual = () =>
            panelFin != null && panelFin.activeInHierarchy ? panelFin :
            panelPausa != null && panelPausa.activeInHierarchy ? panelPausa : null;

        // Avisos en pantalla (quien lleva el diamante) y el "+1" en la tabla de puntos
        gameObject.AddComponent<AvisosPartida>().fuente = fuenteNombres;

        // 3, 2, 1, GO! antes de empezar
        CuentaAtras.Empezar(fuenteNombres);
    }

    private void PonerColor(int i)
    {
        GameSettings.PlayerColor color = GameSettings.SettingsChosen
            ? GameSettings.PlayerColors[i]
            : (GameSettings.PlayerColor)(i % GameSettings.MaxPlayers);

        AspectoPersonaje aspecto = jugadores[i].GetComponent<AspectoPersonaje>();

        if (aspecto == null)
            aspecto = jugadores[i].AddComponent<AspectoPersonaje>();

        aspecto.Poner(color);

        // Flecha + nombre encima de la cabeza (tarjetas #054 y #064)
        EtiquetaJugador.Poner(jugadores[i], color, flechaJugador, fuenteNombres, EsIA(i));
    }

    private bool EsIA(int i)
    {
        return GameSettings.SettingsChosen && i >= GameSettings.HumanPlayers;
    }

    private void ConvertirEnIA(int i)
    {
        PlayerInput input = jugadores[i].GetComponent<PlayerInput>();
        if (input != null)
            input.enabled = false;

        Debug.Log("Jugador " + (i + 1) + " es IA");
    }

    private void Update()
    {
        // Mientras se cambia de escena (carga o burbuja) no se pausa ni se vuelve a pulsar nada
        if (Transiciones.Tapando)
            return;

        if (partidaTerminada)
        {
            // En la pantalla final, Esc / Start vuelve al menu principal
            if (PausaPulsada())
                MenuPrincipal();
            return;
        }

        if (PausaPulsada())
        {
            if (enPausa)
                Continuar();
            else
                Pausar();
        }
        else if (enPausa && ControlesJugador.VolverPulsado())
        {
            Continuar(); // B / ○ en la pausa: seguir jugando
        }
    }

    // Para que el mando pueda pulsar los botones: deja marcado el primero
    public static void SeleccionarPrimerBoton(GameObject panel)
    {
        if (panel == null || EventSystem.current == null)
            return;

        foreach (Selectable s in panel.GetComponentsInChildren<Selectable>())
        {
            if (s.IsInteractable() && s.gameObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(s.gameObject);
                return;
            }
        }
    }

    private bool PausaPulsada()
    {
        // Esc en el teclado o Start/Options en CUALQUIER mando
        return ControlesJugador.PausaPulsada();
    }

    public void Pausar()
    {
        if (partidaTerminada || enPausa || CuentaAtras.EnMarcha)
            return;

        enPausa = true;

        Time.timeScale = 0f;

        if (panelPausa != null)
            panelPausa.SetActive(true);

        if (botonPausa != null)
            botonPausa.SetActive(false);

        SeleccionarPrimerBoton(panelPausa);
    }

    public void Continuar()
    {
        enPausa = false;
        Time.timeScale = 1f;

        if (panelPausa != null)
            panelPausa.SetActive(false);

        if (botonPausa != null)
            botonPausa.SetActive(true);

        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void LateUpdate()
    {
        if (partidaTerminada)
            return;

        int participantes = 0;
        int vivos = 0;
        int ultimoVivo = -1;
        int realesVivos = 0;
        int iasVivas = 0;

        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == null)
                continue;

            participantes++;

            if (jugadores[i].activeSelf)
            {
                vivos++;
                ultimoVivo = i;

                if (EsIA(i))
                    iasVivas++;
                else
                    realesVivos++;
            }
        }

        if (participantes < 2)
            return;

        if (vivos == 1)
        {
            TerminarPartida("¡Gana " + NombreJugador(ultimoVivo) + "!", ultimoVivo);
        }
        else if (vivos == 0)
        {
            TerminarPartida("¡Empate!");
        }
        else if (GameSettings.SettingsChosen && realesVivos == 0 && iasVivas >= 2)
        {
            // Han muerto todos los jugadores reales: no esperamos a las IAs
            TerminarSinJugadoresReales();
        }
    }

    // Gana la IA con mas vidas; si varias tienen las mismas, empate entre ellas
    private void TerminarSinJugadoresReales()
    {
        int maxVidas = -1;

        // 1. Buscar el maximo de vidas entre los que siguen vivos
        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == null || !jugadores[i].activeSelf)
                continue;

            int vidas = VidasDe(i);
            if (vidas > maxVidas)
                maxVidas = vidas;
        }

        // 2. Juntar todos los que tienen ese maximo
        string nombres = "";
        List<int> ganadores = new List<int>();

        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == null || !jugadores[i].activeSelf)
                continue;

            if (VidasDe(i) != maxVidas)
                continue;

            if (ganadores.Count > 0)
                nombres += " y ";
            nombres += NombreJugador(i);
            ganadores.Add(i);
        }

        string motivo = "No quedan jugadores reales";
        string vidasTexto = maxVidas == 1 ? " vida" : " vidas";

        if (ganadores.Count == 1)
            TerminarPartida(motivo + "\n¡Gana " + nombres +
                            " con " + maxVidas + vidasTexto + "!", ganadores.ToArray());
        else
            TerminarPartida(motivo + "\n¡Empate entre " + nombres +
                            " con " + maxVidas + vidasTexto + "!", ganadores.ToArray());
    }

    private int VidasDe(int i)
    {
        PlayerDamage dano = jugadores[i].GetComponent<PlayerDamage>();
        return dano != null ? dano.GetCurrentLives() : 0;
    }

    // Fin por tiempo (modo Diamante: 3 min / modo Boss: 5 min)
    public void TerminarPorTiempo()
    {
        if (partidaTerminada)
            return;

        TerminarPorPuntos("¡Se acabó el tiempo!");
    }

    // Modo Boss: se llama cuando el Boss muere (evento alMorir de VidaBoss)
    public void TerminarPorBossDerrotado(int jugadorGolpeFinal)
    {
        if (partidaTerminada)
            return;

        TerminarPorPuntos("¡Boss derrotado por " +
                          NombreJugador(jugadorGolpeFinal) + "!");
    }

    // Gana quien tenga mas puntos (puntos del Boss o del Diamante)
    private void TerminarPorPuntos(string motivo)
    {
        PuntosBoss puntosBoss = FindAnyObjectByType<PuntosBoss>();
        PuntosAD puntosAD = FindAnyObjectByType<PuntosAD>();

        if (puntosBoss == null && puntosAD == null)
        {
            TerminarPartida(motivo);
            return;
        }

        // 1. Buscar los puntos mas altos
        int maxPuntos = -1;
        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == null)
                continue;

            int p = puntosBoss != null ? puntosBoss.GetPuntos(i) : puntosAD.GetPuntos(i);
            if (p > maxPuntos)
                maxPuntos = p;
        }

        // 2. Juntar a todos los que tienen esos puntos (si son varios, empate)
        List<int> ganadores = new List<int>();
        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == null)
                continue;

            int p = puntosBoss != null ? puntosBoss.GetPuntos(i) : puntosAD.GetPuntos(i);
            if (p == maxPuntos)
                ganadores.Add(i);
        }

        if (ganadores.Count != 1)
            TerminarPartida(motivo + "\n¡Empate!", ganadores.ToArray());
        else
            TerminarPartida(motivo + "\n¡Gana " + NombreJugador(ganadores[0]) +
                            " con " + maxPuntos + " puntos!", ganadores.ToArray());
    }

    // ganadores: los jugadores que salen celebrando (vacio = nadie)
    private void TerminarPartida(string mensaje, params int[] ganadores)
    {
        partidaTerminada = true;

        Time.timeScale = 0f;

        Debug.Log("Fin de la partida: " + mensaje);

        if (panelFin != null)
        {
            panelFin.SetActive(true);
            SeleccionarPrimerBoton(panelFin);
        }

        if (textoGanador != null)
            textoGanador.text = mensaje;

        if (celebracion != null)
        {
            // Debajo del nombre de cada ganador: sus puntos (o sus vidas en el clasico)
            string[] textos = new string[ganadores.Length];
            for (int k = 0; k < ganadores.Length; k++)
                textos[k] = TextoResultado(ganadores[k]);
            celebracion.Mostrar(ganadores, textos);
        }

        if (botonPausa != null)
            botonPausa.SetActive(false);
    }

    // Nombre del personaje del jugador: Flami, Chispi, Gotti o Broti (tarjeta #054)
    private string NombreJugador(int i)
    {
        return GameSettings.NombrePersonaje(GameSettings.ColorDe(i));
    }

    // "98 pts" en los modos con puntos, "2 vidas" en el clasico
    private string TextoResultado(int i)
    {
        PuntosBoss puntosBoss = FindAnyObjectByType<PuntosBoss>();
        if (puntosBoss != null)
            return puntosBoss.GetPuntos(i) + " pts";

        PuntosAD puntosAD = FindAnyObjectByType<PuntosAD>();
        if (puntosAD != null)
            return puntosAD.GetPuntos(i) + " pts";

        int vidas = VidasDe(i);
        return vidas + (vidas == 1 ? " vida" : " vidas");
    }

    public void VolverAJugar()
    {
        // La partida se queda congelada detras de la pantalla de carga;
        // Transiciones vuelve a poner el tiempo normal al cambiar de escena
        Time.timeScale = 0f;

        // Otra vez: su pantalla de carga y se vuelve a entrar (#063)
        Transiciones.CargarTablero(SceneManager.GetActiveScene().name);
    }

    public void MenuPrincipal()
    {
        Time.timeScale = 0f;   // congelada mientras se cierra la burbuja (luego vuelve a 1)
        GameSettings.SettingsChosen = false;
        // Al menu: la pantalla se cierra en una burbuja (#063)
        Transiciones.IrAlMenu("Menu inicio");
    }

    public int IndiceDe(GameObject jugador)
    {
        for (int i = 0; i < jugadores.Length; i++)
        {
            if (jugadores[i] == jugador)
                return i;
        }

        return -1;
    }

    public string NombreDe(int i)
    {
        return NombreJugador(i);
    }
}
