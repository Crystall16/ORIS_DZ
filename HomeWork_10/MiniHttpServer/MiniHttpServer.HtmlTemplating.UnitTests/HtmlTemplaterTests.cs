using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.HtmlTemplating.UnitTests;

[TestClass]
public class HtmlTemplaterTests
{
    private readonly HtmlTemplater _templater = new();

    [TestMethod]
    public void SimpleReplace()
    {
        var result = _templater.Render(
            "Hello {{name}}",
            new Dictionary<string, object> { { "name", "Test" } });

        Assert.AreEqual("Hello Test", result);
    }

    [TestMethod]
    public void MissingVariable_RendersEmptyString()
    {
        var result = _templater.Render(
            "Hello {{name}}!",
            new Dictionary<string, object>());

        Assert.AreEqual("Hello !", result);
    }

    [TestMethod]
    public void IfTrue()
    {
        var result = _templater.Render(
            "{{#if flag}}Yes{{/if}}",
            new Dictionary<string, object> { { "flag", true } });

        Assert.AreEqual("Yes", result);
    }

    [TestMethod]
    public void IfFalse()
    {
        var result = _templater.Render(
            "{{#if flag}}Yes{{/if}}",
            new Dictionary<string, object> { { "flag", false } });

        Assert.AreEqual(string.Empty, result);
    }

    [TestMethod]
    public void Each_RendersEveryItem()
    {
        var result = _templater.Render(
            "{{#each items}}<li>{{item}}</li>{{/each}}",
            new Dictionary<string, object>
            {
                { "items", new List<object> { "a", "b", "c" } }
            });

        Assert.AreEqual("<li>a</li><li>b</li><li>c</li>", result);
    }
}
