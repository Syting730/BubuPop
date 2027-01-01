using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ayudas para que la partida se entienda mejor:
//  - Modo Asalto Diamante: el personaje que lleva el diamante se ve mas grande,
//    asi se sabe quien lo tiene sin leer nombres (el choque con las paredes no cambia)
//  - Pone un "+1" rosa en el hueco de la Burbuja extra de las tarjetas de puntos,
//    para que no se confunda con el escudo (tarjeta #051)
//  - Encima del aviso rojo de cada burbuja pone rayas, un borde blanco y una señal de peligro
//    que late cada vez mas rapido: se ve tambien sin distinguir el rojo (tarjeta #064)
// Lo añade PartidaManager. Solo mira los scripts de los demas, no los cambia.
public class AvisosPartida : MonoBehaviour
{
    public TMP_FontAsset fuente;

    private const float EscalaPortador = 1.3f;
    private const float VelocidadCrecer = 2.5f;   // tarda ~0,1 s en crecer

    private Diamante diamante;

    // Jugador agrandado y como era antes (tamano y colisionadores)
    private GameObject grande;
    private Vector3 escalaBase;
    private float factor = 1f;
    private Collider2D[] colisionadores;
    private Vector2[] tamanos;
    private Vector2[] desplazamientos;
    private float[] radios;

    // Icono de la burbuja en cada tarjeta y su "+1" (el "+1" copia si el icono esta encendido o gris)
    private readonly List<Image> iconos = new List<Image>();
    private readonly List<Image> insignias = new List<Image>();
    private float siguienteRevision;

    // Avisos de las burbujas a los que ya se les puso la señal
    private class AvisoBurbuja
    {
        public Transform senal;
        public float desde;
        public float dura;
    }
    private readonly Dictionary<GameObject, AvisoBurbuja> avisos = new Dictionary<GameObject, AvisoBurbuja>();
    private readonly List<GameObject> avisosQuitar = new List<GameObject>();
    private static readonly FieldInfo campoAvisos =
        typeof(Boom).GetField("warningObjects", BindingFlags.Instance | BindingFlags.NonPublic);
    private static Sprite spriteRayas, spriteSenal;

    private void Start()
    {
        diamante = FindFirstObjectByType<Diamante>();
    }

    private void Update()
    {
        // Las tarjetas se pueden volver a construir (al cambiar de color): se revisa cada segundo
        if (Time.unscaledTime >= siguienteRevision)
        {
            siguienteRevision = Time.unscaledTime + 1f;
            PonerMasUnoEnTarjetas();
        }

        for (int i = iconos.Count - 1; i >= 0; i--)
        {
            if (iconos[i] == null || insignias[i] == null)
            {
                iconos.RemoveAt(i);
                insignias.RemoveAt(i);
                continue;
            }
            insignias[i].color = iconos[i].color;
            insignias[i].enabled = iconos[i].enabled;
        }

        SenalesEnAvisos();

        if (diamante != null)
        {
            Agrandar(diamante.Portador);
            if (grande != null && factor < EscalaPortador)
            {
                factor = Mathf.MoveTowards(factor, EscalaPortador, VelocidadCrecer * Time.deltaTime);
                Aplicar();
            }
        }
    }

    private void OnDestroy()
    {
        Restaurar();
    }

    // ---------- Señal de peligro en el aviso de las burbujas (#064) ----------

    private void SenalesEnAvisos()
    {
        if (campoAvisos != null)
        {
            foreach (Boom bomba in FindObjectsByType<Boom>(FindObjectsSortMode.None))
            {
                if (!(campoAvisos.GetValue(bomba) is List<GameObject> lista))
                    continue;
                foreach (GameObject aviso in lista)
                    if (aviso != null && !avisos.ContainsKey(aviso))
                        avisos[aviso] = PonerSenal(aviso, bomba);
            }
        }

        // La señal late cada vez mas rapido hasta que explota (y se va con el aviso rojo)
        avisosQuitar.Clear();
        foreach (var par in avisos)
        {
            if (par.Key == null)
            {
                avisosQuitar.Add(par.Key);   // exploto: el aviso rojo (y la señal) ya no estan
                continue;
            }
            if (par.Value.senal == null)
                continue;                    // casilla de la burbuja: solo rayas
            float p = Mathf.Clamp01((Time.time - par.Value.desde) / Mathf.Max(0.1f, par.Value.dura));
            float fase = (Time.time - par.Value.desde) * Mathf.Lerp(4f, 14f, p * p);
            float s = 1f + 0.12f * Mathf.Sin(fase) + 0.1f * p;
            par.Value.senal.localScale = new Vector3(s, s, 1f);
        }
        foreach (GameObject g in avisosQuitar)
            avisos.Remove(g);
    }

