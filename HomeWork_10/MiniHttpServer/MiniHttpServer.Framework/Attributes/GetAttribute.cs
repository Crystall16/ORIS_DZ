namespace MiniHttpServer.Framework.Attributes;

/// <summary>
/// Действие обрабатывает GET-запросы.
/// </summary>
public sealed class GetAttribute : HttpMethodAttribute
{
    public GetAttribute(string? route = null) : base("GET", route)
    {
    }
}
