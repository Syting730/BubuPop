using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de fin de partida (como un pequeño escenario):
// el ganador sale con el trofeo, salta, gira y besa el trofeo. Arriba pone WIN!
// Encima de cada ganador: flecha, nombre y puntos.
// Dos cañones de confeti, a los lados del escenario, disparan hacia el ganador.
// Si hay empate salen los ganadores en circulo con un trofeo y el titulo ¡EMPATE!
// Usa tiempo sin escala porque al terminar la partida Time.timeScale = 0.
public class CelebracionFin : MonoBehaviour
{
    [Header("Dibujos")]
    [SerializeField] private Sprite trofeo;
    [SerializeField] private Sprite mano;
    [SerializeField] private Sprite canon;
    [SerializeField] private Sprite tituloEmpate;
    [SerializeField] private Sprite tituloWin;
    [SerializeField] private Sprite foco;        // luz suave en el suelo
    [SerializeField] private Sprite flecha;      // triangulo blanco (se tiñe)
    [SerializeField] private Sprite[] formasConfeti;

    [Header("Letras")]
    [SerializeField] private TMP_FontAsset fuenteNombre;
    [SerializeField] private TMP_FontAsset fuentePuntos;
    [SerializeField] private Color colorFondo = new Color(0.14f, 0.10f, 0.20f, 0.6f);

    [Header("Posicion y tamaño (en pixeles de una pantalla 1920x1080)")]
    [SerializeField] private float tamPersonaje = 360f;
    [SerializeField] private float alturaPies = -150f;   // donde apoyan los pies (0 = centro)
    [SerializeField] private float tamCanon = 170f;
    [SerializeField] private Vector2 posCanonesEscenario = new Vector2(400f, -200f); // a los lados del escenario (el izquierdo usa -x)
    [SerializeField] private float alturaTitulo = 455f;

    [Header("Empate: los ganadores dan vueltas alrededor del trofeo")]
    [SerializeField] private float tamGrupo = 300f;       // personajes un poco mas pequeños
    [SerializeField] private float alturaGrupo = -60f;    // centro del circulo
    [SerializeField] private float velocidadRonda = 1.6f; // radianes por segundo

    [Header("Confeti")]
    [SerializeField] private int piezasPorDisparo = 30;   // por cada cañon
    [SerializeField] private Color[] coloresConfeti =
    {
        new Color(0.97f, 0.77f, 0.84f),   // rosa palo
        new Color(0.99f, 0.90f, 0.69f),   // crema
        new Color(0.75f, 0.89f, 0.88f),   // menta
        new Color(0.80f, 0.74f, 0.94f),   // lila
        new Color(0.73f, 0.84f, 0.96f),   // azul bebe
        new Color(0.98f, 0.83f, 0.75f)    // melocoton
    };

    private class Pieza
    {
        public RectTransform rt;
        public Vector2 velocidad;
        public float giro;
        public float fase;
    }

    private class Personaje
    {
        public RectTransform raiz;      // pivote en los pies
        public Image cuerpo;
        public GameSettings.PlayerColor color;
        public Sprite frente, derecha, espalda, izquierda;
        public RectTransform etiqueta;  // flecha + nombre + puntos encima de la cabeza
        public float tam;
    }

    private RectTransform zona;
    private readonly List<RectTransform> canones = new List<RectTransform>();
    private RectTransform trofeoRT;
    private RectTransform manoIzq;
    private RectTransform manoDer;
    private RectTransform titulo;
    private readonly List<Personaje> personajes = new List<Personaje>();
    private readonly List<RectTransform> manosRonda = new List<RectTransform>();
    private RectTransform ronda;
    private RectTransform etiquetas;
    private readonly List<Pieza> piezas = new List<Pieza>();

