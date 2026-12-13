using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

public partial class IA
{
    private const float IntervaloAtaquesRival = 5f;
    private const float IntervaloBombaExtra = 0.45f;
    private const int DistanciaMaximaParaUsarGuante = 3;

    [Header("Modo Boss")]
    [SerializeField, Min(1f)] private float intervaloAtaquesBoss = 12f;

    private BossEnTablero bossTablero;
    private AvisoSuelo avisoBoss;
    private Tilemap sueloBoss;
    private PlayerGlovePowerUp guanteBoss;
    private PlayerShieldPowerUps escudoBoss;
    private PlayerExtraBombPowerUp bombaExtraBoss;
    private PlayerSkatePowerUp patinBoss;
    private Vector3Int origenTrayectoBoss;
    private float proximoAtaqueBoss;
    private float proximoAtaqueRival;
    private readonly HashSet<Vector3Int> peligroBoss = new HashSet<Vector3Int>();

    private void InicializarModoBoss(PlayerGlovePowerUp guante)
    {
        bossTablero = FindAnyObjectByType<BossEnTablero>();
        if (bossTablero == null)
            return;

        avisoBoss = FindAnyObjectByType<AvisoSuelo>();
        sueloBoss = GameObject.Find("Suelo")?.GetComponent<Tilemap>();
        guanteBoss = guante;
        escudoBoss = GetComponentInChildren<PlayerShieldPowerUps>();
        bombaExtraBoss = GetComponentInChildren<PlayerExtraBombPowerUp>();
        patinBoss = GetComponentInChildren<PlayerSkatePowerUp>();
        origenTrayectoBoss = casillaDestino;
        proximoAtaqueBoss = Time.time + 4f + numeroJugador * 2f;

        Boom prefab = bombPlacer != null ? bombPlacer.ConfiguracionBomba : null;
        if (prefab != null)
        {
            alcanceExplosion = prefab.AlcanceExplosion;
            tiempoExplosion = prefab.TiempoExplosion;
        }
    }

    private void ActualizarPeligroBoss()
    {
        peligroBoss.Clear();
        if (avisoBoss != null)
            peligroBoss.UnionWith(avisoBoss.CasillasEnPeligro);

        peligro.UnionWith(peligroBoss);
    }

    private void RevisarTrayectoBoss()
    {
        Vector3Int actual = grid.WorldToCell(rb.position);
        bool haReaparecido = actual != origenTrayectoBoss && actual != casillaDestino;
        bool entrandoEnAtaque = avisoBoss != null && actual != casillaDestino &&
                               avisoBoss.EstaAvisada(casillaDestino) && !avisoBoss.EstaAvisada(actual);

        if (haReaparecido || entrandoEnAtaque)
        {
            casillaDestino = actual;
            origenTrayectoBoss = actual;
            tiempoAtascado = 0f;
        }
    }

    private void DecidirModoBoss(Vector3Int casilla)
    {
        bool puedeAtacarBoss = Time.time >= proximoAtaqueBoss;
        bool puedeAtacarRival = Time.time >= proximoAtaqueRival;
        List<Vector3Int> rivales = CasillasDeRivalesBoss();

        if (!peligroBoss.Contains(casilla) &&
            IntentarUsarGuanteBoss(casilla, puedeAtacarRival ? rivales : null))
            return;

        if (peligro.Contains(casilla))
        {
            estado = "Esquivando ataques";
            if (!Huir(casilla, evitarAtaqueBoss: true))
                Huir(casilla);
            return;
        }

        Explorar(casilla, true);

        bool tieneBombaExtra = bombPlacer != null && bombPlacer.BombaExtraPendiente;
        float intervalo = tieneBombaExtra ? IntervaloBombaExtra : tiempoEntreBurbujas;
        bool puedePoner = bombPlacer != null && bombPlacer.isActiveAndEnabled &&
                          Time.time - tiempoUltimaBurbuja >= intervalo;

        if (puedePoner)
        {
            HashSet<Vector3Int> explosion = ExplosionBoss(casilla);
            if (AlcanzaBoss(explosion))
            {
                if (puedeAtacarBoss && IntentarBombaBoss(casilla, "Atacando al Boss"))
                    return;
            }
            else if (puedeAtacarRival && explosion.Overlaps(rivales) &&
                     IntentarBombaBoss(casilla, "Atacando a otra IA"))
            {
                proximoAtaqueRival = Time.time + IntervaloAtaquesRival;
                return;
            }
        }

        if (IrAlMasCercano(CasillasDePowerUpsBoss(), distanciaPowerUp))
        {
            estado = "Recogiendo power-up";
            return;
        }

        if (puedeAtacarBoss)
        {
            if (IrAPosicionDeAtaque(bossTablero.CasillasOcupadas, casilla, true, !puedePoner,
                                  "Buscando una posición de ataque al Boss"))
                return;

            if (IntentarAbrirPasoBoss(casilla, bossTablero.Casilla, puedePoner, true))
                return;
        }

        if (!puedeAtacarBoss &&
            IrAPosicionDeAtaque(CasillasDeRivalesBoss(soloHumanos: true),
                            casilla, false, !puedePoner || !puedeAtacarRival,
                            "Persiguiendo al jugador"))
        {
            return;
        }

        if (rivales.Count > 0)
        {
            if (IrAPosicionDeAtaque(rivales, casilla, puedeAtacarBoss,
                                  !puedePoner || !puedeAtacarRival, "Persiguiendo a otra IA"))
                return;

            Vector3Int rivalCercano = rivales.OrderBy(rival => Manhattan(casilla, rival)).First();
            if (IntentarAbrirPasoBoss(casilla, rivalCercano, puedePoner, puedeAtacarBoss))
                return;
        }

        estado = "Buscando paso";
        Pasear(casilla);
    }

