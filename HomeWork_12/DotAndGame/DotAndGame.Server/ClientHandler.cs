using System.Net.Sockets;
using System.Threading.Channels;
using DotAndGame.Shared;

namespace DotAndGame.Server;

/// <summary>
/// Обслуживает одно TCP-подключение: читает сообщения клиента
/// и отправляет ему сообщения из очереди.
/// </summary>
public sealed class ClientHandler
{
    private const int MaxNameLength = 24;

    private readonly TcpClient _tcpClient;
    private readonly TcpGameServer _server;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly Channel<string> _outgoing = Channel.CreateUnbounded<string>();

    public ClientHandler(TcpClient tcpClient, TcpGameServer server)
    {
        _tcpClient = tcpClient;
        _server = server;

        NetworkStream stream = tcpClient.GetStream();
        _reader = new StreamReader(stream);
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    /// <summary>
    /// Игрок этого соединения; задаётся сервером после сообщения Join.
    /// Идентификатор игрока определяется только по соединению.
    /// </summary>
    public Player? Player { get; internal set; }

    /// <summary>
    /// Ставит сообщение в очередь отправки (не блокирует вызывающего).
    /// </summary>
    public void Enqueue(GameMessage message)
    {
        _outgoing.Writer.TryWrite(GameMessageSerializer.Serialize(message));
    }

    public async Task RunAsync()
    {
        Task writeTask = WriteLoopAsync();

        try
        {
            await ReadLoopAsync();
        }
        catch (Exception ex) when (
            ex is IOException or ObjectDisposedException or SocketException)
        {
            // соединение разорвано
        }
        finally
        {
            _server.Leave(this);
            _outgoing.Writer.TryComplete();
            await writeTask;
            Close();
        }
    }

    private async Task ReadLoopAsync()
    {
        string? line;

        while ((line = await _reader.ReadLineAsync()) is not null)
        {
            GameMessage? message = GameMessageSerializer.TryDeserialize(line);

            if (message is null)
            {
                continue;
            }

            switch (message.Type)
            {
                case MessageTypes.Join when Player is null:
                    if (!HandleJoin(message))
                    {
                        return;
                    }

                    break;

                case MessageTypes.PlacePoint:
                    _server.PlacePoint(this, message.X, message.Y);
                    break;
            }
        }
    }

    private bool HandleJoin(GameMessage message)
    {
        string name = message.Name?.Trim() ?? string.Empty;

        if (name.Length == 0)
        {
            Enqueue(new GameMessage
            {
                Type = MessageTypes.Error,
                Text = "Имя игрока не может быть пустым."
            });
            return false;
        }

        if (name.Length > MaxNameLength)
        {
            name = name[..MaxNameLength];
        }

        if (!_server.Join(this, name))
        {
            return false;
        }

        Console.WriteLine($"{Player!.Name} подключился ({Player.Color})");
        return true;
    }

    private async Task WriteLoopAsync()
    {
        try
        {
            await foreach (string json in _outgoing.Reader.ReadAllAsync())
            {
                await _writer.WriteLineAsync(json);
            }
        }
        catch (Exception ex) when (
            ex is IOException or ObjectDisposedException or SocketException)
        {
            // клиент отключился: чтение завершится само
        }
    }

    public void Close()
    {
        _tcpClient.Close();
    }
}
