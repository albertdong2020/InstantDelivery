using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// VehiclesController. Vehicles/Models (GET and POST) is covered in ExampleTests.
/// Frozen data: 30 vehicles, 10 models, no vehicle belongs to an employee.
/// </summary>
[Collection(ApiCollection.Name)]
public class VehiclesTests : ApiTest
{
    [Theory]
    [InlineData(1)]
    [InlineData(999999)]
    public async Task Vehicle_by_id(int id)
    {
        using var resp = await Api.Get($"Vehicles/{id}", As.Employee);
        await Golden.Check($"Vehicles/{id}", resp);
    }

    // Query strings as the WPF client builds them (ToQueryString): empty sort
    // values are sent, empty filters are not. Sorted by Id, so there are no ties.
    [Theory]
    [InlineData("Default", "PageSize=5&PageIndex=1&SortDirection=&SortProperty=")]
    [InlineData("SortFilter", "PageSize=3&PageIndex=1&SortDirection=Descending&SortProperty=Id&Brand=Opel&Model=V")]
    [InlineData("Registration", "PageSize=5&PageIndex=1&SortDirection=&SortProperty=&RegistrationNumber=WWW405")]
    [InlineData("PastTheEnd", "PageSize=20&PageIndex=9&SortDirection=&SortProperty=")]
    public async Task Vehicles_page(string label, string query)
    {
        using var resp = await Api.Get("Vehicles/Page?" + query, As.Employee);
        await Golden.Check($"Vehicles/Page-{label}", resp);
    }

    [Fact]
    public async Task Available_vehicles_leave_out_the_assigned_one()
    {
        await FrozenDatabase.Fresh();

        const string query = "Vehicles/Available/Page?PageSize=2&PageIndex=1&SortDirection=&SortProperty=";
        using var before = await Api.Get(query, As.Employee);
        await Golden.Check("Vehicles/Available-Page", before);

        using var assigned = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=1", As.Employee);
        Assert.True(assigned.IsSuccessStatusCode, "Assigning the vehicle failed.");
        using var after = await Api.Get(query, As.Employee);
        await Golden.Check("Vehicles/Available-Page-AfterAssign", after);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Add_vehicle_then_it_can_be_read()
    {
        await FrozenDatabase.Fresh();

        using var created = await Api.Post("Vehicles",
            new { Id = 7, RegistrationNumber = "BASE001", VehicleModelId = 2 }, As.Employee); // the Id is ignored
        await Golden.Check("Vehicles/Add", created);
        using var read = await Api.Get("Vehicles/31", As.Employee); // the answer has no id; 30 is the last one
        await Golden.Check("Vehicles/31-AfterAdd", read);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Add_vehicle_without_registration_number_is_rejected()
    {
        await FrozenDatabase.Fresh();

        // [Required] on AddVehicleDto.RegistrationNumber
        using var rejected = await Api.Post("Vehicles", new { VehicleModelId = 2 }, As.Employee);
        await Golden.Check("Vehicles/Add-NoRegistration", rejected);
        using var read = await Api.Get("Vehicles/31", As.Employee);
        await Golden.Check("Vehicles/999999", read); // nothing saved: same golden as an unknown vehicle

        await FrozenDatabase.Fresh();
    }

    // Vehicles 1 and 2 share model 1. Vehicle 2 and the model list are read back
    // too: editing one vehicle rewrites the shared model, so vehicle 2 changes with it.
    [Fact]
    public async Task Update_vehicle_then_it_is_changed()
    {
        await FrozenDatabase.Fresh();

        using var updated = await Api.Put("Vehicles", Vehicle(1), As.Employee);
        await Golden.Check("Vehicles/Update", updated);
        using var read = await Api.Get("Vehicles/1", As.Employee);
        await Golden.Check("Vehicles/1-AfterUpdate", read);
        using var sameModel = await Api.Get("Vehicles/2", As.Employee);
        await Golden.Check("Vehicles/2-AfterUpdateOf1", sameModel);
        using var models = await Api.Get("Vehicles/Models", As.Employee);
        await Golden.Check("Vehicles/Models-AfterVehicleUpdate", models);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Update_unknown_vehicle_is_not_found()
    {
        using var resp = await Api.Put("Vehicles", Vehicle(999999), As.Employee);
        await Golden.Check("Vehicles/Update-Unknown", resp);
    }

    // The vehicle is in use, so this also records that its driver stays.
    [Fact]
    public async Task Delete_vehicle_then_it_is_gone_and_its_driver_has_none()
    {
        await FrozenDatabase.Fresh();

        using var assigned = await Api.PostEmpty("Employees/ChangeVehicle?employeeid=1&vehicleId=1", As.Employee);
        Assert.True(assigned.IsSuccessStatusCode, "Assigning the vehicle failed.");

        using var deleted = await Api.Delete("Vehicles/1", As.Employee);
        await Golden.Check("Vehicles/Delete", deleted);
        using var read = await Api.Get("Vehicles/1", As.Employee);
        await Golden.Check("Vehicles/999999", read); // gone: same golden as an unknown vehicle
        using var driver = await Api.Get(EmployeesTests.DriverOne, As.Employee);
        await Golden.Check("Employees/Vehicles-Page-NoVehicle", driver);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Delete_unknown_vehicle_is_not_found()
    {
        using var resp = await Api.Delete("Vehicles/999999", As.Employee);
        await Golden.Check("Vehicles/Delete-Unknown", resp);
    }

    private static object Vehicle(int id) => new
    {
        Id = id,
        RegistrationNumber = "BASE002",
        VehicleModelId = 1,
        Brand = "Baseline",
        Model = "Edited",
        Payload = 55.0,
        AvailableSpaceX = 1.0,
        AvailableSpaceY = 2.0,
        AvailableSpaceZ = 3.0,
    };
}
