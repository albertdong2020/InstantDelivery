namespace Baseline.Tests.Harness;

/// <summary>
/// Everything the harness needs from outside, read from environment variables
/// so the same tests run against the old API, the new API, locally or in CI.
/// </summary>
public static class Settings
{
    /// <summary>API root, ending in "/". Old API under IIS Express: http://localhost:13600/</summary>
    public static Uri BaseUrl { get; } =
        new(Env("BASELINE_URL", "http://localhost:13600/").TrimEnd('/') + "/");

    /// <summary>"record" writes golden files from the API's answers; "verify" (default) compares.</summary>
    public static bool Recording { get; } =
        Env("BASELINE_MODE", "verify").Equals("record", StringComparison.OrdinalIgnoreCase);

    /// <summary>SQL Server that hosts InstantDeliveryDb. The harness restores the frozen copy there.</summary>
    public static string SqlServer { get; } =
        Env("BASELINE_SQL", @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true");

    public static string DatabaseName { get; } = Env("BASELINE_DB", "InstantDeliveryDb");

    /// <summary>baseline/ folder in the repo, found by walking up from the test binaries.</summary>
    public static string BaselineDir { get; } = FindBaselineDir();

    public static string BackupFile => Path.Combine(BaselineDir, "InstantDeliveryDb.bak");
    public static string GoldenDir => Path.Combine(BaselineDir, "golden");

    private static string Env(string name, string fallback) =>
        Environment.GetEnvironmentVariable(name) is { Length: > 0 } v ? v : fallback;

    private static string FindBaselineDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "Baseline.Tests", "Baseline.Tests.csproj")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new InvalidOperationException("Cannot find the baseline/ folder above " + AppContext.BaseDirectory);
    }
}
