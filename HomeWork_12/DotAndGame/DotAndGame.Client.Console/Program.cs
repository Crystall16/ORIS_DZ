using System.Net.Sockets;
using DotAndGame.Shared;

string host = args.Length > 0 ? args[0] : "127.0.0.1";
int port = args.Length > 1 ? int.Parse(args[1]) : 8888;

Console.Write("Введите свое имя: ");
string? userName = Console.ReadLine();

if (string.IsNullOrWhiteSpace(userName))
{
    Console.WriteLine("Имя не может быть пустым.");
    return;
}

using var client = new TcpClient();

try
{
    await client.ConnectAsync(host, port);
}
catch (SocketException ex)
{
    Console.WriteLine($"Не удалось подключиться к {host}:{port}: {ex.Message}");
    return;
}

var reader = new StreamReader(client.GetStream());
var writer = new StreamWriter(client.GetStream()) { AutoFlush = true };

var players = new List<Player>();
var points = new List<GamePoint>();

await SendAsync(new GameMessage { Type = MessageTypes.Join, Name = userName });

Console.WriteLine("Ставьте точки командой: <x> <y> (числа от 0 до 1, например 0.25 0.4).");
Console.WriteLine("Пустая строка или Ctrl+Z/Ctrl+D - выход.");

Task receiveTask = ReceiveAsync();
Task sendTask = SendLoopAsync();

// завершаем работу, когда закончился ввод или сервер закрыл соединение
await Task.WhenAny(receiveTask, sendTask);

async Task SendAsync(GameMessage message)
{
    await writer.WriteLineAsync(GameMessageSerializer.Serialize(message));
}

// ввод команд
async Task SendLoopAsync()
{
    while (true)
    {
        string? line = await Task.Run(Console.ReadLine);

        if (string.IsNullOrEmpty(line))
        {
            return;
        }

        string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length != 2 ||
            !float.TryParse(parts[0], System.Globalization.CultureInfo.InvariantCulture, out float x) ||
            !float.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out float y))
        {
            Console.WriteLine("Формат команды: <x> <y>");
            continue;
        }

        await SendAsync(new GameMessage { Type = MessageTypes.PlacePoint, X = x, Y = y });
    }
}

// получение сообщений сервера
async Task ReceiveAsync()
{
    try
    {
        string? line;

        while ((line = await reader.ReadLineAsync()) is not null)
        {
            GameMessage? message = GameMessageSerializer.TryDeserialize(line);

            if (message is not null)
            {
                Handle(message);
            }
        }

        Console.WriteLine("Соединение с сервером потеряно.");
    }
    catch (IOException)
    {
        Console.WriteLine("Соединение с сервером прервано.");
    }
}

void Handle(GameMessage message)
{
    switch (message.Type)
    {
        case MessageTypes.Joined:
            Console.WriteLine($"Вы вошли в игру, ваш цвет: {message.Color}");
            break;

        case MessageTypes.GameState:
            players = message.Players ?? new();
            points = message.Points ?? new();
            PrintPlayers();
            Console.WriteLine($"Точек на поле: {points.Count}");
            break;

        case MessageTypes.Players:
            players = message.Players ?? new();
            PrintPlayers();
            break;

        case MessageTypes.PointAdded:
            points.Add(new GamePoint
            {
                X = message.X,
                Y = message.Y,
                PlayerId = message.PlayerId ?? string.Empty,
                Color = message.Color ?? string.Empty
            });
            string owner = players.FirstOrDefault(p => p.Id == message.PlayerId)?.Name ?? "?";
            Console.WriteLine($"Точка ({message.X:0.##}; {message.Y:0.##}) от {owner} {message.Color}. Всего точек: {points.Count}");
            break;

        case MessageTypes.Error:
            Console.WriteLine($"Ошибка: {message.Text}");
            break;
    }
}

void PrintPlayers()
{
    Console.WriteLine("Игроки: " + string.Join(", ", players.Select(p => $"{p.Name} {p.Color}")));
}
