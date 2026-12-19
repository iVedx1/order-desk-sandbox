using Microsoft.Data.Sqlite;

namespace OrderDesk.Data;

/// <summary>Opens connections to the SQLite file and creates it on first run.</summary>
public class Database
{
    private readonly string _path;
    private readonly string _connectionString;

    public Database(string path)
    {
        _path = path;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
        }.ToString();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>
    /// Creates the database from sql/schema.sql and sql/seed.sql if the file does not exist.
    /// Returns true if it was created.
    /// </summary>
    public bool EnsureCreated()
    {
        if (File.Exists(_path)) return false;

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        try
        {
            using var connection = Open();
            using var transaction = connection.BeginTransaction();
            RunScript(connection, "schema.sql");
            RunScript(connection, "seed.sql");
            transaction.Commit();
        }
        catch
        {
            // Don't leave a half-built file behind, or the next run would skip creation.
            SqliteConnection.ClearAllPools();
            File.Delete(_path);
            throw;
        }
        return true;
    }

    private static void RunScript(SqliteConnection connection, string fileName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "sql", fileName));
        command.ExecuteNonQuery();
    }
}
