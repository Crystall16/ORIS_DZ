using System.Net;
using System.Net.Sockets;
using Reversi4.Server;
using Reversi4.Shared;

namespace Reversi4.Tests;

/// <summary>Сквозные тесты: настоящий сервер и 4 простых клиента (без интерфейса).</summary>
[TestClass]
public class GameServerTests
{
    /// <summary>Маленький тестовый клиент: подключается, отправляет и читает сообщения.</summary>
    private class TestClient
    {
        private readonly TcpClient _tcp = new TcpClient();
        private StreamReader _reader = null!;
        private StreamWriter _writer = null!;
        public string Nickname;
        public int Number;
        public Message? GameOver;
        public int GameStates;

        public TestClient(string nickname) { Nickname = nickname; }

        public async Task ConnectAsync(int port)
        {
            await _tcp.ConnectAsync(IPAddress.Loopback, port);
            _reader = new StreamReader(_tcp.GetStream());
            _writer = new StreamWriter(_tcp.GetStream()) { AutoFlush = true };
            await SendAsync(new Message { Type = MessageType.Join, Nickname = Nickname, Email = Nickname + "@test.ru" });
        }

        /// <summary>Читает сообщения, пока не придёт сообщение нужного типа.</summary>
        public async Task<Message> WaitForAsync(MessageType type)
        {
            Message? m;
            do { m = await ReceiveAsync(); } while (m != null && m.Type != type);
            return m!;
        }

        public Task SendAsync(Message m) => _writer.WriteLineAsync(m.ToLine());

        public async Task<Message?> ReceiveAsync()
        {
            string? line = await _reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(10));
            return line == null ? null : Message.FromLine(line);
        }

        /// <summary>Играет до сообщения GameOver: в свой ход ходит в первую допустимую клетку.</summary>
        public async Task PlayAsync()
        {
            while (GameOver == null)
            {
                Message? m = await ReceiveAsync();
                if (m == null) return;
                if (m.Type == MessageType.PlayerList)
                    Number = m.Players!.First(p => p.Nickname == Nickname).Number;
                if (m.Type == MessageType.GameOver)
                    GameOver = m;
                if (m.Type == MessageType.GameState)
                {
                    GameStates++;
                    if (m.CurrentPlayer == Number) await MoveAsync(m);
                }
            }
        }

        private async Task MoveAsync(Message state)
        {
            var game = new Reversi4Game { Board = state.Board!, CurrentPlayer = Number };
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++)
                    if (game.IsLegalMove(r, c, Number))
                    {
                        await SendAsync(new Message { Type = MessageType.Move, Row = r, Col = c });
                        return;
                    }
        }

        public void Close() => _tcp.Close();
    }

    private static TcpListener StartServer()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        _ = new GameRoom().RunAsync(listener);
        return listener;
    }

    [TestMethod]
    public async Task FourPlayers_PlayWholeGame_AllGetSameWinnerMessage()
    {
        var listener = StartServer();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var clients = new[] { "Anna", "Boris", "Vera", "Gleb" }.Select(n => new TestClient(n)).ToList();

        foreach (var c in clients) await c.ConnectAsync(port);
        await Task.WhenAll(clients.Select(c => c.PlayAsync()));

        foreach (var c in clients)
        {
            Assert.IsNotNull(c.GameOver);
            Assert.AreEqual(clients[0].GameOver!.Text, c.GameOver!.Text);
            Assert.AreEqual(61, c.GameStates);   // стартовое состояние + 60 ходов
        }
        Assert.IsTrue(clients[0].GameOver!.Text!.Contains("Победил") || clients[0].GameOver!.Text == "Ничья!");

        foreach (var c in clients) c.Close();
        listener.Stop();
    }

    [TestMethod]
    public async Task FifthPlayer_GetsError()
    {
        var listener = StartServer();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var clients = new[] { "Anna", "Boris", "Vera", "Gleb" }.Select(n => new TestClient(n)).ToList();
        foreach (var c in clients) await c.ConnectAsync(port);
        await clients[3].WaitForAsync(MessageType.GameState);   // все 4 уже вошли, игра началась

        var fifth = new TestClient("Dima");
        await fifth.ConnectAsync(port);
        Message? answer = await fifth.ReceiveAsync();
        Assert.AreEqual(MessageType.Error, answer!.Type);

        foreach (var c in clients) c.Close();
        fifth.Close();
        listener.Stop();
    }

    [TestMethod]
    public async Task PlayerLeavesDuringGame_OthersGetGameOver()
    {
        var listener = StartServer();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var clients = new[] { "Anna", "Boris", "Vera", "Gleb" }.Select(n => new TestClient(n)).ToList();
        foreach (var c in clients) await c.ConnectAsync(port);

        // ждём начала игры у Vera, потом Gleb уходит
        await clients[2].WaitForAsync(MessageType.GameState);
        clients[3].Close();

        Message m = await clients[2].WaitForAsync(MessageType.GameOver);
        Assert.IsTrue(m.Text!.Contains("Gleb"));
        Assert.AreEqual("", m.Winner ?? "");

        foreach (var c in clients) c.Close();
        listener.Stop();
    }

    [TestMethod]
    public async Task DuplicateNickname_GetsError()
    {
        var listener = StartServer();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var first = new TestClient("Anna");
        await first.ConnectAsync(port);
        await first.WaitForAsync(MessageType.PlayerList);       // Anna уже вошла
        var second = new TestClient("anna");
        await second.ConnectAsync(port);
        Assert.AreEqual(MessageType.Error, (await second.ReceiveAsync())!.Type);
        first.Close();
        second.Close();
        listener.Stop();
    }
}
