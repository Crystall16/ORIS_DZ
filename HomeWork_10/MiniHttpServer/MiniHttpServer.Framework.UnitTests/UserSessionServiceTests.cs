using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class UserSessionServiceTests
{
    [TestMethod]
    public void CreateSession_ReturnsNonEmptySessionId()
    {
        var service = new UserSessionService();

        string sessionId = service.CreateSession(1);

        Assert.IsFalse(string.IsNullOrWhiteSpace(sessionId));
    }

    [TestMethod]
    public void GetUserId_ValidSession_ReturnsUserId()
    {
        var service = new UserSessionService();
        string sessionId = service.CreateSession(42);

        Assert.AreEqual(42, service.GetUserId(sessionId));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("   ")]
    [DataRow("unknown-session-id")]
    public void GetUserId_MissingOrUnknownSessionId_ReturnsNull(string? sessionId)
    {
        var service = new UserSessionService();
        service.CreateSession(1);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void GetUserId_ExpiredSession_ReturnsNull()
    {
        var clock = new FakeTimeProvider();
        var service = new UserSessionService(TimeSpan.FromMinutes(30), clock);
        string sessionId = service.CreateSession(1);

        clock.Advance(TimeSpan.FromMinutes(29));
        Assert.AreEqual(1, service.GetUserId(sessionId));

        clock.Advance(TimeSpan.FromMinutes(2));
        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_MakesSessionInvalid()
    {
        var service = new UserSessionService();
        string sessionId = service.CreateSession(1);

        service.RemoveSession(sessionId);

        Assert.IsNull(service.GetUserId(sessionId));
    }

    [TestMethod]
    public void RemoveSession_NullOrUnknown_DoesNotThrow()
    {
        var service = new UserSessionService();

        service.RemoveSession(null);
        service.RemoveSession("unknown");
    }

    [TestMethod]
    public void CreateSession_ManyTimes_ReturnsUniqueIds()
    {
        var service = new UserSessionService();

        var ids = Enumerable.Range(0, 1000)
            .Select(_ => service.CreateSession(1))
            .ToList();

        Assert.AreEqual(ids.Count, ids.Distinct().Count());
    }
}
