using UnityEngine;

public static class GameSettings
{
    public enum GameMode
    {
        Clasico,
        AsaltoDiamante,
        BossVolcan
    }

    public enum PlayerColor
    {
        Rojo,
        Amarillo,
        Azul,
        Verde
    }

    public const int MaxPlayers = 4;

    public static GameMode SelectedMode = GameMode.Clasico;

    public static bool SettingsChosen = false;

    public static int HumanPlayers = 1;

    public static int AIPlayers
    {
        get { return MaxPlayers - HumanPlayers; }
    }

    public static PlayerColor[] PlayerColors = new PlayerColor[MaxPlayers];

    public static Color ToUnityColor(PlayerColor color)
    {
        switch (color)
        {
            case PlayerColor.Rojo: return new Color(1f, 0.2f, 0.2f);
            case PlayerColor.Amarillo: return new Color(1f, 0.85f, 0f);
            case PlayerColor.Azul: return new Color(0.2f, 0.4f, 1f);
            default: return new Color(0.2f, 0.8f, 0.2f);
        }
    }

    // Nombre de cada personaje (tarjeta #054)
    public static string NombrePersonaje(PlayerColor color)
    {
        switch (color)
        {
            case PlayerColor.Rojo: return "Flami";
            case PlayerColor.Amarillo: return "Chispi";
            case PlayerColor.Azul: return "Gotti";
            default: return "Broti";
        }
    }

    // Color para escribir el nombre sobre fondo claro (el amarillo puro casi no se lee)
    public static Color ColorTexto(PlayerColor color)
    {
        if (color == PlayerColor.Amarillo)
            return new Color(0.95f, 0.6f, 0.05f);
        return ToUnityColor(color);
    }

    // Color del jugador (si no se eligio en el menu: J1 rojo, J2 amarillo, J3 azul, J4 verde)
    public static PlayerColor ColorDe(int jugador)
    {
        return SettingsChosen ? PlayerColors[jugador] : (PlayerColor)(jugador % MaxPlayers);
    }
}