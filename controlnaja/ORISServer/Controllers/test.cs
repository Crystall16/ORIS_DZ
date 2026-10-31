using MyServer.Framework.Attributes;
using MyServer.Framework.Template;

namespace MyServer.Controllers;

[HttpController("test")]
public class TestController
{
    [Get("template")]
    public string Template()
    {
        var renderer = new HtmlTemplateRenderer();

        var model = new
        {
            Name = "Осень",
            Age = 20,
            IsGirl = true,
            Items = new[] { "яблоко", "груша", "банан" }
        };

        string template = """
            <h1>Привет, ${Name}!</h1>
            <p>Возраст: ${Age}</p>
            $if (IsGirl == true)
                <p>Это девушка</p>
            $else
                <p>Это мальчик</p>
            $endif
            <ul>
            $foreach (item in Items)
                <li>${item}</li>
            $endfor
            </ul>
            """;

        return renderer.RenderFromString(template, model);
    }
}