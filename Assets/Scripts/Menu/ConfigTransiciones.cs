using TMPro;
using UnityEngine;

// Dibujos y letras que usan las pantallas de carga y las transiciones (tarjeta #063).
// El archivo esta en Resources/ConfigTransiciones para poder cargarlo desde cualquier escena.
[CreateAssetMenu(fileName = "ConfigTransiciones", menuName = "BubuPop/Config transiciones")]
public class ConfigTransiciones : ScriptableObject
{
    [Header("Fondo de cada tablero")]
    public Sprite fondoClasico;
    public Sprite fondoDiamante;
    public Sprite fondoVolcan;

    [Header("Logo dentro de la burbuja")]
    public Sprite logoClasico;   // un corazon (se ponen tres)
    public Sprite logoDiamante;
    public Sprite logoVolcan;

    [Header("Burbuja")]
    public Sprite burbuja;

    [Header("Menu")]
    public Sprite botonSalir;    // burbuja con la puerta (#076)
    public Sprite botonSi;       // "¿Salir del juego?": Sí (rosa con la puerta)
    public Sprite botonNo;       // "¿Salir del juego?": No (verde con el play, como Continuar)

    [Header("Letras")]
    public TMP_FontAsset fuenteTitulo;
    public TMP_FontAsset fuenteTexto;
}