    // ganadores: indices de los jugadores (0..3). Si hay mas de uno es empate.
    // Si esta vacio (todos murieron a la vez) sale solo ¡EMPATE!
    // textos: lo que sale debajo del nombre de cada ganador ("98 pts", "2 vidas"...)
    public void Mostrar(int[] ganadores, string[] textos = null)
    {
        StopAllCoroutines();
        if (zona != null)
            Destroy(zona.gameObject);
        personajes.Clear();
        piezas.Clear();
        canones.Clear();
        manosRonda.Clear();

        Crear(ganadores, textos);

        if (personajes.Count != 1)
            StartCoroutine(AnimacionEmpate());
        else
            StartCoroutine(AnimacionGanador());
    }

    // ---------------- Crear los objetos ----------------

    private void Crear(int[] ganadores, string[] textos)
    {
        zona = NuevoRect("Celebracion", transform);
        zona.anchorMin = Vector2.zero;
        zona.anchorMax = Vector2.one;
        zona.offsetMin = Vector2.zero;
        zona.offsetMax = Vector2.zero;
        zona.SetAsFirstSibling();   // detras de los botones

        // Fondo oscuro para que el tablero se quede detras y se vea bien al ganador
        Image fondo = zona.gameObject.AddComponent<Image>();
        fondo.color = colorFondo;
        fondo.raycastTarget = false;

        int n = ganadores == null ? 0 : ganadores.Length;

        // Luz en el suelo, como un escenario
        if (foco != null && n > 0)
        {
            RectTransform luz = NuevaImagen("Foco", zona, foco, 1f);
            float ancho = n == 1 ? 620f : tamGrupo * (n == 2 ? 1.25f : 1.5f) + 320f;
            luz.sizeDelta = new Vector2(ancho, 150f);
            luz.anchoredPosition = new Vector2(0f, n == 1 ? alturaPies : alturaGrupo);
            luz.GetComponent<Image>().preserveAspect = false;
        }

        // Dos cañones, uno a cada lado del escenario, inclinados 45 grados hacia el ganador
        foreach (float lado in new[] { -1f, 1f })
        {
            RectTransform c = NuevaImagen("Canon", zona, canon, tamCanon);
            c.anchoredPosition = new Vector2(lado * posCanonesEscenario.x, posCanonesEscenario.y);
            float angulo = lado * 45f;   // el dibujo apunta hacia arriba: izquierdo -45, derecho +45
            c.localRotation = Quaternion.Euler(0f, 0f, angulo);
            canones.Add(c);
        }

        if (n == 1)
        {
            Personaje p = CrearPersonaje(ganadores[0], zona, tamPersonaje);
            p.tam = tamPersonaje;
            p.raiz.anchoredPosition = new Vector2(0f, alturaPies);
            personajes.Add(p);

            // El ganador lleva el trofeo con las dos manos
            trofeoRT = NuevaImagen("Trofeo", zona, trofeo, tamPersonaje * 0.48f);
            Color c = GameSettings.ToUnityColor(p.color);
            manoIzq = NuevaImagen("ManoIzq", zona, mano, tamPersonaje * 0.17f);
            manoDer = NuevaImagen("ManoDer", zona, mano, tamPersonaje * 0.17f);
            manoIzq.GetComponent<Image>().color = c;
            manoDer.GetComponent<Image>().color = c;
        }
        else if (n > 1)
        {
            // Empate: todos en circulo alrededor de un trofeo, cada uno con una mano en el
            ronda = NuevoRect("Ronda", zona);
            for (int i = 0; i < n; i++)
            {
                Personaje p = CrearPersonaje(ganadores[i], ronda, tamGrupo);
                p.tam = tamGrupo;
                personajes.Add(p);

                RectTransform m = NuevaImagen("Mano", ronda, mano, tamGrupo * 0.17f);
                m.GetComponent<Image>().color = GameSettings.ToUnityColor(p.color);
                manosRonda.Add(m);
            }
            trofeoRT = NuevaImagen("Trofeo", ronda, trofeo, tamGrupo * 0.55f);
        }

        // Encima de cada ganador: flecha, nombre y puntos (siempre delante de todo)
        etiquetas = NuevoRect("Etiquetas", zona);
        for (int i = 0; i < personajes.Count; i++)
        {
            string texto = textos != null && i < textos.Length ? textos[i] : "";
            personajes[i].etiqueta = CrearEtiqueta(personajes[i], texto, n == 1 ? 1.2f : 0.9f);
        }

        // Titulo: WIN! si gana uno, ¡EMPATE! si no
        Sprite dibujoTitulo = n == 1 ? tituloWin : tituloEmpate;
        if (dibujoTitulo != null)
        {
            titulo = NuevaImagen("Titulo", zona, dibujoTitulo, n == 1 ? 400f : 540f);
            titulo.anchoredPosition = new Vector2(0f, alturaTitulo);
            titulo.localScale = Vector3.zero;
        }
    }

