using System.Net;
using System.Text;

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server at http://localhost:5000/");

var mimeTypes = new Dictionary<string, string>
{
    { ".html", "text/html" },
    { ".css", "text/css" },
    { ".js", "application/javascript" },
    { ".png", "image/png" },
    { ".jpg", "image/jpeg" },
    { ".ico", "image/x-icon" }
};

while (true)
{
    var context = await listener.GetContextAsync();
    var request = context.Request;
    var response = context.Response;
    var path = request.Url?.LocalPath ?? "/";

    if (path == "/") path = "/search-engine/index.html";

    var filePath = Path.Combine("static", path.TrimStart('/'));
    if (File.Exists(filePath))
    {
        var ext = Path.GetExtension(filePath).ToLower();
        response.ContentType = mimeTypes.GetValueOrDefault(ext, "application/octet-stream");
        var bytes = await File.ReadAllBytesAsync(filePath);
        response.ContentLength64 = bytes.Length;
        await response.OutputStream.WriteAsync(bytes);
    }
    else
    {
        response.StatusCode = 404;
        var html404 = "<h1>404 Not Found</h1>";
        var buffer = Encoding.UTF8.GetBytes(html404);
        response.ContentType = "text/html";
        response.ContentLength64 = buffer.Length;
        await response.OutputStream.WriteAsync(buffer);
    }
    response.Close();
}