    private bool IntentarAbrirPasoBoss(Vector3Int casilla, Vector3Int meta,
                                     bool puedePoner, bool puedeAtacarBoss)
    {
        if (!BuscarSitioParaRomper(meta, out Vector3Int sitio, posicion =>
            (puedeAtacarBoss || !AlcanzaBoss(ExplosionBoss(posicion))) && PuedeEscaparDeBurbuja(posicion)))
            return false;

        if (sitio != casilla)
        {
            estado = "Abriendo paso entre los obstáculos";
            Mover(casilla, primerPaso[sitio]);
            return true;
        }

        return puedePoner && IntentarBombaBoss(casilla, "Rompiendo un obstáculo");
    }

    private List<Vector3Int> CasillasDeRivalesBoss(bool soloHumanos = false)
    {
        List<Vector3Int> casillas = new List<Vector3Int>();
        foreach (PlayerMovement jugador in Enemigos())
        {
            if (soloHumanos && !EsHumano(jugador))
                continue;

            PlayerDamage vida = jugador.GetComponentInChildren<PlayerDamage>();
            if (vida == null || !vida.IsInvulnerable())
                casillas.Add(grid.WorldToCell(jugador.transform.position));
        }

        return casillas;
    }

    private List<Vector3Int> CasillasDePowerUpsBoss()
    {
        List<Vector3Int> casillas = new List<Vector3Int>();
        foreach (PowerUpPickup powerUp in FindObjectsByType<PowerUpPickup>())
        {
            if (!powerUp.Disponible)
                continue;

            bool util = powerUp.Tipo switch
            {
                PowerUpPickup.TipoPowerUp.Escudo => escudoBoss != null && !escudoBoss.EscudoActivo,
                PowerUpPickup.TipoPowerUp.Guante => guanteBoss != null && guanteBoss.GuantesDisponibles == 0,
                PowerUpPickup.TipoPowerUp.BombaExtra => bombaExtraBoss != null && bombPlacer != null &&
                                                       !bombPlacer.BombaExtraPendiente,
                PowerUpPickup.TipoPowerUp.Patin => patinBoss != null && !patinBoss.PatinActivo,
                _ => false
            };

            if (util)
                casillas.Add(grid.WorldToCell(powerUp.transform.position));
        }

        return casillas;
    }

    private bool IrAPosicionDeAtaque(IEnumerable<Vector3Int> objetivos, Vector3Int origen,
                                   bool permitirGolpearBoss, bool esperar, string accion)
    {
        HashSet<Vector3Int> metas = new HashSet<Vector3Int>(objetivos);
        HashSet<Vector3Int> candidatas = new HashSet<Vector3Int>();
        foreach (Vector3Int meta in metas)
            candidatas.UnionWith(Boom.CasillasExplosion(meta, alcanceExplosion, muros, obstaculos, bossTablero));

        List<Vector3Int> posicionesValidas = new List<Vector3Int>();
        foreach (Vector3Int candidata in candidatas)
        {
            if (metas.Contains(candidata) || !distancia.ContainsKey(candidata) || !Libre(candidata))
                continue;

            HashSet<Vector3Int> explosion = ExplosionBoss(candidata);
            if (explosion.Overlaps(metas) && (permitirGolpearBoss || !AlcanzaBoss(explosion)) &&
                PuedeEscaparDeBurbuja(candidata))
                posicionesValidas.Add(candidata);
        }

        if (esperar && posicionesValidas.Contains(origen))
        {
            estado = "Esperando para atacar";
            return true;
        }

        if (!IrAlMasCercano(posicionesValidas, int.MaxValue))
            return false;

        estado = accion;
        return true;
    }

