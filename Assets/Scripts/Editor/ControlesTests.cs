using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using D = ControlesJugador.Dispositivo;
using A = ControlesJugador.Accion;
using T = ControlesJugador.Tipo;

// Tarjeta: cambio de controles de mando
// Tests con mandos "de mentira" (no hace falta tener mandos conectados)
public class ControlesTests
{
    // ---------- mandos y teclado de mentira ----------
    private class FuenteFalsa : ControlesJugador.IFuente
    {
        public readonly List<D> conectados = new List<D>();
        public readonly Dictionary<D, Vector2> mover = new Dictionary<D, Vector2>();
        public readonly HashSet<KeyValuePair<D, A>> pulsado = new HashSet<KeyValuePair<D, A>>();
        public bool pausa, volver;

        public void Pulsar(D d, A a) { pulsado.Add(new KeyValuePair<D, A>(d, a)); }
        public void Soltar() { pulsado.Clear(); mover.Clear(); pausa = volver = false; }

        public Vector2 Movimiento(D d) { Vector2 v; return mover.TryGetValue(d, out v) ? v : Vector2.zero; }
        public bool Pulsado(D d, A a) { return pulsado.Contains(new KeyValuePair<D, A>(d, a)); }
        public bool PausaPulsada() { return pausa; }
        public bool VolverPulsado() { return volver; }
        public List<D> Conectados() { return new List<D>(conectados); }
        public int NumeroDeMando(D d)
        {
            int n = 0;
            foreach (D c in conectados)
            {
                if (c.tipo != T.Mando) continue;
                n++;
                if (c.Equals(d)) return n;
            }
            return 0;
        }
    }

    private static readonly D TecladoIzq = D.Teclado(T.TecladoIzquierda);
    private static readonly D TecladoDer = D.Teclado(T.TecladoDerecha);

    private FuenteFalsa fuente;
    private int humanosGuardados;
    private readonly List<Object> creados = new List<Object>();

    [SetUp]
    public void Preparar()
    {
        humanosGuardados = GameSettings.HumanPlayers;
        fuente = new FuenteFalsa();
        fuente.conectados.Add(TecladoIzq);
        fuente.conectados.Add(TecladoDer);
        ControlesJugador.Fuente = fuente;
        ControlesJugador.Limpiar();
    }

    [TearDown]
    public void Limpiar()
    {
        ControlesJugador.Fuente = null; // vuelve el teclado y los mandos de verdad
        ControlesJugador.Limpiar();
        GameSettings.HumanPlayers = humanosGuardados;
        foreach (Object o in creados)
            if (o != null) Object.DestroyImmediate(o);
        creados.Clear();
    }

    private D Mando(int id)
    {
        D m = D.Mando(id);
        fuente.conectados.Add(m);
        return m;
    }

    private static void ElegirComoEnElMenu(params D[] dispositivos)
    {
        SalaMandos sala = new SalaMandos(dispositivos.Length);
        foreach (D d in dispositivos)
            Assert.IsTrue(sala.Unirse(d));
        Assert.IsTrue(sala.Completa);

        ControlesJugador.Limpiar();
        for (int i = 0; i < sala.Plazas; i++)
            ControlesJugador.Asignar(i, sala.En(i));
        GameSettings.HumanPlayers = dispositivos.Length;
    }

    // =====================================================================
    // Tests de la tarjeta
    // =====================================================================

    [Test]
    public void TecladoYMando_ALaVez_SinControlarAlMismoPersonaje()
    {
        D mando = Mando(11);
        ElegirComoEnElMenu(TecladoIzq, mando); // J1 teclado, J2 mando

        fuente.mover[TecladoIzq] = Vector2.right;
        fuente.mover[mando] = Vector2.up;
        Assert.That(ControlesJugador.Movimiento(0), Is.EqualTo(Vector2.right), "J1 se mueve con el teclado");
        Assert.That(ControlesJugador.Movimiento(1), Is.EqualTo(Vector2.up), "J2 se mueve con el mando");

        fuente.Soltar();
        fuente.Pulsar(mando, A.Burbuja);
        Assert.IsTrue(ControlesJugador.BurbujaPulsada(1), "A del mando: burbuja de J2");
        Assert.IsFalse(ControlesJugador.BurbujaPulsada(0), "...y no de J1");

        fuente.Soltar();
        fuente.Pulsar(TecladoIzq, A.Burbuja);
        Assert.IsTrue(ControlesJugador.BurbujaPulsada(0), "Espacio: burbuja de J1");
        Assert.IsFalse(ControlesJugador.BurbujaPulsada(1), "...y no de J2");

        fuente.Soltar();
        fuente.mover[TecladoIzq] = Vector2.left;
        Assert.That(ControlesJugador.Movimiento(1), Is.EqualTo(Vector2.zero), "El teclado no mueve a J2");
    }

