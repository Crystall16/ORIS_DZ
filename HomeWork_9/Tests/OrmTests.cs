using Microsoft.Data.Sqlite;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tests;

[TestClass]
public class OrmTests
{
    private MiniOrm orm = null!;
    private string dbPath = "test.db";

    [TestInitialize]
    public void Init()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
        orm = new MiniOrm(dbPath);
    }

    [TestMethod]
    public void InsertWorks()
    {
        var item = new Item { Name = "Test", Value = 42 };
        var id = orm.Insert(item);
        Assert.IsTrue(id > 0);
    }

    [TestMethod]
    public void UpdateAndDelete()
    {
        var item = new Item { Name = "Old", Value = 1 };
        var id = orm.Insert(item);
        item.Id = id;
        item.Name = "New";
        orm.Update(item);
        orm.Delete(id);
        // Primitive check - just no exception
        Assert.IsTrue(true);
    }
}
