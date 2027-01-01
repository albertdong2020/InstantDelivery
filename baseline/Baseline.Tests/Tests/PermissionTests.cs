using System.Text.Json;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// Who may do what after batch 16a (decided 2027-01-01, docs/端点清单.md, bugs 1-4,
/// 12 and 19). The old API lets every logged-in user do everything, so there is
/// nothing to compare with; the golden files used here are only the two refusals.
/// Explicit: verify.sh asks for this class by name.
/// Frozen data: 8 is being delivered by employee 1 (the seed account "courier"),
/// 151 is in the warehouse, employee 50 has no account.
/// </summary>
[Collection(ApiCollection.Name)]
public class PermissionTests : IAsyncLifetime
{
    private static readonly As[] Everyone = [As.Admin, As.Employee, As.Courier, As.Customer];

    public async ValueTask InitializeAsync()
    {
        if (Database.Dirty) await FrozenDatabase.Fresh();
    }

    public async ValueTask DisposeAsync()
    {
        if (Database.Dirty) await FrozenDatabase.Fresh();
    }

    // Each case asks as all four roles. The ids do not exist and the bodies are empty:
    // whoever is let in gets some other answer (200, 400, 404), but not a refusal.
    [Theory(Explicit = true)]
    [InlineData("GET", "Employees/999999", "Employee")]
    [InlineData("GET", "Employees/Page?PageSize=1&PageIndex=1", "Employee")]
    [InlineData("GET", "Employees/Packages/Page?PageSize=1&PageIndex=1", "Employee")]
    [InlineData("GET", "Employees/Vehicles/Page?PageSize=1&PageIndex=1", "Employee")]
    [InlineData("POST", "Employees", "Employee")]
    [InlineData("PUT", "Employees", "Employee")]
    [InlineData("DELETE", "Employees/999999", "Employee")]
    [InlineData("POST", "Employees/ChangeVehicle?employeeId=999999&vehicleId=999999", "Employee")]
    [InlineData("GET", "Employees/LoggedCourierData", "Courier")]
    [InlineData("GET", "Packages/999999", "Employee")]
    [InlineData("GET", "Packages/Employee/Page?PageSize=1&PageIndex=1", "Employee")]
    [InlineData("GET", "Packages/999999/Employee", "Employee")]
    [InlineData("GET", "Packages/AvailableEmployees/Page?packageId=151&PageSize=1&PageIndex=1", "Employee")]
    [InlineData("POST", "Packages/Register", "Employee")]
    [InlineData("POST", "Packages/Assign/999999", "Employee")]
    [InlineData("DELETE", "Packages/999999", "Employee")]
    [InlineData("GET", "Packages/LoggedEmployee/Page?PageSize=1&PageIndex=1", "Courier")]
    [InlineData("POST", "Packages/MarkAsDelivered", "Employee Courier")]
    [InlineData("POST", "Packages/DetachPackageFromEmployee", "Employee Courier")]
    [InlineData("POST", "Packages/999999/CheckIn", "Employee")]
    [InlineData("POST", "Packages/999999/ReturnToWarehouse", "Employee")]
    [InlineData("GET", "Statistics/Finance", "Employee")]
    [InlineData("GET", "Statistics/General", "Employee")]
    [InlineData("GET", "Vehicles/999999", "Employee")]
    [InlineData("GET", "Vehicles/Page?PageSize=1&PageIndex=1", "Employee")]
    [InlineData("GET", "Vehicles/Models", "Employee")]
    [InlineData("GET", "Vehicles/Available/Page?PageSize=1&PageIndex=1", "Employee")]
    [InlineData("POST", "Vehicles", "Employee")]
    [InlineData("POST", "Vehicles/Models", "Employee")]
    [InlineData("PUT", "Vehicles", "Employee")]
    [InlineData("DELETE", "Vehicles/999999", "Employee")]
    public async Task Only_these_roles_get_in(string verb, string path, string allowed)
    {
        var wrong = new List<string>();
        foreach (var who in Everyone)
        {
            using var resp = verb switch
            {
                "GET" => await Api.Get(path, who),
                "DELETE" => await Api.Delete(path, who),
                "PUT" => await Api.Put(path, new { }, who),
                _ => await Api.Post(path, new { }, who),
            };
            var letIn = (int)resp.StatusCode is not (401 or 403);
            if (letIn != allowed.Split(' ').Contains(who.ToString()))
                wrong.Add($"{who}: {(int)resp.StatusCode}");
            else if (!letIn)
                await Golden.Check("Auth/NonAdmin-Refused", resp); // 401 and the usual text, not 403
        }
        Assert.True(wrong.Count == 0, $"{verb} {path} is for {allowed} only, but " + string.Join(", ", wrong));
    }

