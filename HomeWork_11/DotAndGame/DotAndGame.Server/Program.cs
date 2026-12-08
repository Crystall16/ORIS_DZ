using DotAndGame.Server;

using var cts = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var server = new ServerObject(8888); // создаем сервер
await server.ListenAsync(cts.Token); // запускаем сервер
