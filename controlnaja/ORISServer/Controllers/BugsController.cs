using System.Net;
using System.Text;
using MyServer.Framework.Attributes;
using MyServer.Framework.Http;
using MyServer.Services;

namespace MyServer.Controllers;

[HttpController("bugs")]
public class BugsController
{
    private static readonly BugRepository Repo = new(seedTestData: true);

    // GET /bugs  (+ ?severity=low|medium|critical)
    [Get("")]
    public ActionResult List(string severity)
    {
        string? filter = string.IsNullOrWhiteSpace(severity) ? null : severity.Trim().ToLowerInvariant();

        if (filter != null && !BugValidator.IsValidSeverity(filter))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Некорректное значение severity. Допустимо: low, medium, critical.</p><p><a href=\"/bugs\">Назад</a></p>"));

        var bugs = Repo.GetAll(filter);
        int openCritical = Repo.CountOpenCritical();

        var sb = new StringBuilder();
        sb.Append("<h1>Список ошибок</h1>");
        sb.Append($"<p><strong>Неисправленных ошибок с критичностью critical:</strong> {openCritical}</p>");

        // Фильтр
        sb.Append("""
            <form method="get" action="/bugs" style="margin-bottom:1em;">
                <label>Критичность:
                    <select name="severity">
                        <option value="">Все</option>
                        <option value="low">low</option>
                        <option value="medium">medium</option>
                        <option value="critical">critical</option>
                    </select>
                </label>
                <button type="submit">Фильтровать</button>
            </form>
            """);

        if (bugs.Count == 0)
        {
            sb.Append("<p>Ошибок не найдено.</p>");
        }
        else
        {
            sb.Append("<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\">");
            sb.Append("<tr><th>Id</th><th>Описание</th><th>Критичность</th><th>Статус</th><th></th></tr>");
            foreach (var b in bugs)
            {
                sb.Append("<tr>");
                sb.Append($"<td>{b.Id}</td>");
                sb.Append($"<td>{Html(b.Description)}</td>");
                sb.Append($"<td>{Html(b.Severity)}</td>");
                sb.Append($"<td>{Html(b.Status)}</td>");
                sb.Append($"<td><a href=\"/bugs/details?id={b.Id}\">Подробнее</a></td>");
                sb.Append("</tr>");
            }
            sb.Append("</table>");
        }

        // Форма создания
        sb.Append("""
            <h2>Зарегистрировать ошибку</h2>
            <form method="post" action="/bugs/create">
                <p>
                    <label>Описание (10–200 символов):<br>
                        <textarea name="description" rows="4" cols="60" required></textarea>
                    </label>
                </p>
                <p>
                    <label>Критичность:
                        <select name="severity" required>
                            <option value="low">low</option>
                            <option value="medium">medium</option>
                            <option value="critical">critical</option>
                        </select>
                    </label>
                </p>
                <button type="submit">Создать</button>
            </form>
            """);

        return ActionResult.Html(Page("Ошибки", sb.ToString()));
    }

    // GET /bugs/details?id=1
    [Get("details")]
    public ActionResult Details(string id)
    {
        if (!int.TryParse(id, out int bugId))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Некорректный идентификатор.</p><p><a href=\"/bugs\">К списку</a></p>"));

        var bug = Repo.GetById(bugId);
        if (bug == null)
            return ActionResult.NotFound(Page("Не найдено", $"<p>Ошибка с id={bugId} не найдена.</p><p><a href=\"/bugs\">К списку</a></p>"));

        var sb = new StringBuilder();
        sb.Append($"<h1>Ошибка #{bug.Id}</h1>");
        sb.Append("<table border=\"1\" cellpadding=\"6\" cellspacing=\"0\">");
        sb.Append($"<tr><th>Описание</th><td>{Html(bug.Description)}</td></tr>");
        sb.Append($"<tr><th>Критичность</th><td>{Html(bug.Severity)}</td></tr>");
        sb.Append($"<tr><th>Статус</th><td>{Html(bug.Status)}</td></tr>");
        sb.Append("</table>");

        // Форма обновления (PUT через fetch)
        string selLow = bug.Severity == "low" ? "selected" : "";
        string selMed = bug.Severity == "medium" ? "selected" : "";
        string selCrit = bug.Severity == "critical" ? "selected" : "";
        string selOpen = bug.Status == "open" ? "selected" : "";
        string selRes = bug.Status == "resolved" ? "selected" : "";

        sb.Append("<h2>Изменить</h2>");
        sb.Append("<form id=\"updateForm\">");
        sb.Append("<p><label>Описание (10–200):<br>");
        sb.Append($"<textarea name=\"description\" rows=\"4\" cols=\"60\" required>{Html(bug.Description)}</textarea>");
        sb.Append("</label></p>");
        sb.Append("<p><label>Критичность: <select name=\"severity\">");
        sb.Append($"<option value=\"low\" {selLow}>low</option>");
        sb.Append($"<option value=\"medium\" {selMed}>medium</option>");
        sb.Append($"<option value=\"critical\" {selCrit}>critical</option>");
        sb.Append("</select></label></p>");
        sb.Append("<p><label>Статус: <select name=\"status\">");
        sb.Append($"<option value=\"open\" {selOpen}>open</option>");
        sb.Append($"<option value=\"resolved\" {selRes}>resolved</option>");
        sb.Append("</select></label></p>");
        sb.Append("<button type=\"button\" onclick=\"sendUpdate()\">Сохранить</button> ");
        sb.Append("<span id=\"msg\"></span>");
        sb.Append("</form>");

        sb.Append("<script>");
        sb.Append("async function sendUpdate() {");
        sb.Append("  const form = document.getElementById('updateForm');");
        sb.Append("  const data = new URLSearchParams(new FormData(form));");
        sb.Append($"  const resp = await fetch('/bugs/update?id={bug.Id}', {{");
        sb.Append("    method: 'PUT',");
        sb.Append("    headers: { 'Content-Type': 'application/x-www-form-urlencoded' },");
        sb.Append("    body: data");
        sb.Append("  });");
        sb.Append("  const msg = document.getElementById('msg');");
        sb.Append("  if (resp.status === 204) {");
        sb.Append("    msg.textContent = ' Сохранено';");
        sb.Append("    setTimeout(() => location.reload(), 400);");
        sb.Append("  } else {");
        sb.Append("    const text = await resp.text();");
        sb.Append("    msg.textContent = ' Ошибка: ' + resp.status;");
        sb.Append("    alert(text);");
        sb.Append("  }");
        sb.Append("}");
        sb.Append("</script>");

        sb.Append("<p><a href=\"/bugs\">К списку</a></p>");
        return ActionResult.Html(Page($"Ошибка #{bug.Id}", sb.ToString()));
    }

    // POST /bugs/create
    [Post("create")]
    public ActionResult Create(string description, string severity)
    {
        description = description?.Trim() ?? "";
        severity = severity?.Trim().ToLowerInvariant() ?? "";

        if (!BugValidator.IsValidDescription(description))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Описание должно быть от 10 до 200 символов.</p><p><a href=\"/bugs\">Назад</a></p>"));

        if (!BugValidator.IsValidSeverity(severity))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Критичность должна быть: low, medium или critical.</p><p><a href=\"/bugs\">Назад</a></p>"));

        var bug = Repo.Create(description, severity);
        return ActionResult.Redirect($"/bugs/details?id={bug.Id}");
    }

    // PUT /bugs/update?id=1
    [Put("update")]
    public ActionResult Update(string id, string description, string severity, string status)
    {
        if (!int.TryParse(id, out int bugId))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Некорректный идентификатор.</p>"));

        description = description?.Trim() ?? "";
        severity = severity?.Trim().ToLowerInvariant() ?? "";
        status = status?.Trim().ToLowerInvariant() ?? "";

        if (!BugValidator.IsValidDescription(description))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Описание должно быть от 10 до 200 символов.</p>"));

        if (!BugValidator.IsValidSeverity(severity))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Критичность должна быть: low, medium или critical.</p>"));

        if (!BugValidator.IsValidStatus(status))
            return ActionResult.BadRequest(Page("Ошибка", "<p>Статус должен быть: open или resolved.</p>"));

        bool updated = Repo.Update(bugId, description, severity, status);
        if (!updated)
            return ActionResult.NotFound(Page("Не найдено", $"<p>Ошибка с id={bugId} не найдена.</p>"));

        return ActionResult.NoContent();
    }

    private static string Html(string? value) =>
        WebUtility.HtmlEncode(value ?? string.Empty);

    private static string Page(string title, string body)
    {
        return "<!DOCTYPE html>\n" +
               "<html lang=\"ru\">\n" +
               "<head>\n" +
               "    <meta charset=\"utf-8\">\n" +
               $"    <title>{Html(title)}</title>\n" +
               "    <style>\n" +
               "        body { font-family: sans-serif; margin: 2rem; }\n" +
               "        table { border-collapse: collapse; }\n" +
               "        th, td { border: 1px solid #999; padding: 6px 10px; }\n" +
               "        textarea { font-family: inherit; }\n" +
               "    </style>\n" +
               "</head>\n" +
               "<body>\n" +
               body + "\n" +
               "</body>\n" +
               "</html>";
    }
}
