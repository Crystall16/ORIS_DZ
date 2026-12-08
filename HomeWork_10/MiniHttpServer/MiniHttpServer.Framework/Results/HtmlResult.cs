using System.Net;
using System.Text;

namespace MiniHttpServer.Framework.Results;

/// <summary>
/// Возвращает HTML-страницу.
/// </summary>
public sealed class HtmlResult : IHttpResult
{
    private readonly string _html;
    private readonly int _statusCode;

    public HtmlResult(string html, int statusCode = 200)
    {
        _html = html;
        _statusCode = statusCode;
    }

    public async Task ExecuteAsync(HttpListenerContext context)
    {
        byte[] buffer = Encoding.UTF8.GetBytes(_html);
        context.Response.StatusCode = _statusCode;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}
