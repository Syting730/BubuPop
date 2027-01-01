using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SpriteRenderer))]
public class AspectoBoss : MonoBehaviour
{
    [SerializeField] private VidaBoss boss;
    [SerializeField] private Image iconoBarra;

    private SpriteRenderer render;
    private readonly Dictionary<string, Sprite[]> animaciones = new Dictionary<string, Sprite[]>();
    private Sprite[] iconos = new Sprite[4];
    private Coroutine actual;
    private int prioridadActual;
    private int vidaAnterior;
    private int faseMostrada = 1;

    private static readonly float[] tiemposLanzar = { 0.07f, 0.07f, 0.11f, 0.06f, 0.07f, 0.08f, 0.08f, 0.08f, 0.12f };
    private static readonly float[] tiemposGolpe = { 0.06f, 0.06f, 0.07f, 0.07f, 0.08f, 0.15f };
    private static readonly float[] tiemposCambio = { 0.09f, 0.085f, 0.08f, 0.075f, 0.07f, 0.065f, 0.06f, 0.055f, 0.05f, 0.05f, 0.09f, 0.08f, 0.08f, 0.09f, 0.09f, 0.2f };
    private static readonly float[] tiemposDerrota = { 0.11f, 0.11f, 0.11f, 0.11f, 0.16f, 0.08f, 0.08f, 0.08f, 0.08f, 0.09f, 0.1f, 0.12f, 0.3f };

    private void Awake()
    {
        render = GetComponent<SpriteRenderer>();
        render.color = Color.white;

        if (boss == null)
            boss = GetComponent<VidaBoss>();
        if (boss == null)
            boss = FindAnyObjectByType<VidaBoss>();

        for (int f = 1; f <= 3; f++)
        {
            Cargar("quieto_fase" + f);
            Cargar("lanzar_fuego_fase" + f);
            Cargar("golpe_fase" + f);
        }
        Cargar("cambio_fase1_a_fase2");
        Cargar("cambio_fase2_a_fase3");
        Cargar("derrota");

        iconos[2] = Resources.Load<Sprite>("Boss/barra_icono_fase2");
        iconos[3] = Resources.Load<Sprite>("Boss/barra_icono_fase3");
    }

    private void Start()
    {
        if (iconoBarra == null)
        {
            GameObject obj = GameObject.Find("Icono");
            if (obj != null)
                iconoBarra = obj.GetComponent<Image>();
        }
        if (iconoBarra != null)
            iconos[1] = iconoBarra.sprite;

        if (boss == null)
            return;

        vidaAnterior = boss.GetVida();
        faseMostrada = boss.GetFase();
        boss.alCambiarVida.AddListener(AlCambiarVida);
        boss.alCambiarFase.AddListener(AlCambiarFase);
        boss.alMorir.AddListener(AlMorir);
        PonerIcono(faseMostrada);
        Reproducir(0, Quieto());
    }

    private void OnDestroy()
    {
        if (boss == null)
            return;

        boss.alCambiarVida.RemoveListener(AlCambiarVida);
        boss.alCambiarFase.RemoveListener(AlCambiarFase);
        boss.alMorir.RemoveListener(AlMorir);
    }

    public void Lanzar()
    {
        if (boss == null || boss.EstaMuerto())
            return;

        Reproducir(2, UnaVez("lanzar_fuego_fase" + faseMostrada, tiemposLanzar, false));
    }

    private void AlCambiarVida(int vida, int vidaMaxima)
    {
        if (vida < vidaAnterior && vida > 0)
            Reproducir(1, UnaVez("golpe_fase" + faseMostrada, tiemposGolpe, false));

        vidaAnterior = vida;
    }

    private void AlCambiarFase(int fase)
    {
        if (fase <= faseMostrada || boss.EstaMuerto())
            return;

        int desde = faseMostrada;
        faseMostrada = fase;
        PonerIcono(fase);
        Reproducir(3, UnaVez("cambio_fase" + desde + "_a_fase" + fase, tiemposCambio, false));
    }

    private void AlMorir(int jugador)
    {
        Reproducir(4, UnaVez("derrota", tiemposDerrota, true));
    }

    private void Reproducir(int prioridad, IEnumerator animacion)
    {
        if (actual != null && prioridad < prioridadActual)
            return;

        if (actual != null)
            StopCoroutine(actual);

        prioridadActual = prioridad;
        actual = StartCoroutine(animacion);
    }

    private IEnumerator Quieto()
    {
        prioridadActual = 0;
        while (true)
        {
            Sprite[] fotos = Fotos("quieto_fase" + faseMostrada);
            float espera = faseMostrada == 3 ? 0.055f : faseMostrada == 2 ? 0.07f : 0.09f;

            if (fotos == null)
                yield break;

            for (int i = 0; i < fotos.Length; i++)
            {
                render.sprite = fotos[i];
                yield return new WaitForSeconds(espera);
            }
        }
    }

    private IEnumerator UnaVez(string nombre, float[] tiempos, bool final)
    {
        Sprite[] fotos = Fotos(nombre);

        if (fotos != null)
        {
            for (int i = 0; i < fotos.Length; i++)
            {
                render.sprite = fotos[i];
                float espera = i < tiempos.Length ? tiempos[i] : 0.08f;

                if (final)
                    yield return new WaitForSecondsRealtime(espera);
                else
                    yield return new WaitForSeconds(espera);
            }
        }

        if (final)
        {
            render.enabled = false;
            actual = null;
            yield break;
        }

        actual = StartCoroutine(Quieto());
    }

    private void PonerIcono(int fase)
    {
        if (iconoBarra != null && fase >= 1 && fase <= 3 && iconos[fase] != null)
            iconoBarra.sprite = iconos[fase];
    }

    private void Cargar(string nombre)
    {
        List<Sprite> fotos = new List<Sprite>();

        for (int i = 1; i < 100; i++)
        {
            Sprite s = Resources.Load<Sprite>("Boss/" + nombre + "/" + nombre + "_" + i.ToString("00"));
            if (s == null)
                break;
            fotos.Add(s);
        }

        if (fotos.Count > 0)
            animaciones[nombre] = fotos.ToArray();
        else
            Debug.LogWarning("AspectoBoss: no encuentro la animación " + nombre);
    }

    private Sprite[] Fotos(string nombre)
    {
        Sprite[] fotos;
        return animaciones.TryGetValue(nombre, out fotos) ? fotos : null;
    }
}