    [Test]
    public void ConUnMando_ElJ1JuegaSinTocarElTeclado()
    {
        D mando = Mando(5);
        GameSettings.HumanPlayers = 1; // aunque no pase por la pantalla de mandos

        fuente.mover[mando] = Vector2.left;
        Assert.That(ControlesJugador.Movimiento(0), Is.EqualTo(Vector2.left), "Moverse con el stick");

        fuente.Pulsar(mando, A.Burbuja);
        Assert.IsTrue(ControlesJugador.BurbujaPulsada(0), "A / ✕: burbuja");

        fuente.Soltar();
        fuente.Pulsar(mando, A.Soltar);
        Assert.IsTrue(ControlesJugador.SoltarPulsado(0), "B / ○: soltar el diamante");

        fuente.Soltar();
        fuente.pausa = true;
        Assert.IsTrue(ControlesJugador.PausaPulsada(), "Start: pausa");

        fuente.Soltar();
        fuente.volver = true;
        Assert.IsTrue(ControlesJugador.VolverPulsado(), "B en la pausa: seguir jugando");

        for (int j = 1; j < 4; j++)
            Assert.That(ControlesJugador.DispositivosDe(j), Is.Empty, "Los demás son IA");
    }

    [Test]
    public void ConUnMando_ElegidoEnElMenu_TambienFunciona()
    {
        D mando = Mando(5);
        ElegirComoEnElMenu(mando);

        fuente.Pulsar(mando, A.Burbuja);
        Assert.IsTrue(ControlesJugador.BurbujaPulsada(0));

        fuente.Soltar();
        fuente.Pulsar(TecladoIzq, A.Burbuja);
        Assert.IsFalse(ControlesJugador.BurbujaPulsada(0), "Eligió el mando: el teclado ya no le controla");
    }

    [Test]
    public void ConDosMandos_CadaJugadorJuegaConElSuyo()
    {
        D mandoA = Mando(5);
        D mandoB = Mando(8);
        ElegirComoEnElMenu(mandoB, mandoA); // J1 se unió con el mando B

        fuente.Pulsar(mandoA, A.Burbuja);
        Assert.IsFalse(ControlesJugador.BurbujaPulsada(0));
        Assert.IsTrue(ControlesJugador.BurbujaPulsada(1), "El mando A es de J2");

        fuente.Soltar();
        fuente.mover[mandoB] = Vector2.down;
        Assert.That(ControlesJugador.Movimiento(0), Is.EqualTo(Vector2.down), "El mando B es de J1");
        Assert.That(ControlesJugador.Movimiento(1), Is.EqualTo(Vector2.zero));
    }

    [Test]
    public void ConCuatroMandos_SePuedeJugarLosCuatro()
    {
        D[] mandos = { Mando(1), Mando(2), Mando(3), Mando(4) };
        ElegirComoEnElMenu(mandos);

        for (int k = 0; k < 4; k++)
        {
            fuente.Soltar();
            fuente.Pulsar(mandos[k], A.Burbuja);
            for (int j = 0; j < 4; j++)
                Assert.That(ControlesJugador.BurbujaPulsada(j), Is.EqualTo(j == k),
                    "El mando " + (k + 1) + " solo controla a J" + (k + 1));
        }
    }

    // ---------- pantalla "Pulsa A para unirte" ----------

    [Test]
    public void Sala_CadaUnoPulsaAYSeQuedaElSiguienteHueco()
    {
        D m1 = Mando(1), m2 = Mando(2);
        SalaMandos sala = new SalaMandos(3);

        Assert.IsTrue(sala.Unirse(m2));
        Assert.IsTrue(sala.Unirse(TecladoDer));
        Assert.IsFalse(sala.Unirse(m2), "Un mando no puede estar en dos huecos");
        Assert.IsFalse(sala.Completa);
        Assert.IsTrue(sala.Unirse(m1));

        Assert.That(sala.En(0), Is.EqualTo(m2), "J1 = el primero que pulsó");
        Assert.That(sala.En(1), Is.EqualTo(TecladoDer));
        Assert.That(sala.En(2), Is.EqualTo(m1));
        Assert.IsTrue(sala.Completa);
        Assert.IsFalse(sala.Unirse(TecladoIzq), "No caben más");
    }

    [Test]
    public void Sala_SePuedeCambiarDeMandoAntesDeEmpezar()
    {
        D m1 = Mando(1), m2 = Mando(2);
        SalaMandos sala = new SalaMandos(2);
        sala.Unirse(m1);
        sala.Unirse(m2);

        Assert.IsTrue(sala.Quitar(m1), "B / ○: me quito");
        Assert.IsFalse(sala.Completa);
        Assert.IsTrue(sala.Unirse(TecladoIzq), "y me uno con el teclado");
        Assert.That(sala.En(0), Is.EqualTo(TecladoIzq), "Vuelvo a mi hueco (el primero libre)");
        Assert.IsTrue(sala.Completa);
    }

    [Test]
    public void Sala_HastaCuatroMandos()
    {
        SalaMandos sala = new SalaMandos(4);
        for (int i = 1; i <= 4; i++)
            Assert.IsTrue(sala.Unirse(Mando(i)));
        Assert.IsTrue(sala.Completa);
        Assert.IsFalse(sala.Unirse(Mando(5)), "El quinto mando no entra");
        Assert.That(new SalaMandos(9).Plazas, Is.EqualTo(4));
    }

