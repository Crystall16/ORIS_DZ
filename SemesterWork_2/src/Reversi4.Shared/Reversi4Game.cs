namespace Reversi4.Shared;

/// <summary>
/// Правила Реверси на 4 игроков. Игроки пронумерованы 1..4 (чёрные, белые, красные, синие).
/// В клетке доски лежит 0 (пусто) или номер игрока, чья там фишка.
///
/// Правила:
/// 1. Ходят по кругу: 1 → 2 → 3 → 4 → 1.
/// 2. Если есть ход, который переворачивает чужие фишки, — ходить нужно именно так.
/// 3. Если таких ходов нет — можно поставить фишку в любую пустую клетку рядом с другой фишкой.
/// 4. Когда вся доска заполнена, побеждает тот, у кого больше фишек.
/// </summary>
public class Reversi4Game
{
    public const int Size = 8;

    /// <summary>Доска: Board[строка][столбец].</summary>
    public int[][] Board { get; set; }

    /// <summary>Номер игрока, чей сейчас ход.</summary>
    public int CurrentPlayer { get; set; } = 1;

    /// <summary>true, когда доска заполнена.</summary>
    public bool IsFinished { get; private set; }

    public Reversi4Game()
    {
        // пустая доска 8x8
        Board = new int[Size][];
        for (int r = 0; r < Size; r++)
            Board[r] = new int[Size];

        // в центре по одной фишке каждого игрока
        Board[3][3] = 1;
        Board[3][4] = 2;
        Board[4][4] = 3;
        Board[4][3] = 4;
    }

    /// <summary>Сколько фишек игрока лежит на доске.</summary>
    public int CountDiscs(int player)
    {
        int count = 0;
        foreach (int[] row in Board)
            foreach (int cell in row)
                if (cell == player) count++;
        return count;
    }

    /// <summary>Номер победителя (у кого больше всех фишек) или 0, если ничья.</summary>
    public int GetWinner()
    {
        int best = 0;
        int winner = 0;
        for (int player = 1; player <= 4; player++)
        {
            int discs = CountDiscs(player);
            if (discs > best)
            {
                best = discs;
                winner = player;
            }
            else if (discs == best)
            {
                winner = 0; // у нескольких игроков поровну — ничья
            }
        }
        return winner;
    }

    /// <summary>
    /// Какие фишки перевернутся, если игрок поставит фишку в (row, col).
    /// Идём от клетки в 8 направлениях: если подряд идут чужие фишки и за ними — своя, то чужие переворачиваются.
    /// </summary>
    public List<(int Row, int Col)> GetFlips(int row, int col, int player)
    {
        var result = new List<(int Row, int Col)>();
        if (!IsInside(row, col) || Board[row][col] != 0)
            return result;

        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;

                var line = new List<(int Row, int Col)>();
                int r = row + dr;
                int c = col + dc;
                while (IsInside(r, c) && Board[r][c] != 0 && Board[r][c] != player)
                {
                    line.Add((r, c));
                    r += dr;
                    c += dc;
                }
                // ряд чужих фишек закрыт нашей фишкой — значит, он наш
                if (line.Count > 0 && IsInside(r, c) && Board[r][c] == player)
                    result.AddRange(line);
            }
        }
        return result;
    }

    /// <summary>Есть ли у игрока хотя бы один ход с захватом.</summary>
    public bool HasCaptureMove(int player)
    {
        for (int r = 0; r < Size; r++)
            for (int c = 0; c < Size; c++)
                if (GetFlips(r, c, player).Count > 0)
                    return true;
        return false;
    }

    /// <summary>Можно ли игроку поставить фишку в эту клетку (по правилам 2 и 3).</summary>
    public bool IsLegalMove(int row, int col, int player)
    {
        if (IsFinished || !IsInside(row, col) || Board[row][col] != 0)
            return false;

        if (HasCaptureMove(player))
            return GetFlips(row, col, player).Count > 0;

        return HasNeighbour(row, col);
    }

    /// <summary>
    /// Сделать ход. Возвращает null, если ход принят, иначе — текст ошибки.
    /// </summary>
    public string? MakeMove(int player, int row, int col)
    {
        if (IsFinished) return "Игра уже окончена.";
        if (player != CurrentPlayer) return "Сейчас не ваш ход.";
        if (!IsInside(row, col)) return "Такой клетки нет.";
        if (Board[row][col] != 0) return "Клетка уже занята.";
        if (!IsLegalMove(row, col, player))
        {
            return HasCaptureMove(player)
                ? "Нужно ходить так, чтобы перевернуть чужие фишки."
                : "Фишку можно ставить только рядом с другой фишкой.";
        }

        // ставим фишку и переворачиваем захваченные
        var flips = GetFlips(row, col, player);
        Board[row][col] = player;
        foreach (var (r, c) in flips)
            Board[r][c] = player;

        if (IsBoardFull())
            IsFinished = true;
        else
            CurrentPlayer = player % 4 + 1; // после 4-го снова 1-й

        return null;
    }

    private bool IsBoardFull()
    {
        foreach (int[] row in Board)
            foreach (int cell in row)
                if (cell == 0) return false;
        return true;
    }

    /// <summary>Есть ли рядом с клеткой (в том числе по диагонали) хоть одна фишка.</summary>
    private bool HasNeighbour(int row, int col)
    {
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
                if ((dr != 0 || dc != 0) && IsInside(row + dr, col + dc) && Board[row + dr][col + dc] != 0)
                    return true;
        return false;
    }

    private static bool IsInside(int row, int col) => row >= 0 && row < Size && col >= 0 && col < Size;
}
