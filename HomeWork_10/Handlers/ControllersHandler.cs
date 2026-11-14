using System.Net;
using System.Reflection;
using System.Text;

public class ControllersHandler
{
    private readonly IUserSessionService sessionService;
    private readonly Dictionary<string, (Type type, MethodInfo method)> routes = new();

    public ControllersHandler(IUserSessionService sessionService)
    {
        this.sessionService = sessionService;
        RegisterControllers();
    }

    private void RegisterControllers()
    {
        var assembly = Assembly.GetExecutingAssembly();
        foreach (var type in assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(BaseController))))
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var route = "/" + type.Name.Replace("Controller", "").ToLower() + "/" + method.Name.ToLower();
                routes[route] = (type, method);
            }
        }
    }

    public async Task Handle(HttpListenerContext context)
    {
        var path = context.Request.Url?.AbsolutePath.ToLower() ?? "/";
        if (!routes.TryGetValue(path, out var route))
        {
            context.Response.StatusCode = 404;
            context.Response.Close();
            return;
        }

        var (type, method) = route;
        var hasAuthorize = method.GetCustomAttribute<AuthorizeAttribute>() != null;

        if (hasAuthorize)
        {
            var cookie = context.Request.Headers["Cookie"];
            string? sessionId = null;
            if (!string.IsNullOrEmpty(cookie))
            {
                foreach (var part in cookie.Split(';'))
                {
                    var kv = part.Trim().Split('=');
                    if (kv.Length == 2 && kv[0] == "session")
                        sessionId = kv[1];
                }
            }
            if (string.IsNullOrEmpty(sessionId) || !sessionService.IsValid(sessionId))
            {
                context.Response.StatusCode = 401;
                var buffer = Encoding.UTF8.GetBytes("Unauthorized");
                context.Response.ContentType = "text/plain";
                context.Response.ContentLength64 = buffer.Length;
                await context.Response.OutputStream.WriteAsync(buffer);
                context.Response.Close();
                return;
            }
        }

        var controller = (BaseController)Activator.CreateInstance(type)!;
        controller.Context = context;
        controller.SessionService = sessionService;
        method.Invoke(controller, null);
    }
}
