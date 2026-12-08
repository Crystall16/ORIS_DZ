using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Controllers;

[Controller]
public class TemplateController : BaseController
{
    [Get]
    public IHttpResult Hello(string name = "Student")
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "Templates",
            "hello.html");

        var model = new Dictionary<string, object>
        {
            { "name", WebUtility.HtmlEncode(name) },
            { "showList", true },
            { "items", new List<object> { "Cookie", "Session", "Authorize" } }
        };

        return Html(new HtmlTemplater().Render(File.ReadAllText(path), model));
    }
}
