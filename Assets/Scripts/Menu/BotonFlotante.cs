using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hace que el botón suba un poco cuando el ratón pasa por encima.
// Como los botones están dentro de un Layout Group (que no deja mover
// el botón), se mueve una copia "Visual" con la imagen y el texto.
public class BotonFlotante : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float altura = 12f;     // cuánto sube
    [SerializeField] private float velocidad = 12f;  // qué tan rápido

    private RectTransform visual;
    private float objetivo = 0f;

    private void Awake()
    {
        Image original = GetComponent<Image>();

        GameObject obj = new GameObject("Visual", typeof(RectTransform));
        visual = obj.GetComponent<RectTransform>();
        visual.SetParent(transform, false);
        visual.SetAsFirstSibling();
        visual.anchorMin = Vector2.zero;
        visual.anchorMax = Vector2.one;
        visual.offsetMin = Vector2.zero;
        visual.offsetMax = Vector2.zero;

        if (original != null)
        {
            Image copia = obj.AddComponent<Image>();
            copia.sprite = original.sprite;
            copia.type = original.type;
            copia.color = original.color;
            copia.pixelsPerUnitMultiplier = original.pixelsPerUnitMultiplier;
            copia.raycastTarget = false;

            // el original sigue recibiendo el ratón, pero ya no se ve
            original.color = new Color(1f, 1f, 1f, 0f);

            Button boton = GetComponent<Button>();
            if (boton != null)
                boton.targetGraphic = copia;
        }

        MeterHijosEnVisual();
    }

    // Mete dentro de "Visual" los hijos del botón (texto, dibujos...)
    private void MeterHijosEnVisual()
    {
        var hijos = new System.Collections.Generic.List<Transform>();
        foreach (Transform hijo in transform)
            if (hijo != visual)
                hijos.Add(hijo);

        bool alPrincipio = visual.childCount > 0;   // dibujos añadidos después van detrás del texto
        for (int i = hijos.Count - 1; i >= 0 && alPrincipio; i--)
        {
            hijos[i].SetParent(visual, false);
            hijos[i].SetAsFirstSibling();
        }
        if (!alPrincipio)
            foreach (Transform hijo in hijos)
                hijo.SetParent(visual, false);
    }

    private void Update()
    {
        Vector2 pos = visual.anchoredPosition;
        pos.y = Mathf.Lerp(pos.y, objetivo, Time.unscaledDeltaTime * velocidad);
        visual.anchoredPosition = pos;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        MeterHijosEnVisual();   // por si se añadieron dibujos después
        Button boton = GetComponent<Button>();
        if (boton == null || boton.interactable)
            objetivo = altura;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        objetivo = 0f;
    }

    private void OnDisable()
    {
        objetivo = 0f;
        if (visual != null)
            visual.anchoredPosition = Vector2.zero;
    }
}
