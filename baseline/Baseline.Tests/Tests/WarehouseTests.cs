using System.Text.Json;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// The two endpoints the old API never had (decided 2026-12-30): a package sent
/// on the web site can be checked in at the warehouse, and a package for which
/// a notice was left can come back to it. Nothing to compare with, so no golden
/// files. Explicit, because the old API answers 404; verify.sh asks for them by
/// class name. Frozen data: 8 is being delivered by employee 1, 151 is in the
/// warehouse.
/// </summary>
[Collection(ApiCollection.Name)]
public class WarehouseTests : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await FrozenDatabase.Fresh();

    public async ValueTask DisposeAsync() => await FrozenDatabase.Fresh();

    private static async Task<int> Post(string path, As who)
    {
        using var resp = await Api.PostEmpty(path, who);
        return (int)resp.StatusCode;
    }

    private static async Task<JsonElement> Read(string path, As who)
    {
        using var resp = await Api.Get(path, who);
        Assert.Equal(200, (int)resp.StatusCode);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
    }

    private static async Task<string?> Status(int id) =>
        (await Read($"Packages/{id}", As.Employee)).GetProperty("status").GetString();

    /// <summary>Newest first, as one string: "Delivered, HandedToCourier, RegisteredInWarehouse".</summary>
    private static async Task<string> History(int id) =>
        string.Join(", ", (await Read($"Packages/{id}/History", As.Anonymous)).EnumerateArray().Select(e => e.GetProperty("eventType").GetString()));

    [Fact(Explicit = true)]
    public async Task Package_sent_on_the_web_site_can_be_checked_in()
    {
        var package = new
        {
            Weight = 5, Height = 20, Width = 30, Length = 40, Sender = "A", Recipient = "B",
            ShippingAddress = new { City = "Radom", Country = "Polska" },
        };
        using var sent = await Api.Post("Customers/SendPackage", package, As.Customer);
        Assert.Equal(200, (int)sent.StatusCode);
        Assert.Equal("AtClientsLocation", await Status(201)); // 200 packages are frozen, so this one is 201

        Assert.Equal(200, await Post("Packages/201/CheckIn", As.Employee));
        Assert.Equal("InWarehouse", await Status(201));
        Assert.Equal("RegisteredInWarehouse, ReadyToPickFromSender", await History(201));
        Assert.Equal(400, await Post("Packages/201/CheckIn", As.Employee)); // a second time: already there
        Assert.Equal("RegisteredInWarehouse, ReadyToPickFromSender", await History(201));
    }

    [Fact(Explicit = true)]
    public async Task After_a_notice_a_package_can_go_out_again()
    {
        using var detached = await Api.PostForm("Packages/DetachPackageFromEmployee", 8, As.Courier);
        Assert.Equal(200, (int)detached.StatusCode);

        Assert.Equal(200, await Post("Packages/8/ReturnToWarehouse", As.Employee));
        Assert.Equal("InWarehouse", await Status(8));

        using var assigned = await Api.PostForm("Packages/Assign/8", 2, As.Employee);
        Assert.Equal(200, (int)assigned.StatusCode);
        Assert.Equal("InDelivery", await Status(8));
        Assert.StartsWith("HandedToCourier, RegisteredInWarehouse, NoticeLeft, ", await History(8));
    }

    [Theory(Explicit = true)]
    [InlineData("CheckIn", 151)]
    [InlineData("CheckIn", 8)]
    [InlineData("ReturnToWarehouse", 151)]
    [InlineData("ReturnToWarehouse", 8)]
    public async Task Package_in_another_state_is_refused_and_unchanged(string action, int id)
    {
        var (status, history) = (await Status(id), await History(id));
        Assert.Equal(400, await Post($"Packages/{id}/{action}", As.Employee));
        Assert.Equal(status, await Status(id));
        Assert.Equal(history, await History(id));
    }

    [Theory(Explicit = true)]
    [InlineData("CheckIn")]
    [InlineData("ReturnToWarehouse")]
    public async Task Unknown_package_is_not_found(string action) =>
        Assert.Equal(404, await Post($"Packages/999999/{action}", As.Employee));

    // The old endpoints let every logged-in user write (known bug). New ones do not repeat that.
    [Theory(Explicit = true)]
    [InlineData("CheckIn", As.Anonymous)]
    [InlineData("CheckIn", As.Customer)]
    [InlineData("CheckIn", As.Courier)]
    [InlineData("CheckIn", As.Admin)]
    [InlineData("ReturnToWarehouse", As.Customer)]
    public async Task Only_office_staff_may_do_it(string action, As who) =>
        Assert.Equal(401, await Post($"Packages/151/{action}", who));
}
