using UnityEngine;

// Hace que un dibujo "respire": crece un poco y brilla más y menos.
// Se usa en el halo del diamante y en los cristales del modo AD.
public class BrilloPulso : MonoBehaviour
{
    [Tooltip("Velocidad del pulso")]
    [SerializeField, Min(0f)] private float velocidad = 3f;

    [Tooltip("Cuánto crece en el punto más alto (0.08 = un 8 %)")]
    [SerializeField, Range(0f, 0.5f)] private float crecimiento = 0.08f;

    [Tooltip("Transparencia mínima (1 = no cambia la transparencia)")]
    [SerializeField, Range(0f, 1f)] private float alfaMinimo = 0.6f;

    private SpriteRenderer sr;
    private Vector3 escalaBase;
    private Color colorBase;
    private float desfase;

    private void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        escalaBase = transform.localScale;
        if (sr != null)
            colorBase = sr.color;

        // Cada uno empieza en un punto distinto para que no latan todos a la vez
        desfase = Random.Range(0f, 10f);
    }

    private void Update()
    {
        float t = (Mathf.Sin((Time.time + desfase) * velocidad) + 1f) / 2f;

        transform.localScale = escalaBase * (1f + crecimiento * t);

        if (sr != null)
        {
            Color c = colorBase;
            c.a = colorBase.a * Mathf.Lerp(alfaMinimo, 1f, t);
            sr.color = c;
        }
    }
}