    // 404, not 401: the pages take a 401 for an expired login and go back to the login page.
    [Theory(Explicit = true)]
    [InlineData("MarkAsDelivered")]
    [InlineData("DetachPackageFromEmployee")]
    public async Task Courier_cannot_touch_the_package_of_someone_else(string action)
    {
        using var assigned = await Api.PostForm("Packages/Assign/151", 2, As.Employee);
        Assert.Equal(200, (int)assigned.StatusCode);
        var history = await History(151);

        using var resp = await Api.PostForm($"Packages/{action}", 151, As.Courier); // employee 1
        Assert.Equal(404, (int)resp.StatusCode);

        Assert.Equal("InDelivery", (await Read("Packages/151")).GetProperty("status").GetString());
        Assert.Equal(2, (await Read("Packages/151/Employee")).GetProperty("id").GetInt32());
        Assert.Equal(history, await History(151));
    }

    [Theory(Explicit = true)]
    [InlineData("MarkAsDelivered", "Delivered")]
    [InlineData("DetachPackageFromEmployee", "NoticeLeft")]
    public async Task Office_staff_may_do_it_for_any_courier(string action, string status)
    {
        using var resp = await Api.PostForm($"Packages/{action}", 8, As.Employee);
        Assert.Equal(200, (int)resp.StatusCode);
        Assert.Equal(status, (await Read("Packages/8")).GetProperty("status").GetString());
    }

    // "customer" becomes a courier without an employee row: nothing is his.
    [Fact(Explicit = true)]
    public async Task Courier_account_without_an_employee_has_no_packages()
    {
        using var changed = await Api.Post("Users/ChangeRole/customer", 1, As.Admin); // 1 = Courier
        Assert.Equal(200, (int)changed.StatusCode);
        var cookie = await Login("customer", "customer123");

        using var page = await Api.Raw(HttpMethod.Get, "Packages/LoggedEmployee/Page?PageSize=5&PageIndex=1", null, cookie);
        Assert.Equal(200, (int)page.StatusCode);
        var body = JsonDocument.Parse(await page.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(0, body.GetProperty("pageCollection").GetArrayLength());
        Assert.Equal(0, body.GetProperty("pageCount").GetInt32());

        foreach (var action in new[] { "MarkAsDelivered", "DetachPackageFromEmployee" })
        {
            using var resp = await Api.Raw(HttpMethod.Post, "Packages/" + action,
                new FormUrlEncodedContent([new KeyValuePair<string, string>("", "8")]), cookie);
            Assert.Equal(404, (int)resp.StatusCode);
        }
        Assert.Equal("InDelivery", (await Read("Packages/8")).GetProperty("status").GetString());
    }

    [Fact(Explicit = true)]
    public async Task Deleted_employee_cannot_log_in()
    {
        using var deleted = await Api.Delete("Employees/1", As.Employee);
        Assert.Equal(200, (int)deleted.StatusCode);

        using var login = await Api.RequestToken("courier", "courier123");
        await Golden.Check("Token/WrongPassword", login); // says nothing about the account
    }

    [Fact(Explicit = true)]
    public async Task Cookie_of_a_deleted_employee_stops_working()
    {
        var cookie = await Login("courier", "courier123");
        using var before = await Api.Raw(HttpMethod.Get, "Account/Roles", null, cookie);
        Assert.Equal(200, (int)before.StatusCode);

        using var deleted = await Api.Delete("Employees/1", As.Employee);
        Assert.Equal(200, (int)deleted.StatusCode);

        using var after = await Api.Raw(HttpMethod.Get, "Account/Roles", null, cookie);
        await Golden.Check("Auth/Anonymous-Refused", after);
        using var someoneElse = await Api.Get("Account/Roles", As.Admin);
        Assert.Equal(200, (int)someoneElse.StatusCode);
    }

    [Fact(Explicit = true)]
    public async Task Employee_without_an_account_can_be_deleted()
    {
        using var deleted = await Api.Delete("Employees/50", As.Employee);
        Assert.Equal(200, (int)deleted.StatusCode);
        using var read = await Api.Get("Employees/50", As.Employee);
        Assert.Equal(404, (int)read.StatusCode);
    }

    private static async Task<JsonElement> Read(string path)
    {
        using var resp = await Api.Get(path, As.Employee);
        Assert.Equal(200, (int)resp.StatusCode);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
    }

    private static async Task<string> History(int id) => (await Read($"Packages/{id}/History")).GetRawText();

    /// <summary>A new login, not the one Api keeps for the seed accounts.</summary>
    private static async Task<string> Login(string user, string password)
    {
        using var login = await Api.RequestToken(user, password);
        Assert.Equal(200, (int)login.StatusCode);
        return string.Join("; ", login.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));
    }
}
