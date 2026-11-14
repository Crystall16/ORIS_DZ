using System.Net;
using System.Text;

public class UserController : BaseController
{
    [Authorize]
    public void Profile()
    {
        var sessionId = GetCookie("session");
        var name = SessionService.GetUsername(sessionId ?? "") ?? "unknown";
        var buffer = Encoding.UTF8.GetBytes("Hello, " + name);
        Context.Response.ContentType = "text/plain";
        Context.Response.ContentLength64 = buffer.Length;
        Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        Context.Response.Close();
    }
}