    private Personaje CrearPersonaje(int jugador, Transform padre, float tam)
    {
        Personaje p = new Personaje();
        p.color = GameSettings.SettingsChosen
            ? GameSettings.PlayerColors[jugador]
            : (GameSettings.PlayerColor)(jugador % GameSettings.MaxPlayers);

        p.frente = AspectoPersonaje.Cargar(p.color, "frente", 1);
        p.derecha = AspectoPersonaje.Cargar(p.color, "derecha", 1);
        p.espalda = AspectoPersonaje.Cargar(p.color, "espalda", 1);
        p.izquierda = AspectoPersonaje.Cargar(p.color, "izquierda", 1);

        p.raiz = NuevoRect("Ganador_" + p.color, padre);
        p.raiz.sizeDelta = new Vector2(tam, tam);
        p.raiz.pivot = new Vector2(0.5f, 0f);

        RectTransform cuerpo = NuevaImagen("Cuerpo", p.raiz, p.frente, tam);
        cuerpo.anchorMin = cuerpo.anchorMax = new Vector2(0.5f, 0f);
        cuerpo.pivot = new Vector2(0.5f, 0f);
        cuerpo.anchoredPosition = Vector2.zero;
        p.cuerpo = cuerpo.GetComponent<Image>();
        return p;
    }

    private RectTransform CrearEtiqueta(Personaje p, string puntos, float escala)
    {
        RectTransform raiz = NuevoRect("Etiqueta_" + p.color, etiquetas);
        raiz.pivot = new Vector2(0.5f, 0f);
        raiz.sizeDelta = new Vector2(400f, 160f);
        raiz.localScale = Vector3.one * escala;

        Color color = GameSettings.ToUnityColor(p.color);

        // Flecha: borde blanco y dentro el color del personaje
        RectTransform borde = NuevaImagen("FlechaBorde", raiz, flecha, 50f);
        borde.anchoredPosition = new Vector2(0f, -80f + 22f);
        RectTransform relleno = NuevaImagen("Flecha", raiz, flecha, 36f);
        relleno.anchoredPosition = new Vector2(0f, -80f + 24f);
        relleno.GetComponent<Image>().color = color;

        // El nombre con el color del personaje y borde blanco (el fondo del final es oscuro)
        TMP_Text nombre = NuevoTexto("Nombre", raiz, GameSettings.NombrePersonaje(p.color),
                                     fuenteNombre, 50f, color, Color.white, 0.42f);
        nombre.rectTransform.anchoredPosition = new Vector2(0f, -80f + 118f);

        if (!string.IsNullOrEmpty(puntos))
        {
            TMP_Text t = NuevoTexto("Puntos", raiz, puntos, fuentePuntos, 32f,
                                    new Color(0.20f, 0.12f, 0.22f), Color.white, 0.42f);
            t.rectTransform.anchoredPosition = new Vector2(0f, -80f + 76f);
        }
        return raiz;
    }

