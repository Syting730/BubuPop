using System.Collections;
using UnityEngine;

public class PlayerShieldPowerUps : MonoBehaviour
{
    [Header("Escudo")]
    [SerializeField] private float duracionEscudo = 5f;
    [SerializeField] private GameObject efectoVisualEscudo;

    private const float TiempoParpadeo = 1.5f;
    private const float RitmoParpadeo = 0.15f;

    private bool escudoActivo;
    private Coroutine temporizadorEscudo;

    public bool EscudoActivo => escudoActivo;

    private void Awake()
    {
        if (efectoVisualEscudo != null)
            efectoVisualEscudo.SetActive(false);
    }

    public bool ActivarEscudo()
    {
        if (escudoActivo || !isActiveAndEnabled)
            return false;

        temporizadorEscudo = StartCoroutine(TemporizadorDelEscudo());
        return true;
    }

    private IEnumerator TemporizadorDelEscudo()
    {
        escudoActivo = true;

        if (efectoVisualEscudo != null)
            efectoVisualEscudo.SetActive(true);

        // El ultimo segundo y medio la burbuja parpadea para avisar
        // de que el escudo se acaba (tarjeta #051)
        float fin = Time.time + duracionEscudo;
        float inicioParpadeo = fin - TiempoParpadeo;
        while (Time.time < fin)
        {
            if (efectoVisualEscudo != null && Time.time >= inicioParpadeo)
            {
                int paso = Mathf.FloorToInt((Time.time - inicioParpadeo) / RitmoParpadeo);
                efectoVisualEscudo.SetActive(paso % 2 == 1);
            }

            yield return null;
        }

        DesactivarEscudo();
    }

    private void OnDisable()
    {
        if (temporizadorEscudo != null)
            StopCoroutine(temporizadorEscudo);

        DesactivarEscudo();
    }

    private void DesactivarEscudo()
    {
        escudoActivo = false;

        if (efectoVisualEscudo != null)
            efectoVisualEscudo.SetActive(false);

        temporizadorEscudo = null;
    }
}
