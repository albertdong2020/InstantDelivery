using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// Worked examples, one per pattern. Copy the pattern that fits when you add
/// the remaining endpoints (exercise 4). Golden file names: Group/Endpoint-Case.
/// </summary>
[Collection(ApiCollection.Name)]
public class ExampleTests : ApiTest
{
    // --- Pattern 1: login. The token itself changes every time, so only the
    // status is compared; the roles the API reports for the account are golden.
    [Theory]
    [InlineData(As.Admin)]
    [InlineData(As.Employee)]
    [InlineData(As.Courier)]
    [InlineData(As.Customer)]
    public async Task Each_seed_account_logs_in_and_gets_its_roles(As who)
    {
        using var resp = await Api.Get("Account/Roles", who);
        await Golden.Check($"Account/Roles-{who}", resp);
    }

    [Fact]
    public async Task Wrong_password_is_rejected()
    {
        using var resp = await Api.RequestToken("admin", "wrong");
        await Golden.Check("Token/WrongPassword", resp);
    }

    // --- Pattern 2: a plain read.
    [Fact]
    public async Task Vehicle_models_list()
    {
        using var resp = await Api.Get("Vehicles/Models", As.Employee);
        await Golden.Check("Vehicles/Models-Admin", resp);
    }

    // --- Pattern 3: a page with sorting and a filter. The query string is the
    // one the WPF client builds (ViewModel/Extensions: ToQueryString).
    [Fact]
    public async Task Employees_page_sorted_and_filtered()
    {
        using var resp = await Api.Get(
            "Employees/Page?PageSize=5&PageIndex=1&SortDirection=Descending&SortProperty=LastName&lastName=A",
            As.Employee);
        await Golden.Check("Employees/Page-SortFilter", resp);
    }

    // --- Pattern 4: anonymous endpoint with input from the query string.
    [Theory]
    [InlineData("small", "Weight=1&Height=10&Width=10&Length=10")]
    [InlineData("heavy", "Weight=30&Height=50&Width=50&Length=50")]
    public async Task Package_cost_is_public(string label, string query)
    {
        using var resp = await Api.Get("Packages/Cost?" + query);
        await Golden.Check($"Packages/Cost-{label}", resp);
    }

    // --- Pattern 5: a known bug, recorded on purpose. A customer can read any
    // employee's salary. The baseline keeps today's behaviour so the migration
    // does not change two things at once; fixing it is its own issue, and that
    // PR updates this golden file (and renames the test) in the same commit.
    [Fact]
    public async Task KnownBug_customer_can_read_employee_salary()
    {
        using var resp = await Api.Get("Employees/1", As.Customer);
        await Golden.Check("KnownBug/Employees-1-AsCustomer", resp);
    }

    // --- Pattern 6: a write. Start from the frozen data, change something,
    // check the answer to the write AND read it back.
    [Fact]
    public async Task Add_vehicle_model_then_it_is_listed()
    {
        await FrozenDatabase.Fresh();

        using var created = await Api.Post("Vehicles/Models", new
        {
            Brand = "Baseline",
            Model = "Test-1",
            Payload = 1200,
            AvailableSpaceX = 2.0,
            AvailableSpaceY = 1.5,
            AvailableSpaceZ = 1.8,
        }, As.Employee);
        await Golden.Check("Vehicles/Models-Add", created);

        using var list = await Api.Get("Vehicles/Models", As.Employee);
        await Golden.Check("Vehicles/Models-AfterAdd", list);

        await FrozenDatabase.Fresh(); // leave the frozen data for the next test
    }

    // --- Pattern 7: invalid input. Payload must be a whole number
    // ([RegularExpression] on AddVehicleModelDto). The old API answers 400 with
    // an empty body; the new one must reject it too, and nothing may be saved.
    [Fact]
    public async Task Add_vehicle_model_with_fractional_payload_is_rejected()
    {
        await FrozenDatabase.Fresh();

        using var rejected = await Api.Post("Vehicles/Models", new
        {
            Brand = "Baseline",
            Model = "Test-2",
            Payload = 1200.5,
            AvailableSpaceX = 2.0,
            AvailableSpaceY = 1.5,
            AvailableSpaceZ = 1.8,
        }, As.Employee);
        await Golden.Check("Vehicles/Models-Add-FractionalPayload", rejected);

        using var list = await Api.Get("Vehicles/Models", As.Employee);
        await Golden.Check("Vehicles/Models-Admin", list); // unchanged: same golden as the plain read

        await FrozenDatabase.Fresh();
    }
}
