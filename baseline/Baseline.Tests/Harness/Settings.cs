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

    /// <summary>
    /// How the API under test knows who is calling. "bearer" (default): the old
    /// API, POST /Token. "cookie": the new API, POST /Account/Login.
    /// </summary>
    public static bool CookieLogin { get; } = Env("BASELINE_AUTH", "bearer") switch
    {
        "bearer" => false,
        "cookie" => true,
        var other => throw new InvalidOperationException($"BASELINE_AUTH={other}: use bearer or cookie"),
    };

    /// <summary>Run only the cases of migration batches up to this one. 0 = all of them (the default).</summary>
    public static int Batch { get; } = int.Parse(Env("BASELINE_BATCH", "0"));

    /// <summary>
    /// Bug-fix batches already in the API under test, e.g. "16a 16b". The cases that
    /// recorded those bugs are skipped. Empty (the default) for the old API.
    /// </summary>
    public static string[] Fixed { get; } = Env("BASELINE_FIXED", "").Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>If set, every case that really runs adds one line here, so verify.sh can count them.</summary>
    public static string RunLog { get; } = Env("BASELINE_RUN_LOG", "");

    public static string DatabaseName { get; } = Env("BASELINE_DB", "InstantDeliveryDb");

    /// <summary>baseline/ folder in the repo, found by walking up from the test binaries.</summary>
    public static string BaselineDir => Dir.Value;
    private static readonly Lazy<string> Dir = new(FindBaselineDir); // lazy: DomainCheck uses this class too, outside baseline/

    /// <summary>
    /// The path of the frozen copy as SQL SERVER sees it. Empty = same machine
    /// (LocalDb). Set when SQL Server runs in a container that mounts baseline/.
    /// </summary>
    public static string ServerBackupFile { get; } = Env("BASELINE_BAK", "");

    public static string BackupFile =>
        ServerBackupFile.Length > 0 ? ServerBackupFile : Path.Combine(BaselineDir, "InstantDeliveryDb.bak");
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
