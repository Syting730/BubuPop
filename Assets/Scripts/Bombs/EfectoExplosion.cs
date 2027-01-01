using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Dibuja la explosión en cruz con pompas de jabón.
// Va en un objeto vacío de la escena ("EfectoExplosion").
// Boom la llama al explotar:  EfectoExplosion.Mostrar(casillas, grid);
// Solo es visual: el daño y la rotura de obstáculos los sigue haciendo Boom.
//
// 1. En el centro la burbuja revienta (framesPop: se rompe -> anillo de gotas -> gotitas).
// 2. Las pompas salen volando del centro hacia cada casilla de la cruz, como
//    cuando soplas pompas: las más lejanas salen un poco más tarde.
// 3. Al llegar crecen un poco y se desvanecen.
// Cada pieza es un poco más grande que la casilla para que se solape con las vecinas.
public class EfectoExplosion : MonoBehaviour
{
    [Header("Prefab de una casilla (solo un SpriteRenderer)")]
    [SerializeField] private GameObject prefabPieza;

    [Header("Sprites")]
    [SerializeField] private Sprite centro;
    [SerializeField] private Sprite brazoHorizontal;
    [SerializeField] private Sprite brazoVertical;
    [SerializeField] private Sprite finalArriba;
    [SerializeField] private Sprite finalAbajo;
    [SerializeField] private Sprite finalIzquierda;
    [SerializeField] private Sprite finalDerecha;

    [Header("Animación")]
    [Tooltip("Segundos que dura la explosión")]
    [SerializeField] private float duracion = 0.45f;
    [Tooltip("Tamaño final respecto a la casilla (más de 1 = se solapan)")]
    [SerializeField] private float tamano = 1.3f;
    [Tooltip("Tamaño con el que empieza el pop")]
    [SerializeField] private float tamanoInicial = 0.5f;
    [Tooltip("Parte de la duración que tarda en crecer (el resto se desvanece)")]
    [SerializeField, Range(0.1f, 0.9f)] private float parteCrecer = 0.3f;

    [Header("Reventar (en el centro)")]
    [Tooltip("pop_1, pop_2, pop_3: la burbuja se rompe en gotas")]
    [SerializeField] private Sprite[] framesPop;
    [SerializeField] private float duracionPop = 0.24f;

    [Header("Pompas que salen volando")]
    [Tooltip("Segundos de retraso por cada casilla de distancia al centro")]
    [SerializeField] private float retrasoPorCasilla = 0.04f;

    private static EfectoExplosion instancia;

    private void Awake()
    {
        instancia = this;
    }

    // La primera casilla de la lista es el centro (así la calcula Boom)
    public static void Mostrar(List<Vector3Int> casillas, Grid grid)
    {
        if (instancia == null || casillas == null || casillas.Count == 0)
            return;

        instancia.Dibujar(casillas, grid);
    }

    private void Dibujar(List<Vector3Int> casillas, Grid grid)
    {
        if (prefabPieza == null)
            return;

        Vector3Int origen = casillas[0];
        HashSet<Vector3Int> enCruz = new HashSet<Vector3Int>(casillas);

        foreach (Vector3Int c in casillas)
        {
            Vector3Int d = c - origen;
            Sprite s;
            int orden = 0;

            if (d == Vector3Int.zero)
            {
                s = centro;
                orden = 1; // el centro por encima de los brazos
            }
            else
            {
                Vector3Int dir = new Vector3Int(System.Math.Sign(d.x), System.Math.Sign(d.y), 0);
                bool esFinal = !enCruz.Contains(c + dir);

                if (dir.x != 0)
                    s = esFinal ? (dir.x > 0 ? finalDerecha : finalIzquierda) : brazoHorizontal;
                else
                    s = esFinal ? (dir.y > 0 ? finalArriba : finalAbajo) : brazoVertical;
            }

            Vector3 pos = grid.GetCellCenterWorld(c);
            pos.z = 0f;

            GameObject pieza = Instantiate(prefabPieza, pos, Quaternion.identity);
            SpriteRenderer sr = pieza.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                sr.sprite = s;
                sr.sortingOrder += orden;
            }

            // Sale del centro y vuela hasta su casilla
            Vector3 desde = grid.GetCellCenterWorld(origen);
            desde.z = 0f;
            int distancia = Mathf.Abs(d.x) + Mathf.Abs(d.y);
            StartCoroutine(Pop(pieza.transform, sr, grid.cellSize, desde, pos, distancia * retrasoPorCasilla));
        }

        // La burbuja revienta en el centro
        if (framesPop != null && framesPop.Length > 0)
        {
            Vector3 centroPos = grid.GetCellCenterWorld(origen);
            centroPos.z = 0f;
            GameObject estallido = Instantiate(prefabPieza, centroPos, Quaternion.identity);
            StartCoroutine(Reventar(estallido, grid.cellSize));
        }
    }

    private IEnumerator Pop(Transform pieza, SpriteRenderer sr, Vector3 casilla,
                            Vector3 desde, Vector3 hasta, float retraso)
    {
        Color color = sr != null ? sr.color : Color.white;

        // Espera su turno (escondida)
        if (retraso > 0f)
        {
            if (sr != null) { Color c0 = color; c0.a = 0f; sr.color = c0; }
            pieza.localScale = Vector3.zero;
            float espera = 0f;
            while (espera < retraso && pieza != null)
            {
                espera += Time.deltaTime;
                yield return null;
            }
            if (sr != null) sr.color = color;
        }

        float t = 0f;
        while (t < duracion && pieza != null)
        {
            float p = t / duracion;

            // 1. Vuela desde el centro hasta su casilla y crece (con un pequeño rebote)
            float escala;
            if (p < parteCrecer)
            {
                float q = p / parteCrecer;
                float suave = 1f - (1f - q) * (1f - q);
                escala = Mathf.Lerp(tamanoInicial, tamano * 1.08f, suave);
                pieza.position = Vector3.Lerp(desde, hasta, suave);
            }
            else
            {
                escala = tamano;
                pieza.position = hasta;
            }

            pieza.localScale = new Vector3(casilla.x * escala, casilla.y * escala, 1f);

            // 2. Se desvanece
            if (sr != null && p >= parteCrecer)
            {
                float q = (p - parteCrecer) / (1f - parteCrecer);
                color.a = 1f - q;
                sr.color = color;
            }

            t += Time.deltaTime;
            yield return null;
        }

        if (pieza != null)
            Destroy(pieza.gameObject);
    }

    // La burbuja se rompe: pasa por los dibujos de framesPop y desaparece
    private IEnumerator Reventar(GameObject estallido, Vector3 casilla)
    {
        SpriteRenderer sr = estallido.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
            sr.sortingOrder += 2;   // por encima de las pompas

        float t = 0f;
        while (t < duracionPop && estallido != null)
        {
            float p = t / duracionPop;
            int i = Mathf.Min(framesPop.Length - 1, (int)(p * framesPop.Length));
            if (sr != null)
                sr.sprite = framesPop[i];

            // Se abre un poco al reventar
            float escala = Mathf.Lerp(1f, tamano * 1.15f, p);
            estallido.transform.localScale = new Vector3(casilla.x * escala, casilla.y * escala, 1f);

            t += Time.deltaTime;
            yield return null;
        }

        if (estallido != null)
            Destroy(estallido);
    }
}
