using UnityEngine;
using UnityEngine.UI;

// Los 4 personajes del fondo del menu (antes estaban dibujados en el fondo; ahora el fondo
// esta limpio y son imagenes que se mueven). Cada uno en su sitio con su cara:
// Flami contento, Chispi guiñando el ojo, Gotti dormido y Broti sorprendido.
// Respiran un poco. La entrada (IntroMenu) los esconde y luego saltan a su sitio;
// al salir del juego (Transiciones) se van andando. Lo añade MenuInicio.
public class PersonajesMenu : MonoBehaviour
{
    // Mismo orden que GameSettings.PlayerColor: Rojo, Amarillo, Azul, Verde
    public static readonly GameSettings.PlayerColor[] Colores =
        { GameSettings.PlayerColor.Rojo, GameSettings.PlayerColor.Amarillo, GameSettings.PlayerColor.Azul, GameSettings.PlayerColor.Verde };

    // Donde estaba cada uno en el fondo (de 0 a 1: izquierda-derecha, abajo-arriba)
    private static readonly Rect[] Sitios =
    {
        Rect.MinMaxRect(0.2650f, 0.1050f, 0.3346f, 0.2288f),   // Flami, en la lava (a la derecha del boton Salir, sin taparlo)
        Rect.MinMaxRect(0.0773f, 0.7793f, 0.1414f, 0.8932f),   // Chispi, en la hierba
        Rect.MinMaxRect(0.8649f, 0.2539f, 0.9225f, 0.3564f),   // Gotti, en la nieve
        Rect.MinMaxRect(0.8513f, 0.8203f, 0.9241f, 0.9496f)    // Broti, en la hierba
    };

    private const float Respirar = 0.025f;      // cuanto se estiran
    private const float TiempoAterrizar = 0.35f;

    private readonly Image[] imagenes = new Image[4];
    private readonly RectTransform[] rects = new RectTransform[4];
    private readonly float[] aterrizo = { -10f, -10f, -10f, -10f };
    private bool quietos;   // al salir del juego se dejan de mover aqui

    public RectTransform[] Rects => rects;

    // Pone los 4 encima de la imagen de fondo. Devuelve false si no la encuentra.
    public bool Montar(Image fondo)
    {
        if (fondo == null)
            return false;

        GameObject caja = new GameObject("PersonajesFondo", typeof(RectTransform));
        RectTransform rc = (RectTransform)caja.transform;
        rc.SetParent(fondo.transform, false);
        rc.anchorMin = Vector2.zero;
        rc.anchorMax = Vector2.one;
        rc.offsetMin = rc.offsetMax = Vector2.zero;

        for (int i = 0; i < Colores.Length; i++)
        {
            GameObject o = new GameObject("Personaje" + Colores[i], typeof(RectTransform));
            RectTransform rt = (RectTransform)o.transform;
            rt.SetParent(rc, false);
            rt.anchorMin = Sitios[i].min;
            rt.anchorMax = Sitios[i].max;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.pivot = new Vector2(0.5f, 0.1f);   // respira desde los pies

            Image img = o.AddComponent<Image>();
            img.sprite = Cara(i);
            img.preserveAspect = true;
            img.raycastTarget = false;
            imagenes[i] = img;
            rects[i] = rt;
        }
        return true;
    }

    // Su cara de siempre en el menu (si no esta el dibujo, la normal del juego)
    public static Sprite Cara(int i)
    {
        Sprite s = Resources.Load<Sprite>("MenuPersonajes/Expresion_" + Colores[i]);
        return s != null ? s : AspectoPersonaje.Cargar(Colores[i], "frente", 1);
    }

    public void Mostrar(int i, bool visible)
    {
        if (imagenes[i] != null)
            imagenes[i].enabled = visible;
    }

    // Llega de un salto: aparece con su cara y hace un pequeño "plof"
    public void Aterrizar(int i)
    {
        Mostrar(i, true);
        if (imagenes[i] != null)
            imagenes[i].sprite = Cara(i);
        aterrizo[i] = Time.unscaledTime;
    }

    public void Parar()
    {
        quietos = true;
    }

    private void Update()
    {
        if (quietos)
            return;

        float t = Time.unscaledTime;
        for (int i = 0; i < rects.Length; i++)
        {
            if (rects[i] == null)
                continue;

            // Respirar: un poco mas ancho y bajo, luego mas alto y estrecho (cada uno a su ritmo)
            float r = Mathf.Sin(t * 2.2f + i * 1.3f) * Respirar;
            Vector3 escala = new Vector3(1f + r, 1f - r, 1f);

            // Al aterrizar se aplasta y vuelve
            float a = (t - aterrizo[i]) / TiempoAterrizar;
            if (a >= 0f && a < 1f)
            {
                float plof = Mathf.Sin(a * Mathf.PI) * 0.18f * (1f - a);
                escala = new Vector3(escala.x + plof, escala.y - plof, 1f);
            }
            rects[i].localScale = escala;
        }
    }
}
