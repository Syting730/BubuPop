using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum TipoMuerte
{
    Burbuja,
    Congelado,
    Quemado
}

public class EfectoMuerte : MonoBehaviour
{
    private const float TiempoPorFoto = 0.04f;
    private const int OrdenDibujo = 8;

    private static readonly string[] colores = { "Rojo", "Amarillo", "Azul", "Verde" };
    private static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();

    private Sprite[] fotos;
    private SpriteRenderer render;

    public static TipoMuerte TipoSegunEscena()
    {
        return SceneManager.GetActiveScene().name == "TableroAD" ? TipoMuerte.Congelado : TipoMuerte.Burbuja;
    }

    public static void Mostrar(GameObject jugador, TipoMuerte tipo)
    {
        if (jugador == null || !Application.isPlaying)
            return;

        string color = ColorDe(jugador);
        string nombre = "muerte_" + tipo.ToString().ToLower() + "_" + color;
        Sprite[] lista = Cargar(nombre);

        if (lista == null || lista.Length == 0)
            return;

        GameObject obj = new GameObject("EfectoMuerte");
        obj.transform.position = jugador.transform.position;

        EfectoMuerte efecto = obj.AddComponent<EfectoMuerte>();
        efecto.fotos = lista;
        efecto.render = obj.AddComponent<SpriteRenderer>();
        efecto.render.sortingOrder = OrdenDibujo;
        efecto.render.sprite = lista[0];
    }

    private void Start()
    {
        StartCoroutine(Reproducir());
    }

    private IEnumerator Reproducir()
    {
        for (int i = 0; i < fotos.Length; i++)
        {
            render.sprite = fotos[i];
            yield return new WaitForSeconds(TiempoPorFoto);
        }

        Destroy(gameObject);
    }

    private static string ColorDe(GameObject jugador)
    {
        foreach (SpriteRenderer sr in jugador.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null)
                continue;

            foreach (string c in colores)
            {
                if (sr.sprite.name.StartsWith(c + "_"))
                    return c;
            }
        }

        return "Rojo";
    }

    private static Sprite[] Cargar(string nombre)
    {
        Sprite[] lista;
        if (cache.TryGetValue(nombre, out lista))
            return lista;

        List<Sprite> fotos = new List<Sprite>();
        for (int i = 1; i < 100; i++)
        {
            Sprite s = Resources.Load<Sprite>("Muertes/" + nombre + "/" + nombre + "_" + i.ToString("00"));
            if (s == null)
                break;
            fotos.Add(s);
        }

        lista = fotos.ToArray();
        cache[nombre] = lista;
        return lista;
    }
}
