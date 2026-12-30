using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Moverse por los menus sin raton:
// flechas / WASD / cruceta / stick para cambiar de boton y Enter / Espacio / A para pulsarlo.
// El boton marcado se ve igual que cuando pasas el raton por encima (sube, brilla y crece un poco).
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
    private bool marcarAlAbrir;
    private float ratonMovido;
    private float ultimoRaton = -10f;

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

        if (ignorar != null && ignorar())
        {
            Marcar(null);
            return;
        }

        // Elegir personaje por turnos: lo mueve MenuInicio, aqui solo se ensena el marcado
        if (soloMarcar != null && soloMarcar())
        {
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

        EventSystem es = EventSystem.current;
        if (es == null || !es.sendNavigationEvents || (ignorar != null && ignorar()))
            return;

        GameObject sel = es.currentSelectedGameObject;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame &&
            Valido(sel) && sel == antesDeEspacio && antesDeEspacio != null)
            ExecuteEvents.Execute(sel, new BaseEventData(es), ExecuteEvents.submitHandler);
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

    private void OnDisable()
    {
        Marcar(null);
        foreach (var par in volviendo)
            if (par.Key != null)
                par.Key.localScale = par.Value;
        volviendo.Clear();
    }
}
