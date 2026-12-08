using Reversi4.Shared;

namespace Reversi4.Tests;

[TestClass]
public class GameTests
{
    /// <summary>Игра с пустой доской, в которую мы сами ставим нужные фишки.</summary>
    private static Reversi4Game EmptyGame(params (int row, int col, int player)[] discs)
    {
        var game = new Reversi4Game();
        foreach (int[] row in game.Board) Array.Clear(row);
        foreach (var (r, c, p) in discs) game.Board[r][c] = p;
        return game;
    }

    [TestMethod]
    public void StartPosition_HasOneDiscOfEachPlayerInCenter()
    {
        var game = new Reversi4Game();
        Assert.AreEqual(1, game.Board[3][3]);
        Assert.AreEqual(2, game.Board[3][4]);
        Assert.AreEqual(3, game.Board[4][4]);
        Assert.AreEqual(4, game.Board[4][3]);
        Assert.AreEqual(1, game.CurrentPlayer);
    }

    [TestMethod]
    public void Capture_FlipsDiscsOfOtherPlayers()
    {
        // ряд: наша фишка, чужая (2), чужая (3), пустая клетка — ставим в неё
        var game = EmptyGame((0, 0, 1), (0, 1, 2), (0, 2, 3));
        Assert.IsNull(game.MakeMove(1, 0, 3));
        Assert.AreEqual(1, game.Board[0][1]);
        Assert.AreEqual(1, game.Board[0][2]);
    }

    [TestMethod]
    public void Capture_IsMandatoryWhenPossible()
    {
        var game = EmptyGame((0, 0, 1), (0, 1, 2), (5, 5, 2));
        Assert.IsNotNull(game.MakeMove(1, 5, 4)); // рядом с фишкой, но есть ход с захватом
        Assert.IsNull(game.MakeMove(1, 0, 2));
    }

    [TestMethod]
    public void WithoutCapture_CanPlaceOnlyNextToAnotherDisc()
    {
        var game = EmptyGame((3, 3, 2));
        Assert.IsNotNull(game.MakeMove(1, 0, 0));  // далеко от фишек
        Assert.IsNull(game.MakeMove(1, 2, 2));     // рядом по диагонали
    }

    [TestMethod]
    public void Turns_GoInCircle_AndWrongTurnIsRejected()
    {
        var game = new Reversi4Game();
        Assert.IsNotNull(game.MakeMove(2, 2, 3));  // ходит игрок 1, а не 2
        var order = new List<int>();
        for (int i = 0; i < 5; i++)
        {
            order.Add(game.CurrentPlayer);
            PlayAnyMove(game);
        }
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 1 }, order);
    }

    [TestMethod]
    public void FullBoard_EndsGame_AndMostDiscsWins()
    {
        var game = EmptyGame();
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                game.Board[r][c] = 4;
        game.Board[0][0] = 0;
        Assert.IsNull(game.MakeMove(1, 0, 0));
        Assert.IsTrue(game.IsFinished);
        Assert.AreEqual(4, game.GetWinner());
    }

    [TestMethod]
    public void RandomGame_Lasts60Moves()
    {
        var game = new Reversi4Game();
        int moves = 0;
        while (!game.IsFinished)
        {
            PlayAnyMove(game);
            moves++;
        }
        Assert.AreEqual(60, moves);  // 64 клетки минус 4 стартовые фишки
    }

    /// <summary>Сходить в первую подходящую клетку за текущего игрока.</summary>
    public static void PlayAnyMove(Reversi4Game game)
    {
        for (int r = 0; r < 8; r++)
            for (int c = 0; c < 8; c++)
                if (game.IsLegalMove(r, c, game.CurrentPlayer))
                {
                    game.MakeMove(game.CurrentPlayer, r, c);
                    return;
                }
        Assert.Fail("Нет допустимых ходов");
    }
}
