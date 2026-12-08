using System.Net;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Возвращает статические файлы из каталога static.
/// </summary>
public sealed class StaticFilesHandler : Handler
{
    private readonly string _root;

    public StaticFilesHandler(string staticDirectory)
    {
        _root = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            staticDirectory));
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        if (!string.Equals(
                context.Request.HttpMethod,
                "GET",
                StringComparison.OrdinalIgnoreCase))
        {
            await PassNext(context);
            return;
        }

        string relative =
            (context.Request.Url?.AbsolutePath ?? "/").TrimStart('/');

        if (relative.Length == 0)
        {
            relative = "index.html";
        }

        string filePath = Path.GetFullPath(Path.Combine(_root, relative));

        if (!filePath.StartsWith(_root, StringComparison.Ordinal)
            || !File.Exists(filePath))
        {
            await PassNext(context);
            return;
        }

        byte[] buffer = await File.ReadAllBytesAsync(filePath);
        context.Response.StatusCode = 200;
        context.Response.ContentType = GetContentType(filePath);
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }

    private static string GetContentType(string filePath)
    {
        return Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".html" => "text/html; charset=utf-8",
            ".css" => "text/css; charset=utf-8",
            ".js" => "text/javascript; charset=utf-8",
            ".json" => "application/json; charset=utf-8",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".svg" => "image/svg+xml",
            ".ico" => "image/x-icon",
            _ => "application/octet-stream"
        };
    }
}
