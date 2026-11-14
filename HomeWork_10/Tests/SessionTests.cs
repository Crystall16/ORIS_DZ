using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class SessionTests
{
    [TestMethod]
    public void CreateAndValidateSession()
    {
        var service = new UserSessionService();
        var id = service.CreateSession("test");
        Assert.IsTrue(service.IsValid(id));
        Assert.AreEqual("test", service.GetUsername(id));
    }

    [TestMethod]
    public void RemoveSession()
    {
        var service = new UserSessionService();
        var id = service.CreateSession("test");
        service.RemoveSession(id);
        Assert.IsFalse(service.IsValid(id));
    }
}
