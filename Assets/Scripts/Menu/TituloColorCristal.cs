using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Muestra "Jugador N: elige tu color" con el mismo estilo de cristal
// que los demas titulos. Lee el texto que pone MenuInicio y elige el dibujo.
public class TituloColorCristal : MonoBehaviour
{
    [SerializeField] private TMP_Text texto;
    [SerializeField] private Image imagen;
    [SerializeField] private Sprite[] normales;
    [SerializeField] private Sprite[] oscuros;

    private void LateUpdate()
    {
        if (texto == null || imagen == null)
            return;

        texto.alpha = 0f;

        int n = 1;
        foreach (char c in texto.text)
        {
            if (char.IsDigit(c))
            {
                n = c - '0';
                break;
            }
        }

        bool nieve = GameSettings.SelectedMode == GameSettings.GameMode.AsaltoDiamante;
        Sprite[] lista = (nieve && oscuros != null && oscuros.Length > 0) ? oscuros : normales;
        if (lista == null || lista.Length == 0)
            return;

        n = Mathf.Clamp(n, 1, lista.Length);
        imagen.sprite = lista[n - 1];
    }
}
