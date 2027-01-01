using TMPro;
using UnityEngine;

// Flecha de color + nombre del personaje encima de la cabeza de cada jugador.
// Asi se sabe en todo momento donde esta cada uno, y no solo por el color
// (accesibilidad: informacion con codigos de color, tarjetas #054 y #064).
// La crea PartidaManager al poner el color de cada jugador.
public class EtiquetaJugador : MonoBehaviour
{
    [SerializeField] private float altoFlecha = 0.3f;    // en unidades del mundo (1 = una casilla)
    [SerializeField] private float altoNombre = 0.38f;
    [SerializeField] private float margen = 0.06f;       // hueco entre la cabeza y la flecha
    [SerializeField] private int ordenDibujo = 50;        // por encima de todo lo del tablero

    private Transform raiz;
    private Transform flecha;
    private SpriteRenderer cuerpo;
    private float baseY;

    public static void Poner(GameObject jugador, GameSettings.PlayerColor color,
                             Sprite dibujoFlecha, TMP_FontAsset fuente, bool esIA = false)
    {
        if (jugador == null)
            return;

        EtiquetaJugador e = jugador.GetComponent<EtiquetaJugador>();
        if (e == null)
            e = jugador.AddComponent<EtiquetaJugador>();

        e.Crear(color, dibujoFlecha, fuente, esIA);
    }

    private void Crear(GameSettings.PlayerColor color, Sprite dibujoFlecha, TMP_FontAsset fuente, bool esIA)
    {
        if (raiz != null)
            Destroy(raiz.gameObject);

        cuerpo = GetComponent<SpriteRenderer>();
        Color c = GameSettings.ToUnityColor(color);

        raiz = new GameObject("Etiqueta").transform;
        raiz.SetParent(transform, false);

        // Flecha: un triangulo blanco un poco mas grande detras hace de borde
        flecha = new GameObject("Flecha").transform;
        flecha.SetParent(raiz, false);
        CrearTriangulo("Borde", flecha, dibujoFlecha, Color.white, altoFlecha * 1.35f, ordenDibujo);
        CrearTriangulo("Relleno", flecha, dibujoFlecha, c, altoFlecha, ordenDibujo + 1);

        // Nombre
        GameObject obj = new GameObject("Nombre");
        obj.transform.SetParent(raiz, false);
        TextMeshPro t = obj.AddComponent<TextMeshPro>();
        if (fuente != null)
            t.font = fuente;
        t.text = GameSettings.NombrePersonaje(color);
        t.alignment = TextAlignmentOptions.Center;
        // Letras del color del personaje. Borde negro en el tablero claro (hielo, modo Diamante)
        // y borde blanco en los tableros oscuros (Clasico y Boss Volcan)
        bool tableroClaro = GameSettings.SelectedMode == GameSettings.GameMode.AsaltoDiamante;
        t.color = c;
        // El borde crea un material nuevo: solo en el juego (en los tests de editor no hace falta)
        if (Application.isPlaying)
        {
            t.outlineColor = tableroClaro ? new Color(0.05f, 0.05f, 0.08f, 1f) : Color.white;
            t.outlineWidth = 0.42f;                         // borde grueso
            t.fontMaterial.SetFloat("_FaceDilate", 0.22f);  // letras mas gordas
        }
        t.enableAutoSizing = true;
        t.fontSizeMin = 0.5f;
        t.fontSizeMax = 20f;
        t.rectTransform.sizeDelta = new Vector2(altoNombre * 6f, altoNombre);
        t.sortingOrder = ordenDibujo + 2;
        obj.transform.localPosition = new Vector3(0f, altoFlecha * 0.7f + altoNombre * 0.55f, 0f);

        // Icono del personaje a la izquierda del nombre (fuego, rayo, gota, brote): asi se sabe
        // quien es tambien sin distinguir colores (daltonismo, tarjeta #064). Son los mismos
        // iconos que las bases y las tarjetas de puntos.
        PonerIcono(color, t, obj.transform);

        // Si lo lleva la IA, encima del nombre pone "IA" en pequeño
        if (esIA)
        {
            GameObject oIA = new GameObject("IA");
            oIA.transform.SetParent(raiz, false);
            TextMeshPro ia = oIA.AddComponent<TextMeshPro>();
            if (fuente != null)
                ia.font = fuente;
            ia.text = "IA";
            ia.alignment = TextAlignmentOptions.Center;
            ia.color = new Color(0.55f, 0.45f, 0.9f);
            if (Application.isPlaying)
            {
                ia.outlineColor = tableroClaro ? new Color(0.05f, 0.05f, 0.08f, 1f) : Color.white;
                ia.outlineWidth = 0.4f;
            }
            ia.enableAutoSizing = true;
            ia.fontSizeMin = 0.3f;
            ia.fontSizeMax = 12f;
            ia.rectTransform.sizeDelta = new Vector2(altoNombre * 2f, altoNombre * 0.55f);
            ia.sortingOrder = ordenDibujo + 2;
            oIA.transform.localPosition = new Vector3(0f, altoFlecha * 0.7f + altoNombre * 1.25f, 0f);
        }

        Colocar();
    }

