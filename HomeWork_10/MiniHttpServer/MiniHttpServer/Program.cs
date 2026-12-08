using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Http;
using MiniHttpServer.Services.Authentication;

AppSettings settings = AppSettings.Load();

// Один общий экземпляр сервиса сеансов на все запросы.
IUserSessionService sessionService = new UserSessionService();

var staticFiles = new StaticFilesHandler(settings.StaticDirectory);
var controllers = new ControllersHandler(sessionService);
var notFound = new NotFoundHandler();

staticFiles.Successor = controllers;
controllers.Successor = notFound;

var server = new HttpServer(settings, staticFiles);
server.Start();

Console.WriteLine($"Сервер запущен: {settings.Prefix}");
Console.WriteLine("Для остановки введите stop.");

while (!server.Completion.IsCompleted)
{
    string? command = Console.ReadLine();

    if (command is null)
    {
        await server.Completion;
    }
    else if (string.Equals(command, "stop", StringComparison.OrdinalIgnoreCase))
    {
        server.Stop();
    }
}
