using System.Net.Sockets;
using DotAndGame.Shared;

namespace DotAndGame.Services;

/// <summary>
/// Сетевой клиент игры: подключение, отправка JSON-сообщений
/// и получение сообщений сервера. Не зависит от интерфейса.
/// </summary>
public sealed class TcpGameClient : IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private bool _disposed;

    /// <summary>
    /// Возникает при получении сообщения от сервера.
    /// </summary>
    public event Action<GameMessage>? MessageReceived;

    /// <summary>
    /// Возникает, когда соединение с сервером потеряно.
    /// Не вызывается при закрытии соединения самим клиентом.
    /// </summary>
    public event Action<string>? ConnectionLost;

    /// <summary>
    /// Подключается к серверу и отправляет сообщение Join с именем игрока.
    /// </summary>
    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (_client is not null)
        {
            throw new InvalidOperationException("Клиент уже подключён.");
        }

        var client = new TcpClient();

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await client.ConnectAsync(host, port, timeout.Token);

            NetworkStream stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream) { AutoFlush = true };

            _client = client;
            _reader = reader;
            _writer = writer;

            await SendAsync(new GameMessage
            {
                Type = MessageTypes.Join,
                Name = userName
            });

            _ = ReceiveMessagesAsync(reader);
        }
        catch (OperationCanceledException)
        {
            Dispose();
            client.Dispose();
            throw new TimeoutException("Сервер не отвечает. Проверьте адрес и порт.");
        }
        catch
        {
            Dispose();
            client.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Отправляет серверу запрос на добавление точки.
    /// Координаты относительные, от 0 до 1.
    /// </summary>
    public Task SendPointAsync(float x, float y)
    {
        return SendAsync(new GameMessage
        {
            Type = MessageTypes.PlacePoint,
            X = x,
            Y = y
        });
    }

    private async Task SendAsync(GameMessage message)
    {
        if (_writer is null)
        {
            throw new InvalidOperationException("Нет подключения к серверу.");
        }

        string json = GameMessageSerializer.Serialize(message);

        await _writeLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(json);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task ReceiveMessagesAsync(StreamReader reader)
    {
        string? reason = null;

        try
        {
            while (true)
            {
                string? line = await reader.ReadLineAsync();

                if (line is null)
                {
                    reason = "Сервер закрыл соединение.";
                    break;
                }

                GameMessage? message = GameMessageSerializer.TryDeserialize(line);

                if (message is not null)
                {
                    MessageReceived?.Invoke(message);
                }
            }
        }
        catch (IOException)
        {
            reason = "Соединение с сервером прервано.";
        }
        catch (ObjectDisposedException)
        {
            // Соединение закрыто пользователем.
        }

        if (reason is not null && !_disposed)
        {
            ConnectionLost?.Invoke(reason);
        }
    }

    public void Dispose()
    {
        _disposed = true;

        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Dispose();

        _reader = null;
        _writer = null;
        _client = null;
    }
}
