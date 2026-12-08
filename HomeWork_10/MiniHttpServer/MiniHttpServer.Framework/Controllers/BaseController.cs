using System.Net;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Controllers;

/// <summary>
/// Базовый класс контроллеров.
/// </summary>
public abstract class BaseController
{
    protected HttpListenerContext Context { get; private set; }
        = null!;

    protected IUserSessionService SessionService
    {
        get;
        private set;
    } = null!;

    /// <summary>
    /// Инициализирует контроллер для текущего запроса.
    /// </summary>
    /// <param name="context">
    /// Контекст HTTP-запроса.
    /// </param>
    /// <param name="sessionService">
    /// Сервис пользовательских сеансов.
    /// </param>
    public void Initialize(
        HttpListenerContext context,
        IUserSessionService sessionService)
    {
        Context = context;
        SessionService = sessionService;
    }

    protected IHttpResult Html(string html, int statusCode = 200)
        => new HtmlResult(html, statusCode);

    protected IHttpResult Json(object? data, int statusCode = 200)
        => new JsonResult(data, statusCode);

    /// <summary>
    /// Возвращает HTML-файл из каталога Templates рядом с приложением.
    /// </summary>
    protected IHttpResult Page(string fileName)
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            fileName);

        return File.Exists(path)
            ? Html(File.ReadAllText(path))
            : Html("<h1>Страница не найдена</h1>", 404);
    }
}
