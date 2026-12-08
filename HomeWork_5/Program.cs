using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server at http://localhost:5000/");

var controllers = Assembly.GetExecutingAssembly().GetTypes()
    .Where(t => t.GetCustomAttribute<HttpControllerAttribute>() != null)
    .ToList();

while (true)
{
    var context = await listener.GetContextAsync();
    var path = context.Request.Url?.AbsolutePath ?? "/";
    var method = context.Request.HttpMethod;

    bool handled = false;
    foreach (var ctrlType in controllers)
    {
        var ctrlAttr = ctrlType.GetCustomAttribute<HttpControllerAttribute>()!;
        foreach (var m in ctrlType.GetMethods())
        {
            var getAttr = m.GetCustomAttribute<HttpGetAttribute>();
            var postAttr = m.GetCustomAttribute<HttpPostAttribute>();
            string? route = null;
            if (method == "GET" && getAttr != null) route = getAttr.Route;
            if (method == "POST" && postAttr != null) route = postAttr.Route;
            if (route == null) continue;

            var fullRoute = "/" + ctrlAttr.Route + (route.Length > 0 ? "/" + route : "");
            if (path.StartsWith(fullRoute))
            {
                var instance = Activator.CreateInstance(ctrlType)!;
                var query = context.Request.QueryString;
                var arguments = m.GetParameters().Select(p => 
                {
                    var val = query[p.Name!];
                    return val ?? (p.HasDefaultValue ? p.DefaultValue : null);
                }).ToArray();

                var result = m.Invoke(instance, arguments);
                var json = JsonSerializer.Serialize(result);
                var buffer = Encoding.UTF8.GetBytes(json);
                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = buffer.Length;
                await context.Response.OutputStream.WriteAsync(buffer);
                context.Response.Close();
                handled = true;
                break;
            }
        }
        if (handled) break;
    }

    if (!handled)
    {
        context.Response.StatusCode = 404;
        context.Response.Close();
    }
}

[AttributeUsage(AttributeTargets.Class)]
public class HttpControllerAttribute : Attribute
{
    public string Route { get; }
    public HttpControllerAttribute(string route) => Route = route;
}

[AttributeUsage(AttributeTargets.Method)]
public class HttpGetAttribute : Attribute
{
    public string Route { get; }
    public HttpGetAttribute(string route = "") => Route = route;
}

[AttributeUsage(AttributeTargets.Method)]
public class HttpPostAttribute : Attribute
{
    public string Route { get; }
    public HttpPostAttribute(string route = "") => Route = route;
}

[HttpController("api")]
public class TestController
{
    [HttpGet("hello")]
    public string Hello(string name = "World") => $"Hello, {name}!";

    [HttpPost("email")]
    public string SendEmail(string to, string message)
    {
        // Primitive email simulation
        Console.WriteLine($"Sending email to {to}: {message}");
        return "Email sent (simulated)";
    }
}
