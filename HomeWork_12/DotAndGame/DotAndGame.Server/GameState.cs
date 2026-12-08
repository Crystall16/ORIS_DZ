using DotAndGame.Shared;

namespace DotAndGame.Server;

/// <summary>
/// Состояние игры: активные игроки и поставленные точки.
/// Не зависит от TCP-соединений, поэтому легко тестируется.
/// </summary>
public sealed class GameState
{
    /// <summary>
    /// Палитра цветов игроков.
    /// </summary>
    public static IReadOnlyList<string> Palette { get; } = new[]
    {
        "#E74C3C", // красный
        "#3498DB", // синий
        "#2ECC71", // зелёный
        "#9B59B6", // фиолетовый
        "#F39C12", // оранжевый
        "#1ABC9C"  // бирюзовый
    };

    private readonly object _lock = new();
    private readonly List<Player> _players = new();
    private readonly List<GamePoint> _points = new();

    /// <summary>
    /// Копия списка активных игроков.
    /// </summary>
    public IReadOnlyList<Player> Players
    {
        get
        {
            lock (_lock)
            {
                return _players.Select(Clone).ToList();
            }
        }
    }

    /// <summary>
    /// Копия списка точек (включая точки вышедших игроков).
    /// </summary>
    public IReadOnlyList<GamePoint> Points
    {
        get
        {
            lock (_lock)
            {
                return _points.Select(Clone).ToList();
            }
        }
    }

    /// <summary>
    /// Добавляет игрока и назначает ему цвет.
    /// </summary>
    /// <returns>
    /// Нового игрока или null, если все цвета палитры заняты.
    /// </returns>
    public Player? TryAddPlayer(string name)
    {
        lock (_lock)
        {
            string? color = PickColor();

            if (color is null)
            {
                return null;
            }

            var player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Color = color
            };

            _players.Add(player);
            return Clone(player);
        }
    }

    /// <summary>
    /// Удаляет игрока из списка активных. Его точки остаются на поле.
    /// Когда уходит последний игрок, поле и назначенные цвета сбрасываются.
    /// </summary>
    /// <returns>True, если игрок был в списке.</returns>
    public bool RemovePlayer(string playerId)
    {
        lock (_lock)
        {
            int removed = _players.RemoveAll(p => p.Id == playerId);

            if (removed == 0)
            {
                return false;
            }

            if (_players.Count == 0)
            {
                _points.Clear();
            }

            return true;
        }
    }

    /// <summary>
    /// Добавляет точку активного игрока. Цвет точки берётся у игрока
    /// в момент создания.
    /// </summary>
    /// <returns>
    /// Созданную точку или null, если координаты некорректны
    /// либо игрок не подключён.
    /// </returns>
    public GamePoint? TryAddPoint(string playerId, float x, float y)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) ||
            x < 0 || x > 1 || y < 0 || y > 1)
        {
            return null;
        }

        lock (_lock)
        {
            Player? player = _players.FirstOrDefault(p => p.Id == playerId);

            if (player is null)
            {
                return null;
            }

            var point = new GamePoint
            {
                X = x,
                Y = y,
                PlayerId = player.Id,
                Color = player.Color
            };

            _points.Add(point);
            return Clone(point);
        }
    }

    // Предпочитаем цвет, которого нет ни у активных игроков,
    // ни у уже стоящих на поле точек; иначе любой цвет,
    // не занятый активными игроками.
    private string? PickColor()
    {
        var active = _players.Select(p => p.Color).ToHashSet();
        var onField = _points.Select(p => p.Color).ToHashSet();

        return Palette.FirstOrDefault(c => !active.Contains(c) && !onField.Contains(c))
            ?? Palette.FirstOrDefault(c => !active.Contains(c));
    }

    private static Player Clone(Player p)
        => new() { Id = p.Id, Name = p.Name, Color = p.Color };

    private static GamePoint Clone(GamePoint p)
        => new() { X = p.X, Y = p.Y, PlayerId = p.PlayerId, Color = p.Color };
}