    private void PonerIcono(GameSettings.PlayerColor color, TextMeshPro nombre, Transform objNombre)
    {
        Sprite icono = Resources.Load<Sprite>("IconosPersonajes/Icono_" + color);
        if (icono == null)
            return;

        nombre.ForceMeshUpdate();
        float anchoTexto = nombre.textBounds.size.x;
        if (anchoTexto <= 0f || float.IsNaN(anchoTexto))
            anchoTexto = altoNombre * 2.2f;

        float lado = altoNombre * 1.25f;     // el icono, un poco mas alto que las letras
        float hueco = altoNombre * 0.08f;
        float total = lado + hueco + anchoTexto;
        float y = objNombre.localPosition.y;

        // Icono + nombre quedan centrados juntos encima de la flecha
        objNombre.localPosition = new Vector3(-total * 0.5f + lado + hueco + anchoTexto * 0.5f, y, 0f);

        GameObject o = new GameObject("Icono");
        o.transform.SetParent(raiz, false);
        SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = icono;
        sr.sortingOrder = ordenDibujo + 2;
        float escala = lado / icono.bounds.size.y;
        o.transform.localScale = new Vector3(escala, escala, 1f);
        o.transform.localPosition = new Vector3(-total * 0.5f + lado * 0.5f, y, 0f);
    }

    private void CrearTriangulo(string nombre, Transform padre, Sprite dibujo, Color color, float alto, int orden)
    {
        GameObject o = new GameObject(nombre);
        o.transform.SetParent(padre, false);
        SpriteRenderer sr = o.AddComponent<SpriteRenderer>();
        sr.sprite = dibujo;
        sr.color = color;
        sr.sortingOrder = orden;
        if (dibujo != null)
        {
            float escala = alto / dibujo.bounds.size.y;
            o.transform.localScale = new Vector3(escala, escala, 1f);
        }
    }

    // Pone la etiqueta justo encima del dibujo del personaje
    private void Colocar()
    {
        float arriba = 0.5f;
        if (cuerpo != null && cuerpo.sprite != null)
            arriba = cuerpo.sprite.bounds.max.y;

        baseY = arriba + margen + altoFlecha * 0.5f;
        raiz.localPosition = new Vector3(0f, baseY, 0f);
    }

    private void LateUpdate()
    {
        if (raiz == null)
            return;

        // Que no gire ni se voltee con el personaje
        raiz.rotation = Quaternion.identity;

        // La flecha sube y baja un poquito (tiempo real: tambien durante la cuenta atras)
        float t = Time.unscaledTime;
        if (flecha != null)
            flecha.localPosition = new Vector3(0f, Mathf.Sin(t * 4f) * 0.03f, 0f);

        // Durante el 3, 2, 1 la etiqueta late para que cada uno se encuentre
        float s = CuentaAtras.EnMarcha ? 1f + Mathf.Abs(Mathf.Sin(t * 6f)) * 0.25f : 1f;
        raiz.localScale = new Vector3(s, s, 1f);
    }
}
