namespace DotAndGame.Shared;

/// <summary>
/// Значения поля GameMessage.Type.
/// </summary>
public static class MessageTypes
{
    /// <summary>Клиент → сервер: вход в игру (Name).</summary>
    public const string Join = "Join";

    /// <summary>Клиент → сервер: поставить точку (X, Y).</summary>
    public const string PlacePoint = "PlacePoint";

    /// <summary>Сервер → клиент: идентификатор и цвет самого игрока (PlayerId, Name, Color).</summary>
    public const string Joined = "Joined";

    /// <summary>Сервер → клиенты: актуальный список игроков (Players).</summary>
    public const string Players = "Players";

    /// <summary>Сервер → клиенты: новая точка (PlayerId, X, Y, Color).</summary>
    public const string PointAdded = "PointAdded";

    /// <summary>Сервер → новый клиент: текущее состояние игры (Players, Points).</summary>
    public const string GameState = "GameState";

    /// <summary>Сервер → клиент: отказ с пояснением (Text).</summary>
    public const string Error = "Error";
}
