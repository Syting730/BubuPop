using UnityEngine;

public class PowerUpPickup : MonoBehaviour
{
    public enum TipoPowerUp
    {
        Escudo,
        Guante,
        BombaExtra,
        Patin
    }

    [SerializeField] private TipoPowerUp tipo = TipoPowerUp.Escudo;

    private bool recogido;
    internal TipoPowerUp Tipo => tipo;
    internal bool Disponible => !recogido;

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
        else if (tipo == TipoPowerUp.Guante)
        {
            PlayerGlovePowerUp guante =
                other.GetComponentInParent<PlayerGlovePowerUp>();

            if (guante == null)
                return;

            recogidaCorrecta = guante.RecogerGuante();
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
            Destroy(gameObject);
        }
    }
}
