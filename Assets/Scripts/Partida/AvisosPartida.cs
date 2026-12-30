using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Ayudas para que la partida se entienda mejor:
//  - Modo Asalto Diamante: el personaje que lleva el diamante se ve mas grande,
//    asi se sabe quien lo tiene sin leer nombres (el choque con las paredes no cambia)
//  - Pone un "+1" rosa en el hueco de la Burbuja extra de las tarjetas de puntos,
//    para que no se confunda con el escudo (tarjeta #051)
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
