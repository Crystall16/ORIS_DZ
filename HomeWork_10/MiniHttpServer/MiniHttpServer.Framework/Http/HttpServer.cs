using System.Net;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework.Http;

/// <summary>
/// HTTP-сервер на HttpListener, передающий запросы в цепочку обработчиков.
/// </summary>
public sealed class HttpServer
{
    private readonly AppSettings _settings;
    private readonly Handler _chain;
    private readonly TaskCompletionSource _stopped = new();
    private HttpListener? _listener;

    public HttpServer(AppSettings settings, Handler chain)
    {
        _settings = settings;
        _chain = chain;
    }

    /// <summary>
    /// Завершается после остановки сервера.
    /// </summary>
    public Task Completion => _stopped.Task;

    /// <summary>
    /// Запускает прослушивание в фоновой задаче.
    /// </summary>
    public void Start()
    {
        _listener = new HttpListener();
        _listener.Prefixes.Add(_settings.Prefix);
        _listener.Start();

        _ = Task.Run(ListenAsync);
    }

    public void Stop()
    {
        _listener?.Close();
        _stopped.TrySetResult();
    }

    private async Task ListenAsync()
    {
        while (_listener is { IsListening: true })
        {
            HttpListenerContext context;

            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception ex) when (
                ex is HttpListenerException or ObjectDisposedException)
            {
                break;
            }

            _ = ProcessRequestAsync(context);
        }
    }

    private async Task ProcessRequestAsync(HttpListenerContext context)
    {
        try
        {
            await _chain.HandleRequest(context);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка обработки запроса: {ex.Message}");

            try
            {
                context.Response.StatusCode = 500;
                context.Response.Close();
            }
            catch (Exception closeError) when (
                closeError is HttpListenerException or ObjectDisposedException
                    or InvalidOperationException)
            {
                // Ответ уже отправлен или соединение закрыто клиентом.
            }
        }
    }
}
