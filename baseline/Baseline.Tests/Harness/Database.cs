using Microsoft.Data.SqlClient;

namespace Baseline.Tests.Harness;

/// <summary>
/// Puts the database back to the frozen copy (baseline/InstantDeliveryDb.bak).
/// Every test class that reads data starts from the same rows; every test that
/// writes restores again first, so tests never see each other's changes.
/// </summary>
public static class Database
{
    /// <summary>
    /// True once a test has sent a request that may have changed data since the
    /// last restore. Set by Api.Send, cleared by Restore, checked by ApiTest.
    /// </summary>
    public static bool Dirty { get; set; }

    public static void Restore()
    {
        var elsewhere = Settings.ServerBackupFile.Length > 0; // the file is on the server's disk, not on ours
        if (!elsewhere && !File.Exists(Settings.BackupFile))
            throw new InvalidOperationException(
                $"No frozen database at {Settings.BackupFile}. Do exercise 3 (freeze the data) first.");

        using var conn = new SqlConnection(Settings.SqlServer + ";Database=master");
        conn.Open();
        var db = Settings.DatabaseName;
        // Kick out the API's open connections, restore, let them back in.
        Exec(conn, $"IF DB_ID(N'{db}') IS NOT NULL ALTER DATABASE [{db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
        Exec(conn, $"RESTORE DATABASE [{db}] FROM DISK = @bak WITH REPLACE{(elsewhere ? Moves(conn) : "")}", ("@bak", Settings.BackupFile));
        Exec(conn, $"ALTER DATABASE [{db}] SET MULTI_USER");
        Dirty = false;
    }

    /// <summary>
    /// The backup remembers C:\Users\... paths. On a Linux server every file needs a MOVE to a path that exists there.
    /// </summary>
    private static string Moves(SqlConnection conn)
    {
        using var dirCmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260))", conn);
        var dir = (string)dirCmd.ExecuteScalar();
        using var cmd = new SqlCommand("RESTORE FILELISTONLY FROM DISK = @bak", conn);
        cmd.Parameters.AddWithValue("@bak", Settings.BackupFile);
        using var r = cmd.ExecuteReader();
        var sql = "";
        while (r.Read())
        {
            var name = ((string)r["LogicalName"]).Replace("'", "''");
            var ext = (string)r["Type"] == "L" ? "ldf" : "mdf";
            sql += $", MOVE N'{name}' TO N'{dir}{Settings.DatabaseName}_{name}.{ext}'";
        }
        return sql;
    }

    /// <summary>
    /// Change a row the API has no endpoint for, such as the date of an old event. The next test starts from a fresh copy.
    /// </summary>
    public static void Write(string sql)
    {
        Dirty = true;
        using var conn = new SqlConnection($"{Settings.SqlServer};Database={Settings.DatabaseName};Pooling=false");
        conn.Open();
        Exec(conn, sql);
    }

    private static void Exec(SqlConnection conn, string sql, params (string Name, object Value)[] args)
    {
        using var cmd = new SqlCommand(sql, conn) { CommandTimeout = 120 };
        foreach (var (name, value) in args)
            cmd.Parameters.AddWithValue(name, value);
        cmd.ExecuteNonQuery();
    }
}
