using System.Net;
using System.Text;

public class CookieController : BaseController
{
    public void Set()
    {
        SetCookie("test", "hello");
        var buffer = Encoding.UTF8.GetBytes("Cookie set");
        Context.Response.ContentType = "text/plain";
        Context.Response.ContentLength64 = buffer.Length;
        Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        Context.Response.Close();
    }

    public void Get()
    {
        var val = GetCookie("test") ?? "no cookie";
        var buffer = Encoding.UTF8.GetBytes("Cookie: " + val);
        Context.Response.ContentType = "text/plain";
        Context.Response.ContentLength64 = buffer.Length;
        Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        Context.Response.Close();
    }

    public void Delete()
    {
        DeleteCookie("test");
        var buffer = Encoding.UTF8.GetBytes("Cookie deleted");
        Context.Response.ContentType = "text/plain";
        Context.Response.ContentLength64 = buffer.Length;
        Context.Response.OutputStream.Write(buffer, 0, buffer.Length);
        Context.Response.Close();
    }
}
