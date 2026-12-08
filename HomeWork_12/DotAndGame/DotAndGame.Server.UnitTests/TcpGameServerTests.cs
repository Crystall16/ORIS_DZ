using System.Net.Sockets;
using DotAndGame.Server;
using DotAndGame.Shared;

namespace DotAndGame.Server.UnitTests;

/// <summary>
/// Проверка протокола на настоящих TCP-соединениях (4 одновременных клиента).
/// </summary>
[TestClass]
public class TcpGameServerTests
{
    private TcpGameServer _server = null!;
    private CancellationTokenSource _cts = null!;
    private readonly List<TestClient> _clients = new();

    [TestInitialize]
    public void Start()
    {
        _server = new TcpGameServer(0);
        _server.Start();
        _cts = new CancellationTokenSource();
        _ = _server.AcceptLoopAsync(_cts.Token);
    }

    [TestCleanup]
    public void Stop()
    {
        foreach (TestClient client in _clients)
        {
            client.Dispose();
        }

        _cts.Cancel();
        _server.Stop();
    }

    [TestMethod]
    public async Task FourClients_SeeEachOther_AndSharePoints()
    {
        string[] names = ["Alex", "Maria", "Ivan", "Olga"];
        var clients = new List<TestClient>();

        foreach (string name in names)
        {
            clients.Add(await Connect(name));
        }

        // Последний клиент получил Joined и GameState со всеми четырьмя игроками.
        GameMessage state = await clients[3].WaitFor(MessageTypes.GameState);
        Assert.AreEqual(4, state.Players!.Count);
        Assert.AreEqual(4, state.Players.Select(p => p.Color).Distinct().Count());

        // Первый клиент получил обновлённый список из 4 игроков.
        GameMessage players = await clients[0].WaitFor(
            MessageTypes.Players,
            m => m.Players!.Count == 4);
        CollectionAssert.AreEquivalent(names, players.Players!.Select(p => p.Name).ToArray());

        // Точка Maria видна всем четырём клиентам её цветом.
        GameMessage joined = await clients[1].WaitFor(MessageTypes.Joined);
        string mariaId = joined.PlayerId!;
        string mariaColor = joined.Color!;
        await clients[1].Send(new GameMessage { Type = MessageTypes.PlacePoint, X = 0.25f, Y = 0.4f });

        foreach (TestClient client in clients)
        {
            GameMessage added = await client.WaitFor(MessageTypes.PointAdded);
            Assert.AreEqual(mariaId, added.PlayerId);
            Assert.AreEqual(mariaColor, added.Color);
            Assert.AreEqual(0.25f, added.X);
            Assert.AreEqual(0.4f, added.Y);
        }
    }

    [TestMethod]
    public async Task ClientCannotPlacePoint_WithoutJoining_OrWithBadCoordinates()
    {
        TestClient anonymous = new(_server.Port);
        _clients.Add(anonymous);
        await anonymous.Send(new GameMessage { Type = MessageTypes.PlacePoint, X = 0.5f, Y = 0.5f });

        TestClient alex = await Connect("Alex");
        await alex.Send(new GameMessage { Type = MessageTypes.PlacePoint, X = 5f, Y = 0.5f });
        await alex.Send(new GameMessage { Type = MessageTypes.PlacePoint, X = 0.1f, Y = 0.2f });

        GameMessage added = await alex.WaitFor(MessageTypes.PointAdded);
        Assert.AreEqual(0.1f, added.X);
    }

    [TestMethod]
    public async Task NewClient_ReceivesExistingPoints_InGameState()
    {
        TestClient alex = await Connect("Alex");
        TestClient maria = await Connect("Maria");
        await alex.Send(new GameMessage { Type = MessageTypes.PlacePoint, X = 0.3f, Y = 0.3f });
        await maria.WaitFor(MessageTypes.PointAdded);
        alex.Dispose();
        await Task.Delay(300);

        TestClient ivan = await Connect("Ivan");

        GameMessage state = await ivan.WaitFor(MessageTypes.GameState);
        Assert.AreEqual(1, state.Points!.Count);
        Assert.AreEqual(2, state.Players!.Count);
    }

    [TestMethod]
    public async Task Field_IsCleared_AfterLastPlayerLeaves()
    {
        TestClient alex = await Connect("Alex");
        await alex.Send(new GameMessage { Type = MessageTypes.PlacePoint, X = 0.3f, Y = 0.3f });
        await alex.WaitFor(MessageTypes.PointAdded);
        alex.Dispose();
        await Task.Delay(300);

        TestClient ivan = await Connect("Ivan");

        GameMessage state = await ivan.WaitFor(MessageTypes.GameState);
        Assert.AreEqual(0, state.Points!.Count);
        Assert.AreEqual(1, state.Players!.Count);
    }

    [TestMethod]
    public async Task SeventhPlayer_IsRejected_WithError()
    {
        for (int i = 0; i < GameState.Palette.Count; i++)
        {
            await Connect($"P{i}");
        }

        TestClient extra = new(_server.Port);
        _clients.Add(extra);
        await extra.Send(new GameMessage { Type = MessageTypes.Join, Name = "Extra" });

        GameMessage error = await extra.WaitFor(MessageTypes.Error);
        StringAssert.Contains(error.Text, "максимум");
    }

    private async Task<TestClient> Connect(string name)
    {
        var client = new TestClient(_server.Port);
        _clients.Add(client);
        await client.Send(new GameMessage { Type = MessageTypes.Join, Name = name });
        await client.WaitFor(MessageTypes.GameState);
        return client;
    }
}

internal sealed class TestClient : IDisposable
{
    private readonly TcpClient _tcp = new();
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly List<GameMessage> _received = new();

    public TestClient(int port)
    {
        _tcp.Connect("127.0.0.1", port);
        _reader = new StreamReader(_tcp.GetStream());
        _writer = new StreamWriter(_tcp.GetStream()) { AutoFlush = true };
    }

    public Task Send(GameMessage message)
        => _writer.WriteLineAsync(GameMessageSerializer.Serialize(message));

    /// <summary>
    /// Ждёт сообщение нужного типа (все уже полученные сообщения
    /// просматриваются повторно, чтобы тест не зависел от порядка ожиданий).
    /// </summary>
    public async Task<GameMessage> WaitFor(string type, Func<GameMessage, bool>? predicate = null)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        while (true)
        {
            GameMessage? found = _received.FirstOrDefault(
                m => m.Type == type && (predicate?.Invoke(m) ?? true));

            if (found is not null)
            {
                return found;
            }

            string? line = await _reader.ReadLineAsync(timeout.Token);

            if (line is null)
            {
                Assert.Fail($"Соединение закрыто, сообщение {type} не получено.");
            }

            _received.Add(GameMessageSerializer.TryDeserialize(line!)!);
        }
    }

    public void Dispose() => _tcp.Dispose();
}
