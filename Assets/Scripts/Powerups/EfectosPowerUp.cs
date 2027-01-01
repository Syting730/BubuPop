using System.Collections;
using TMPro;
using UnityEngine;

// Efectos al coger un power-up (tarjeta #051):
//  - Pop: el power-up crece, desaparece y salen estrellitas de colores
//  - MasUno: al coger la Burbuja +1 sube un "+1" rosa encima del jugador
//  - PonerInsignia: circulo rosa "+1" en la Burbuja +1 del suelo (asi no parece el escudo)
// Se crean solos en un objeto nuevo y se borran al terminar, asi que no hace
// falta poner nada en las escenas ni en los prefabs.
public class EfectosPowerUp : MonoBehaviour
{
    private const float TiempoCrecer = 0.12f;
    private const float TiempoPop = 0.35f;
    private const float TiempoMasUno = 0.8f;
    private const int NumeroEstrellas = 6;
    private const int OrdenEncima = 40;   // por encima de los jugadores, debajo de las etiquetas

    private static readonly Color[] ColoresEstrella =
    {
        new Color(1f, 0.82f, 0.24f),   // amarillo
        new Color(1f, 0.55f, 0.75f),   // rosa
        new Color(0.47f, 0.86f, 1f)    // azul claro
    };
    private static readonly Color RosaMasUno = new Color(1f, 0.41f, 0.67f);

    private static Sprite estrella;
    private static Sprite anillo;
    private static Sprite insignia;

    // ---------- Pop al coger el power-up ----------

    public static void Pop(SpriteRenderer original)
    {
        if (original == null || original.sprite == null || !Application.isPlaying)
            return;

        GameObject obj = new GameObject("Efecto pop");
        obj.transform.position = original.transform.position;
        EfectosPowerUp efecto = obj.AddComponent<EfectosPowerUp>();
        efecto.StartCoroutine(efecto.AnimarPop(original));
    }

    private IEnumerator AnimarPop(SpriteRenderer original)
    {
        int capa = original.sortingLayerID;
        float tam = Mathf.Max(original.bounds.size.x, original.bounds.size.y);
        if (tam <= 0f)
            tam = 0.75f;

        // Copia del dibujo del power-up (el original se borra al cogerlo)
        SpriteRenderer icono = Crear("Icono", original.sprite, capa, OrdenEncima);
        Vector3 escalaIcono = original.transform.lossyScale;
        icono.transform.localScale = escalaIcono;

        SpriteRenderer aro = Crear("Aro", Anillo(), capa, OrdenEncima - 1);

        SpriteRenderer[] estrellas = new SpriteRenderer[NumeroEstrellas];
        Vector3[] direcciones = new Vector3[NumeroEstrellas];
        for (int i = 0; i < NumeroEstrellas; i++)
        {
            estrellas[i] = Crear("Estrella", Estrella(), capa, OrdenEncima + 1);
            estrellas[i].color = ColoresEstrella[i % ColoresEstrella.Length];
            float angulo = (i * 360f / NumeroEstrellas + 17f) * Mathf.Deg2Rad;
            direcciones[i] = new Vector3(Mathf.Cos(angulo), Mathf.Sin(angulo), 0f);
        }

        float t = 0f;
        while (t < TiempoPop)
        {
            t += Time.deltaTime;

            // 1) El icono crece un poco y se desvanece
            float c = Mathf.Clamp01(t / TiempoCrecer);
            icono.transform.localScale = escalaIcono * (1f + 0.4f * c);
            icono.color = new Color(1f, 1f, 1f, 1f - c);

            // 2) Un aro blanco se abre
            float p = Mathf.Clamp01(t / TiempoPop);
            aro.transform.localScale = Vector3.one * tam * Mathf.Lerp(0.6f, 1.4f, p);
            aro.color = new Color(1f, 1f, 1f, 0.9f * (1f - p));

            // 3) Las estrellas salen hacia fuera, giran y se hacen pequenas
            for (int i = 0; i < NumeroEstrellas; i++)
            {
                estrellas[i].transform.localPosition = direcciones[i] * tam * Mathf.Lerp(0.35f, 0.95f, p);
                estrellas[i].transform.localRotation = Quaternion.Euler(0f, 0f, 200f * p);
                estrellas[i].transform.localScale = Vector3.one * tam * 0.28f * (1f - 0.5f * p);
                Color color = estrellas[i].color;
                color.a = p < 0.5f ? 1f : 1f - (p - 0.5f) * 2f;
                estrellas[i].color = color;
            }

            yield return null;
        }

        Destroy(gameObject);
    }

