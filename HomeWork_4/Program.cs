using System.Net;
using System.Text;

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server at http://localhost:5000/");

var staticHandler = new StaticFilesHandler("static");
var notFound = new NotFoundHandler();
staticHandler.SetNext(notFound);

while (true)
{
    var context = await listener.GetContextAsync();
    await staticHandler.Handle(context);
}

public abstract class Handler
{
    protected Handler? next;

    public void SetNext(Handler next) => this.next = next;

    public abstract Task Handle(HttpListenerContext context);
}

public class StaticFilesHandler : Handler
{
    private readonly string root;
    private readonly Dictionary<string, string> mime = new()
    {
        { ".html", "text/html" }, { ".css", "text/css" }, { ".js", "application/javascript" },
        { ".png", "image/png" }, { ".jpg", "image/jpeg" }
    };

    public StaticFilesHandler(string root) => this.root = root;

    public override async Task Handle(HttpListenerContext context)
    {
        var path = context.Request.Url?.LocalPath ?? "/";
        if (path == "/") path = "/index.html";
        var file = Path.Combine(root, path.TrimStart('/'));
        if (File.Exists(file))
        {
            var ext = Path.GetExtension(file).ToLower();
            context.Response.ContentType = mime.GetValueOrDefault(ext, "application/octet-stream");
            var bytes = await File.ReadAllBytesAsync(file);
            context.Response.ContentLength64 = bytes.Length;
            await context.Response.OutputStream.WriteAsync(bytes);
            context.Response.Close();
            return;
        }
        if (next != null) await next.Handle(context);
    }
}

public class NotFoundHandler : Handler
{
    public override async Task Handle(HttpListenerContext context)
    {
        context.Response.StatusCode = 404;
        var html = "<h1>404 Not Found</h1>";
        var buffer = Encoding.UTF8.GetBytes(html);
        context.Response.ContentType = "text/html";
        context.Response.ContentLength64 = buffer.Length;
        await context.Response.OutputStream.WriteAsync(buffer);
        context.Response.Close();
    }
}
