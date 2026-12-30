using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public static class ControlesJugador
{
    public enum Tipo { Ninguno, TecladoIzquierda, TecladoDerecha, Mando }

    public enum Accion { Burbuja, Soltar, Unirse, Salir }

    [System.Serializable]
    public struct Dispositivo : System.IEquatable<Dispositivo>
    {
        public Tipo tipo;
        public int idMando; // deviceId del mando (solo si tipo = Mando)

        public static Dispositivo Teclado(Tipo t)
        {
            return new Dispositivo { tipo = t, idMando = -1 };
        }

        public static Dispositivo Mando(int id)
        {
            return new Dispositivo { tipo = Tipo.Mando, idMando = id };
        }

        public bool Vacio { get { return tipo == Tipo.Ninguno; } }

        public bool Equals(Dispositivo otro)
        {
            if (tipo != otro.tipo) return false;
            return tipo != Tipo.Mando || idMando == otro.idMando;
        }

        public override bool Equals(object obj) { return obj is Dispositivo d && Equals(d); }
        public override int GetHashCode() { return ((int)tipo * 397) ^ (tipo == Tipo.Mando ? idMando : 0); }
        public override string ToString() { return Nombre(this); }
    }

    // ---------- de dónde se leen las teclas y botones ----------

    // La real lee el teclado y los mandos. Los tests ponen una falsa.
    public interface IFuente
    {
        Vector2 Movimiento(Dispositivo d);
        bool Pulsado(Dispositivo d, Accion a);
        bool PausaPulsada();
        bool VolverPulsado();
        List<Dispositivo> Conectados();
        int NumeroDeMando(Dispositivo d); // 1, 2, 3... (para enseñarlo en pantalla)
    }

    private static IFuente fuente;

    public static IFuente Fuente
    {
        get { return fuente ?? (fuente = new FuenteReal()); }
        set { fuente = value; }
    }

    // ---------- quién tiene qué ----------

    private static readonly Dispositivo[] asignados = new Dispositivo[GameSettings.MaxPlayers];

    // true cuando ya se eligieron los mandos en el menú
    public static bool Elegidos { get; private set; }

    public static void Asignar(int jugador, Dispositivo d)
    {
        if (jugador < 0 || jugador >= asignados.Length)
            return;

        asignados[jugador] = d;
        Elegidos = true;
    }

    public static void Limpiar()
    {
        for (int i = 0; i < asignados.Length; i++)
            asignados[i] = default(Dispositivo);
        Elegidos = false;
    }

    public static Dispositivo AsignadoA(int jugador)
    {
        return jugador >= 0 && jugador < asignados.Length ? asignados[jugador] : default(Dispositivo);
    }

    // Dispositivos con los que se controla al jugador
    public static List<Dispositivo> DispositivosDe(int jugador)
    {
        List<Dispositivo> lista = new List<Dispositivo>();
        if (jugador < 0 || jugador >= GameSettings.MaxPlayers)
            return lista;

        if (Elegidos)
        {
            if (!asignados[jugador].Vacio)
                lista.Add(asignados[jugador]);
            return lista;
        }

        // Sin elegir en el menú: por orden
        List<Dispositivo> conectados = Fuente.Conectados();
        List<Dispositivo> mandos = conectados.FindAll(d => d.tipo == Tipo.Mando);

        if (GameSettings.HumanPlayers <= 1)
        {
            if (jugador == 0)
                lista.AddRange(conectados); // jugando solo: teclado entero y cualquier mando
            return lista;
        }

        if (jugador == 0)
            lista.Add(Dispositivo.Teclado(Tipo.TecladoIzquierda));
        else if (jugador == 1)
            lista.Add(Dispositivo.Teclado(Tipo.TecladoDerecha));
        else if (jugador - 2 < mandos.Count)
            lista.Add(mandos[jugador - 2]);

        return lista;
    }

    // ---------- lo que usan los scripts del juego ----------

    // Dirección (solo una: arriba, abajo, izquierda o derecha) o cero
    public static Vector2 Movimiento(int jugador)
    {
        Vector2 mejor = Vector2.zero;
        foreach (Dispositivo d in DispositivosDe(jugador))
        {
            Vector2 v = Fuente.Movimiento(d);
            if (v.sqrMagnitude > mejor.sqrMagnitude)
                mejor = v;
        }
        return mejor;
    }

    public static bool BurbujaPulsada(int jugador)
    {
        return AlgunoPulsa(jugador, Accion.Burbuja);
    }

    public static bool SoltarPulsado(int jugador)
    {
        return AlgunoPulsa(jugador, Accion.Soltar);
    }

    // Esc en el teclado o Start/Options en cualquier mando
    public static bool PausaPulsada()
    {
        return Fuente.PausaPulsada();
    }

    // B/○ en cualquier mando (para volver en los menús y salir de la pausa)
    public static bool VolverPulsado()
    {
        return Fuente.VolverPulsado();
    }

    private static bool AlgunoPulsa(int jugador, Accion a)
    {
        foreach (Dispositivo d in DispositivosDe(jugador))
        {
            if (Fuente.Pulsado(d, a))
                return true;
        }
        return false;
    }

    // Texto para enseñar en pantalla
    public static string Nombre(Dispositivo d)
    {
        switch (d.tipo)
        {
            case Tipo.TecladoIzquierda: return "Teclado WASD";
            case Tipo.TecladoDerecha: return "Teclado flechas";
            case Tipo.Mando:
                int n = Fuente.NumeroDeMando(d);
                return n > 0 ? "Mando " + n : "Mando";
            default: return "—";
        }
    }

    // Convierte el stick en una sola dirección (como un tablero por casillas)
    public static Vector2 UnaDireccion(Vector2 v, float zonaMuerta = 0.5f)
    {
        if (v.magnitude <= zonaMuerta)
            return Vector2.zero;

        if (Mathf.Abs(v.x) >= Mathf.Abs(v.y))
            return new Vector2(Mathf.Sign(v.x), 0f);

        return new Vector2(0f, Mathf.Sign(v.y));
    }

    // =====================================================================
    // Fuente real: teclado y mandos de verdad
    // =====================================================================
    private class FuenteReal : IFuente
    {
        public Vector2 Movimiento(Dispositivo d)
        {
            if (d.tipo == Tipo.Mando)
            {
                Gamepad mando = MandoDe(d);
                if (mando == null)
                    return Vector2.zero;
                return UnaDireccion(mando.leftStick.ReadValue() + mando.dpad.ReadValue());
            }

            Keyboard k = Keyboard.current;
            if (k == null)
                return Vector2.zero;

            Vector2 dir = Vector2.zero;
            if (d.tipo == Tipo.TecladoIzquierda)
            {
                if (k.wKey.isPressed) dir.y += 1;
                if (k.sKey.isPressed) dir.y -= 1;
                if (k.dKey.isPressed) dir.x += 1;
                if (k.aKey.isPressed) dir.x -= 1;
            }
            else if (d.tipo == Tipo.TecladoDerecha)
            {
                if (k.upArrowKey.isPressed) dir.y += 1;
                if (k.downArrowKey.isPressed) dir.y -= 1;
                if (k.rightArrowKey.isPressed) dir.x += 1;
                if (k.leftArrowKey.isPressed) dir.x -= 1;
            }
            return UnaDireccion(dir);
        }

        public bool Pulsado(Dispositivo d, Accion a)
        {
            bool unirOBurbuja = a == Accion.Burbuja || a == Accion.Unirse;

            if (d.tipo == Tipo.Mando)
            {
                Gamepad mando = MandoDe(d);
                if (mando == null)
                    return false;
                return unirOBurbuja ? mando.buttonSouth.wasPressedThisFrame
                                    : mando.buttonEast.wasPressedThisFrame;
            }

            Keyboard k = Keyboard.current;
            if (k == null)
                return false;

            if (d.tipo == Tipo.TecladoIzquierda)
                return unirOBurbuja ? k.spaceKey.wasPressedThisFrame : k.qKey.wasPressedThisFrame;

            if (d.tipo == Tipo.TecladoDerecha)
                return unirOBurbuja
                    ? k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame
                    : k.rightCtrlKey.wasPressedThisFrame || k.rightShiftKey.wasPressedThisFrame;

            return false;
        }

        public bool PausaPulsada()
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                return true;

            foreach (Gamepad m in Gamepad.all)
                if (m.startButton.wasPressedThisFrame)
                    return true;

            return false;
        }

        public bool VolverPulsado()
        {
            foreach (Gamepad m in Gamepad.all)
                if (m.buttonEast.wasPressedThisFrame)
                    return true;

            return false;
        }

        public List<Dispositivo> Conectados()
        {
            List<Dispositivo> lista = new List<Dispositivo>();
            if (Keyboard.current != null)
            {
                lista.Add(Dispositivo.Teclado(Tipo.TecladoIzquierda));
                lista.Add(Dispositivo.Teclado(Tipo.TecladoDerecha));
            }
            foreach (Gamepad m in Gamepad.all)
                lista.Add(Dispositivo.Mando(m.deviceId));
            return lista;
        }

        public int NumeroDeMando(Dispositivo d)
        {
            for (int i = 0; i < Gamepad.all.Count; i++)
                if (Gamepad.all[i].deviceId == d.idMando)
                    return i + 1;
            return 0;
        }

        private static Gamepad MandoDe(Dispositivo d)
        {
            return InputSystem.GetDeviceById(d.idMando) as Gamepad;
        }
    }
}
