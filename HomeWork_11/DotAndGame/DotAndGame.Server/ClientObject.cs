using System.Net.Sockets;

namespace DotAndGame.Server;

/// <summary>
/// Обрабатывает одно подключение клиента.
/// </summary>
public sealed class ClientObject
{
    private readonly TcpClient _client;
    private readonly ServerObject _server; // объект сервера
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public string Id { get; } = Guid.NewGuid().ToString();

    public ClientObject(TcpClient tcpClient, ServerObject serverObject)
    {
        _client = tcpClient;
        _server = serverObject;

        // получаем NetworkStream для взаимодействия с клиентом
        NetworkStream stream = _client.GetStream();
        // создаем StreamReader для чтения данных
        _reader = new StreamReader(stream);
        // создаем StreamWriter для отправки данных
        _writer = new StreamWriter(stream) { AutoFlush = true };
    }

    public async Task ProcessAsync()
    {
        string? userName = null;

        try
        {
            // получаем имя пользователя
            userName = await _reader.ReadLineAsync();

            if (string.IsNullOrWhiteSpace(userName))
            {
                return;
            }

            string message = $"{userName} вошел в чат";
            Console.WriteLine(message);
            await _server.BroadcastMessageAsync(message, Id);

            // получаем сообщения от клиента, пока он не отключится
            while ((message = (await _reader.ReadLineAsync())!) is not null)
            {
                message = $"{userName}: {message}";
                Console.WriteLine(message);
                await _server.BroadcastMessageAsync(message, Id);
            }
        }
        catch (Exception ex) when (
            ex is IOException or ObjectDisposedException or SocketException)
        {
            // соединение разорвано
        }
        finally
        {
            // клиент отключился: убираем его из списка и закрываем ресурсы
            _server.RemoveConnection(Id);

            if (!string.IsNullOrWhiteSpace(userName))
            {
                string message = $"{userName} покинул чат";
                Console.WriteLine(message);
                await _server.BroadcastMessageAsync(message, Id);
            }
        }
    }

    // отправка сообщения клиенту (записи разных задач не перемешиваются)
    public async Task SendAsync(string message)
    {
        await _writeLock.WaitAsync();

        try
        {
            await _writer.WriteLineAsync(message);
        }
        catch (Exception ex) when (
            ex is IOException or ObjectDisposedException or SocketException)
        {
            // клиент уже отключился: его удалит собственный ProcessAsync
        }
        finally
        {
            _writeLock.Release();
        }
    }

    // закрытие подключения
    public void Close()
    {
        _writer.Close();
        _reader.Close();
        _client.Close();
    }
}
