using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// PackagesController. Packages/Cost is covered in ExampleTests.
/// Frozen data: 200 packages. 8 is being delivered by employee 1 (the seed
/// account "courier"); 151 is in the warehouse. None is delivered yet, so the
/// tests that need a delivered package deliver one first.
///
/// "date" is ignored only in histories read after a write: the new event is
/// stamped "now". The order of the events is still compared.
/// Do not give employees an Email here; see EmployeesTests.
/// </summary>
[Collection(ApiCollection.Name)]
public class PackagesTests : ApiTest
{
    private const string FirstPage = "PageSize=3&PageIndex=1&SortDirection=&SortProperty=";

    [Theory]
    [InlineData(8)]
    [InlineData(999999)]
    public async Task Package_by_id(int id)
    {
        using var resp = await Api.Get($"Packages/{id}", As.Employee);
        await Golden.Check($"Packages/{id}", resp);
    }

    // No login: the "track a package" page of the web site uses it. The frozen
    // events have fixed dates, so nothing is ignored.
    [Theory]
    [InlineData(8)]
    [InlineData(999999)]
    public async Task Package_history_is_public(int id)
    {
        using var resp = await Api.Get($"Packages/{id}/History");
        await Golden.Check($"Packages/{id}-History", resp);
    }

    // 151 has no employee: 200 with an empty body, not 404.
    [Theory]
    [InlineData(8)]
    [InlineData(151)]
    public async Task Employee_of_a_package(int id)
    {
        using var resp = await Api.Get($"Packages/{id}/Employee", As.Employee);
        await Golden.Check($"Packages/{id}-Employee", resp);
    }

    // Query strings as the WPF client builds them. With EmployeeId the old API
    // sorts and filters in memory instead of in SQL.
    [Theory]
    [InlineData("Default", FirstPage)]
    [InlineData("IdFilter", "PageSize=3&PageIndex=2&SortDirection=Descending&SortProperty=Id&Id=15")]
    [InlineData("InDelivery", "PageSize=3&PageIndex=1&SortDirection=Descending&SortProperty=Id&Status=InDelivery")]
    [InlineData("OfEmployee", "PageSize=3&PageIndex=1&SortDirection=Descending&SortProperty=Id&EmployeeId=1")]
    [InlineData("OfUnknownEmployee", FirstPage + "&EmployeeId=999999")] // the filter is dropped
    public async Task Packages_page(string label, string query)
    {
        using var resp = await Api.Get("Packages/Employee/Page?" + query, As.Employee);
        await Golden.Check($"Packages/Employee-Page-{label}", resp);
    }

    // The WPF filter "new" sends Status=InWarehouse, which is a PackageStatus but
    // not a PackageStatusFilter (that one is called New). The API answers 200 and
    // drops the filter, so the user sees all packages.
    [Fact]
    public async Task KnownBug_wpf_filter_for_new_packages_does_not_match_the_api()
    {
        using var wpf = await Api.Get($"Packages/Employee/Page?{FirstPage}&Status=InWarehouse", As.Employee);
        await Golden.Check("KnownBug/Packages-Employee-Page-StatusInWarehouse", wpf);
        using var valid = await Api.Get($"Packages/Employee/Page?{FirstPage}&Status=New", As.Employee);
        await Golden.Check("Packages/Employee-Page-New", valid);
    }

    // The WPF client always sends the text "User.Id" as EmployeeId; the API ignores it.
    [Theory]
    [InlineData("Default", FirstPage + "&EmployeeId=User.Id")]
    [InlineData("SortFilter", "PageSize=2&PageIndex=1&SortDirection=Descending&SortProperty=Id&Status=InDelivery&EmployeeId=User.Id")]
    public async Task Packages_page_of_logged_courier(string label, string query)
    {
        using var resp = await Api.Get("Packages/LoggedEmployee/Page?" + query, As.Courier);
        await Golden.Check($"Packages/LoggedEmployee-Page-{label}", resp);
    }

    [Theory]
    [InlineData("1", "Packages-1")]
    [InlineData("Employee/Page?" + FirstPage, "Packages-Employee-Page")]
    [InlineData("LoggedEmployee/Page?" + FirstPage, "Packages-LoggedEmployee-Page")]
    public async Task KnownBug_customer_can_read_all_packages(string path, string golden)
    {
        using var resp = await Api.Get("Packages/" + path, As.Customer);
        await Golden.Check($"KnownBug/{golden}-AsCustomer", resp);
    }