    private AvisoBurbuja PonerSenal(GameObject aviso, Boom bomba)
    {
        AvisoBurbuja a = new AvisoBurbuja { desde = Time.time, dura = bomba.TiempoExplosion };
        SpriteRenderer rojo = aviso.GetComponent<SpriteRenderer>();
        // En el suelo: encima del suelo y de los obstaculos (0 y 1) y debajo de los personajes (3 y 4),
        // asi no tapa a nadie. El rojo (5) queda por encima, como antes.
        const int orden = 2;
        int capa = rojo != null ? rojo.sortingLayerID : 0;
        // Del mismo tamano que el cuadrado rojo (una casilla)
        float lado = rojo != null && rojo.sprite != null ? rojo.sprite.bounds.size.x : 1f;

        GameObject r = new GameObject("RayasAviso");
        r.transform.SetParent(aviso.transform, false);
        SpriteRenderer sr = r.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteRayas();
        sr.sortingLayerID = capa;
        sr.sortingOrder = orden;
        r.transform.localScale = new Vector3(lado, lado, 1f);

        // En la casilla de la burbuja no va el triangulo (ya se ve la burbuja)
        bool centro = (aviso.transform.position - bomba.transform.position).sqrMagnitude < 0.04f;
        if (!centro)
        {
            GameObject t = new GameObject("SenalPeligro");
            t.transform.SetParent(r.transform, false);
            SpriteRenderer st = t.AddComponent<SpriteRenderer>();
            st.sprite = SpriteSenal();
            st.sortingLayerID = capa;
            st.sortingOrder = orden;
            t.transform.localPosition = new Vector3(0f, 0f, -0.01f);   // delante de las rayas
            a.senal = t.transform;
        }
        return a;
    }

