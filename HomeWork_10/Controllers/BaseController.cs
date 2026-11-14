using System.Net;
using System.Text;

public abstract class BaseController
{
    public HttpListenerContext Context { get; set; } = null!;
    public IUserSessionService SessionService { get; set; } = null!;

    protected void SetCookie(string name, string value)
    {
        Context.Response.Headers.Add("Set-Cookie", $"{name}={value}; Path=/; HttpOnly");
    }

    protected string? GetCookie(string name)
    {
        var cookieHeader = Context.Request.Headers["Cookie"];
        if (string.IsNullOrEmpty(cookieHeader)) return null;
        var parts = cookieHeader.Split(';');
        foreach (var part in parts)
        {
            var kv = part.Trim().Split('=');
            if (kv.Length == 2 && kv[0] == name)
                return kv[1];
        }
        return null;
    }

    protected void DeleteCookie(string name)
    {
        Context.Response.Headers.Add("Set-Cookie", $"{name}=; Path=/; Expires=Thu, 01 Jan 1970 00:00:00 GMT");
    }
}
