using System.Net;
using System.Text;

var listener = new HttpListener();
listener.Prefixes.Add("http://localhost:5000/");
listener.Start();
Console.WriteLine("Server at http://localhost:5000/");

var templater = new HtmlTemplater();
var template = @"
<h1>Hello {{name}}</h1>
{{#if showList}}
<ul>
{{#each items}}
<li>{{item}}</li>
{{/each}}
</ul>
{{/if}}
";

while (true)
{
    var context = await listener.GetContextAsync();
    var model = new Dictionary<string, object>
    {
        { "name", "Student" },
        { "showList", true },
        { "items", new List<object> { "Item 1", "Item 2", "Item 3" } }
    };
    var html = templater.Render(template, model);
    var buffer = Encoding.UTF8.GetBytes(html);
    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.ContentLength64 = buffer.Length;
    await context.Response.OutputStream.WriteAsync(buffer);
    context.Response.Close();
}
