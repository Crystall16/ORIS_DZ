using System.Net.Sockets;
using Reversi4.Shared;

namespace Reversi4.Server;

/// <summary>
/// Единственная игровая комната на 4 игроков: принимает подключения, ведёт игру и рассылает сообщения.
/// Все изменения общих данных (список игроков, игра) делаются внутри lock (_lock),
/// потому что каждый клиент обслуживается в своей задаче, и они работают одновременно.
/// </summary>
public class GameRoom
{
    /// <summary>Один подключённый игрок.</summary>
    private class Player
    {
        public int Number;                          // номер 1..4
        public string Nickname = "";
        public string Email = "";
        public TcpClient Tcp = null!;
        public StreamWriter Writer = null!;
    }

    private readonly object _lock = new();
    private readonly List<Player> _players = new();
    private Reversi4Game? _game;                    // null, пока игра не началась

    /// <summary>Ждёт новые подключения и для каждого запускает отдельную задачу HandleClientAsync.</summary>
    public async Task RunAsync(TcpListener listener)
    {
        try
        {
            while (true)
            {
                TcpClient tcp = await listener.AcceptTcpClientAsync();
                _ = Task.Run(() => HandleClientAsync(tcp));
            }
        }
        catch (Exception)
        {
            // listener остановили — выходим из цикла
        }
    }

    /// <summary>Читает сообщения одного клиента, пока он не отключится.</summary>
    private async Task HandleClientAsync(TcpClient tcp)
    {
        Player? player = null;
        try
        {
            StreamReader reader = new StreamReader(tcp.GetStream());
            StreamWriter writer = new StreamWriter(tcp.GetStream()) { AutoFlush = true };

            while (true)
            {
                string? line = await reader.ReadLineAsync();
                if (line == null) break;                       // клиент закрыл соединение

                Message message = Message.FromLine(line);
                if (message.Type == MessageType.Join && player == null)
                {
                    player = Join(tcp, writer, message);
                    if (player == null) break;                 // вход отклонён
                }
                else if (message.Type == MessageType.Move && player != null)
                {
                    HandleMove(player, message);
                }
                else
                {
                    Send(writer, new Message { Type = MessageType.Error, Text = "Неожиданное сообщение." });
                }
            }
        }
        catch (Exception)
        {
            // обрыв связи или испорченное сообщение — просто отключаем клиента
        }
        finally
        {
            if (player != null) Leave(player);
            tcp.Close();
        }
    }

    /// <summary>Вход в игру. Возвращает игрока или null, если войти нельзя (клиенту уйдёт Error).</summary>
    private Player? Join(TcpClient tcp, StreamWriter writer, Message message)
    {
        string nickname = (message.Nickname ?? "").Trim();
        string email = (message.Email ?? "").Trim();

        lock (_lock)
        {
            string? error = null;
            if (nickname.Length < 2 || nickname.Length > 20)
                error = "Никнейм должен быть от 2 до 20 символов.";
            else if (!email.Contains('@') || email.Length > 100)
                error = "Введите корректную почту.";
            else if (_players.Count >= 4)
                error = "В комнате уже 4 игрока.";
            else if (_players.Any(p => p.Nickname.ToLower() == nickname.ToLower()))
                error = "Такой никнейм уже занят.";

            if (error != null)
            {
                Send(writer, new Message { Type = MessageType.Error, Text = error });
                return null;
            }

            // берём первый свободный номер 1..4
            int number = 1;
            while (_players.Any(p => p.Number == number)) number++;

            Player player = new Player { Number = number, Nickname = nickname, Email = email, Tcp = tcp, Writer = writer };
            _players.Add(player);
            Console.WriteLine($"Вошёл {nickname} ({email}), номер {number}. Игроков: {_players.Count}/4");

            Broadcast(MakePlayerList());

            if (_players.Count == 4)
            {
                _game = new Reversi4Game();
                Console.WriteLine("Все 4 игрока на месте — игра началась.");
                Broadcast(MakeGameState());
            }
            return player;
        }
    }

    /// <summary>Обработка хода игрока.</summary>
    private void HandleMove(Player player, Message message)
    {
        lock (_lock)
        {
            if (_game == null)
            {
                Send(player.Writer, new Message { Type = MessageType.Error, Text = "Игра ещё не началась." });
                return;
            }

            string? error = _game.MakeMove(player.Number, message.Row, message.Col);
            if (error != null)
            {
                Send(player.Writer, new Message { Type = MessageType.Error, Text = error });
                return;
            }

            Console.WriteLine($"Ход: {player.Nickname} → ({message.Row}, {message.Col})");
            Broadcast(MakeGameState());

            if (_game.IsFinished)
            {
                int winner = _game.GetWinner();
                if (winner == 0)
                {
                    EndGame("", "Ничья!");
                }
                else
                {
                    Player winnerPlayer = _players.First(p => p.Number == winner);
                    EndGame(winnerPlayer.Nickname, $"Победил {winnerPlayer.Nickname}! Фишек: {_game.CountDiscs(winner)}.");
                }
            }
        }
    }

    /// <summary>Игрок отключился. В лобби просто обновляем список, во время игры — игра прерывается.</summary>
    private void Leave(Player player)
    {
        lock (_lock)
        {
            if (!_players.Remove(player)) return;   // уже удалён (игра закончилась)
            Console.WriteLine($"Вышел {player.Nickname}");

            if (_game != null)
                EndGame("", $"Игрок {player.Nickname} отключился — игра прервана.");
            else
                Broadcast(MakePlayerList());
        }
    }

    /// <summary>Отправить всем GameOver, закрыть соединения и освободить комнату для новой игры.</summary>
    private void EndGame(string winner, string text)
    {
        Console.WriteLine("Игра окончена: " + text);
        Broadcast(new Message { Type = MessageType.GameOver, Winner = winner, Text = text });

        List<Player> all = _players.ToList();
        _players.Clear();
        _game = null;
        foreach (Player p in all)
            p.Tcp.Close();
    }

    // ----- сборка сообщений и отправка -----

    private Message MakePlayerList()
    {
        var infos = _players
            .OrderBy(p => p.Number)
            .Select(p => new PlayerInfo { Number = p.Number, Nickname = p.Nickname, Email = p.Email })
            .ToList();
        return new Message { Type = MessageType.PlayerList, Players = infos };
    }

    private Message MakeGameState() =>
        new Message { Type = MessageType.GameState, Board = _game!.Board, CurrentPlayer = _game.CurrentPlayer };

    /// <summary>Отправить сообщение всем игрокам в комнате.</summary>
    private void Broadcast(Message message)
    {
        foreach (Player p in _players.ToList())
            Send(p.Writer, message);
    }

    /// <summary>Отправить одну строку одному клиенту. Ошибку записи игнорируем: обрыв заметит цикл чтения.</summary>
    private static void Send(StreamWriter writer, Message message)
    {
        try
        {
            writer.WriteLine(message.ToLine());
        }
        catch (Exception)
        {
        }
    }
}
