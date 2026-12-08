using System.Net;
using System.Net.Sockets;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Configuration;
using MiniHttpServer.Framework.Handlers;
using MiniHttpServer.Framework.Http;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests;

/// <summary>
/// Полный сценарий на настоящем HTTP-сервере:
/// вход, Cookie, защищённый маршрут, выход, отказ в доступе.
/// </summary>
[TestClass]
public class AuthenticationFlowTests
{
    private FakeTimeProvider _clock = null!;
    private HttpServer _server = null!;
    private HttpClient _client = null!;

    [TestInitialize]
    public void Start()
    {
        _clock = new FakeTimeProvider();
        var sessions = new UserSessionService(TimeSpan.FromMinutes(30), _clock);

        var controllers = new ControllersHandler(sessions, typeof(UserController).Assembly);
        controllers.Successor = new NotFoundHandler();

        int port = GetFreePort();
        _server = new HttpServer(
            new AppSettings { Host = "127.0.0.1", Port = port },
            controllers);
        _server.Start();

        _client = new HttpClient(new HttpClientHandler { UseCookies = false })
        {
            BaseAddress = new Uri($"http://127.0.0.1:{port}/")
        };
    }

    [TestCleanup]
    public void Stop()
    {
        _client.Dispose();
        _server.Stop();
    }

    [TestMethod]
    public async Task Profile_WithoutCookie_Returns401()
    {
        var response = await _client.GetAsync("user/profile");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Login_WrongPassword_Returns401_WithoutCookie()
    {
        var response = await Login("student", "wrong");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.IsFalse(response.Headers.Contains("Set-Cookie"));
    }

    [TestMethod]
    public async Task FullScenario_Login_Profile_Logout_Profile()
    {
        var login = await Login("student", "test123");
        Assert.AreEqual(HttpStatusCode.OK, login.StatusCode);
        string sessionId = ReadSessionId(login);
        Assert.IsFalse(string.IsNullOrEmpty(sessionId));

        var profile = await GetProfile(sessionId);
        Assert.AreEqual(HttpStatusCode.OK, profile.StatusCode);
        StringAssert.Contains(await profile.Content.ReadAsStringAsync(), "Личный кабинет");

        var logout = await Post("auth/logout", sessionId);
        Assert.AreEqual(HttpStatusCode.OK, logout.StatusCode);

        var afterLogout = await GetProfile(sessionId);
        Assert.AreEqual(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [TestMethod]
    public async Task Profile_UnknownSessionId_Returns401()
    {
        var response = await GetProfile("00000000000000000000000000000000");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task Profile_ExpiredSession_Returns401()
    {
        string sessionId = ReadSessionId(await Login("student", "test123"));

        _clock.Advance(TimeSpan.FromMinutes(31));

        var response = await GetProfile(sessionId);
        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [TestMethod]
    public async Task CookieController_SetGetDelete()
    {
        var set = await _client.GetAsync("cookie/set");
        Assert.AreEqual(HttpStatusCode.OK, set.StatusCode);
        StringAssert.Contains(set.Headers.GetValues("Set-Cookie").First(), "testCookie=HelloWorld");

        var request = new HttpRequestMessage(HttpMethod.Get, "cookie/get");
        request.Headers.Add("Cookie", "testCookie=HelloWorld");
        string json = await (await _client.SendAsync(request)).Content.ReadAsStringAsync();
        StringAssert.Contains(json, "HelloWorld");

        var delete = await _client.GetAsync("cookie/delete");
        StringAssert.Contains(delete.Headers.GetValues("Set-Cookie").First(), "testCookie=");
    }

    [TestMethod]
    public async Task UnknownRoute_Returns404()
    {
        var response = await _client.GetAsync("no/such/route");

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    private Task<HttpResponseMessage> Login(string login, string password)
        => _client.PostAsync("auth/login", new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["login"] = login,
                ["password"] = password
            }));

    private Task<HttpResponseMessage> GetProfile(string sessionId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "user/profile");
        request.Headers.Add("Cookie", $"sessionId={sessionId}");
        return _client.SendAsync(request);
    }

    private Task<HttpResponseMessage> Post(string url, string sessionId)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Cookie", $"sessionId={sessionId}");
        return _client.SendAsync(request);
    }

    private static string ReadSessionId(HttpResponseMessage response)
    {
        string header = response.Headers.GetValues("Set-Cookie")
            .First(h => h.StartsWith("sessionId=", StringComparison.Ordinal));

        return header.Split(';')[0]["sessionId=".Length..];
    }

    private static int GetFreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }
}
