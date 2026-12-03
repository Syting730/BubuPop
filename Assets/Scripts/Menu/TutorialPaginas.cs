using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class TutorialPaginas : MonoBehaviour
{
    [Header("Páginas (en orden)")]
    [SerializeField] private GameObject[] paginas;

    [Header("Pestañas (mismo orden que las páginas)")]
    [SerializeField] private Button[] pestanas;

    [Tooltip("Color de la pestaña cuando está abierta (mismo orden que las páginas)")]
    [SerializeField] private Color[] coloresActiva =
    {
        new Color(0.59f, 0.43f, 0.90f), // Controles: lila
        new Color(0.59f, 0.39f, 0.24f), // Clásico: marrón
        new Color(0.27f, 0.59f, 0.90f), // Diamante: azul
        new Color(0.90f, 0.35f, 0.16f), // Volcán: naranja
        new Color(0.24f, 0.67f, 0.35f)  // Power-ups: verde
    };

    [SerializeField] private Color colorInactiva = new Color(0.37f, 0.32f, 0.65f);

    [Header("Texto de las pestañas")]
    [SerializeField] private Color textoActiva = Color.white;
    [SerializeField] private Color textoInactiva = new Color(0.78f, 0.76f, 0.92f);

    [Tooltip("Borde blanco alrededor de la pestaña abierta")]
    [SerializeField] private bool bordeEnActiva = true;
    [SerializeField] private Color colorBorde = Color.white;
    [SerializeField] private float grosorBorde = 3f;

    [Header("Flechas y número de página")]
    [SerializeField] private Button botonAnterior;
    [SerializeField] private Button botonSiguiente;
    [SerializeField] private TMP_Text textoPagina;

    private int actual = 0;

    private void Awake()
    {
        // Cada pestaña abre su página
        for (int i = 0; i < pestanas.Length; i++)
        {
            int indice = i; // copia para el listener
            if (pestanas[i] != null)
                pestanas[i].onClick.AddListener(() => IrA(indice));
        }

        if (botonAnterior != null)
            botonAnterior.onClick.AddListener(Anterior);

        if (botonSiguiente != null)
            botonSiguiente.onClick.AddListener(Siguiente);
    }

    private void OnEnable()
    {
        IrA(0);
    }

    private void Update()
    {
        if (IzquierdaPulsada())
            Anterior();
        else if (DerechaPulsada())
            Siguiente();
    }

    // ---------- Cambiar de página ----------

    public void Siguiente()
    {
        if (actual < paginas.Length - 1)
            IrA(actual + 1);
    }

    public void Anterior()
    {
        if (actual > 0)
            IrA(actual - 1);
    }

    public void IrA(int indice)
    {
        if (paginas == null || paginas.Length == 0)
            return;

        actual = Mathf.Clamp(indice, 0, paginas.Length - 1);

        for (int i = 0; i < paginas.Length; i++)
        {
            if (paginas[i] != null)
                paginas[i].SetActive(i == actual);
        }

        PintarPestanas();

        if (textoPagina != null)
            textoPagina.text = (actual + 1) + " / " + paginas.Length;

        // Sin página anterior o siguiente, la flecha se apaga
        if (botonAnterior != null)
            botonAnterior.interactable = actual > 0;

        if (botonSiguiente != null)
            botonSiguiente.interactable = actual < paginas.Length - 1;
    }

    private void PintarPestanas()
    {
        for (int i = 0; i < pestanas.Length; i++)
        {
            if (pestanas[i] == null)
                continue;

            bool activa = i == actual;

            // Fondo de la pestaña
            Image fondo = pestanas[i].GetComponent<Image>();
            if (fondo != null)
            {
                fondo.color = activa && i < coloresActiva.Length
                    ? coloresActiva[i]
                    : colorInactiva;
            }

            // Texto de la pestaña
            TMP_Text texto = pestanas[i].GetComponentInChildren<TMP_Text>();
            if (texto != null)
                texto.color = activa ? textoActiva : textoInactiva;

            // Borde blanco solo en la abierta
            Outline borde = pestanas[i].GetComponent<Outline>();
            if (borde == null && bordeEnActiva)
                borde = pestanas[i].gameObject.AddComponent<Outline>();

            if (borde != null)
            {
                borde.effectColor = colorBorde;
                borde.effectDistance = new Vector2(grosorBorde, -grosorBorde);
                borde.enabled = bordeEnActiva && activa;
            }

            // Que el botón no cambie el color al pasar el ratón por encima
            ColorBlock colores = pestanas[i].colors;
            colores.normalColor = Color.white;
            colores.highlightedColor = new Color(1f, 1f, 1f, 0.9f);
            colores.selectedColor = Color.white;
            pestanas[i].colors = colores;
        }
    }

    // ---------- Teclado y mando ----------

    private bool IzquierdaPulsada()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado != null &&
            (teclado.aKey.wasPressedThisFrame || teclado.leftArrowKey.wasPressedThisFrame))
            return true;

        foreach (Gamepad mando in Gamepad.all)
        {
            if (mando.dpad.left.wasPressedThisFrame ||
                mando.leftStick.left.wasPressedThisFrame ||
                mando.leftShoulder.wasPressedThisFrame)
                return true;
        }

        return false;
    }

    private bool DerechaPulsada()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado != null &&
            (teclado.dKey.wasPressedThisFrame || teclado.rightArrowKey.wasPressedThisFrame))
            return true;

        foreach (Gamepad mando in Gamepad.all)
        {
            if (mando.dpad.right.wasPressedThisFrame ||
                mando.leftStick.right.wasPressedThisFrame ||
                mando.rightShoulder.wasPressedThisFrame)
                return true;
        }

        return false;
    }
}
