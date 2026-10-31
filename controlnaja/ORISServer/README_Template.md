# MiniTemplateEngine встроен внутрь ORISServer

Шаблонизатор лежит в `Framework/Template/`:
- `IHtmlTemplateRenderer.cs`
- `HtmlTemplateRenderer.cs`

Пространство имён: `MyServer.Framework.Template`

Использование в любом месте проекта:
```csharp
using MyServer.Framework.Template;

var renderer = new HtmlTemplateRenderer();
string html = renderer.RenderFromString("<p>Привет, ${Name}!</p>", new { Name = "Осень" });
```

Один проект — запускается как обычно (`dotnet run` или кнопка в Visual Studio / Rider).
