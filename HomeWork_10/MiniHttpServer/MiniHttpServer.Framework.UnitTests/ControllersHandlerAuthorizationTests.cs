using System.Reflection;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class ControllersHandlerAuthorizationTests
{
    private static readonly MethodInfo Public =
        typeof(CookieController).GetMethod(nameof(CookieController.Get))!;

    private static readonly MethodInfo Protected =
        typeof(UserController).GetMethod(nameof(UserController.Profile))!;

    private UserSessionService _sessions = null!;
    private ControllersHandler _handler = null!;

    [TestInitialize]
    public void Init()
    {
        _sessions = new UserSessionService();
        _handler = new ControllersHandler(_sessions, typeof(UserController).Assembly);
    }

    [TestMethod]
    public void IsAuthorized_MethodWithoutAuthorize_AllowsAnonymous()
    {
        Assert.IsTrue(_handler.IsAuthorized(typeof(CookieController), Public, null));
    }

    [TestMethod]
    public void IsAuthorized_ValidSession_AllowsAccess()
    {
        string sessionId = _sessions.CreateSession(1);

        Assert.IsTrue(_handler.IsAuthorized(typeof(UserController), Protected, sessionId));
    }

    [TestMethod]
    public void IsAuthorized_NoSession_DeniesAccess()
    {
        Assert.IsFalse(_handler.IsAuthorized(typeof(UserController), Protected, null));
    }

    [TestMethod]
    public void IsAuthorized_UnknownSession_DeniesAccess()
    {
        Assert.IsFalse(_handler.IsAuthorized(typeof(UserController), Protected, "unknown"));
    }

    [TestMethod]
    public void IsAuthorized_RemovedSession_DeniesAccess()
    {
        string sessionId = _sessions.CreateSession(1);
        _sessions.RemoveSession(sessionId);

        Assert.IsFalse(_handler.IsAuthorized(typeof(UserController), Protected, sessionId));
    }
}