    // ---------- sin pasar por el menú ----------

    [Test]
    public void SinElegir_ConVariosJugadores_SeRepartenPorOrden()
    {
        D m1 = Mando(1), m2 = Mando(2);
        GameSettings.HumanPlayers = 4;

        Assert.That(ControlesJugador.DispositivosDe(0), Is.EqualTo(new List<D> { TecladoIzq }));
        Assert.That(ControlesJugador.DispositivosDe(1), Is.EqualTo(new List<D> { TecladoDer }));
        Assert.That(ControlesJugador.DispositivosDe(2), Is.EqualTo(new List<D> { m1 }));
        Assert.That(ControlesJugador.DispositivosDe(3), Is.EqualTo(new List<D> { m2 }));
    }

    [Test]
    public void Stick_EnDiagonal_SoloUnaDireccion()
    {
        Assert.That(ControlesJugador.UnaDireccion(new Vector2(0.9f, 0.4f)), Is.EqualTo(Vector2.right));
        Assert.That(ControlesJugador.UnaDireccion(new Vector2(-0.3f, -0.8f)), Is.EqualTo(Vector2.down));
        Assert.That(ControlesJugador.UnaDireccion(new Vector2(0.2f, 0.1f)), Is.EqualTo(Vector2.zero), "Zona muerta");
    }

    // ---------- el personaje obedece solo a su jugador ----------

    [Test]
    public void EnLaPartida_ElPersonajeSoloObedeceASuJugador()
    {
        D mando = Mando(7);
        ElegirComoEnElMenu(TecladoIzq, mando);

        GameObject obj = new GameObject("Jugador2_Test");
        creados.Add(obj);
        PlayerMovement mov = obj.AddComponent<PlayerMovement>();
        mov.controls = PlayerMovement.ControlScheme.WASD; // da igual: manda ControlesJugador
        typeof(PlayerMovement).GetField("indiceJugador", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(mov, 1); // es el J2
        FieldInfo entrada = typeof(PlayerMovement).GetField("movementInput", BindingFlags.NonPublic | BindingFlags.Instance);
        MethodInfo update = typeof(PlayerMovement).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance);

        fuente.mover[TecladoIzq] = Vector2.right; // WASD es de J1
        update.Invoke(mov, null);
        Assert.That((Vector2)entrada.GetValue(mov), Is.EqualTo(Vector2.zero), "WASD no mueve al J2");

        fuente.mover[mando] = Vector2.up;
        update.Invoke(mov, null);
        Assert.That((Vector2)entrada.GetValue(mov), Is.EqualTo(Vector2.up), "Su mando sí");
    }

    // ---------- escenas montadas ----------

    [TestCase("Assets/Scenes/Tablero.unity")]
    [TestCase("Assets/Scenes/TableroAD.unity")]
    [TestCase("Assets/Scenes/TableroBoss.unity")]
    public void EnLasEscenas_LosJugadoresUsanElSistemaNuevo(string ruta)
    {
        ConEscena(ruta, escena =>
        {
            int n = 0;
            foreach (GameObject raiz in escena.GetRootGameObjects())
            {
                foreach (PlayerMovement m in raiz.GetComponentsInChildren<PlayerMovement>(true))
                {
                    n++;
                    Assert.That(m.controls, Is.Not.EqualTo(PlayerMovement.ControlScheme.InputActions),
                        escena.name + "/" + m.name + ": Controls no puede ser InputActions");
                }
            }
            Assert.That(n, Is.EqualTo(4), escena.name + ": tiene que haber 4 jugadores");
        });
    }

    [Test]
    public void EnElMenu_EstaLaPantallaDeMandos()
    {
        ConEscena("Assets/Scenes/Menu inicio.unity", escena =>
        {
            MenuInicio menu = null;
            foreach (GameObject raiz in escena.GetRootGameObjects())
                if (menu == null) menu = raiz.GetComponentInChildren<MenuInicio>(true);
            Assert.IsNotNull(menu, "Falta MenuInicio");

            Object panel = new SerializedObject(menu).FindProperty("panelMandos").objectReferenceValue;
            Assert.IsNotNull(panel, "MenuManager: falta arrastrar el Panel Mandos");

            SerializedObject datos = new SerializedObject(panel);
            foreach (string campo in new[] { "hueco", "iconoMando", "iconoTecladoWASD", "iconoTecladoFlechas",
                                             "botonA", "botonCruz", "fuente" })
                Assert.IsNotNull(datos.FindProperty(campo).objectReferenceValue, "Panel Mandos: falta " + campo);
        });
    }

    private static void ConEscena(string ruta, System.Action<Scene> comprobar)
    {
        Scene escena = SceneManager.GetSceneByPath(ruta);
        bool abierta = false;
        if (!escena.isLoaded)
        {
            escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive);
            abierta = true;
        }
        try { comprobar(escena); }
        finally { if (abierta) EditorSceneManager.CloseScene(escena, true); }
    }
}
