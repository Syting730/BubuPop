using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Al pasar el raton por encima de un personaje:
// sale un foco de luz, un brillo de su color y el personaje sube flotando.
public class LuzPersonaje : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Sprite foco;
    [SerializeField] private Sprite brillo;
    [SerializeField] private Color colorFoco = new Color(1f, 0.95f, 0.7f, 1f);
    [SerializeField] private Color colorBrillo = Color.white;
    [SerializeField] private float subida = 45f;
    [SerializeField] private float velocidad = 8f;

    private Image imgFoco;
    private Image imgBrillo;
    private RectTransform personaje;
    private Button boton;
    private bool encima;
    private float alfa;
    private float tiempo;

    private void Awake()
    {
        boton = GetComponent<Button>();

        imgBrillo = Crear("Brillo", brillo, new Vector2(380f, 380f), new Vector2(0.5f, 0.5f), new Vector2(0f, 330f));
        imgFoco = Crear("Foco", foco, new Vector2(380f, 1100f), new Vector2(0.5f, 0f), new Vector2(0f, 150f));
        Ordenar();
        Pintar(0f);
    }

    private Image Crear(string nombre, Sprite sprite, Vector2 tam, Vector2 pivote, Vector2 pos)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.SetParent(transform, false);
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = pivote;
        rt.sizeDelta = tam;
        rt.anchoredPosition = pos;

        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    // foco y brillo siempre detras del personaje y del texto
    private void Ordenar()
    {
        imgBrillo.transform.SetAsFirstSibling();
        imgFoco.transform.SetAsFirstSibling();
    }

    private void Update()
    {
        if (personaje == null)
        {
            Transform p = transform.Find("Personaje");
            if (p != null)
            {
                personaje = p as RectTransform;
                Ordenar();
            }
        }

        bool activo = encima && (boton == null || boton.interactable);
        alfa = Mathf.MoveTowards(alfa, activo ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        Pintar(alfa);

        if (personaje != null)
        {
            tiempo += Time.unscaledDeltaTime;
            float objetivo = activo ? subida + Mathf.Sin(tiempo * 4f) * 6f : 0f;
            Vector2 pos = personaje.anchoredPosition;
            pos.y = Mathf.Lerp(pos.y, objetivo, Time.unscaledDeltaTime * velocidad);
            personaje.anchoredPosition = pos;

            float angulo = activo ? Mathf.Sin(tiempo * 3f) * 5f : 0f;
            personaje.localRotation = Quaternion.Lerp(personaje.localRotation,
                Quaternion.Euler(0f, 0f, angulo), Time.unscaledDeltaTime * velocidad);
        }
    }

    private void Pintar(float a)
    {
        Color f = colorFoco; f.a *= a; imgFoco.color = f;
        Color b = colorBrillo; b.a *= a; imgBrillo.color = b;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        encima = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        encima = false;
    }

    private void OnDisable()
    {
        encima = false;
        alfa = 0f;
        if (imgFoco != null)
            Pintar(0f);
        if (personaje != null)
        {
            personaje.anchoredPosition = Vector2.zero;
            personaje.localRotation = Quaternion.identity;
        }
    }
}