    // ---------- "+1" encima del jugador ----------

    public static void MasUno(Component jugador)
    {
        if (jugador == null || !Application.isPlaying)
            return;

        GameObject obj = new GameObject("Efecto +1");
        obj.transform.SetParent(jugador.transform, false);
        EfectosPowerUp efecto = obj.AddComponent<EfectosPowerUp>();
        efecto.StartCoroutine(efecto.AnimarMasUno(jugador));
    }

    private IEnumerator AnimarMasUno(Component jugador)
    {
        // Empieza encima de la cabeza, un poco a la derecha para no tapar el nombre
        SpriteRenderer cuerpo = jugador.GetComponent<SpriteRenderer>();
        float cabeza = cuerpo != null ? cuerpo.bounds.extents.y : 0.4f;
        Vector3 inicio = new Vector3(0.38f, cabeza * 0.7f, 0f);

        TextMeshPro texto = gameObject.AddComponent<TextMeshPro>();
        // Misma letra que el nombre del jugador, si ya tiene etiqueta
        TextMeshPro nombre = jugador.GetComponentInChildren<TextMeshPro>();
        if (nombre != null && nombre != texto && nombre.font != null)
            texto.font = nombre.font;
        texto.text = "+1";
        texto.alignment = TextAlignmentOptions.Center;
        texto.enableAutoSizing = true;
        texto.fontSizeMin = 0.5f;
        texto.fontSizeMax = 20f;
        texto.rectTransform.sizeDelta = new Vector2(0.8f, 0.42f);
        texto.color = RosaMasUno;
        texto.sortingOrder = OrdenEncima + 15;
        if (Application.isPlaying)
        {
            texto.outlineColor = Color.white;
            texto.outlineWidth = 0.3f;
        }

        float t = 0f;
        while (t < TiempoMasUno)
        {
            t += Time.deltaTime;
            float p = Mathf.Clamp01(t / TiempoMasUno);

            // Sube despacio
            transform.localPosition = inicio + Vector3.up * 0.45f * p;

            // Al salir hace un pequeno "pop" (crece y vuelve a su tamano)
            float s = p < 0.15f ? Mathf.Lerp(0.6f, 1.15f, p / 0.15f)
                    : p < 0.3f ? Mathf.Lerp(1.15f, 1f, (p - 0.15f) / 0.15f) : 1f;
            transform.localScale = Vector3.one * s;

            // Se desvanece al final
            Color color = RosaMasUno;
            color.a = p < 0.55f ? 1f : 1f - (p - 0.55f) / 0.45f;
            texto.color = color;

            yield return null;
        }

        Destroy(gameObject);
    }

    // ---------- "+1" en la Burbuja +1 del suelo ----------

    public static void PonerInsignia(SpriteRenderer powerUp)
    {
        if (powerUp == null || powerUp.sprite == null || !Application.isPlaying)
            return;

        GameObject obj = new GameObject("Insignia +1");
        obj.transform.SetParent(powerUp.transform, false);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = InsigniaMasUno();
        sr.sortingLayerID = powerUp.sortingLayerID;
        sr.sortingOrder = powerUp.sortingOrder + 1;

        // Arriba a la derecha de la burbuja, mas o menos la mitad de grande
        Bounds b = powerUp.bounds;
        float tam = Mathf.Max(b.extents.x, b.extents.y) * 0.85f;
        obj.transform.position = b.center + new Vector3(b.extents.x * 0.65f, b.extents.y * 0.65f, 0f);
        Vector3 escalaPadre = powerUp.transform.lossyScale;
        obj.transform.localScale = new Vector3(tam / escalaPadre.x, tam / escalaPadre.y, 1f);
    }

