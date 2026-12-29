using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>Both StatisticsController endpoints. Neither depends on today's date.</summary>
[Collection(ApiCollection.Name)]
public class StatisticsTests : ApiTest
{
    [Theory]
    [InlineData("Finance")]
    [InlineData("General")]
    public async Task Company_statistics(string name)
    {
        using var resp = await Api.Get($"Statistics/{name}", As.Employee);
        await Golden.Check($"Statistics/{name}", resp);
    }

    // Own golden files, so the PR that fixes the bug changes only these.
    [Theory]
    [InlineData("Finance")]
    [InlineData("General")]
    public async Task KnownBug_customer_can_read_company_statistics(string name)
    {
        using var resp = await Api.Get($"Statistics/{name}", As.Customer);
        await Golden.Check($"KnownBug/Statistics-{name}-AsCustomer", resp);
    }

    // No employee has a vehicle in the frozen data, so UsedVehicles is 0 there.
    // Give one away and deliver one package to see the counters move.
    [Fact]
    public async Task General_statistics_after_changes()
    {
        await FrozenDatabase.Fresh();

        using var vehicle = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=17", As.Employee);
        using var delivered = await Api.PostForm("Packages/MarkAsDelivered", 8, As.Courier);
        Assert.True(vehicle.IsSuccessStatusCode && delivered.IsSuccessStatusCode, "Preparing the data failed.");

        using var resp = await Api.Get("Statistics/General", As.Employee);
        await Golden.Check("Statistics/General-AfterChanges", resp);

        await FrozenDatabase.Fresh();
    }
}
