using System.Net;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Controllers;

[Controller]
public class AuthController : BaseController
{
    [Post]
    public IHttpResult Login(
        string login,
        string password)
    {
        const string testLogin = "student";
        const string testPassword = "test123";

        if (login != testLogin ||
            password != testPassword)
        {
            return new JsonResult(
                new
                {
                    Success = false,
                    Message = "Неверный логин или пароль"
                },
                401);
        }

        int userId = 1;
        string sessionId =
            SessionService.CreateSession(userId);

        var cookie = new Cookie(
            AuthenticationDefaults.SessionCookieName,
            sessionId,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddMinutes(30)
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            Success = true,
            Message = "Вход выполнен"
        });
    }

    [Post]
    public IHttpResult Logout()
    {
        string? sessionId = Context.Request.Cookies[
            AuthenticationDefaults.SessionCookieName]?.Value;

        SessionService.RemoveSession(sessionId);

        var cookie = new Cookie(
            AuthenticationDefaults.SessionCookieName,
            string.Empty,
            "/")
        {
            HttpOnly = true,
            Secure = Context.Request.IsSecureConnection,
            Expires = DateTime.UtcNow.AddDays(-1)
        };

        Context.Response.SetCookie(cookie);

        return Json(new
        {
            Success = true,
            Message = "Выход выполнен"
        });
    }
}
