namespace MiniHttpServer.Framework.Attributes;

/// <summary>
/// Помечает класс как контроллер. Если маршрут не указан,
/// используется имя класса без суффикса Controller.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ControllerAttribute : Attribute
{
    public ControllerAttribute(string? route = null)
    {
        Route = route?.Trim('/');
    }

    public string? Route { get; }
}
