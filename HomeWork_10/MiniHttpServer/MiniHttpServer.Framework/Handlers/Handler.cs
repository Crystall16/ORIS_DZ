using System.Net;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Звено цепочки обязанностей обработки HTTP-запроса.
/// </summary>
public abstract class Handler
{
    public Handler? Successor { get; set; }

    public abstract Task HandleRequest(HttpListenerContext context);

    protected Task PassNext(HttpListenerContext context)
        => Successor?.HandleRequest(context) ?? Task.CompletedTask;
}
