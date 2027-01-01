using System.Text.Json;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// The data logic after batch 16b (docs/端点清单.md, bugs 7, 8, 10 and 16). The
/// old API does these wrong, so there is nothing to compare with and no golden
/// files. Explicit: verify.sh asks for this class by name.
/// Frozen data: nobody has a vehicle and "customer" has no packages; 151 (86 kg)
/// is in the warehouse; employee 51 carries nothing; vehicles 17 and 18 carry
/// 665 kg, vehicle 1 carries 40; the next new package is 201.
/// </summary>
[Collection(ApiCollection.Name)]
public class DataLogicTests : IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await FrozenDatabase.Fresh();

    public async ValueTask DisposeAsync() => await FrozenDatabase.Fresh();

    // --- Bug 8: who can take a package

    [Fact(Explicit = true)]
    public async Task Employee_who_carries_nothing_is_available()
    {
        await GiveVehicle(51, 18);
        Assert.Equal(new[] { 51 }, await AvailableFor(151));
    }

    // The package itself does not count as load, so this is "nothing" too.
    [Fact(Explicit = true)]
    public async Task Employee_who_carries_only_this_package_is_available()
    {
        await GiveVehicle(51, 18);
        using var assigned = await Api.PostForm("Packages/Assign/151", 51, As.Employee);
        Assert.Equal(200, (int)assigned.StatusCode);
        Assert.Equal(new[] { 51 }, await AvailableFor(151));
    }

    [Fact(Explicit = true)]
    public async Task Employee_who_carries_nothing_still_needs_a_big_enough_vehicle()
    {
        await GiveVehicle(51, 1);
        Assert.Empty(await AvailableFor(151));
    }

    // --- Bug 7: assigning what does not exist

    [Theory(Explicit = true)]
    [InlineData(999999, 1)]
    [InlineData(151, 999999)]
    [InlineData(999999, 999999)]
    public async Task Assigning_an_unknown_package_or_employee_is_not_found(int package, int employee)
    {
        var history = await History(151);
        using var resp = await Api.PostForm($"Packages/Assign/{package}", employee, As.Employee);
        Assert.Equal(404, (int)resp.StatusCode);
        Assert.Equal("", await resp.Content.ReadAsStringAsync());

        Assert.Equal("InWarehouse", (await Read("Packages/151")).GetProperty("status").GetString());
        Assert.Equal(history, await History(151));
    }

    // --- Bug 10: an unknown vehicle

    [Fact(Explicit = true)]
    public async Task Unknown_vehicle_is_not_found_and_the_current_one_stays()
    {
        await GiveVehicle(1, 17);
        const string drivers = "Employees/Vehicles/Page?PageSize=1&PageIndex=1&SortDirection=&SortProperty=&FirstName=Ted&LastName=Kolonko";
        var before = (await Read(drivers)).GetRawText();

        using var resp = await Api.PostEmpty("Employees/ChangeVehicle?employeeId=1&vehicleId=999999", As.Employee);
        Assert.Equal(404, (int)resp.StatusCode);
        Assert.Equal(before, (await Read(drivers)).GetRawText());
    }

    // --- Bug 16: the customer's statistics

    [Fact(Explicit = true)]
    public async Task Package_counts_once_however_long_its_history()
    {
        await Send();
        await Send();
        await Deliver(201); // now four lines of history; 202 has one
        var cost = (await Read("Packages/201")).GetProperty("cost").GetDecimal()
                   + (await Read("Packages/202")).GetProperty("cost").GetDecimal();

        var (month, week) = await Statistics();
        Assert.Equal([(2, cost)], month);
        Assert.Equal([(2, cost)], week);
    }

    // Sent a year ago, delivered today: it belongs to last year. A year back is
    // outside this year and this week on any day the test runs.
    [Fact(Explicit = true)]
    public async Task Package_counts_on_the_day_it_was_sent()
    {
        await Send();
        Database.Write("UPDATE PackageHistory SET [Date] = DATEADD(year, -1, [Date]) WHERE Package_Id = 201"); // one line: sent
        await Deliver(201);

        var (month, week) = await Statistics();
        Assert.Empty(month);
        Assert.Empty(week);
    }

    private static async Task Send()
    {
        using var sent = await Api.Post("Customers/SendPackage", new
        {
            Weight = 5, Height = 20, Width = 30, Length = 40, Sender = "A", Recipient = "B",
            ShippingAddress = new { City = "Radom", Country = "Polska" },
        }, As.Customer);
        Assert.Equal(200, (int)sent.StatusCode);
    }

    private static async Task Deliver(int id)
    {
        using var checkedIn = await Api.PostEmpty($"Packages/{id}/CheckIn", As.Employee);
        using var assigned = await Api.PostForm($"Packages/Assign/{id}", 1, As.Employee);
        using var delivered = await Api.PostForm("Packages/MarkAsDelivered", id, As.Employee);
        Assert.Equal((200, 200, 200), ((int)checkedIn.StatusCode, (int)assigned.StatusCode, (int)delivered.StatusCode));
    }

    private static async Task<((int, decimal)[] Month, (int, decimal)[] Week)> Statistics()
    {
        var body = await Read("Customers/Packages/Statistics", As.Customer);
        (int, decimal)[] Rows(string name) => body.GetProperty(name).EnumerateArray()
            .Select(r => (r.GetProperty("count").GetInt32(), r.GetProperty("cost").GetDecimal())).ToArray();
        return (Rows("monthStatistics"), Rows("weekStatistics"));
    }

    private static async Task GiveVehicle(int employee, int vehicle)
    {
        using var resp = await Api.PostEmpty($"Employees/ChangeVehicle?employeeId={employee}&vehicleId={vehicle}", As.Employee);
        Assert.Equal(200, (int)resp.StatusCode);
    }

    private static async Task<int[]> AvailableFor(int package) =>
        (await Read($"Packages/AvailableEmployees/Page?packageId={package}&PageSize=5&PageIndex=1&SortDirection=&SortProperty="))
            .GetProperty("pageCollection").EnumerateArray().Select(e => e.GetProperty("id").GetInt32()).ToArray();

    private static async Task<string> History(int id) => (await Read($"Packages/{id}/History")).GetRawText();

    private static async Task<JsonElement> Read(string path, As who = As.Employee)
    {
        using var resp = await Api.Get(path, who);
        Assert.Equal(200, (int)resp.StatusCode);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
    }
}
