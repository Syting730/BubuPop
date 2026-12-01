using UnityEngine;
using UnityEngine.UI;

// Confeti y serpentinas cayendo en la pantalla de fin de partida.
// Usa el tiempo real porque al terminar la partida Time.timeScale = 0.
public class ConfetiFin : MonoBehaviour
{
    [SerializeField] private Sprite[] formas;
    [SerializeField] private int cantidad = 110;
    [SerializeField] private Color[] colores =
    {
        new Color(0.92f, 0.24f, 0.24f),
        new Color(0.98f, 0.80f, 0.16f),
        new Color(0.24f, 0.52f, 0.92f),
        new Color(0.28f, 0.72f, 0.32f),
        new Color(0.78f, 0.47f, 0.90f),
        new Color(1f, 0.55f, 0.75f),
        Color.white
    };

    private class Pieza
    {
        public RectTransform rt;
        public Vector2 velocidad;
        public float giro;
        public float fase;
        public float balanceo;
    }

    private RectTransform zona;
    private Pieza[] piezas;
    private float tiempo;

    private void OnEnable()
    {
        // Al recompilar en Play, Unity puede conservar la zona y perder el estado de las piezas.
        if (zona == null || piezas == null)
        {
            if (zona == null)
                Crear();

            piezas = new Pieza[zona.childCount];
            for (int i = 0; i < piezas.Length; i++)
                piezas[i] = new Pieza { rt = (RectTransform)zona.GetChild(i) };
        }

        foreach (Pieza p in piezas)
            Reiniciar(p, true);
    }

    private void Crear()
    {
        GameObject obj = new GameObject("Confeti", typeof(RectTransform));
        zona = obj.GetComponent<RectTransform>();
        zona.SetParent(transform, false);
        zona.SetAsFirstSibling();
        zona.anchorMin = Vector2.zero;
        zona.anchorMax = Vector2.one;
        zona.offsetMin = Vector2.zero;
        zona.offsetMax = Vector2.zero;

        for (int i = 0; i < cantidad; i++)
        {
            GameObject o = new GameObject("Pieza", typeof(RectTransform), typeof(Image));
            RectTransform rt = o.GetComponent<RectTransform>();
            rt.SetParent(zona, false);

            Image img = o.GetComponent<Image>();
            img.raycastTarget = false;
            if (formas != null && formas.Length > 0)
                img.sprite = formas[Random.Range(0, formas.Length)];
            img.color = colores[Random.Range(0, colores.Length)];
            img.preserveAspect = true;

            float tam = Random.Range(18f, 34f);
            bool cinta = img.sprite != null && img.sprite.rect.height > img.sprite.rect.width * 2f;
            rt.sizeDelta = cinta ? new Vector2(tam * 0.6f, tam * 2.2f) : new Vector2(tam, tam);
        }
    }

    private void Reiniciar(Pieza p, bool alEmpezar)
    {
        Rect r = zona.rect;
        float x = Random.Range(-r.width / 2f, r.width / 2f);
        float y = alEmpezar
            ? Random.Range(r.height / 2f + 20f, r.height * 1.6f)
            : r.height / 2f + Random.Range(30f, 200f);

        p.rt.anchoredPosition = new Vector2(x, y);
        p.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        p.velocidad = new Vector2(Random.Range(-40f, 40f), -Random.Range(140f, 300f));
        p.giro = Random.Range(-220f, 220f);
        p.fase = Random.Range(0f, 6.28f);
        p.balanceo = Random.Range(30f, 90f);
    }

    private void Update()
    {
        if (piezas == null)
            return;

        float dt = Time.unscaledDeltaTime;
        tiempo += dt;
        float abajo = -zona.rect.height / 2f - 80f;

        foreach (Pieza p in piezas)
        {
            Vector2 pos = p.rt.anchoredPosition;
            pos += p.velocidad * dt;
            pos.x += Mathf.Sin(tiempo * 2.5f + p.fase) * p.balanceo * dt;
            p.rt.anchoredPosition = pos;

            p.rt.Rotate(0f, 0f, p.giro * dt);

            // efecto de dar vueltas en el aire
            float vuelta = Mathf.Abs(Mathf.Cos(tiempo * 4f + p.fase));
            p.rt.localScale = new Vector3(Mathf.Max(0.15f, vuelta), 1f, 1f);

            if (pos.y < abajo)
                Reiniciar(p, false);
        }
    }
}
