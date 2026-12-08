using System.Reflection;
using MiniHttpServer.Controllers;
using MiniHttpServer.Framework.Attributes;

namespace MiniHttpServer.Framework.UnitTests;

[TestClass]
public class AuthorizeAttributeTests
{
    [TestMethod]
    public void PublicMethod_HasNoAuthorizeAttribute()
    {
        MethodInfo method = typeof(CookieController).GetMethod(nameof(CookieController.Set))!;

        Assert.IsFalse(method.IsDefined(typeof(AuthorizeAttribute), true));
    }

    [TestMethod]
    public void ProfileMethod_HasAuthorizeAttribute()
    {
        MethodInfo method = typeof(UserController).GetMethod(nameof(UserController.Profile))!;

        Assert.IsTrue(method.IsDefined(typeof(AuthorizeAttribute), true));
    }

    [TestMethod]
    public void AttributeCanBeAppliedToClassAndMethod()
    {
        var usage = typeof(AuthorizeAttribute).GetCustomAttribute<AttributeUsageAttribute>()!;

        Assert.IsTrue(usage.ValidOn.HasFlag(AttributeTargets.Class));
        Assert.IsTrue(usage.ValidOn.HasFlag(AttributeTargets.Method));
    }
}
