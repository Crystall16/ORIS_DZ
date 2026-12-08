using System.Net;
using System.Net.Sockets;
using Reversi4.Server;

// Запуск сервера. Порт можно передать первым параметром: dotnet run -- 9000
int port = args.Length > 0 ? int.Parse(args[0]) : 8888;

TcpListener listener = new TcpListener(IPAddress.Any, port);
listener.Start();
Console.WriteLine($"Сервер запущен на порту {port}. Ждём 4 игроков. Остановить: Ctrl+C.");

GameRoom room = new GameRoom();
await room.RunAsync(listener);
