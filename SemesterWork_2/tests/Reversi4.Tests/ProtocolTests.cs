using Reversi4.Shared;

namespace Reversi4.Tests;

[TestClass]
public class ProtocolTests
{
    [TestMethod]
    public void Join_RoundTrip()
    {
        var sent = new Message { Type = MessageType.Join, Nickname = "Осень", Email = "autumn@kfu.ru" };
        Message got = Message.FromLine(sent.ToLine());
        Assert.AreEqual(MessageType.Join, got.Type);
        Assert.AreEqual("Осень", got.Nickname);
        Assert.AreEqual("autumn@kfu.ru", got.Email);
    }

    [TestMethod]
    public void Move_RoundTrip_EvenWithZeroRowAndCol()
    {
        Message got = Message.FromLine(new Message { Type = MessageType.Move, Row = 0, Col = 5 }.ToLine());
        Assert.AreEqual(0, got.Row);
        Assert.AreEqual(5, got.Col);
    }

    [TestMethod]
    public void GameState_RoundTrip_KeepsBoard()
    {
        var game = new Reversi4Game();
        var sent = new Message { Type = MessageType.GameState, Board = game.Board, CurrentPlayer = 3 };
        Message got = Message.FromLine(sent.ToLine());
        Assert.AreEqual(3, got.CurrentPlayer);
        Assert.AreEqual(8, got.Board!.Length);
        Assert.AreEqual(4, got.Board[4][3]);
    }

    [TestMethod]
    public void PlayerList_RoundTrip()
    {
        var players = new List<PlayerInfo> { new PlayerInfo { Number = 2, Nickname = "Аня", Email = "a@mail.ru" } };
        Message got = Message.FromLine(new Message { Type = MessageType.PlayerList, Players = players }.ToLine());
        Assert.AreEqual(1, got.Players!.Count);
        Assert.AreEqual("Аня", got.Players[0].Nickname);
        Assert.AreEqual(2, got.Players[0].Number);
    }

    [TestMethod]
    public void JsonFormat_IsShortAndTypeIsAWord()
    {
        string json = new Message { Type = MessageType.Move, Row = 2, Col = 4 }.ToJson();
        Assert.AreEqual("{\"Type\":\"Move\",\"Row\":2,\"Col\":4}", json);
    }

    [TestMethod]
    public void BrokenLine_Throws()
    {
        Assert.ThrowsException<FormatException>(() => Message.FromLine("это не base64!"));
        Assert.ThrowsException<System.Security.Cryptography.CryptographicException>(
            () => Message.FromLine(Convert.ToBase64String(new byte[48])));
    }
}
