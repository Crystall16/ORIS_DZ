using System.Net;
using System.Text;
using System.Text.Json;

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server at http://localhost:5000/");

while (true)
{
    var context = await listener.GetContextAsync();
    var path = context.Request.Url?.AbsolutePath ?? "/";
    var controller = new HomeController();
    controller.SetContext(context);

    IHttpResult? result = path switch
    {
        "/" or "/index" => controller.Index(),
        "/data" => controller.Data(),
        _ => null
    };

    if (result != null)
        await result.Execute(context);
    else
    {
        context.Response.StatusCode = 404;
        context.Response.Close();
    }
}

public interface IHttpResult
{
    Task Execute(HttpListenerContext context);
}

public class HtmlResult : IHttpResult
{
    private readonly string html;
    public HtmlResult(string html) => this.html = html;
    public async Task Execute(HttpListenerContext context)
    {
        var buffer = Encoding.UTF8.GetBytes(html);
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}

public class JsonResult : IHttpResult
{
    private readonly object data;
    public JsonResult(object data) => this.data = data;
    public async Task Execute(HttpListenerContext context)
    {
        var json = JsonSerializer.Serialize(data);
        var buffer = Encoding.UTF8.GetBytes(json);
        context.Response.ContentType = "application/json";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}

public abstract class BaseController
{
    protected HttpListenerContext Context { get; private set; } = null!;
    public void SetContext(HttpListenerContext ctx) => Context = ctx;
    protected HtmlResult Html(string html) => new(html);
    protected JsonResult Json(object data) => new(data);
}

public class HomeController : BaseController
{
    public IHttpResult Index() => Html("<h1>Home Page</h1><p>Primitive controller</p>");
    public IHttpResult Data() => Json(new { message = "Hello from JSON", time = DateTime.Now });
}
