using UnityEngine;

public class PowerUpPickup : MonoBehaviour
{
    public enum TipoPowerUp
    {
        // Los numeros se quedan fijos para que los prefabs sigan con su tipo
        // (el 1 era el guante, que se ha quitado del juego)
        Escudo = 0,
        BombaExtra = 2,
        Patin = 3
    }

    [SerializeField] private TipoPowerUp tipo = TipoPowerUp.Escudo;

    private bool recogido;
    internal TipoPowerUp Tipo => tipo;
    internal bool Disponible => !recogido;

    private void Start()
    {
        // La Burbuja +1 lleva un "+1" rosa para que no se confunda con el escudo (#051)
        if (tipo == TipoPowerUp.BombaExtra)
            EfectosPowerUp.PonerInsignia(GetComponent<SpriteRenderer>());
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        IntentarRecoger(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        IntentarRecoger(other);
    }

    private void IntentarRecoger(Collider2D other)
    {
        if (recogido)
            return;

        bool recogidaCorrecta = false;

        if (tipo == TipoPowerUp.Escudo)
        {
            PlayerShieldPowerUps escudo =
                other.GetComponentInParent<PlayerShieldPowerUps>();

            if (escudo == null)
                return;

            recogidaCorrecta = escudo.ActivarEscudo();
        }
        else if (tipo == TipoPowerUp.BombaExtra)
        {
            PlayerExtraBombPowerUp bombaExtra =
                other.GetComponentInParent<PlayerExtraBombPowerUp>();

            if (bombaExtra == null)
                return;

            recogidaCorrecta = bombaExtra.RecogerBombaExtra();
        }
        else if (tipo == TipoPowerUp.Patin)
        {
            PlayerSkatePowerUp patin = other.GetComponentInParent<PlayerSkatePowerUp>();
            recogidaCorrecta = patin != null && patin.ActivarPatin();
        }

        if (recogidaCorrecta)
        {
            recogido = true;

            // Efectos de la tarjeta #051: "pop" con estrellitas y "+1" de la burbuja extra
            EfectosPowerUp.Pop(GetComponent<SpriteRenderer>());
            if (tipo == TipoPowerUp.BombaExtra)
                EfectosPowerUp.MasUno(other.GetComponentInParent<PlayerExtraBombPowerUp>());

            Destroy(gameObject);
        }
    }
}
