using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Qué ataque viene: cada uno tiene su propio aviso
public enum TipoAviso
{
    Fuego,      // cruz de fuego: grietas de lava en el suelo
    Erupcion    // bola de fuego: diana donde va a caer
}

// Aviso en el suelo (modo Boss Volcán)
// Antes de cada ataque del Boss las casillas que van a recibir el ataque
// se marcan durante 1 segundo. Cada ataque tiene su propio dibujo:
//   - Fuego en cruz -> el suelo se agrieta con lava a lo largo de la cruz
//   - Erupción      -> diana que se cierra justo donde cae la bola
//   - Cambio de fase del Boss -> todo el suelo parpadea con grietas de lava
// Las casillas avisadas tiemblan cada vez más y, cuando llega el ataque,
// tiembla la pantalla (TemblorCamara).
// Cada aviso tiene una forma distinta (grietas, diana), así que se distinguen
// también sin ver bien los colores (modo daltónico).
//
// Cómo lo usa un ataque:
//     yield return aviso.Avisar(casillas, TipoAviso.Fuego);   // aviso 1 s
//     ... hacer el daño en esas casillas ...
//     aviso.QuitarAviso(casillas);                            // termina el ataque
//
// Va en un objeto vacío de la escena del Boss (por ejemplo "AvisoSuelo").
public class AvisoSuelo : MonoBehaviour
{
    [Header("Aspecto")]
    [Tooltip("Cuadrado que se pinta en cada casilla (vale el prefab ExplosionWarning)")]
    [SerializeField] private GameObject prefabAviso;
    [Tooltip("Color si falta el dibujo de un aviso")]
    [SerializeField] private Color color = new Color(1f, 0f, 0f, 0.6f);

    [Header("Dibujo de cada aviso")]
    [SerializeField] private Sprite spriteFuego;
    [SerializeField] private Sprite spriteErupcion;
    [SerializeField] private Sprite spriteFase;

    [Header("Temblor de pantalla")]
    [SerializeField, Range(0f, 0.5f)] private float temblorFuego = 0.06f;
    [SerializeField, Range(0f, 0.5f)] private float temblorErupcion = 0.12f;
    [SerializeField, Range(0f, 0.5f)] private float temblorFase = 0.05f;

    [Header("Tiempo")]
    [Tooltip("Segundos que dura el aviso antes del ataque")]
    [SerializeField] private float duracion = 1f;
    [Tooltip("Segundos que parpadea el suelo al cambiar de fase")]
    [SerializeField] private float duracionFase = 1.2f;

    [Header("Mapa (si se deja vacío, se busca solo)")]
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap suelo;
    [SerializeField] private Tilemap muros;
    [SerializeField] private VidaBoss boss;

    // Cuántos avisos tiene cada casilla ahora mismo
    // (puede haber dos ataques avisando la misma casilla a la vez)
    private Dictionary<Vector3Int, int> avisadas = new Dictionary<Vector3Int, int>();

    // Qué ataque se avisó el último en cada casilla
    private Dictionary<Vector3Int, TipoAviso> tipos = new Dictionary<Vector3Int, TipoAviso>();

    // Dibujos que se ven ahora mismo en el suelo
    private List<GameObject> cuadrosActivos = new List<GameObject>();

    internal IEnumerable<Vector3Int> CasillasEnPeligro => avisadas.Keys;

    public float Duracion
    {
        get { return duracion; }
    }

    public IReadOnlyList<GameObject> CuadrosActivos
    {
        get { return cuadrosActivos; }
    }

    private void Awake()
    {
        BuscarReferencias();
    }

    private void Start()
    {
        // Cuando el Boss cambia de fase, parpadea todo el suelo
        if (boss != null)
            boss.alCambiarFase.AddListener(fase => StartCoroutine(AvisarCambioFase()));
    }

    private void BuscarReferencias()
    {
        if (grid == null)
            grid = FindAnyObjectByType<Grid>();

        if (suelo == null)
        {
            GameObject obj = GameObject.Find("Suelo");
            if (obj != null)
                suelo = obj.GetComponent<Tilemap>();
        }

        if (muros == null)
        {
            GameObject obj = GameObject.Find("MurosFijos");
            if (obj != null)
                muros = obj.GetComponent<Tilemap>();
        }

        if (boss == null)
            boss = FindAnyObjectByType<VidaBoss>();
    }

    // ¿Esta casilla está avisada? Los ataques solo hacen daño aquí
    public bool EstaAvisada(Vector3Int casilla)
    {
        return avisadas.ContainsKey(casilla);
    }

    // Qué ataque se ha avisado en esta casilla
    public TipoAviso TipoEn(Vector3Int casilla)
    {
        return tipos.ContainsKey(casilla) ? tipos[casilla] : TipoAviso.Fuego;
    }

    // Dibujo de cada tipo de aviso
    public Sprite SpriteDe(TipoAviso tipo)
    {
        return tipo == TipoAviso.Erupcion ? spriteErupcion : spriteFuego;
    }

