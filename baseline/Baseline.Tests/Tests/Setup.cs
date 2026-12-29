using Baseline.Tests.Harness;


namespace Baseline.Tests.Tests;

/// <summary>
/// All tests sit in this one collection, so xUnit runs them one at a time.
/// One restore before the read-only tests. Tests that write call
/// <see cref="Fresh"/> themselves, so the order of tests never matters.
/// </summary>
public sealed class FrozenDatabase : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await Fresh();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public static async Task Fresh()
    {
        Database.Restore();
        await Api.WarmUp();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<FrozenDatabase>
{
    public const string Name = "api";
}
