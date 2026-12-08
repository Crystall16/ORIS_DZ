using Microsoft.Data.Sqlite;

namespace MiniHttpServer.ORM;

public class MiniOrm
{
    private readonly string connectionString;

    public MiniOrm(string dbPath)
    {
        connectionString = $"Data Source={dbPath}";
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS Items (Id INTEGER PRIMARY KEY, Name TEXT, Value INTEGER)";
        cmd.ExecuteNonQuery();
    }

    public int Insert(object entity)
    {
        var type = entity.GetType();
        var props = type.GetProperties().Where(p => p.Name != "Id").ToArray();
        var columns = string.Join(", ", props.Select(p => p.Name));
        var values = string.Join(", ", props.Select(p => "@" + p.Name));
        var sql = $"INSERT INTO Items ({columns}) VALUES ({values}); SELECT last_insert_rowid();";

        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        foreach (var p in props)
            cmd.Parameters.AddWithValue("@" + p.Name, p.GetValue(entity) ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Update(object entity)
    {
        var type = entity.GetType();
        var idProp = type.GetProperty("Id");
        var props = type.GetProperties().Where(p => p.Name != "Id").ToArray();
        var sets = string.Join(", ", props.Select(p => $"{p.Name}=@{p.Name}"));
        var sql = $"UPDATE Items SET {sets} WHERE Id=@Id";

        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("@Id", idProp!.GetValue(entity));
        foreach (var p in props)
            cmd.Parameters.AddWithValue("@" + p.Name, p.GetValue(entity) ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var conn = new SqliteConnection(connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "DELETE FROM Items WHERE Id=@Id";
        cmd.Parameters.AddWithValue("@Id", id);
        cmd.ExecuteNonQuery();
    }
}

public class Item
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Value { get; set; }
}
