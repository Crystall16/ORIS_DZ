using System.Net;

namespace MiniHttpServer.Framework.Results;

/// <summary>
/// Результат действия контроллера, который умеет записать себя в HTTP-ответ.
/// </summary>
public interface IHttpResult
{
    Task ExecuteAsync(HttpListenerContext context);
}
