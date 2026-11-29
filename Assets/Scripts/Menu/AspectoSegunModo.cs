using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cambia el aspecto segun el modo de juego elegido:
// el dibujo de una Image (fondos, pedestales, titulos)
// y, si se pone, el color y el material de un texto.
public class AspectoSegunModo : MonoBehaviour
{
    [SerializeField] private Image imagen;
    [SerializeField] private Sprite clasico;
    [SerializeField] private Sprite diamante;
    [SerializeField] private Sprite volcan;

    [Header("Opcional: texto (en Diamante se ve oscuro)")]
    [SerializeField] private TMP_Text texto;
    [SerializeField] private Color colorTextoNormal = Color.white;
    [SerializeField] private Color colorTextoDiamante = new Color(0.11f, 0.19f, 0.38f);
    [SerializeField] private Material materialNormal;
    [SerializeField] private Material materialDiamante;

    private void OnEnable()
    {
        Aplicar();
    }

    private void Start()
    {
        Aplicar();
    }

    private void Aplicar()
    {
        GameSettings.GameMode modo = GameSettings.SelectedMode;

        if (texto != null)
        {
            bool nieve = modo == GameSettings.GameMode.AsaltoDiamante;
            texto.color = nieve ? colorTextoDiamante : colorTextoNormal;
            Material m = nieve ? materialDiamante : materialNormal;
            if (m != null)
                texto.fontSharedMaterial = m;
        }

        if (imagen == null)
            imagen = GetComponent<Image>();
        if (imagen == null)
            return;

        Sprite s = clasico;
        if (modo == GameSettings.GameMode.AsaltoDiamante)
            s = diamante;
        else if (modo == GameSettings.GameMode.BossVolcan)
            s = volcan;

        if (s == null)
            return;

        imagen.sprite = s;

        // si BotonFlotante ya hizo su copia, cambiamos tambien la copia
        Button boton = imagen.GetComponent<Button>();
        if (boton != null && boton.targetGraphic is Image copia && copia != imagen)
            copia.sprite = s;
    }
}
