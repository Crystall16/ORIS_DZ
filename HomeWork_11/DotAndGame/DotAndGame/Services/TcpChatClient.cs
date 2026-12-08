using System.Net.Sockets;

namespace DotAndGame.Services;

/// <summary>
/// Предоставляет методы подключения к TCP-серверу,
/// отправки и получения текстовых сообщений.
/// </summary>
public sealed class TcpChatClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private bool _disposed;

    /// <summary>
    /// Возникает при получении сообщения от сервера.
    /// </summary>
    public event Action<string>? MessageReceived;

    /// <summary>
    /// Возникает, когда соединение с сервером потеряно
    /// (сервер остановлен или сетевая ошибка).
    /// Не вызывается при закрытии соединения самим клиентом.
    /// </summary>
    public event Action<string>? ConnectionLost;

    /// <summary>
    /// Подключается к серверу и передаёт имя пользователя.
    /// </summary>
    /// <param name="host">Адрес сервера.</param>
    /// <param name="port">TCP-порт сервера.</param>
    /// <param name="userName">Имя пользователя.</param>
    public async Task ConnectAsync(
        string host,
        int port,
        string userName)
    {
        if (_client is not null)
        {
            throw new InvalidOperationException(
                "Клиент уже подключён.");
        }

        var client = new TcpClient();

        try
        {
            using var timeout = new CancellationTokenSource(
                TimeSpan.FromSeconds(5));
            await client.ConnectAsync(host, port, timeout.Token);

            NetworkStream stream = client.GetStream();
            var reader = new StreamReader(stream);
            var writer = new StreamWriter(stream)
            {
                AutoFlush = true
            };

            _client = client;
            _reader = reader;
            _writer = writer;

            // Первое сообщение — имя пользователя.
            await writer.WriteLineAsync(userName);

            // Ожидаем сообщения независимо от UI.
            _ = ReceiveMessagesAsync(reader);
        }
        catch (OperationCanceledException)
        {
            Dispose();
            client.Dispose();
            throw new TimeoutException(
                "Сервер не отвечает. Проверьте адрес и порт.");
        }
        catch
        {
            Dispose();
            client.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Отправляет текстовое сообщение серверу.
    /// </summary>
    public async Task SendMessageAsync(string message)
    {
        if (_writer is null)
        {
            throw new InvalidOperationException(
                "Нет подключения к серверу.");
        }

        await _writer.WriteLineAsync(message);
    }

    /// <summary>
    /// Непрерывно получает сообщения от сервера.
    /// </summary>
    private async Task ReceiveMessagesAsync(StreamReader reader)
    {
        string? reason = null;

        try
        {
            while (true)
            {
                string? message = await reader.ReadLineAsync();

                if (message is null)
                {
                    reason = "Сервер закрыл соединение.";
                    break;
                }

                MessageReceived?.Invoke(message);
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

    /// <summary>
    /// Закрывает TCP-соединение.
    /// </summary>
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
