using Microsoft.VisualStudio.TestTools.UnitTesting;
using MyServer.Services;

namespace ORISServer.Tests;

[TestClass]
public class BugValidatorTests
{
    [TestMethod]
    public void Description_TooShort_IsInvalid()
    {
        Assert.IsFalse(BugValidator.IsValidDescription("коротко"));
        Assert.IsFalse(BugValidator.IsValidDescription("123456789")); // 9 символов
    }

    [TestMethod]
    public void Description_ValidLength_IsValid()
    {
        Assert.IsTrue(BugValidator.IsValidDescription("1234567890")); // ровно 10
        Assert.IsTrue(BugValidator.IsValidDescription(new string('а', 200)));
        Assert.IsFalse(BugValidator.IsValidDescription(new string('а', 201)));
    }

    [TestMethod]
    public void Severity_OnlyAllowedValues()
    {
        Assert.IsTrue(BugValidator.IsValidSeverity("low"));
        Assert.IsTrue(BugValidator.IsValidSeverity("MEDIUM"));
        Assert.IsTrue(BugValidator.IsValidSeverity("critical"));
        Assert.IsFalse(BugValidator.IsValidSeverity("high"));
        Assert.IsFalse(BugValidator.IsValidSeverity(""));
    }

    [TestMethod]
    public void Status_OnlyOpenOrResolved()
    {
        Assert.IsTrue(BugValidator.IsValidStatus("open"));
        Assert.IsTrue(BugValidator.IsValidStatus("resolved"));
        Assert.IsFalse(BugValidator.IsValidStatus("closed"));
        Assert.IsFalse(BugValidator.IsValidStatus("in_progress"));
    }
}
