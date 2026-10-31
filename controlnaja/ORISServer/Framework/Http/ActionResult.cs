namespace MyServer.Framework.Http;

public class ActionResult
{
    public int StatusCode { get; set; } = 200;
    public string? ContentType { get; set; }
    public string Body { get; set; } = string.Empty;
    public string? RedirectUrl { get; set; }

    public static ActionResult Html(string html) =>
        new() { Body = html, ContentType = "text/html; charset=utf-8" };

    public static ActionResult Text(string text) =>
        new() { Body = text, ContentType = "text/plain; charset=utf-8" };

    public static ActionResult Redirect(string url) =>
        new() { StatusCode = 303, RedirectUrl = url };

    public static ActionResult NoContent() =>
        new() { StatusCode = 204 };

    public static ActionResult BadRequest(string message) =>
        new() { StatusCode = 400, Body = message, ContentType = "text/html; charset=utf-8" };

    public static ActionResult NotFound(string message) =>
        new() { StatusCode = 404, Body = message, ContentType = "text/html; charset=utf-8" };

    public static ActionResult Conflict(string message) =>
        new() { StatusCode = 409, Body = message, ContentType = "text/html; charset=utf-8" };
}
