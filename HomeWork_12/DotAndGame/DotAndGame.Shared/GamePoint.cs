namespace DotAndGame.Shared;

/// <summary>
/// Точка на игровом поле. Координаты относительные, от 0 до 1.
/// </summary>
public class GamePoint
{
    public float X { get; set; }

    public float Y { get; set; }

    public string PlayerId { get; set; } = string.Empty;

    /// <summary>
    /// Цвет точки (цвет владельца на момент создания), назначается сервером.
    /// </summary>
    public string Color { get; set; } = string.Empty;
}
