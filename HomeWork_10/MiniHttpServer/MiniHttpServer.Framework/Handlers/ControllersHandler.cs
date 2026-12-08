using System.Net;
using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.Handlers;

/// <summary>
/// Находит контроллеры, выбирает действие по маршруту,
/// проверяет [Authorize] и выполняет действие.
/// </summary>
public sealed class ControllersHandler : Handler
{
    private readonly IUserSessionService _sessionService;
    private readonly List<RouteEntry> _routes = new();

    /// <summary>
    /// Ищет контроллеры в приложении, которое запустило сервер.
    /// </summary>
    public ControllersHandler(IUserSessionService sessionService)
        : this(sessionService, Assembly.GetEntryAssembly()!)
    {
    }

    /// <summary>
    /// Ищет контроллеры в указанной сборке.
    /// </summary>
    public ControllersHandler(
        IUserSessionService sessionService,
        Assembly controllersAssembly)
    {
        _sessionService = sessionService;
        DiscoverControllers(controllersAssembly);
    }

    public override async Task HandleRequest(HttpListenerContext context)
    {
        string httpMethod = context.Request.HttpMethod.ToUpperInvariant();
        string path =
            (context.Request.Url?.AbsolutePath ?? "/").Trim('/');

        RouteEntry? route = _routes.FirstOrDefault(r =>
            r.HttpMethod == httpMethod &&
            string.Equals(r.Path, path, StringComparison.OrdinalIgnoreCase));

        if (route is null)
        {
            await PassNext(context);
            return;
        }

        if (!IsAuthorized(context, route.ControllerType, route.Action))
        {
            context.Response.StatusCode = 401;
            context.Response.Close();
            return;
        }

        var controller = (BaseController)
            Activator.CreateInstance(route.ControllerType)!;
        controller.Initialize(context, _sessionService);

        object?[] arguments = await BindArguments(
            context,
            route.Action.GetParameters());

        object? result = route.Action.Invoke(controller, arguments);

        IHttpResult httpResult = result switch
        {
            IHttpResult r => r,
            string html => new HtmlResult(html),
            _ => new HtmlResult(string.Empty, 204)
        };

        await httpResult.ExecuteAsync(context);
    }

    /// <summary>
    /// Определяет, разрешён ли доступ к действию контроллера.
    /// </summary>
    /// <param name="context">
    /// Контекст HTTP-запроса.
    /// </param>
    /// <param name="controllerType">
    /// Тип вызываемого контроллера.
    /// </param>
    /// <param name="method">
    /// Вызываемый метод контроллера.
    /// </param>
    /// <returns>
    /// True, если доступ разрешён; иначе false.
    /// </returns>
    private bool IsAuthorized(
        HttpListenerContext context,
        Type controllerType,
        MethodInfo method)
    {
        string? sessionId = context.Request.Cookies[
            AuthenticationDefaults.SessionCookieName]?.Value;

        return IsAuthorized(controllerType, method, sessionId);
    }

    /// <summary>
    /// Проверка доступа по идентификатору сеанса
    /// (отделена от HttpListenerContext для модульных тестов).
    /// </summary>
    internal bool IsAuthorized(
        Type controllerType,
        MethodInfo method,
        string? sessionId)
    {
        bool requiresAuthorization =
            controllerType.IsDefined(typeof(AuthorizeAttribute), true)
            || method.IsDefined(typeof(AuthorizeAttribute), true);

        if (!requiresAuthorization)
        {
            return true;
        }

        int? userId = _sessionService.GetUserId(sessionId);
        return userId.HasValue;
    }

    private void DiscoverControllers(Assembly assembly)
    {
        foreach (Type type in assembly.GetTypes())
        {
            var controllerAttribute = type.GetCustomAttribute<ControllerAttribute>();

            if (controllerAttribute is null ||
                !typeof(BaseController).IsAssignableFrom(type))
            {
                continue;
            }

            string controllerRoute = controllerAttribute.Route
                ?? type.Name.Replace("Controller", string.Empty);

            foreach (MethodInfo action in type.GetMethods(
                         BindingFlags.Instance |
                         BindingFlags.Public |
                         BindingFlags.DeclaredOnly))
            {
                var methodAttribute = action.GetCustomAttribute<HttpMethodAttribute>();

                if (methodAttribute is null)
                {
                    continue;
                }

                string actionRoute = methodAttribute.Route ?? action.Name;
                string path = $"{controllerRoute}/{actionRoute}".Trim('/');

                _routes.Add(new RouteEntry(
                    methodAttribute.HttpMethod,
                    path,
                    type,
                    action));
            }
        }
    }

    private static async Task<object?[]> BindArguments(
        HttpListenerContext context,
        ParameterInfo[] parameters)
    {
        var values = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (string? key in context.Request.QueryString.AllKeys)
        {
            if (key is not null)
            {
                values[key] = context.Request.QueryString[key] ?? string.Empty;
            }
        }

        if (context.Request.HasEntityBody)
        {
            using var reader = new StreamReader(
                context.Request.InputStream,
                context.Request.ContentEncoding);
            string body = await reader.ReadToEndAsync();

            foreach (var pair in ParseForm(body))
            {
                values[pair.Key] = pair.Value;
            }
        }

        var arguments = new object?[parameters.Length];

        for (int i = 0; i < parameters.Length; i++)
        {
            ParameterInfo parameter = parameters[i];

            if (values.TryGetValue(parameter.Name ?? string.Empty, out string? raw))
            {
                Type target = Nullable.GetUnderlyingType(parameter.ParameterType)
                    ?? parameter.ParameterType;
                arguments[i] = Convert.ChangeType(
                    raw,
                    target,
                    System.Globalization.CultureInfo.InvariantCulture);
            }
            else if (parameter.HasDefaultValue)
            {
                arguments[i] = parameter.DefaultValue;
            }
            else if (parameter.ParameterType == typeof(string))
            {
                arguments[i] = string.Empty;
            }
            else
            {
                arguments[i] = Activator.CreateInstance(parameter.ParameterType);
            }
        }

        return arguments;
    }

    private static Dictionary<string, string> ParseForm(string body)
    {
        var result = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase);

        foreach (string pair in body.Split(
                     '&',
                     StringSplitOptions.RemoveEmptyEntries))
        {
            string[] parts = pair.Split('=', 2);

            if (parts.Length != 2)
            {
                continue;
            }

            result[Uri.UnescapeDataString(parts[0].Replace('+', ' '))] =
                Uri.UnescapeDataString(parts[1].Replace('+', ' '));
        }

        return result;
    }

    private sealed record RouteEntry(
        string HttpMethod,
        string Path,
        Type ControllerType,
        MethodInfo Action);
}
