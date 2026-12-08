using DotAndGame.Server;

using var cts = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var server = new TcpGameServer(8888);
await server.ListenAsync(cts.Token);