    // Empty in the frozen data, because nobody has a vehicle. So hand out some:
    // employee 1 gets a large van (payload 665), 3 a small one (40), and 51,
    // who carries no packages, a large one.
    [Fact]
    public async Task Employees_available_for_a_package()
    {
        await FrozenDatabase.Fresh();

        const string query = "Packages/AvailableEmployees/Page?packageId=151&PageSize=5&PageIndex=1&SortDirection=&SortProperty=";
        using var nobody = await Api.Get(query, As.Employee);
        await Golden.Check("Packages/AvailableEmployees-Page-NoVehicles", nobody);

        await GiveVehicle(employee: 1, vehicle: 17);
        await GiveVehicle(employee: 3, vehicle: 1);
        using var some = await Api.Get(query, As.Employee);
        await Golden.Check("Packages/AvailableEmployees-Page", some);

        await FrozenDatabase.Fresh();
    }

    // SQL SUM over no rows is NULL, so someone who carries nothing is never
    // offered. EF Core turns that SUM into 0: this answer is likely to change.
    [Fact]
    public async Task KnownBug_employee_without_packages_is_not_available()
    {
        await FrozenDatabase.Fresh();

        await GiveVehicle(employee: 51, vehicle: 18);
        using var resp = await Api.Get(
            "Packages/AvailableEmployees/Page?packageId=151&PageSize=5&PageIndex=1&SortDirection=&SortProperty=", As.Employee);
        await Golden.Check("KnownBug/Packages-AvailableEmployees-Page-NoPackages", resp);

        await FrozenDatabase.Fresh();
    }

