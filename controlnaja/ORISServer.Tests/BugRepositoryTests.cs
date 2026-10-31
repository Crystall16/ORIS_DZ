using Microsoft.VisualStudio.TestTools.UnitTesting;
using MyServer.Services;

namespace ORISServer.Tests;

[TestClass]
public class BugRepositoryTests
{
    private BugRepository _repo = null!;

    [TestInitialize]
    public void Setup() => _repo = new BugRepository();

    [TestMethod]
    public void Create_SetsOpenStatusAndIncrementsId()
    {
        var bug = _repo.Create("Описание ошибки минимум десять символов", "critical");

        Assert.AreEqual(1, bug.Id);
        Assert.AreEqual("open", bug.Status);
        Assert.AreEqual("critical", bug.Severity);
        Assert.AreEqual(1, _repo.CountOpenCritical());
    }

    [TestMethod]
    public void Update_ChangesFields_AndCountUpdates()
    {
        var bug = _repo.Create("Описание ошибки минимум десять символов", "critical");
        Assert.AreEqual(1, _repo.CountOpenCritical());

        bool ok = _repo.Update(bug.Id, "Новое описание ошибки длиннее десяти", "low", "resolved");
        Assert.IsTrue(ok);
        Assert.AreEqual(0, _repo.CountOpenCritical());

        var updated = _repo.GetById(bug.Id);
        Assert.IsNotNull(updated);
        Assert.AreEqual("low", updated.Severity);
        Assert.AreEqual("resolved", updated.Status);
    }

    [TestMethod]
    public void GetAll_FiltersBySeverity()
    {
        _repo.Create("Описание первой ошибки достаточно длинное", "low");
        _repo.Create("Описание второй ошибки тоже достаточно", "critical");
        _repo.Create("Описание третьей ошибки тоже длинное", "critical");

        var all = _repo.GetAll();
        Assert.AreEqual(3, all.Count);

        var critical = _repo.GetAll("critical");
        Assert.AreEqual(2, critical.Count);
        Assert.IsTrue(critical.All(b => b.Severity == "critical"));
    }

    [TestMethod]
    public void Update_NonExisting_ReturnsFalse()
    {
        Assert.IsFalse(_repo.Update(999, "Описание ошибки минимум десять символов", "low", "open"));
    }
}