    private TMP_Text NuevoTexto(string nombreObj, Transform padre, string texto, TMP_FontAsset fuente,
                                float tam, Color color, Color borde, float grosor)
    {
        RectTransform rt = NuevoRect(nombreObj, padre);
        rt.sizeDelta = new Vector2(500f, 70f);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            t.font = fuente;
        t.text = texto;
        t.fontSize = tam;
        t.alignment = TextAlignmentOptions.Center;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.color = color;
        t.outlineColor = borde;
        t.outlineWidth = grosor;
        t.fontMaterial.SetFloat("_FaceDilate", 0.22f);  // letras mas gordas
        return t;
    }

    // Las etiquetas siguen a su personaje (encima de la cabeza)
    private void LateUpdate()
    {
        foreach (Personaje p in personajes)
        {
            if (p.etiqueta == null)
                continue;
            float alto = p.tam * 0.86f * p.raiz.localScale.y;
            p.etiqueta.anchoredPosition = p.raiz.anchoredPosition + new Vector2(0f, alto + 6f);
        }
    }

    private RectTransform NuevoRect(string nombre, Transform padre)
    {
        GameObject o = new GameObject(nombre, typeof(RectTransform));
        RectTransform rt = o.GetComponent<RectTransform>();
        rt.SetParent(padre, false);
        return rt;
    }

    // Imagen con el lado mas largo = tam
    private RectTransform NuevaImagen(string nombre, Transform padre, Sprite dibujo, float tam)
    {
        RectTransform rt = NuevoRect(nombre, padre);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = dibujo;
        img.raycastTarget = false;
        img.preserveAspect = true;

        float ancho = tam, alto = tam;
        if (dibujo != null)
        {
            float w = dibujo.rect.width, h = dibujo.rect.height;
            if (w > h) alto = tam * h / w;
            else ancho = tam * w / h;
        }
        rt.sizeDelta = new Vector2(ancho, alto);
        return rt;
    }

    // ---------------- Animaciones ----------------

    private IEnumerator AnimacionGanador()
    {
        Personaje p = personajes[0];
        PonerTrofeoDelante(p, 1f);

        yield return Entrar(0.55f);
        Disparar();
        StartCoroutine(SacarTitulo(0.4f));
        yield return Esperar(0.35f);

        // Salta y gira: frente -> derecha -> espalda -> izquierda -> frente
        yield return SaltoConGiro(0.8f, 170f);
        yield return Aplastar(0.2f);
        Disparar();
        yield return Esperar(0.3f);

        // Besa el trofeo
        yield return Beso(p);

        // Se queda contento dando saltitos
        while (true)
            yield return Saltito(0.45f, 22f);
    }

    private IEnumerator AnimacionEmpate()
    {
        float angulo = 0f;

        // Entran desde abajo ya en circulo
        float inicio = -zona.rect.height / 2f - tamGrupo - alturaGrupo;
        for (float t = 0f; t < 0.55f; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / 0.55f, 3f);
            ColocarRonda(angulo, Mathf.Lerp(inicio, 0f, k) + Mathf.Sin(k * Mathf.PI) * 120f);
            yield return null;
        }
        ColocarRonda(angulo, 0f);
        Disparar();
        StartCoroutine(SacarTitulo(0.4f));

