using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// EmployeesController. Frozen data: employees 1-49 are couriers (1 is the seed
/// account "courier"), 51-89 office, 91-100 admins; 50 and 90 have no account.
///
/// Never send an Email here or in PackagesTests: adding an employee and assigning
/// a package send a real mail through smtp.gmail.com when the employee has an
/// address. All frozen employees have none. So mails are NOT covered.
/// </summary>
[Collection(ApiCollection.Name)]
public class EmployeesTests : ApiTest
{
    /// <summary>Employee 1 with vehicle: the only courier called Ted Kolonko.</summary>
    public const string DriverOne =
        "Employees/Vehicles/Page?PageSize=5&PageIndex=1&SortDirection=&SortProperty=&FirstName=Ted&LastName=Kolonko";

    [Theory]
    [InlineData(As.Courier)]
    [InlineData(As.Customer)] // no Employee row: an empty employee, not an error
    public async Task Logged_courier_data(As who)
    {
        using var resp = await Api.Get("Employees/LoggedCourierData", who);
        await Golden.Check($"Employees/LoggedCourierData-{who}", resp);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(999999)]
    public async Task Employee_by_id(int id)
    {
        using var resp = await Api.Get($"Employees/{id}", As.Employee);
        await Golden.Check($"Employees/{id}", resp);
    }

    // Page 10 of 10 holds employees 46-50. 50 has no account: the controller
    // counts it for pageCount but drops it from the page.
    [Theory]
    [InlineData("Default", "PageSize=5&PageIndex=1&SortDirection=&SortProperty=")]
    [InlineData("NoAccount", "PageSize=5&PageIndex=10&SortDirection=Ascending&SortProperty=Id")]
    [InlineData("TwoFilters", "PageSize=5&PageIndex=1&SortDirection=Descending&SortProperty=Id&FirstName=Britney&LastName=R")]
    public async Task Employees_page(string label, string query)
    {
        using var resp = await Api.Get("Employees/Page?" + query, As.Employee);
        await Golden.Check($"Employees/Page-{label}", resp);
    }

    [Fact]
    public async Task KnownBug_customer_can_page_through_all_employees()
    {
        using var resp = await Api.Get("Employees/Page?PageSize=2&PageIndex=1&SortDirection=&SortProperty=", As.Customer);
        await Golden.Check("KnownBug/Employees-Page-AsCustomer", resp);
    }

    // Couriers only, each with its packages.
    [Theory]
    [InlineData("Default", "PageSize=2&PageIndex=1&SortDirection=&SortProperty=")]
    [InlineData("SortFilter", "PageSize=2&PageIndex=1&SortDirection=Descending&SortProperty=Id&LastName=Reid")]
    [InlineData("OfficeStaff", "PageSize=2&PageIndex=1&SortDirection=&SortProperty=&FirstName=Mariusz&LastName=Piasecki")]
    public async Task Employees_with_packages_page(string label, string query)
    {
        using var resp = await Api.Get("Employees/Packages/Page?" + query, As.Employee);
        await Golden.Check($"Employees/Packages-Page-{label}", resp);
    }

    [Fact]
    public async Task Employees_with_vehicles_page()
    {
        using var resp = await Api.Get(
            "Employees/Vehicles/Page?PageSize=3&PageIndex=1&SortDirection=Descending&SortProperty=Id", As.Employee);
        await Golden.Check("Employees/Vehicles-Page", resp);
    }

