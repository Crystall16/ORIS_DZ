using System.Text;
using System.Text.RegularExpressions;

public class HtmlTemplater
{
    public string Render(string template, Dictionary<string, object> model)
    {
        // Simple {{var}} replacement
        var result = Regex.Replace(template, @"\{\{(\w+)\}\}", m =>
        {
            var key = m.Groups[1].Value;
            return model.TryGetValue(key, out var val) ? val?.ToString() ?? "" : "";
        });

        // Simple {{#if cond}} ... {{/if}}
        result = Regex.Replace(result, @"\{\{#if (\w+)\}\}(.*?)\{\{/if\}\}", m =>
        {
            var key = m.Groups[1].Value;
            var content = m.Groups[2].Value;
            if (model.TryGetValue(key, out var val) && val is bool b && b)
                return content;
            return "";
        }, RegexOptions.Singleline);

        // Simple {{#each list}} ... {{/each}}
        result = Regex.Replace(result, @"\{\{#each (\w+)\}\}(.*?)\{\{/each\}\}", m =>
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

        return result;
    }
}
