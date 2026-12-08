namespace DotAndGame.Shared;

/// <summary>
/// Сетевое сообщение. Одна модель используется для всех типов сообщений,
/// каждое сообщение передаётся одной строкой JSON.
/// </summary>
public class GameMessage
{
    public string Type { get; set; } = string.Empty;

    public string? Name { get; set; }

    public string? PlayerId { get; set; }

    public string? Color { get; set; }

    public string? Text { get; set; }

    public float X { get; set; }

    public float Y { get; set; }

    public List<Player>? Players { get; set; }

    public List<GamePoint>? Points { get; set; }
}