    private HashSet<Vector3Int> ExplosionBoss(Vector3Int origen)
    {
        return new HashSet<Vector3Int>(Boom.CasillasExplosion(
            origen, alcanceExplosion, muros, obstaculos, bossTablero));
    }

    private bool AlcanzaBoss(HashSet<Vector3Int> explosion)
    {
        return explosion.Overlaps(bossTablero.CasillasOcupadas);
    }

    private bool IntentarBombaBoss(Vector3Int casilla, string accion)
    {
        if (!PuedeEscaparDeBurbuja(casilla) || !bombPlacer.IntentarColocarBomba())
            return false;

        tiempoUltimaBurbuja = Time.time;
        if (AlcanzaBoss(ExplosionBoss(casilla)))
            proximoAtaqueBoss = Time.time + intervaloAtaquesBoss;

        estado = accion;
        return true;
    }

    private bool PuedeEscaparDeBurbuja(Vector3Int origen)
    {
        float paso = Mathf.Max(grid.cellSize.x, grid.cellSize.y);
        float velocidad = movimiento.VelocidadActual * factorVelocidad;
        int pasosDisponibles = Mathf.FloorToInt((tiempoExplosion - Time.fixedDeltaTime) * velocidad / paso);
        HashSet<Vector3Int> explosion = ExplosionBoss(origen);
        HashSet<Vector3Int> visitadas = new HashSet<Vector3Int> { origen };
        Queue<(Vector3Int casilla, int pasos)> pendientes = new Queue<(Vector3Int, int)>();
        pendientes.Enqueue((origen, 0));

        while (pendientes.Count > 0)
        {
            var actual = pendientes.Dequeue();
            if (!explosion.Contains(actual.casilla))
                return true;

            if (actual.pasos >= pasosDisponibles)
                continue;

            foreach (Vector3Int direccion in direcciones)
            {
                Vector3Int vecina = actual.casilla + direccion;
                if (Libre(vecina) && !peligro.Contains(vecina) && visitadas.Add(vecina))
                    pendientes.Enqueue((vecina, actual.pasos + 1));
            }
        }

        return false;
    }

    private bool IntentarUsarGuanteBoss(Vector3Int casilla, List<Vector3Int> rivales)
    {
        if (guanteBoss == null || guanteBoss.GuantesDisponibles == 0)
            return false;

        foreach (Boom bomba in FindObjectsByType<Boom>())
        {
            Vector3Int origen = grid.WorldToCell(bomba.transform.position);
            if (!IntentarDireccionGuante(casilla, origen, out Vector3Int empuje) ||
                !bomba.IntentarCalcularEmpuje(empuje, guanteBoss.DistanciaEmpuje, out Vector3Int destino))
                continue;

            HashSet<Vector3Int> antes = new HashSet<Vector3Int>(
                Boom.CasillasExplosion(origen, bomba.AlcanceExplosion, muros, obstaculos, bossTablero));
            HashSet<Vector3Int> despues = new HashSet<Vector3Int>(
                Boom.CasillasExplosion(destino, bomba.AlcanceExplosion, muros, obstaculos, bossTablero));

            if (AlcanzaBoss(antes) || despues.Contains(casilla))
                continue;

            bool haciaBoss = AlcanzaBoss(despues);
            if (haciaBoss && Time.time < proximoAtaqueBoss)
                continue;

            bool haciaRival = rivales != null && !antes.Overlaps(rivales) && despues.Overlaps(rivales);
            if ((!haciaBoss && !haciaRival) || !guanteBoss.UsarGuante(bomba, empuje))
                continue;

            if (haciaBoss)
                proximoAtaqueBoss = Time.time + intervaloAtaquesBoss;
            else
                proximoAtaqueRival = Time.time + IntervaloAtaquesRival;

            estado = haciaBoss ? "Empujando una bomba hacia el Boss" : "Empujando una bomba hacia otra IA";
            return true;
        }

        return false;
    }

    private bool IntentarDireccionGuante(Vector3Int casilla, Vector3Int bomba, out Vector3Int empuje)
    {
        empuje = default;
        Vector3Int diferencia = bomba - casilla;
        int distanciaBomba = Manhattan(casilla, bomba);
        if (distanciaBomba == 0 || distanciaBomba > DistanciaMaximaParaUsarGuante ||
            (diferencia.x != 0 && diferencia.y != 0))
            return false;

        empuje = new Vector3Int(diferencia.x / distanciaBomba, diferencia.y / distanciaBomba, 0);
        for (Vector3Int paso = casilla + empuje; paso != bomba; paso += empuje)
        {
            if (!Libre(paso))
                return false;
        }

        return true;
    }
}
