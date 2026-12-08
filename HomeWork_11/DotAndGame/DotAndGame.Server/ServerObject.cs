using System.Net;
using System.Net.Sockets;

namespace DotAndGame.Server;

/// <summary>
/// Принимает подключения и рассылает сообщения подключённым клиентам.
/// </summary>
public sealed class ServerObject
{
    private readonly TcpListener _tcpListener; // сервер для прослушивания
    private readonly List<ClientObject> _clients = new(); // все подключения
    private readonly object _clientsLock = new();

    public ServerObject(int port)
    {
        _tcpListener = new TcpListener(IPAddress.Any, port);
    }

    // прослушивание входящих подключений
    public async Task ListenAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _tcpListener.Start();
            Console.WriteLine("Сервер запущен. Ожидание подключений...");

            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient tcpClient =
                    await _tcpListener.AcceptTcpClientAsync(cancellationToken);

                var clientObject = new ClientObject(tcpClient, this);

                lock (_clientsLock)
                {
                    _clients.Add(clientObject);
                }

                _ = Task.Run(clientObject.ProcessAsync, CancellationToken.None);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Сервер останавливается...");
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
        finally
        {
            Disconnect();
        }
    }

    // получаем по id закрытое подключение и удаляем его из списка
    public void RemoveConnection(string id)
    {
        ClientObject? client;

        lock (_clientsLock)
        {
            client = _clients.FirstOrDefault(c => c.Id == id);

            if (client is not null)
            {
                _clients.Remove(client);
            }
        }

        client?.Close();
    }

    // трансляция сообщения подключенным клиентам
    public async Task BroadcastMessageAsync(string message, string id)
    {
        ClientObject[] recipients;

        lock (_clientsLock)
        {
            recipients = _clients.Where(c => c.Id != id).ToArray();
        }

        foreach (ClientObject client in recipients)
        {
            await client.SendAsync(message);
        }
    }

    // отключение всех клиентов
    private void Disconnect()
    {
        ClientObject[] clients;

        lock (_clientsLock)
        {
            clients = _clients.ToArray();
            _clients.Clear();
        }

        foreach (ClientObject client in clients)
        {
            client.Close();
        }

        _tcpListener.Stop();
    }
}
