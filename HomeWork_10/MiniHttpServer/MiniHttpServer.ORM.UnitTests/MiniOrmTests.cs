using Microsoft.Data.Sqlite;
using MiniHttpServer.ORM;

namespace MiniHttpServer.ORM.UnitTests;

[TestClass]
public class MiniOrmTests
{
    private string _dbPath = null!;
    private MiniOrm _orm = null!;

    [TestInitialize]
    public void Init()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"orm-{Guid.NewGuid():N}.db");
        _orm = new MiniOrm(_dbPath);
    }

    [TestCleanup]
    public void Cleanup()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }

    [TestMethod]
    public void Insert_ReturnsNewId_AndStoresRow()
    {
        int id = _orm.Insert(new Item { Name = "Test", Value = 42 });

        Assert.IsTrue(id > 0);
        Assert.AreEqual(("Test", 42L), ReadRow(id));
    }

    [TestMethod]
    public void Update_ChangesRow()
    {
        var item = new Item { Name = "Old", Value = 1 };
        item.Id = _orm.Insert(item);

        item.Name = "New";
        item.Value = 2;
        _orm.Update(item);

        Assert.AreEqual(("New", 2L), ReadRow(item.Id));
    }

    [TestMethod]
    public void Delete_RemovesRow()
    {
        int id = _orm.Insert(new Item { Name = "Temp", Value = 5 });

        _orm.Delete(id);

        Assert.IsNull(ReadRow(id));
    }

    private (string Name, long Value)? ReadRow(int id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Name, Value FROM Items WHERE Id = @Id";
        command.Parameters.AddWithValue("@Id", id);
        using var reader = command.ExecuteReader();

        return reader.Read()
            ? (reader.GetString(0), reader.GetInt64(1))
            : null;
    }
}
