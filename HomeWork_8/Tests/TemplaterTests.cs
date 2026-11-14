using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests;

[TestClass]
public class TemplaterTests
{
    [TestMethod]
    public void SimpleReplace()
    {
        var t = new HtmlTemplater();
        var result = t.Render("Hello {{name}}", new Dictionary<string, object> { { "name", "Test" } });
        Assert.AreEqual("Hello Test", result);
    }

    [TestMethod]
    public void IfTrue()
    {
        var t = new HtmlTemplater();
        var result = t.Render("{{#if flag}}Yes{{/if}}", new Dictionary<string, object> { { "flag", true } });
        Assert.AreEqual("Yes", result);
    }

    [TestMethod]
    public void IfFalse()
    {
        var t = new HtmlTemplater();
        var result = t.Render("{{#if flag}}Yes{{/if}}", new Dictionary<string, object> { { "flag", false } });
        Assert.AreEqual("", result);
    }
}
