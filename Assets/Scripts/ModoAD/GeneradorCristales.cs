using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GeneradorCristales : MonoBehaviour
{
    [Header("Mapa (si se dejan vacios, se buscan por nombre)")]
    [SerializeField] private Tilemap suelo;
    [SerializeField] private Tilemap murosFijos;
    [SerializeField] private Tilemap obstaculos;

    [Tooltip("Para no poner cristales en el pedestal. Si se deja vacío, se busca solo")]
    [SerializeField] private Diamante diamante;

    [Header("Aparicion")]
    [Tooltip("Segundos entre un cristal y el siguiente")]
    [SerializeField, Min(0.5f)] private float intervalo = 6f;

    [Tooltip("Cristales que puede haber a la vez en el tablero")]
    [SerializeField, Min(1)] private int maximo = 3;

    [Header("Aspecto")]
    [Tooltip("Dibujo del cristal. Si se deja vacío, sale el cuadrado de antes")]
    [SerializeField] private Sprite spriteCristal;
    [Tooltip("Solo para el cuadrado de antes (sin dibujo)")]
    [SerializeField] private Color color = new Color(0.55f, 0.95f, 1f);
    [Tooltip("Tamaño respecto a una casilla (con dibujo: el ancho del dibujo)")]
    [SerializeField, Range(0.1f, 1f)] private float tamano = 0.35f;

    private List<Cristal> cristales = new List<Cristal>();
    private float contador;
    private Sprite sprite;

    private void Start()
    {
        if (suelo == null) suelo = Buscar("Suelo");
        if (murosFijos == null) murosFijos = Buscar("MurosFijos");
        if (obstaculos == null) obstaculos = Buscar("ObstaculosDestructibles");
        if (diamante == null) diamante = FindAnyObjectByType<Diamante>();

        if (suelo == null)
            Debug.LogError("GeneradorCristales: no encuentro el Suelo");

        sprite = Sprite.Create(
            Texture2D.whiteTexture,
            new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
            new Vector2(0.5f, 0.5f),
            Texture2D.whiteTexture.width);

        contador = intervalo;
    }

    private void Update()
    {
        if (suelo == null)
            return;

        contador -= Time.deltaTime;
        if (contador > 0f)
            return;

        contador = intervalo;

        cristales.RemoveAll(c => c == null);
        if (cristales.Count < maximo)
            CrearCristal();
    }

    private void CrearCristal()
    {
        List<Vector3Int> libres = new List<Vector3Int>();

        foreach (Vector3Int celda in suelo.cellBounds.allPositionsWithin)
        {
            if (CasillaLibre(celda))
                libres.Add(celda);
        }

        if (libres.Count == 0)
            return;

        Vector3Int elegida = libres[Random.Range(0, libres.Count)];
        Vector3 posicion = suelo.GetCellCenterWorld(elegida);
        posicion.z = 0f;

        GameObject obj = new GameObject("Cristal");
        obj.transform.position = posicion;

        Vector3 casilla = suelo.layoutGrid != null ? suelo.layoutGrid.cellSize : Vector3.one;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 5;

        if (spriteCristal != null && spriteCristal.bounds.size.x > 0f)
        {
            // Dibujo nuevo: derecho y del ancho que diga 'tamano'
            float k = casilla.x * tamano / spriteCristal.bounds.size.x;
            obj.transform.localScale = new Vector3(k, k, 1f);
            sr.sprite = spriteCristal;
            sr.color = Color.white;
        }
        else
        {
            // Cuadrado de antes, girado como un rombo
            obj.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            obj.transform.localScale = new Vector3(casilla.x * tamano, casilla.y * tamano, 1f);
            sr.sprite = sprite;
            sr.color = color;
        }

        BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;

        if (spriteCristal != null)
            obj.AddComponent<BrilloPulso>();

        Cristal cristal = obj.AddComponent<Cristal>();
        cristal.SetGenerador(this);
        cristales.Add(cristal);
    }

    private bool CasillaLibre(Vector3Int celda)
    {
        if (!suelo.HasTile(celda))
            return false;

        if (murosFijos != null && murosFijos.HasTile(celda))
            return false;

        if (obstaculos != null && obstaculos.HasTile(celda))
            return false;

        // Nunca encima del pedestal del diamante
        if (diamante != null && diamante.EsCasillaDelPedestal(celda))
            return false;

        Vector3 centro = suelo.GetCellCenterWorld(celda);
        Vector3 tam = suelo.layoutGrid != null ? suelo.layoutGrid.cellSize : Vector3.one;
        Collider2D[] hits = Physics2D.OverlapBoxAll(
            centro, new Vector2(tam.x * 0.8f, tam.y * 0.8f), 0f);

        foreach (Collider2D hit in hits)
        {
            if (hit.isTrigger && hit.GetComponent<Base>() != null)
                continue;

            return false;
        }

        return true;
    }

    public void CristalCogido(Cristal c)
    {
        cristales.Remove(c);
    }

    private Tilemap Buscar(string nombre)
    {
        GameObject obj = GameObject.Find(nombre);
        return obj != null ? obj.GetComponent<Tilemap>() : null;
    }
}
