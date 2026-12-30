using Baseline.Tests.Harness;


namespace Baseline.Tests.Tests;

/// <summary>
/// All tests sit in this one collection, so xUnit runs them one at a time.
/// One restore before the first test. After that <see cref="ApiTest"/> restores
/// whenever an earlier test left changes behind, so the order never matters.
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

/// <summary>
/// Base of every test class. xUnit calls InitializeAsync before each test case.
/// A failed Golden.Check throws, so the Fresh() at the end of a writing test
/// does not run; without this check the next tests would read its leftovers
/// and fail too, hiding which one is really broken.
/// </summary>
public abstract class ApiTest : IAsyncLifetime
{
    public async ValueTask InitializeAsync()
    {
        Batches.SkipIfLater();
        if (Database.Dirty) await FrozenDatabase.Fresh();
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<FrozenDatabase>
{
    public const string Name = "api";
}
