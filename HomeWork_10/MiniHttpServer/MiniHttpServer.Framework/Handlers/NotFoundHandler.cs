using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Последнее звено цепочки: возвращает 404.
/// </summary>
public sealed class NotFoundHandler : Handler
{
    public override async Task HandleRequest(HttpListenerContext context)
    {
        byte[] buffer = Encoding.UTF8.GetBytes("<h1>404 Not Found</h1>");
        context.Response.StatusCode = 404;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}
