using Baseline.Tests.Harness;
using Microsoft.Data.SqlClient;

namespace Baseline.Tests.Tests;

/// <summary>
/// Checks the harness itself, without any API: can this machine restore the
/// frozen copy into that SQL Server? Explicit, so a normal run does not
/// include it; "migrator.py selftest" asks for it by name.
/// </summary>
public class HarnessTests
{
    [Fact(Explicit = true)]
    public void Frozen_database_can_be_restored_twice()
    {
        for (var i = 0; i < 2; i++) // the second time the files already exist
        {
            Database.Restore();
            using var conn = new SqlConnection(Settings.SqlServer + ";Database=" + Settings.DatabaseName);
            conn.Open();
            using var cmd = new SqlCommand("SELECT CONCAT((SELECT COUNT(*) FROM Packages), '|', (SELECT COUNT(*) FROM AspNetUsers))", conn);
            Assert.Equal("200|108", cmd.ExecuteScalar());
        }
    }
}
