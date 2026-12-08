namespace MiniHttpServer.Framework.Attributes;

/// <summary>
/// Базовый атрибут HTTP-метода действия контроллера.
/// Если маршрут не указан, используется имя метода.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public abstract class HttpMethodAttribute : Attribute
{
    protected HttpMethodAttribute(string httpMethod, string? route)
    {
        HttpMethod = httpMethod;
        Route = route?.Trim('/');
    }

    public string HttpMethod { get; }

    public string? Route { get; }
}
