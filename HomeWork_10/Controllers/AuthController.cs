using System.Net;
using System.Text;

public class AuthController : BaseController
{
    public void Login()
    {
        var sessionId = SessionService.CreateSession("student");
        SetCookie("session", sessionId);
        var buffer = Encoding.UTF8.GetBytes("Logged in");
        Context.Response.ContentType = "text/plain";
        Context.Response.ContentLength64 = buffer.Length;
        Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        Context.Response.Close();
    }

    public void Logout()
    {
        var sessionId = GetCookie("session");
        if (!string.IsNullOrEmpty(sessionId))
            SessionService.RemoveSession(sessionId);
        DeleteCookie("session");
        var buffer = Encoding.UTF8.GetBytes("Logged out");
        Context.Response.ContentType = "text/plain";
        Context.Response.ContentLength64 = buffer.Length;
        Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        Context.Response.Close();
    }
}