    // Circulo rosa con borde blanco y "+1" blanco (mide 1 unidad)
    public static Sprite InsigniaMasUno()
    {
        if (insignia != null)
            return insignia;

        const int n = 64;
        Texture2D tex = NuevaTextura(n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                Color suma = Color.clear;
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        suma += ColorInsignia((x + 0.25f + 0.5f * sx) / n, (y + 0.25f + 0.5f * sy) / n);
                tex.SetPixel(x, y, suma / 4f);
            }
        tex.Apply();
        insignia = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return insignia;
    }

    private static Color ColorInsignia(float x, float y)
    {
        float d = Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.5f));
        if (d > 0.49f)
            return Color.clear;
        if (d > 0.42f)
            return Color.white;   // borde

        // "+": dos barras
        bool mas = (x > 0.17f && x < 0.45f && y > 0.45f && y < 0.56f) ||
                   (x > 0.255f && x < 0.365f && y > 0.36f && y < 0.65f);
        // "1": palo, base y el piquito de arriba
        bool uno = (x > 0.56f && x < 0.67f && y > 0.27f && y < 0.73f) ||
                   (x > 0.5f && x < 0.75f && y > 0.27f && y < 0.35f) ||
                   (y > 0.58f && y < 0.73f && x > 0.49f && x < 0.6f && (y - 0.58f) > (0.6f - x) * 0.9f - 0.02f &&
                    (y - 0.58f) < (0.6f - x) * 0.9f + 0.1f);
        if (mas || uno)
            return Color.white;

        return RosaMasUno;
    }

    // ---------- Ayudas ----------

    private SpriteRenderer Crear(string nombre, Sprite sprite, int capa, int orden)
    {
        GameObject obj = new GameObject(nombre);
        obj.transform.SetParent(transform, false);
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = capa;
        sr.sortingOrder = orden;
        return sr;
    }

    // Estrella de 5 puntas blanca (se tine con el color del SpriteRenderer)
    private static Sprite Estrella()
    {
        if (estrella != null)
            return estrella;

        const int n = 64;
        Vector2[] puntas = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            float r = k % 2 == 0 ? 0.48f : 0.21f;
            float a = Mathf.PI / 2f + k * Mathf.PI / 5f;
            puntas[k] = new Vector2(0.5f + r * Mathf.Cos(a), 0.5f + r * Mathf.Sin(a));
        }

        Texture2D tex = NuevaTextura(n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                // 4 muestras por pixel para que el borde no salga en escalera
                int dentro = 0;
                for (int sy = 0; sy < 2; sy++)
                    for (int sx = 0; sx < 2; sx++)
                        if (DentroPoligono(new Vector2((x + 0.25f + 0.5f * sx) / n, (y + 0.25f + 0.5f * sy) / n), puntas))
                            dentro++;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, dentro / 4f));
            }
        tex.Apply();
        estrella = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return estrella;
    }

    // Aro blanco fino (mide 1 unidad de ancho)
    private static Sprite Anillo()
    {
        if (anillo != null)
            return anillo;

        const int n = 128;
        Texture2D tex = NuevaTextura(n);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / n;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.44f) / 0.035f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        anillo = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return anillo;
    }

    private static Texture2D NuevaTextura(int n)
    {
        Texture2D tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        return tex;
    }

    private static bool DentroPoligono(Vector2 p, Vector2[] v)
    {
        bool dentro = false;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i++)
        {
            if ((v[i].y > p.y) != (v[j].y > p.y) &&
                p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x)
                dentro = !dentro;
        }
        return dentro;
    }
}