    [Fact]
    public async Task Change_vehicle_then_take_it_away()
    {
        await FrozenDatabase.Fresh();

        using var given = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=17", As.Employee);
        await Golden.Check("Employees/ChangeVehicle", given);
        using var with = await Api.Get(DriverOne, As.Employee);
        await Golden.Check("Employees/Vehicles-Page-AfterChange", with);

        // The WPF client sends an empty vehicleId for "no vehicle".
        using var taken = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=", As.Employee);
        await Golden.Check("Employees/ChangeVehicle-None", taken);
        using var without = await Api.Get(DriverOne, As.Employee);
        await Golden.Check("Employees/Vehicles-Page-NoVehicle", without);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Change_vehicle_of_unknown_employee_is_not_found()
    {
        using var resp = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=999999&vehicleId=1", As.Employee);
        await Golden.Check("Employees/ChangeVehicle-UnknownEmployee", resp);
    }

    // An unknown vehicle is not an error: the employee loses the one they had.
    [Fact]
    public async Task KnownBug_unknown_vehicle_takes_the_current_one_away()
    {
        await FrozenDatabase.Fresh();

        using var given = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=17", As.Employee);
        Assert.True(given.IsSuccessStatusCode, "Assigning the vehicle failed.");
        using var unknown = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=999999", As.Employee);
        await Golden.Check("KnownBug/Employees-ChangeVehicle-UnknownVehicle", unknown);
        using var read = await Api.Get(DriverOne, As.Employee);
        await Golden.Check("KnownBug/Employees-Vehicles-Page-AfterUnknownVehicle", read);

        await FrozenDatabase.Fresh();
    }

    // The password is random and only goes out by mail, so the new account
    // cannot log in here. The generated user name is read from Users/Page:
    // "Żyła" sorts last, so the new user is the first row in descending order.
    [Fact]
    public async Task Add_employee_then_it_is_listed_with_role_and_user_name()
    {
        await FrozenDatabase.Fresh();

        using var created = await Api.Post("Employees", NewEmployee("Łucja"), As.Employee);
        await Golden.Check("Employees/Add", created);
        using var page = await Api.Get("Employees/Page?PageSize=5&PageIndex=1&LastName=%C5%BBy%C5%82a", As.Employee);
        await Golden.Check("Employees/Page-AfterAdd", page);
        using var user = await Api.Get(
            "Users/Page?PageSize=1&PageIndex=1&SortDirection=Descending&SortProperty=LastName", As.Admin);
        await Golden.Check("Users/Page-AfterAddEmployee", user, "id"); // id: a new GUID for every account

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Add_employee_with_lower_case_name_is_rejected()
    {
        await FrozenDatabase.Fresh();

        // [RegularExpression] on EmployeeDto.FirstName: must start with a capital
        using var rejected = await Api.Post("Employees", NewEmployee("łucja"), As.Employee);
        await Golden.Check("Employees/Add-LowerCaseName", rejected);
        using var page = await Api.Get("Employees/Page?PageSize=5&PageIndex=1&LastName=%C5%BBy%C5%82a", As.Employee);
        await Golden.Check("Employees/Page-NothingAdded", page);

        await FrozenDatabase.Fresh();
    }

    // Role is sent, but only Users/ChangeRole changes it: the page still says Courier.
    [Fact]
    public async Task Update_employee_then_it_is_changed_except_the_role()
    {
        await FrozenDatabase.Fresh();

        using var updated = await Api.Put("Employees", Employee(2, "Łucja"), As.Employee);
        await Golden.Check("Employees/Update", updated);
        using var page = await Api.Get("Employees/Page?PageSize=5&PageIndex=1&LastName=%C5%BBy%C5%82a", As.Employee);
        await Golden.Check("Employees/Page-AfterUpdate", page);

        await FrozenDatabase.Fresh();
    }

    // PUT does not look at ModelState, so a name that POST refuses is saved.
    [Fact]
    public async Task KnownBug_update_employee_saves_an_invalid_name()
    {
        await FrozenDatabase.Fresh();

        using var updated = await Api.Put("Employees", Employee(2, "łucja 1"), As.Employee);
        await Golden.Check("KnownBug/Employees-Update-InvalidName", updated);
        using var read = await Api.Get("Employees/2", As.Employee);
        await Golden.Check("KnownBug/Employees-2-AfterInvalidUpdate", read);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Update_unknown_employee_is_not_found()
    {
        using var resp = await Api.Put("Employees", Employee(999999, "Łucja"), As.Employee);
        await Golden.Check("Employees/Update-Unknown", resp);
    }

    // Package 8 was being delivered by employee 1. It goes back to the warehouse.
    [Fact]
    public async Task Delete_employee_then_packages_go_back_to_the_warehouse()
    {
        await FrozenDatabase.Fresh();

        using var deleted = await Api.Delete("Employees/1", As.Employee);
        await Golden.Check("Employees/Delete", deleted);
        using var read = await Api.Get("Employees/1", As.Employee);
        await Golden.Check("Employees/999999", read); // gone: same golden as an unknown employee
        using var package = await Api.Get("Packages/8", As.Employee);
        await Golden.Check("Packages/8-AfterEmployeeDeleted", package);

        await FrozenDatabase.Fresh();
    }

    // The account outlives the employee, and without an Employee row
    // LoggedEmployee/Page no longer filters: the ex-courier sees every package.
    [Fact]
    public async Task KnownBug_deleted_courier_can_log_in_and_see_all_packages()
    {
        await FrozenDatabase.Fresh();

        using var deleted = await Api.Delete("Employees/1", As.Employee);
        Assert.True(deleted.IsSuccessStatusCode, "Deleting the employee failed.");
        using var page = await Api.GetAs("courier", "courier123",
            "Packages/LoggedEmployee/Page?PageSize=2&PageIndex=1&SortDirection=&SortProperty=");
        await Golden.Check("KnownBug/Packages-LoggedEmployee-Page-DeletedCourier", page);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Delete_unknown_employee_is_not_found()
    {
        using var resp = await Api.Delete("Employees/999999", As.Employee);
        await Golden.Check("Employees/Delete-Unknown", resp);
    }

    // Writes need a login but no role, so a customer can do them.
    [Fact]
    public async Task KnownBug_customer_can_delete_an_employee()
    {
        await FrozenDatabase.Fresh();

        using var deleted = await Api.Delete("Employees/2", As.Customer);
        await Golden.Check("KnownBug/Employees-Delete-AsCustomer", deleted);
        using var read = await Api.Get("Employees/2", As.Employee);
        await Golden.Check("KnownBug/Employees-2-AfterDeleteByCustomer", read);

        await FrozenDatabase.Fresh();
    }

    private static object NewEmployee(string firstName) => new
    {
        Id = 7, // ignored: the database gives the next number
        FirstName = firstName,
        LastName = "Żyła",
        Gender = "Female",
        DateOfBirth = "1990-05-17T00:00:00",
        PhoneNumber = "700800900",
        Pesel = "90051700000",
        Comments = "Baseline",
        Salary = 4321.50m,
        HireDate = "2020-02-03T00:00:00",
        Role = "Courier",
        MotherName = "Anna",
        FatherName = "Jan",
    };

    private static object Employee(int id, string firstName) => new
    {
        Id = id,
        FirstName = firstName,
        LastName = "Żyła",
        Gender = "Male",
        DateOfBirth = "1990-05-17T00:00:00",
        PhoneNumber = "700800900",
        Pesel = "90051700000",
        Comments = "Baseline",
        Salary = 4321.50m,
        HireDate = "2020-02-03T00:00:00",
        Role = "Admin",
    };
}