    // Casilla de 1 x 1: rayas blancas suaves y un borde blanco redondeado
    private static Sprite SpriteRayas()
    {
        if (spriteRayas != null) return spriteRayas;
        const int n = 128;
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float a = ((x + y) % 34) < 17 ? 0.18f : 0f;   // rayas en diagonal
                // borde blanco redondeado
                float cx = Mathf.Clamp(x + 0.5f, 18f, n - 18f), cy = Mathf.Clamp(y + 0.5f, 18f, n - 18f);
                float d = 14f - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)); // dentro > 0
                float fuera = Mathf.Clamp01(d + 0.5f);
                float borde = Mathf.Clamp01(d + 0.5f) * Mathf.Clamp01(5.5f - d);
                a = Mathf.Max(a * fuera, borde * 0.9f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        spriteRayas = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return spriteRayas;
    }

    // Triangulo amarillo con borde oscuro y "!" (señal de peligro), de media casilla
    private static Sprite SpriteSenal()
    {
        if (spriteSenal != null) return spriteSenal;
        const int n = 128;
        Vector2 p0 = new Vector2(64f, 112f), p1 = new Vector2(120f, 18f), p2 = new Vector2(8f, 18f);
        Color amarillo = new Color(1f, 0.88f, 0.24f), oscuro = new Color(0.24f, 0.08f, 0.08f);
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                float d = Mathf.Min(Lado(p, p0, p1), Mathf.Min(Lado(p, p1, p2), Lado(p, p2, p0)));  // >0 dentro
                Color c = d > 9f ? amarillo : oscuro;
                // "!": palito y punto
                bool palo = Mathf.Abs(p.x - 64f) < 6.5f && p.y > 48f && p.y < 88f;
                bool punto = Vector2.Distance(p, new Vector2(64f, 36f)) < 7f;
                if (d > 9f && (palo || punto))
                    c = oscuro;
                c.a = Mathf.Clamp01(d + 0.5f);
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        spriteSenal = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n * 2f);   // media casilla
        return spriteSenal;
    }

    // Distancia con signo de p a la recta a-b (positiva hacia dentro del triangulo)
    private static float Lado(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 dir = (b - a).normalized;
        return -(dir.x * (p.y - a.y) - dir.y * (p.x - a.x));
    }

    // ---------- Quien lleva el diamante se ve mas grande ----------

    public void Agrandar(GameObject portador)
    {
        if (portador == grande)
            return;

        Restaurar();
        grande = portador;
        if (grande == null)
            return;

        escalaBase = grande.transform.localScale;
        factor = 1f;
        colisionadores = grande.GetComponents<Collider2D>();
        tamanos = new Vector2[colisionadores.Length];
        desplazamientos = new Vector2[colisionadores.Length];
        radios = new float[colisionadores.Length];
        for (int i = 0; i < colisionadores.Length; i++)
        {
            Collider2D c = colisionadores[i];
            desplazamientos[i] = c.offset;
            if (c is BoxCollider2D caja) tamanos[i] = caja.size;
            else if (c is CapsuleCollider2D capsula) tamanos[i] = capsula.size;
            else if (c is CircleCollider2D circulo) radios[i] = circulo.radius;
        }
    }

    // Para los tests: pone el tamano de golpe (en el juego crece poco a poco)
    public void PonerFactor(float nuevo)
    {
        factor = nuevo;
        Aplicar();
    }

    // Crece el dibujo pero el colisionador se encoge lo mismo: choca igual que antes
    private void Aplicar()
    {
        if (grande == null)
            return;

        grande.transform.localScale = escalaBase * factor;
        for (int i = 0; i < colisionadores.Length; i++)
        {
            Collider2D c = colisionadores[i];
            if (c == null)
                continue;
            c.offset = desplazamientos[i] / factor;
            if (c is BoxCollider2D caja) caja.size = tamanos[i] / factor;
            else if (c is CapsuleCollider2D capsula) capsula.size = tamanos[i] / factor;
            else if (c is CircleCollider2D circulo) circulo.radius = radios[i] / factor;
        }
    }

    public void Restaurar()
    {
        if (grande == null)
            return;

        factor = 1f;
        Aplicar();
        grande = null;
    }

    // ---------- "+1" en las tarjetas de puntos ----------

    private void PonerMasUnoEnTarjetas()
    {
        foreach (TarjetaJugador tarjeta in FindObjectsByType<TarjetaJugador>(FindObjectsSortMode.None))
        {
            Transform hueco = Buscar(tarjeta.transform, "HuecoBurbujaExtra");
            Transform icono = hueco != null ? hueco.Find("Icono") : null;
            if (icono == null || icono.Find("Insignia +1") != null)
                continue;

            Image dibujo = icono.GetComponent<Image>();
            RectTransform rtIcono = (RectTransform)icono;
            float tam = Mathf.Max(rtIcono.rect.width, rtIcono.rect.height) * 0.55f;
            if (tam <= 0f)
                tam = 24f;

            GameObject obj = new GameObject("Insignia +1", typeof(RectTransform));
            RectTransform rt = (RectTransform)obj.transform;
            rt.SetParent(icono, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(-tam * 0.2f, -tam * 0.2f);
            rt.sizeDelta = Vector2.one * tam;

            Image insignia = obj.AddComponent<Image>();
            insignia.sprite = EfectosPowerUp.InsigniaMasUno();
            insignia.preserveAspect = true;
            insignia.raycastTarget = false;

            if (dibujo != null)
            {
                iconos.Add(dibujo);
                insignias.Add(insignia);
            }
        }
    }

    private static Transform Buscar(Transform padre, string nombre)
    {
        foreach (Transform hijo in padre)
        {
            if (hijo.name == nombre)
                return hijo;
            Transform dentro = Buscar(hijo, nombre);
            if (dentro != null)
                return dentro;
        }
        return null;
    }
}
