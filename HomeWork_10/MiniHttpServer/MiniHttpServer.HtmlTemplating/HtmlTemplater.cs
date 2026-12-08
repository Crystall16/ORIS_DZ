using System.Text;
using System.Text.RegularExpressions;

namespace MiniHttpServer.HtmlTemplating;

public class HtmlTemplater
{
    public string Render(string template, Dictionary<string, object> model)
    {
        // Simple {{#each list}} ... {{/each}}
        var result = Regex.Replace(template, @"\{\{#each (\w+)\}\}(.*?)\{\{/each\}\}", m =>
        {
            var key = m.Groups[1].Value;
            var itemTemplate = m.Groups[2].Value;
            if (model.TryGetValue(key, out var val) && val is IEnumerable<object> list)
            {
                var sb = new StringBuilder();
                foreach (var item in list)
                {
                    var itemModel = new Dictionary<string, object> { { "item", item } };
                    sb.Append(Render(itemTemplate, itemModel));
                }
                return sb.ToString();
            }
            return "";
        }, RegexOptions.Singleline);

        // Simple {{#if cond}} ... {{/if}}
        result = Regex.Replace(result, @"\{\{#if (\w+)\}\}(.*?)\{\{/if\}\}", m =>
        {
            var key = m.Groups[1].Value;
            var content = m.Groups[2].Value;
            if (model.TryGetValue(key, out var val) && val is bool b && b)
                return content;
            return "";
        }, RegexOptions.Singleline);

        // Simple {{var}} replacement
        result = Regex.Replace(result, @"\{\{(\w+)\}\}", m =>
        {
            var key = m.Groups[1].Value;
            return model.TryGetValue(key, out var val) ? val?.ToString() ?? "" : "";
        });

        return result;
    }
}