    // Marca las casillas y espera 'duracion' segundos.
    // Las casillas siguen contando como avisadas hasta QuitarAviso.
    public IEnumerator Avisar(List<Vector3Int> casillas, TipoAviso tipo = TipoAviso.Fuego)
    {
        List<GameObject> cuadros = new List<GameObject>();

        // El fuego sale del Boss: con su casilla se sabe hacia dónde va cada brazo
        BuscarReferencias();
        Vector3Int? centro = null;
        if (boss != null && grid != null)
            centro = grid.WorldToCell(boss.transform.position);

        foreach (Vector3Int c in casillas)
        {
            if (avisadas.ContainsKey(c))
                avisadas[c]++;
            else
                avisadas[c] = 1;

            tipos[c] = tipo;

            AnimacionAviso.Modo modo = tipo == TipoAviso.Erupcion
                ? AnimacionAviso.Modo.Diana
                : AnimacionAviso.Modo.Grietas;

            GameObject cuadro = CrearCuadro(c, SpriteDe(tipo), modo, duracion);
            if (cuadro != null)
            {
                // Las grietas del fuego siguen la línea de la cruz
                if (tipo == TipoAviso.Fuego && EsVertical(c, casillas, centro))
                    cuadro.transform.rotation = Quaternion.Euler(0f, 0f, 90f);

                cuadros.Add(cuadro);
            }
        }

        yield return new WaitForSeconds(duracion);

        // Se quita el aviso: el ataque llega justo ahora y tiembla la pantalla
        Borrar(cuadros);
        TemblorCamara.Temblar(tipo == TipoAviso.Erupcion ? temblorErupcion : temblorFuego, 0.3f);
    }

    // El ataque ha terminado: las casillas dejan de estar avisadas
    public void QuitarAviso(List<Vector3Int> casillas)
    {
        foreach (Vector3Int c in casillas)
        {
            if (!avisadas.ContainsKey(c))
                continue;

            avisadas[c]--;
            if (avisadas[c] <= 0)
            {
                avisadas.Remove(c);
                tipos.Remove(c);
            }
        }
    }

    // Cambio de fase: todo el suelo parpadea con grietas de lava.
    // No es un ataque: no hace daño y no marca casillas como avisadas.
    public IEnumerator AvisarCambioFase()
    {
        List<GameObject> cuadros = new List<GameObject>();

        foreach (Vector3Int c in CasillasDelSuelo())
        {
            GameObject cuadro = CrearCuadro(c, spriteFase, AnimacionAviso.Modo.Parpadeo, duracionFase);
            if (cuadro != null)
                cuadros.Add(cuadro);
        }

        TemblorCamara.Temblar(temblorFase, duracionFase);

        yield return new WaitForSeconds(duracionFase);

        Borrar(cuadros);
    }

    // Casillas de suelo donde se puede andar (sin muros ni el volcán)
    public List<Vector3Int> CasillasDelSuelo()
    {
        BuscarReferencias();
        List<Vector3Int> casillas = new List<Vector3Int>();
        if (suelo == null)
            return casillas;

        foreach (Vector3Int c in suelo.cellBounds.allPositionsWithin)
        {
            if (!suelo.HasTile(c))
                continue;
            if (muros != null && muros.HasTile(c))
                continue;
            casillas.Add(c);
        }
        return casillas;
    }

    private GameObject CrearCuadro(Vector3Int casilla, Sprite dibujo,
                                   AnimacionAviso.Modo modo, float tiempo)
    {
        if (prefabAviso == null)
        {
            Debug.LogWarning("AvisoSuelo: falta asignar Prefab Aviso.");
            return null;
        }

        BuscarReferencias();
        if (grid == null)
            return null;

        Vector3 posicion = grid.GetCellCenterWorld(casilla);
        posicion.z = 0f;

        GameObject cuadro = Instantiate(prefabAviso, posicion, Quaternion.identity);

        // Del tamaño de la casilla (igual que hace Boom)
        cuadro.transform.localScale = new Vector3(grid.cellSize.x, grid.cellSize.y, 1f);

        SpriteRenderer sr = cuadro.GetComponentInChildren<SpriteRenderer>();
        if (sr != null)
        {
            if (dibujo != null)
            {
                sr.sprite = dibujo;
                sr.color = Color.white;   // el dibujo ya lleva sus colores
            }
            else
            {
                sr.color = color;         // sin dibujo: cuadrado rojo como antes
            }
        }

        AnimacionAviso anim = cuadro.AddComponent<AnimacionAviso>();
        anim.Iniciar(modo, tiempo);

        cuadrosActivos.Add(cuadro);
        return cuadro;
    }

    // ¿La casilla está en un brazo vertical de la cruz?
    // Con el centro (el Boss): vertical si está más arriba/abajo que a los lados.
    // Sin centro: se miran las casillas vecinas avisadas.
    public static bool EsVertical(Vector3Int casilla, List<Vector3Int> casillas,
                                  Vector3Int? centro = null)
    {
        if (centro.HasValue)
        {
            Vector3Int d = casilla - centro.Value;
            return Mathf.Abs(d.y) > Mathf.Abs(d.x);
        }

        if (casillas.Contains(casilla + Vector3Int.left) || casillas.Contains(casilla + Vector3Int.right))
            return false;

        return casillas.Contains(casilla + Vector3Int.up) || casillas.Contains(casilla + Vector3Int.down);
    }

    private void Borrar(List<GameObject> cuadros)
    {
        foreach (GameObject cuadro in cuadros)
        {
            cuadrosActivos.Remove(cuadro);
            if (cuadro != null)
                Destroy(cuadro);
        }
    }
}
