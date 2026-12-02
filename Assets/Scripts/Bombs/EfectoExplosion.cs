using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Dibuja la explosión en cruz con nubes de espuma.
// Va en un objeto vacío de la escena ("EfectoExplosion").
// Boom la llama al explotar:  EfectoExplosion.Mostrar(casillas, grid);
// Solo es visual: el daño y la rotura de obstáculos los sigue haciendo Boom.
//
// Cada nube es un poco más grande que la casilla para que se solape con
// las vecinas (así no hay cortes rectos) y hace un "pop":
// crece rápido y luego se desvanece.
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

            StartCoroutine(Pop(pieza.transform, sr, grid.cellSize));
        }
    }

    private IEnumerator Pop(Transform pieza, SpriteRenderer sr, Vector3 casilla)
    {
        float t = 0f;
        Color color = sr != null ? sr.color : Color.white;

        while (t < duracion && pieza != null)
        {
            float p = t / duracion;

            // 1. Crece rápido (con un pequeño rebote)
            float escala;
            if (p < parteCrecer)
            {
                float q = p / parteCrecer;
                escala = Mathf.Lerp(tamanoInicial, tamano * 1.08f, 1f - (1f - q) * (1f - q));
            }
            else
            {
                escala = tamano;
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
}
