using System.Net;
using System.Net.Sockets;
using DotAndGame.Shared;

namespace DotAndGame.Server;

/// <summary>
/// Принимает TCP-подключения, хранит состояние игры и рассылает события.
/// </summary>
/// <remarks>
/// Изменение состояния и постановка сообщений в очереди клиентов выполняются
/// под одной блокировкой, поэтому каждый клиент получает события в том же
/// порядке, в котором они применены к состоянию. Сами сетевые записи
/// выполняет ClientHandler вне блокировки.
/// </remarks>
public sealed class TcpGameServer
{
    private readonly TcpListener _listener;
    private readonly GameState _state = new();
    private readonly List<ClientHandler> _clients = new();
    private readonly object _sync = new();

    public TcpGameServer(int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
    }

    /// <summary>
    /// Порт, на котором сервер принимает подключения (после запуска).
    /// </summary>
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>
    /// Начинает прослушивание порта.
    /// </summary>
    public void Start()
    {
        _listener.Start();
        Console.WriteLine($"Сервер запущен на порту {Port}. Ожидание подключений...");
    }

    /// <summary>
    /// Запускает сервер и принимает подключения до отмены токена.
    /// </summary>
    public async Task ListenAsync(CancellationToken cancellationToken = default)
    {
        Start();
        await AcceptLoopAsync(cancellationToken);
    }

    /// <summary>
    /// Принимает подключения (после Start) до отмены токена,
    /// затем останавливает сервер.
    /// </summary>
    public async Task AcceptLoopAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient tcpClient =
                    await _listener.AcceptTcpClientAsync(cancellationToken);

                var handler = new ClientHandler(tcpClient, this);
                _ = Task.Run(handler.RunAsync, CancellationToken.None);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Сервер останавливается...");
        }
        catch (Exception ex) when (
            ex is ObjectDisposedException or SocketException)
        {
            // прослушивание остановлено
        }
        finally
        {
            Stop();
        }
    }

    /// <summary>
    /// Останавливает приём подключений и закрывает все соединения.
    /// </summary>
    public void Stop()
    {
        _listener.Stop();

        ClientHandler[] clients;

        lock (_sync)
        {
            clients = _clients.ToArray();
        }

        foreach (ClientHandler client in clients)
        {
            client.Close();
        }
    }

    /// <summary>
    /// Регистрирует игрока: отправляет ему его данные и снимок состояния,
    /// остальным — обновлённый список игроков.
    /// </summary>
    /// <returns>False, если игрок не принят (нет свободных цветов).</returns>
    internal bool Join(ClientHandler client, string name)
    {
        lock (_sync)
        {
            Player? player = _state.TryAddPlayer(name);

            if (player is null)
            {
                client.Enqueue(new GameMessage
                {
                    Type = MessageTypes.Error,
                    Text = $"Игра заполнена: максимум {GameState.Palette.Count} игроков."
                });
                return false;
            }

            client.Player = player;
            _clients.Add(client);

            client.Enqueue(new GameMessage
            {
                Type = MessageTypes.Joined,
                PlayerId = player.Id,
                Name = player.Name,
                Color = player.Color
            });

            client.Enqueue(new GameMessage
            {
                Type = MessageTypes.GameState,
                Players = _state.Players.ToList(),
                Points = _state.Points.ToList()
            });

            BroadcastPlayersExcept(client);
            return true;
        }
    }

    /// <summary>
    /// Ставит точку от имени игрока этого соединения
    /// и рассылает её всем, включая отправителя.
    /// </summary>
    internal void PlacePoint(ClientHandler client, float x, float y)
    {
        lock (_sync)
        {
            if (client.Player is null)
            {
                return;
            }

            GamePoint? point = _state.TryAddPoint(client.Player.Id, x, y);

            if (point is null)
            {
                return;
            }

            var message = new GameMessage
            {
                Type = MessageTypes.PointAdded,
                PlayerId = point.PlayerId,
                X = point.X,
                Y = point.Y,
                Color = point.Color
            };

            foreach (ClientHandler other in _clients)
            {
                other.Enqueue(message);
            }
        }
    }

    /// <summary>
    /// Убирает отключившегося клиента и сообщает остальным новый список игроков.
    /// </summary>
    internal void Leave(ClientHandler client)
    {
        lock (_sync)
        {
            if (client.Player is null || !_clients.Remove(client))
            {
                return;
            }

            _state.RemovePlayer(client.Player.Id);
            Console.WriteLine($"{client.Player.Name} отключился. Игроков: {_clients.Count}");
            BroadcastPlayersExcept(client);
        }
    }

    // Вызывается под _sync.
    private void BroadcastPlayersExcept(ClientHandler excluded)
    {
        var message = new GameMessage
        {
            Type = MessageTypes.Players,
            Players = _state.Players.ToList()
        };

        foreach (ClientHandler other in _clients)
        {
            if (other != excluded)
            {
                other.Enqueue(message);
            }
        }
    }
}
