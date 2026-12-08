namespace DotAndGame.Shared;

/// <summary>
/// Подключённый игрок.
/// </summary>
public class Player
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Цвет игрока в формате #RRGGBB, назначается сервером.
    /// </summary>
    public string Color { get; set; } = string.Empty;
}
