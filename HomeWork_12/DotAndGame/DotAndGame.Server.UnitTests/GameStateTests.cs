using DotAndGame.Server;
using DotAndGame.Shared;

namespace DotAndGame.Server.UnitTests;

[TestClass]
public class GameStateTests
{
    [TestMethod]
    public void FirstPlayer_GetsFirstPaletteColor()
    {
        var state = new GameState();

        Player player = state.TryAddPlayer("Alex")!;

        Assert.AreEqual(GameState.Palette[0], player.Color);
        Assert.IsFalse(string.IsNullOrEmpty(player.Id));
        Assert.AreEqual("Alex", player.Name);
    }

    [TestMethod]
    public void TwoPlayers_GetDifferentColors()
    {
        var state = new GameState();

        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;

        Assert.AreNotEqual(alex.Color, maria.Color);
        Assert.AreNotEqual(alex.Id, maria.Id);
    }

    [TestMethod]
    public void AllActivePlayers_HaveUniqueColors_UntilPaletteIsExhausted()
    {
        var state = new GameState();

        var players = Enumerable.Range(0, GameState.Palette.Count)
            .Select(i => state.TryAddPlayer($"P{i}"))
            .ToList();

        Assert.IsTrue(players.All(p => p is not null));
        Assert.AreEqual(GameState.Palette.Count, players.Select(p => p!.Color).Distinct().Count());
        Assert.IsNull(state.TryAddPlayer("OneMore"));
    }

    [TestMethod]
    public void PlayerColor_IsKeptWhileOthersJoinAndLeave()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;

        state.RemovePlayer(maria.Id);
        state.TryAddPlayer("Ivan");

        Assert.AreEqual(alex.Color, state.Players.Single(p => p.Id == alex.Id).Color);
    }

    [TestMethod]
    public void Point_KeepsOwnerColor()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;

        GamePoint first = state.TryAddPoint(alex.Id, 0.25f, 0.40f)!;
        GamePoint second = state.TryAddPoint(maria.Id, 0.65f, 0.20f)!;

        Assert.AreEqual(alex.Color, first.Color);
        Assert.AreEqual(maria.Color, second.Color);
        Assert.AreEqual(alex.Color, state.Points[0].Color);
    }

    [TestMethod]
    public void Point_BelongsToPlayerWhoPlacedIt()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;

        state.TryAddPoint(alex.Id, 0.1f, 0.1f);
        state.TryAddPoint(maria.Id, 0.9f, 0.9f);

        Assert.AreEqual(alex.Id, state.Points[0].PlayerId);
        Assert.AreEqual(maria.Id, state.Points[1].PlayerId);
    }

    [TestMethod]
    public void Point_OfUnknownPlayer_IsRejected()
    {
        var state = new GameState();
        state.TryAddPlayer("Alex");

        Assert.IsNull(state.TryAddPoint("not-a-player", 0.5f, 0.5f));
        Assert.AreEqual(0, state.Points.Count);
    }

    [TestMethod]
    [DataRow(-0.1f, 0.5f)]
    [DataRow(1.1f, 0.5f)]
    [DataRow(0.5f, -0.1f)]
    [DataRow(0.5f, 1.1f)]
    [DataRow(float.NaN, 0.5f)]
    [DataRow(0.5f, float.PositiveInfinity)]
    public void Point_WithInvalidCoordinates_IsRejected(float x, float y)
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;

        Assert.IsNull(state.TryAddPoint(alex.Id, x, y));
        Assert.AreEqual(0, state.Points.Count);
    }

    [TestMethod]
    public void Points_RemainAfterOnePlayerDisconnects()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;
        state.TryAddPoint(alex.Id, 0.1f, 0.1f);
        state.TryAddPoint(maria.Id, 0.2f, 0.2f);

        state.RemovePlayer(alex.Id);

        Assert.AreEqual(1, state.Players.Count);
        Assert.AreEqual(maria.Id, state.Players[0].Id);
        Assert.AreEqual(2, state.Points.Count);
        Assert.AreEqual(alex.Color, state.Points.Single(p => p.PlayerId == alex.Id).Color);
    }

    [TestMethod]
    public void NewPlayer_ReceivesPointsOfDisconnectedPlayers()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;
        state.TryAddPoint(alex.Id, 0.1f, 0.1f);
        state.RemovePlayer(alex.Id);

        Player ivan = state.TryAddPlayer("Ivan")!;

        Assert.AreEqual(1, state.Points.Count);
        Assert.AreNotEqual(alex.Color, ivan.Color);
        Assert.AreNotEqual(maria.Color, ivan.Color);
    }

    [TestMethod]
    public void Points_AreCleared_WhenLastPlayerDisconnects()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        Player maria = state.TryAddPlayer("Maria")!;
        state.TryAddPoint(alex.Id, 0.1f, 0.1f);
        state.TryAddPoint(maria.Id, 0.2f, 0.2f);

        state.RemovePlayer(alex.Id);
        Assert.AreEqual(2, state.Points.Count);

        state.RemovePlayer(maria.Id);

        Assert.AreEqual(0, state.Players.Count);
        Assert.AreEqual(0, state.Points.Count);
    }

    [TestMethod]
    public void NewSession_StartsEmpty_AndColorsAreReset()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        state.TryAddPlayer("Maria");
        state.TryAddPoint(alex.Id, 0.5f, 0.5f);
        foreach (Player player in state.Players)
        {
            state.RemovePlayer(player.Id);
        }

        Player ivan = state.TryAddPlayer("Ivan")!;

        Assert.AreEqual(1, state.Players.Count);
        Assert.AreEqual(0, state.Points.Count);
        Assert.AreEqual(GameState.Palette[0], ivan.Color);
    }

    [TestMethod]
    public void RemovePlayer_Unknown_ReturnsFalse_AndKeepsState()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        state.TryAddPoint(alex.Id, 0.5f, 0.5f);

        Assert.IsFalse(state.RemovePlayer("unknown"));
        Assert.AreEqual(1, state.Points.Count);
    }

    [TestMethod]
    public void Snapshots_AreCopies()
    {
        var state = new GameState();
        Player alex = state.TryAddPlayer("Alex")!;
        state.TryAddPoint(alex.Id, 0.5f, 0.5f);

        state.Players[0].Name = "Hacked";
        state.Points[0].X = 0.99f;

        Assert.AreEqual("Alex", state.Players[0].Name);
        Assert.AreEqual(0.5f, state.Points[0].X);
    }
}
