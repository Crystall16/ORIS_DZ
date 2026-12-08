using System.Net;
using System.Text;
using System.Text.Json;

namespace MiniHttpServer.Framework.Results;

/// <summary>
/// Возвращает объект, сериализованный в JSON, с заданным HTTP-статусом.
/// </summary>
public sealed class JsonResult : IHttpResult
{
    private readonly object? _data;
    private readonly int _statusCode;

    public JsonResult(object? data, int statusCode = 200)
    {
        _data = data;
        _statusCode = statusCode;
    }

    public async Task ExecuteAsync(HttpListenerContext context)
    {
        byte[] buffer = JsonSerializer.SerializeToUtf8Bytes(_data);
        context.Response.StatusCode = _statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}
