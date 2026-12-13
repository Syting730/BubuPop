using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMovement))]
public class PlayerSkatePowerUp : MonoBehaviour
{
    [Header("Patín")]
    [SerializeField, Min(0.1f)] private float duracionPatin = 5f;
    [Tooltip("1,5 equivale a un 50 % más de velocidad.")]
    [SerializeField, Min(1f)] private float multiplicadorVelocidad = 1.5f;
    [SerializeField] private Sprite spritePatin;

    private const float IntervaloEstela = 0.045f;
    private readonly SpriteRenderer[] estela = new SpriteRenderer[3];
    private readonly Vector3[] huellas = new Vector3[3];
    private PlayerMovement movimiento;
    private SpriteRenderer patin;
    private Coroutine temporizador;
    private float siguienteHuella;

    public bool PatinActivo => temporizador != null;

    private void Awake()
    {
        movimiento = GetComponent<PlayerMovement>();
    }

    public bool ActivarPatin()
    {
        if (PatinActivo || !isActiveAndEnabled)
            return false;

        movimiento.MultiplicadorPatin = Mathf.Max(1f, multiplicadorVelocidad);
        MostrarPatin();
        temporizador = StartCoroutine(TemporizadorDelPatin());
        return true;
    }

    private IEnumerator TemporizadorDelPatin()
    {
        yield return new WaitForSeconds(duracionPatin);
        DesactivarPatin();
    }

    private void MostrarPatin()
    {
        if (spritePatin == null)
            return;

        if (patin == null)
        {
            SpriteRenderer personaje = GetComponent<SpriteRenderer>();
            patin = CrearSprite("Patín", personaje, 1);
            patin.transform.localPosition = new Vector3(0f, -0.26f, 0f);

            for (int i = 0; i < estela.Length; i++)
            {
                estela[i] = CrearSprite("Estela del patín", personaje, -1);
                estela[i].color = new Color(1f, 0.88f, 0.5f, 0.42f - i * 0.12f);
                estela[i].enabled = false;
            }
        }

        patin.enabled = true;
        for (int i = 0; i < huellas.Length; i++)
            huellas[i] = patin.transform.position;
        siguienteHuella = Time.time + IntervaloEstela;
    }

    private SpriteRenderer CrearSprite(string nombre, SpriteRenderer personaje, int ordenRelativo)
    {
        GameObject visual = new GameObject(nombre);
        visual.transform.SetParent(transform, false);
        visual.transform.localScale = Vector3.one * 0.64f;
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, 31f);

        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = spritePatin;
        if (personaje != null)
        {
            renderer.sharedMaterial = personaje.sharedMaterial;
            renderer.sortingLayerID = personaje.sortingLayerID;
            renderer.sortingOrder = personaje.sortingOrder + ordenRelativo;
        }

        return renderer;
    }

    private void LateUpdate()
    {
        if (!PatinActivo || patin == null)
            return;

        Vector3 posicion = patin.transform.position;
        for (int i = 0; i < estela.Length; i++)
        {
            float distancia = (posicion - huellas[i]).sqrMagnitude;
            estela[i].enabled = distancia >= 0.01f && distancia < 2.25f;
            estela[i].transform.position = huellas[i];
        }

        if (Time.time >= siguienteHuella)
        {
            for (int i = huellas.Length - 1; i > 0; i--)
                huellas[i] = huellas[i - 1];

            huellas[0] = posicion;
            siguienteHuella = Time.time + IntervaloEstela;
        }
    }

    private void OnDisable()
    {
        if (temporizador != null)
            StopCoroutine(temporizador);

        DesactivarPatin();
    }

    private void DesactivarPatin()
    {
        temporizador = null;
        if (movimiento != null)
            movimiento.MultiplicadorPatin = 1f;

        if (patin != null)
        {
            patin.enabled = false;
            foreach (SpriteRenderer huella in estela)
                huella.enabled = false;
        }
    }
}
