using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Cuenta atrás al empezar la partida: 3, 2, 1, GO!
// Mientras cuenta todo está parado (Time.timeScale = 0): nadie se mueve ni pone burbujas
// y el tiempo de la partida no corre. Los nombres de encima de los jugadores laten
// para que cada uno se encuentre. La crea PartidaManager al empezar.
public class CuentaAtras : MonoBehaviour
{
    public static bool EnMarcha { get; private set; }

    // Cada Play en el editor empieza de cero (el proyecto no recarga el codigo al dar a Play)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reiniciar()
    {
        EnMarcha = false;
        // Si el Play anterior se paro en pausa o en la cuenta atras, el tiempo se quedaba
        // congelado (timeScale = 0) y el juego y los tests que esperan tiempo no avanzaban
        Time.timeScale = 1f;
    }

    private const float PorNumero = 0.8f;

    private TextMeshProUGUI texto;
    private Image fondo;

    public static void Empezar(TMP_FontAsset fuente)
    {
        GameObject obj = new GameObject("CuentaAtras", typeof(RectTransform));
        Canvas canvas = obj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;   // encima de todo
        CanvasScaler escala = obj.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;

        CuentaAtras c = obj.AddComponent<CuentaAtras>();
        c.Crear(fuente);
        c.StartCoroutine(c.Contar());
    }

    private void Crear(TMP_FontAsset fuente)
    {
        GameObject f = new GameObject("Fondo", typeof(RectTransform));
        RectTransform rf = (RectTransform)f.transform;
        rf.SetParent(transform, false);
        rf.anchorMin = Vector2.zero;
        rf.anchorMax = Vector2.one;
        rf.offsetMin = rf.offsetMax = Vector2.zero;
        fondo = f.AddComponent<Image>();
        fondo.color = new Color(0.08f, 0.05f, 0.15f, 0.3f);
        fondo.raycastTarget = false;

        GameObject t = new GameObject("Numero", typeof(RectTransform));
        RectTransform rt = (RectTransform)t.transform;
        rt.SetParent(transform, false);
        rt.sizeDelta = new Vector2(1200f, 500f);
        texto = t.AddComponent<TextMeshProUGUI>();
        if (fuente != null)
            texto.font = fuente;
        texto.fontSize = 340f;
        texto.alignment = TextAlignmentOptions.Center;
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        texto.raycastTarget = false;
        texto.enableVertexGradient = true;
        texto.text = "";
    }

    private IEnumerator Contar()
    {
        EnMarcha = true;
        Time.timeScale = 0f;

        // Si aun se ve la pantalla de carga, se espera a que se vaya (#063)
        while (Transiciones.Tapando)
            yield return null;

        foreach (string n in new[] { "3", "2", "1" })
        {
            // Numeros como los titulos: blanco que pasa a gris, con borde azul oscuro
            Poner(n, new Color(1f, 1f, 1f), new Color(0.72f, 0.76f, 0.86f), new Color(0.1f, 0.15f, 0.36f));
            yield return Saltar(PorNumero);
        }

        // GO! en dorado y ya se puede jugar
        Poner("GO!", new Color(1f, 0.93f, 0.45f), new Color(1f, 0.62f, 0.15f), new Color(0.55f, 0.27f, 0.05f));
        Time.timeScale = 1f;
        EnMarcha = false;
        yield return Saltar(0.55f);

        // Se desvanece
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
        {
            float a = 1f - t / 0.35f;
            texto.alpha = a;
            fondo.color = new Color(fondo.color.r, fondo.color.g, fondo.color.b, 0.3f * a);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void Poner(string s, Color arriba, Color abajo, Color borde)
    {
        texto.text = s;
        texto.colorGradient = new VertexGradient(arriba, arriba, abajo, abajo);
        texto.outlineColor = borde;
        texto.outlineWidth = 0.28f;
        texto.alpha = 1f;
    }

    // Aparece grande y "rebota" hasta su tamaño
    private IEnumerator Saltar(float duracion)
    {
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / 0.25f);
            float s = Mathf.Lerp(1.8f, 1f, 1f - Mathf.Pow(1f - k, 3f));
            texto.rectTransform.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
    }

    private void OnDestroy()
    {
        // Por si se sale de la escena a mitad de la cuenta
        if (EnMarcha)
        {
            EnMarcha = false;
            Time.timeScale = 1f;
        }
    }
}
