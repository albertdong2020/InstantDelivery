using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// Who is let in. 39 of the 43 endpoints need a login; Token, Customers/Register,
/// Packages/{id}/History and Packages/Cost do not.
/// </summary>
[Collection(ApiCollection.Name)]
public class AuthTests : ApiTest
{
    // One golden file for all 39: the refusal is the same everywhere. IDs do not
    // exist and bodies are empty, so if a new API forgets [Authorize] on a write,
    // the test fails without changing the data for the tests after it.
    [Theory]
    [InlineData("GET", "Account/Roles")]
    [InlineData("POST", "Account/ChangePassword")]
    [InlineData("GET", "Customers/Packages/Page?pageSize=1&pageIndex=1")]
    [InlineData("GET", "Customers/Address")]
    [InlineData("POST", "Customers/SendPackage")]
    [InlineData("GET", "Customers/Profile")]
    [InlineData("GET", "Customers/Packages/Statistics")]
    [InlineData("POST", "Customers/UpdateProfile")]
    [InlineData("GET", "Employees/LoggedCourierData")]
    [InlineData("GET", "Employees/999999")]
    [InlineData("GET", "Employees/Page?PageSize=1&PageIndex=1")]
    [InlineData("GET", "Employees/Packages/Page?PageSize=1&PageIndex=1")]
    [InlineData("GET", "Employees/Vehicles/Page?PageSize=1&PageIndex=1")]
    [InlineData("POST", "Employees")]
    [InlineData("PUT", "Employees")]
    [InlineData("DELETE", "Employees/999999")]
    [InlineData("POST", "Employees/ChangeVehicle?employeeId=999999&vehicleId=999999")]
    [InlineData("GET", "Packages/999999")]
    [InlineData("GET", "Packages/Employee/Page?PageSize=1&PageIndex=1")]
    [InlineData("GET", "Packages/LoggedEmployee/Page?PageSize=1&PageIndex=1")]
    [InlineData("POST", "Packages/Register")]
    [InlineData("POST", "Packages/MarkAsDelivered")]
    [InlineData("POST", "Packages/Assign/999999")]
    [InlineData("GET", "Packages/999999/Employee")]
    [InlineData("GET", "Packages/AvailableEmployees/Page?packageId=999999&PageSize=1&PageIndex=1")]
    [InlineData("DELETE", "Packages/999999")]
    [InlineData("POST", "Packages/DetachPackageFromEmployee")]
    [InlineData("GET", "Statistics/Finance")]
    [InlineData("GET", "Statistics/General")]
    [InlineData("GET", "Users/Page?PageSize=1&PageIndex=1")]
    [InlineData("POST", "Users/ChangeRole/nobody")]
    [InlineData("GET", "Vehicles/999999")]
    [InlineData("GET", "Vehicles/Page?PageSize=1&PageIndex=1")]
    [InlineData("GET", "Vehicles/Models")]
    [InlineData("POST", "Vehicles")]
    [InlineData("POST", "Vehicles/Models")]
    [InlineData("PUT", "Vehicles")]
    [InlineData("DELETE", "Vehicles/999999")]
    [InlineData("GET", "Vehicles/Available/Page?PageSize=1&PageIndex=1")]
    public async Task Anonymous_is_refused(string verb, string path)
    {
        using var resp = verb switch
        {
            "GET" => await Api.Get(path),
            "DELETE" => await Api.Delete(path),
            "PUT" => await Api.Put(path, new { }),
            _ => await Api.Post(path, new { }),
        };
        await Golden.Check("Auth/Anonymous-Refused", resp);
    }

    // The only two endpoints limited to a role (Admin). Two tests, because the
    // two endpoints are migrated in different batches (5 and 8).
    [Theory]
    [InlineData(As.Employee)]
    [InlineData(As.Courier)]
    [InlineData(As.Customer)]
    public async Task Users_page_is_refused_for_non_admins(As who)
    {
        using var page = await Api.Get("Users/Page?PageSize=1&PageIndex=1", who);
        await Golden.Check("Auth/NonAdmin-Refused", page);
    }

    // "customer" exists, so the refusal is about the caller, not about an
    // unknown user name.
    [Theory]
    [InlineData(As.Employee)]
    [InlineData(As.Courier)]
    [InlineData(As.Customer)]
    public async Task Change_role_is_refused_for_non_admins(As who)
    {
        using var change = await Api.Post("Users/ChangeRole/customer", 3, who); // 3 = the role it already has
        await Golden.Check("Auth/NonAdmin-Refused", change);
    }
}