    // Cost, Status and Id in the request are overruled by the API.
    [Fact]
    public async Task Register_package_then_it_can_be_read()
    {
        await FrozenDatabase.Fresh();

        using var created = await Api.Post("Packages/Register", Package(weight: 12.5m), As.Employee);
        await Golden.Check("Packages/Register", created);
        using var read = await Api.Get("Packages/201", As.Employee); // the answer has no id; 200 is the last one
        await Golden.Check("Packages/201-AfterRegister", read);
        using var history = await Api.Get("Packages/201/History");
        await Golden.Check("Packages/201-History-AfterRegister", history, "date"); // stamped "now"

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Register_too_heavy_package_is_rejected()
    {
        await FrozenDatabase.Fresh();

        // [Range(1, 150)] on PackageDto.Weight
        using var rejected = await Api.Post("Packages/Register", Package(weight: 151), As.Employee);
        await Golden.Check("Packages/Register-TooHeavy", rejected);
        using var read = await Api.Get("Packages/201", As.Employee);
        await Golden.Check("Packages/999999", read); // nothing saved: same golden as an unknown package

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Assign_package_then_the_employee_has_it()
    {
        await FrozenDatabase.Fresh();

        using var assigned = await Api.PostForm("Packages/Assign/151", 1, As.Employee);
        await Golden.Check("Packages/Assign", assigned);
        using var read = await Api.Get("Packages/151", As.Employee);
        await Golden.Check("Packages/151-AfterAssign", read);
        using var employee = await Api.Get("Packages/151/Employee", As.Employee);
        await Golden.Check("Packages/151-Employee-AfterAssign", employee);
        using var history = await Api.Get("Packages/151/History");
        await Golden.Check("Packages/151-History-AfterAssign", history, "date"); // stamped "now"

        await FrozenDatabase.Fresh();
    }

    // Status only: the body is an exception page with a .NET stack trace, which
    // no other implementation can or should repeat.
    [Theory]
    [InlineData(999999, 1)]
    [InlineData(151, 999999)]
    public async Task KnownBug_assign_with_unknown_id_is_a_server_error(int package, int employee)
    {
        await FrozenDatabase.Fresh();

        using var resp = await Api.PostForm($"Packages/Assign/{package}", employee, As.Employee);
        Assert.Equal(500, (int)resp.StatusCode);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task KnownBug_customer_can_assign_a_package()
    {
        await FrozenDatabase.Fresh();

        using var assigned = await Api.PostForm("Packages/Assign/151", 1, As.Customer);
        await Golden.Check("KnownBug/Packages-Assign-AsCustomer", assigned);
        using var read = await Api.Get("Packages/151", As.Employee);
        await Golden.Check("KnownBug/Packages-151-AfterAssignByCustomer", read);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Deliver_package_then_the_courier_no_longer_has_it()
    {
        await FrozenDatabase.Fresh();

        using var delivered = await Api.PostForm("Packages/MarkAsDelivered", 8, As.Courier);
        await Golden.Check("Packages/MarkAsDelivered", delivered);
        using var employee = await Api.Get("Packages/8/Employee", As.Employee);
        await Golden.Check("Packages/8-Employee-AfterDelivery", employee);
        using var history = await Api.Get("Packages/8/History");
        await Golden.Check("Packages/8-History-AfterDelivery", history, "date"); // stamped "now"
        // The only delivered package there is, so this also covers the filter.
        using var page = await Api.Get($"Packages/Employee/Page?{FirstPage}&Status=Delivered", As.Employee);
        await Golden.Check("Packages/Employee-Page-Delivered", page);

        await FrozenDatabase.Fresh();
    }

    // 151 has no courier: refused, and it stays in the warehouse.
    [Fact]
    public async Task Deliver_package_without_courier_is_rejected()
    {
        await FrozenDatabase.Fresh();

        using var rejected = await Api.PostForm("Packages/MarkAsDelivered", 151, As.Courier);
        await Golden.Check("Packages/MarkAsDelivered-NoCourier", rejected);
        using var read = await Api.Get("Packages/151", As.Employee);
        await Golden.Check("Packages/151", read);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Leave_a_notice_then_the_courier_no_longer_has_the_package()
    {
        await FrozenDatabase.Fresh();

        using var detached = await Api.PostForm("Packages/DetachPackageFromEmployee", 8, As.Courier);
        await Golden.Check("Packages/Detach", detached);
        using var read = await Api.Get("Packages/8", As.Employee);
        await Golden.Check("Packages/8-AfterDetach", read);
        using var employee = await Api.Get("Packages/8/Employee", As.Employee);
        await Golden.Check("Packages/8-Employee-AfterDetach", employee);
        using var history = await Api.Get("Packages/8/History");
        await Golden.Check("Packages/8-History-AfterDetach", history, "date"); // stamped "now"

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Delete_package_then_it_is_gone()
    {
        await FrozenDatabase.Fresh();

        using var deleted = await Api.Delete("Packages/8", As.Employee);
        await Golden.Check("Packages/Delete", deleted);
        using var read = await Api.Get("Packages/8", As.Employee);
        await Golden.Check("Packages/999999", read); // gone: same goldens as an unknown package
        using var history = await Api.Get("Packages/8/History");
        await Golden.Check("Packages/999999-History", history);

        await FrozenDatabase.Fresh();
    }

    // 151 exists but has no courier, which Detach also answers with 404.
    [Fact]
    public async Task Writes_to_unknown_packages_are_not_found()
    {
        using var delivered = await Api.PostForm("Packages/MarkAsDelivered", 999999, As.Courier);
        await Golden.Check("Packages/MarkAsDelivered-Unknown", delivered);
        using var detached = await Api.PostForm("Packages/DetachPackageFromEmployee", 999999, As.Courier);
        await Golden.Check("Packages/Detach-Unknown", detached);
        using var noCourier = await Api.PostForm("Packages/DetachPackageFromEmployee", 151, As.Courier);
        await Golden.Check("Packages/Detach-NoCourier", noCourier);
        using var deleted = await Api.Delete("Packages/999999", As.Employee);
        await Golden.Check("Packages/Delete-Unknown", deleted);
    }

    private static async Task GiveVehicle(int employee, int vehicle)
    {
        using var resp = await Api.PostEmpty(
            $"Employees/ChangeVehicle?employeeid={employee}&vehicleId={vehicle}", As.Employee);
        Assert.True(resp.IsSuccessStatusCode, $"Giving vehicle {vehicle} to employee {employee} failed.");
    }

    private static object Package(decimal weight) => new
    {
        Id = 7,
        Weight = weight,
        Height = 10.0,
        Width = 20.5,
        Length = 30.0,
        Cost = 999.0,
        Status = "Delivered",
        ShippingAddress = new
        {
            City = "Łódź",
            Street = "Piotrkowska",
            Number = "1",
            PostalCode = "90-001",
            State = "łódzkie",
            Country = "Polska",
        },
        Sender = "Baseline Sender",
        Recipient = "Baseline Recipient",
    };
}
