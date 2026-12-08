namespace MiniHttpServer.Framework.Attributes;

/// <summary>
/// Действие обрабатывает POST-запросы.
/// </summary>
public sealed class PostAttribute : HttpMethodAttribute
{
    public PostAttribute(string? route = null) : base("POST", route)
    {
    }
}