        // Dan vueltas alrededor del trofeo dando saltitos
        float tiempo = 0f;
        bool segundoDisparo = false;
        while (true)
        {
            float dt = Time.unscaledDeltaTime;
            tiempo += dt;
            if (personajes.Count > 2)          // con 2 no dan vueltas, solo saltan
                angulo += velocidadRonda * dt;
            ColocarRonda(angulo, Mathf.Abs(Mathf.Sin(tiempo * Mathf.PI / 0.45f)) * 18f);

            if (!segundoDisparo && tiempo > 1.5f)
            {
                Disparar();
                segundoDisparo = true;
            }
            yield return null;
        }
    }

    // Coloca a los empatados en un circulo (visto un poco desde arriba) mirando al trofeo
    private void ColocarRonda(float angulo, float salto)
    {
        int n = personajes.Count;
        if (n == 0 || ronda == null)
            return;

        float rx = tamGrupo * (n == 2 ? 0.62f : 0.75f);   // muy juntos
        float ry = tamGrupo * 0.22f;
        Vector2 centro = new Vector2(0f, alturaGrupo);
        // El trofeo en el centro, a la altura de la barriga: todos lo cogen con una mano
        Vector2 copa = centro + new Vector2(0f, tamGrupo * 0.36f + salto);

        float[] profundidad = new float[n * 2 + 1];
        RectTransform[] cosas = new RectTransform[n * 2 + 1];

        for (int i = 0; i < n; i++)
        {
            Personaje p = personajes[i];
            // con 2 empiezan a izquierda y derecha; con 3 o 4, uno delante
            float a = angulo + i * 2f * Mathf.PI / n + (n == 2 ? Mathf.PI : -Mathf.PI / 2f);
            float sen = Mathf.Sin(a), cos = Mathf.Cos(a);

            Vector2 pies = centro + new Vector2(cos * rx, sen * ry + salto);
            float escala = Mathf.Lerp(1f, 0.82f, (sen + 1f) / 2f);   // los de atras se ven mas pequeños
            p.raiz.anchoredPosition = pies;
            p.raiz.localScale = new Vector3(escala, escala, 1f);

            // Todos miran hacia el trofeo (con 2, de frente)
            if (n == 2) p.cuerpo.sprite = p.frente;
            else if (sen < -0.5f) p.cuerpo.sprite = p.espalda;          // delante: lo vemos de espaldas
            else if (sen > 0.5f) p.cuerpo.sprite = p.frente;       // detras: lo vemos de frente
            else p.cuerpo.sprite = cos < 0f ? p.derecha : p.izquierda;

            // Cada uno tiene una mano en el trofeo, por su lado
            Vector2 cuerpo = pies + new Vector2(0f, tamGrupo * 0.4f * escala);
            RectTransform m = manosRonda[i];
            Vector2 haciaCuerpo = (cuerpo - copa).normalized;
            m.anchoredPosition = copa + haciaCuerpo * trofeoRT.sizeDelta.x * 0.42f;   // tocando el trofeo
            m.localScale = new Vector3(escala, escala, 1f);

            cosas[i * 2] = p.raiz;
            profundidad[i * 2] = sen;
            cosas[i * 2 + 1] = m;
            profundidad[i * 2 + 1] = sen < -0.5f ? sen + 0.01f : sen - 0.01f; // la de delante queda tapada
        }

        trofeoRT.anchoredPosition = copa;
        cosas[n * 2] = trofeoRT;
        profundidad[n * 2] = -0.05f;   // delante de los de los lados, detras del de delante

        // Dibujar de atras hacia delante
        System.Array.Sort(profundidad, cosas);
        for (int i = cosas.Length - 1, orden = 0; i >= 0; i--, orden++)
            cosas[i].SetSiblingIndex(orden);
    }

    // Suben desde abajo de la pantalla hasta su sitio
    private IEnumerator Entrar(float duracion)
    {
        float inicioY = -zona.rect.height / 2f - tamPersonaje;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / duracion, 3f);   // frena al llegar
            float y = Mathf.Lerp(inicioY, alturaPies, k) + Mathf.Sin(k * Mathf.PI) * 120f;
            PonerAltura(y);
            yield return null;
        }
        PonerAltura(alturaPies);
        yield return Aplastar(0.18f);
    }

    private IEnumerator SaltoConGiro(float duracion, float altura)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = t / duracion;
            PonerAltura(alturaPies + Mathf.Sin(k * Mathf.PI) * altura);

            int lado = Mathf.Min(4, (int)(k * 5f));   // 5 tramos: F D E I F
            foreach (Personaje p in personajes)
                p.cuerpo.sprite = lado == 1 ? p.derecha
                                : lado == 2 ? p.espalda
                                : lado == 3 ? p.izquierda
                                : p.frente;

            // De espaldas el trofeo queda detras del cuerpo
            bool espaldas = lado == 2;
            if (trofeoRT != null)
            {
                trofeoRT.gameObject.SetActive(!espaldas);
                manoIzq.gameObject.SetActive(!espaldas);
                manoDer.gameObject.SetActive(!espaldas);
            }

            // izquierda: el trofeo pasa al otro lado
            float ladoX = lado == 3 ? -1f : 1f;
            if (personajes.Count == 1)
                PonerTrofeoDelante(personajes[0], ladoX);
            else
                PonerTrofeoEntreDos(0f);

            yield return null;
        }
        PonerAltura(alturaPies);
        foreach (Personaje p in personajes)
            p.cuerpo.sprite = p.frente;
        if (personajes.Count == 1)
            PonerTrofeoDelante(personajes[0], 1f);
    }

    private IEnumerator Beso(Personaje p)
    {
        p.cuerpo.sprite = p.derecha;

        // Sube el trofeo hasta la boca
        yield return MoverTrofeo(p, 0.3f, 0f, 1f);
        // Pequeño "muac": se encoge un poco y vuelve
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float s = 1f - Mathf.Sin(t / 0.35f * Mathf.PI) * 0.06f;
            p.raiz.localScale = new Vector3(2f - s, s, 1f);
            yield return null;
        }
        p.raiz.localScale = Vector3.one;
        yield return Esperar(0.2f);
        yield return MoverTrofeo(p, 0.3f, 1f, 0f);

        p.cuerpo.sprite = p.frente;
        PonerTrofeoDelante(p, 1f);
    }

    // beso = 0: trofeo delante de la barriga / beso = 1: trofeo en la boca
    private IEnumerator MoverTrofeo(Personaje p, float duracion, float desde, float hasta)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(desde, hasta, t / duracion);
            PonerTrofeoBeso(p, k);
            yield return null;
        }
        PonerTrofeoBeso(p, hasta);
    }

    private IEnumerator Saltito(float duracion, float altura)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            PonerAltura(alturaPies + Mathf.Abs(Mathf.Sin(t / duracion * Mathf.PI)) * altura);
            yield return null;
        }
        PonerAltura(alturaPies);
    }

    // Al caer se aplasta y vuelve
    private IEnumerator Aplastar(float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float a = Mathf.Sin(t / duracion * Mathf.PI) * 0.15f;
            foreach (Personaje p in personajes)
                p.raiz.localScale = new Vector3(1f + a, 1f - a, 1f);
            yield return null;
        }
        foreach (Personaje p in personajes)
            p.raiz.localScale = Vector3.one;
    }

    private IEnumerator SacarTitulo(float duracion)
    {
        if (titulo == null)
            yield break;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = t / duracion;
            float s = k < 0.7f ? k / 0.7f * 1.15f : Mathf.Lerp(1.15f, 1f, (k - 0.7f) / 0.3f);
            titulo.localScale = Vector3.one * s;
            yield return null;
        }
        titulo.localScale = Vector3.one;
    }

    private IEnumerator Esperar(float segundos)
    {
        yield return new WaitForSecondsRealtime(segundos);
    }

    // ---------------- Colocar cosas ----------------

    private void PonerAltura(float y)
    {
        foreach (Personaje p in personajes)
            p.raiz.anchoredPosition = new Vector2(p.raiz.anchoredPosition.x, y);

        if (personajes.Count == 1)
            PonerTrofeoDelante(personajes[0], trofeoLadoX);
        else if (personajes.Count > 1)
            PonerTrofeoEntreDos(0f);
    }

    private float trofeoLadoX = 1f;

    // El trofeo va al lado del cuerpo para no tapar la cara.
    // ladoX: 1 = a la derecha, -1 = a la izquierda
    private void PonerTrofeoDelante(Personaje p, float ladoX)
    {
        if (trofeoRT == null)
            return;
        trofeoLadoX = ladoX;
        Vector2 pies = p.raiz.anchoredPosition;
        Vector2 centro = pies + new Vector2(ladoX * tamPersonaje * 0.56f, tamPersonaje * 0.32f);
        ColocarTrofeo(centro, 0f);
    }

    private void PonerTrofeoBeso(Personaje p, float k)
    {
        Vector2 pies = p.raiz.anchoredPosition;
        Vector2 barriga = pies + new Vector2(tamPersonaje * 0.56f, tamPersonaje * 0.32f);
        Vector2 boca = pies + new Vector2(tamPersonaje * 0.40f, tamPersonaje * 0.42f);
        ColocarTrofeo(Vector2.Lerp(barriga, boca, k), Mathf.Lerp(0f, 12f, k));
    }

    private void PonerTrofeoEntreDos(float extra)
    {
        if (trofeoRT == null || personajes.Count < 2)
            return;
        Vector2 a = personajes[0].raiz.anchoredPosition;
        Vector2 b = personajes[1].raiz.anchoredPosition;
        Vector2 centro = (a + b) / 2f + new Vector2(0f, tamPersonaje * 0.30f + extra);
        ColocarTrofeo(centro, 0f);
    }

    private void ColocarTrofeo(Vector2 centro, float angulo)
    {
        trofeoRT.anchoredPosition = centro;
        trofeoRT.localRotation = Quaternion.Euler(0f, 0f, -angulo);
        float dx = trofeoRT.sizeDelta.x * 0.45f;
        manoIzq.anchoredPosition = centro + new Vector2(-dx, 0f);
        manoDer.anchoredPosition = centro + new Vector2(dx, 0f);
        trofeoRT.SetAsLastSibling();
        manoIzq.SetAsLastSibling();
        manoDer.SetAsLastSibling();
    }

    // ---------------- Confeti ----------------

    private void Disparar()
    {
        foreach (RectTransform c in canones)
            DispararDesde(c);
    }

    private void DispararDesde(RectTransform c)
    {
        if (c == null)
            return;
        Vector2 dir = c.localRotation * Vector2.up;
        Vector2 boca = c.anchoredPosition + dir * c.sizeDelta.y * 0.45f;

        for (int i = 0; i < piezasPorDisparo; i++)
        {
            Sprite forma = formasConfeti != null && formasConfeti.Length > 0
                ? formasConfeti[Random.Range(0, formasConfeti.Length)]
                : null;
            RectTransform rt = NuevaImagen("Confeti", zona, forma, Random.Range(22f, 40f));
            rt.GetComponent<Image>().color = coloresConfeti[Random.Range(0, coloresConfeti.Length)];
            rt.anchoredPosition = boca;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            rt.SetSiblingIndex(canones.Count);   // delante de los cañones, detras del ganador

            // Sale en la direccion del cañon, un poco abierto
            Vector2 d = Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f)) * dir;
            float rapidez = Random.Range(1600f, 2000f);
            piezas.Add(new Pieza
            {
                rt = rt,
                velocidad = d * rapidez,
                giro = Random.Range(-300f, 300f),
                fase = Random.Range(0f, 6.28f)
            });
        }
    }

    private void Update()
    {
        if (zona == null)
            return;

        float dt = Time.unscaledDeltaTime;
        float abajo = -zona.rect.height / 2f - 60f;

        for (int i = piezas.Count - 1; i >= 0; i--)
        {
            Pieza p = piezas[i];
            p.velocidad.y -= 700f * dt;                       // gravedad
            p.velocidad *= 1f - 1.4f * dt;                    // el aire frena
            p.velocidad.y = Mathf.Max(p.velocidad.y, -200f);  // cae despacio
            p.fase += dt * 4f;

            Vector2 pos = p.rt.anchoredPosition + p.velocidad * dt;
            pos.x += Mathf.Sin(p.fase) * 40f * dt;
            p.rt.anchoredPosition = pos;
            p.rt.Rotate(0f, 0f, p.giro * dt);
            p.rt.localScale = new Vector3(Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(p.fase))), 1f, 1f);

            if (pos.y < abajo)
            {
                Destroy(p.rt.gameObject);
                piezas.RemoveAt(i);
            }
        }
    }
}
