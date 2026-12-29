using System.Net.Http.Headers;
using System.Text.Json;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// The 7 endpoints of CustomersController. Only the web client uses them, so
/// query strings and bodies follow InstantDelivery.Web/App/services.
/// Pattern numbers refer to ExampleTests.
/// </summary>
[Collection(ApiCollection.Name)]
public class CustomersTests : ApiTest
{
    // --- Pattern 2: plain reads of the logged-in customer's own data.
    [Fact]
    public async Task Address_of_logged_in_customer()
    {
        using var resp = await Api.Get("Customers/Address", As.Customer);
        await Golden.Check("Customers/Address", resp);
    }

    [Fact]
    public async Task Profile_of_logged_in_customer()
    {
        using var resp = await Api.Get("Customers/Profile", As.Customer);
        await Golden.Check("Customers/Profile", resp);
    }

    // Anonymous is stopped by [Authorize]; an admin gets through it but has no
    // Customer row, which the controller answers differently.
    [Theory]
    [InlineData(As.Anonymous)]
    [InlineData(As.Admin)]
    public async Task Profile_is_refused_for_non_customers(As who)
    {
        using var resp = await Api.Get("Customers/Profile", who);
        await Golden.Check($"Customers/Profile-{who}", resp);
    }

    // The controller filters by the current year and week. The frozen customer
    // has no packages, so this answer is the same on any date. It covers only
    // the empty case; see Package_statistics_after_sending_packages for the rest.
    [Fact]
    public async Task Package_statistics_without_packages()
    {
        using var resp = await Api.Get("Customers/Packages/Statistics", As.Customer);
        await Golden.Check("Customers/Packages-Statistics-Empty", resp);
    }

    // --- Pattern 3: a page. The web client sends no sorting or filter; the
    // controller always sorts by Id, newest first.
    [Fact]
    public async Task Packages_page_without_packages()
    {
        using var resp = await Api.Get("Customers/Packages/Page?pageSize=20&pageIndex=1", As.Customer);
        await Golden.Check("Customers/Packages-Page-Empty", resp);
    }

    // --- Pattern 6: writes, each read back.
    // Two packages and a page size of 1, so order and page count are visible.
    [Fact]
    public async Task Send_packages_then_they_are_listed_newest_first()
    {
        await FrozenDatabase.Fresh();

        using var first = await Api.Post("Customers/SendPackage", Package(weight: 2), As.Customer);
        await Golden.Check("Customers/SendPackage-First", first);
        using var second = await Api.Post("Customers/SendPackage", Package(weight: 3), As.Customer);
        await Golden.Check("Customers/SendPackage-Second", second);

        using var page1 = await Api.Get("Customers/Packages/Page?pageSize=1&pageIndex=1", As.Customer);
        await Golden.Check("Customers/Packages-Page-AfterSend-1", page1);
        using var page2 = await Api.Get("Customers/Packages/Page?pageSize=1&pageIndex=2", As.Customer);
        await Golden.Check("Customers/Packages-Page-AfterSend-2", page2);

        await FrozenDatabase.Fresh();
    }

    // The statistics depend on today's date (current year and week), so the test
    // sends its own packages: they are always dated "now". Only month and day
    // change between runs; they are ignored in the golden file and checked below.
    // Not covered: that older packages are left out. That needs a fixed clock.
    [Fact]
    public async Task Package_statistics_after_sending_packages()
    {
        await FrozenDatabase.Fresh();

        using var first = await Api.Post("Customers/SendPackage", Package(weight: 2), As.Customer);
        using var second = await Api.Post("Customers/SendPackage", Package(weight: 3), As.Customer);
        Assert.True(first.IsSuccessStatusCode && second.IsSuccessStatusCode, "Sending the packages failed.");

        using var resp = await Api.Get("Customers/Packages/Statistics", As.Customer);
        await Golden.Check("Customers/Packages-Statistics-AfterSend", resp, "month", "day");

        var body = JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
        var now = DateTime.Now;
        Assert.Equal(now.Month, body.GetProperty("monthStatistics")[0].GetProperty("month").GetInt32());
        Assert.Equal((int)now.DayOfWeek, body.GetProperty("weekStatistics")[0].GetProperty("day").GetInt32());

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Update_profile_then_it_is_changed()
    {
        await FrozenDatabase.Fresh();

        using var updated = await Api.Post("Customers/UpdateProfile", new
        {
            FirstName = "Łucja",
            LastName = "Baseline",
            PhoneNumber = "700800900",
            Address = Address(),
        }, As.Customer);
        await Golden.Check("Customers/UpdateProfile", updated);

        using var profile = await Api.Get("Customers/Profile", As.Customer);
        await Golden.Check("Customers/Profile-AfterUpdate", profile);

        await FrozenDatabase.Fresh();
    }

    // Read back as the new user: the account can log in and has its profile.
    [Fact]
    public async Task Register_then_new_customer_can_log_in_and_read_profile()
    {
        await FrozenDatabase.Fresh();

        using var registered = await Api.Post("Customers/Register", Registration("baselinenew"));
        await Golden.Check("Customers/Register", registered);

        using var login = await Api.RequestToken("baselinenew", Password);
        var json = await login.Content.ReadAsStringAsync();
        Assert.True(login.IsSuccessStatusCode, $"New customer cannot log in: {(int)login.StatusCode} {json}");
        var token = JsonDocument.Parse(json).RootElement.GetProperty("access_token").GetString();

        // Api only knows the seed accounts, so this request is built by hand.
        using var http = new HttpClient { BaseAddress = Settings.BaseUrl };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var profile = await http.GetAsync("Customers/Profile");
        await Golden.Check("Customers/Profile-AfterRegister", profile);

        await FrozenDatabase.Fresh();
    }

    // --- Pattern 7: invalid input, and nothing may be saved.
    [Fact]
    public async Task Send_package_with_zero_weight_is_rejected()
    {
        await FrozenDatabase.Fresh();

        // [Range(1, 150)] on PackageDto.Weight
        using var rejected = await Api.Post("Customers/SendPackage", Package(weight: 0), As.Customer);
        await Golden.Check("Customers/SendPackage-ZeroWeight", rejected);

        using var page = await Api.Get("Customers/Packages/Page?pageSize=20&pageIndex=1", As.Customer);
        await Golden.Check("Customers/Packages-Page-Empty", page); // unchanged: same golden as the plain read

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Update_profile_without_last_name_is_rejected()
    {
        await FrozenDatabase.Fresh();

        // [Required] on CustomerUpdateProfileDto.LastName
        using var rejected = await Api.Post("Customers/UpdateProfile", new
        {
            FirstName = "Łucja",
            PhoneNumber = "700800900",
            Address = Address(),
        }, As.Customer);
        await Golden.Check("Customers/UpdateProfile-NoLastName", rejected);

        using var profile = await Api.Get("Customers/Profile", As.Customer);
        await Golden.Check("Customers/Profile", profile); // unchanged: same golden as the plain read

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Register_with_different_passwords_is_rejected()
    {
        await FrozenDatabase.Fresh();

        // [Compare] on CustomerRegisterDto.Password
        using var rejected = await Api.Post("Customers/Register", Registration("baselinebad", confirm: "other123"));
        await Golden.Check("Customers/Register-PasswordMismatch", rejected);

        using var login = await Api.RequestToken("baselinebad", Password);
        Assert.False(login.IsSuccessStatusCode, "The rejected customer was saved and can log in.");

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Register_with_taken_user_name_is_rejected()
    {
        await FrozenDatabase.Fresh();

        using var rejected = await Api.Post("Customers/Register", Registration("customer"));
        await Golden.Check("Customers/Register-UserNameTaken", rejected);

        await FrozenDatabase.Fresh();
    }

    // --- Pattern 5: a known bug, recorded on purpose. When Identity refuses the
    // account (here: "-" in the user name), the controller calls ToString() on
    // the error list, so the user sees "System.String[]" instead of the reason.
    [Fact]
    public async Task KnownBug_register_hides_why_the_user_name_is_refused()
    {
        await FrozenDatabase.Fresh();

        using var rejected = await Api.Post("Customers/Register", Registration("baseline-new"));
        await Golden.Check("KnownBug/Customers-Register-InvalidUserName", rejected);

        await FrozenDatabase.Fresh();
    }

    private const string Password = "baseline123";

    private static object Address() => new
    {
        City = "Łódź",
        Street = "Piotrkowska",
        Number = "1",
        PostalCode = "90-001",
        State = "łódzkie",
        Country = "Polska",
    };

    private static object Package(int weight) => new
    {
        Weight = weight,
        Height = 10,
        Width = 20,
        Length = 30,
        ShippingAddress = Address(),
        Sender = "Baseline Sender",
        Recipient = "Baseline Recipient",
    };

    private static object Registration(string userName, string confirm = Password) => new
    {
        UserName = userName,
        FirstName = "Łucja",
        LastName = "Baseline",
        Email = "baseline@example.com",
        Gender = "Female",
        DateOfBirth = "1990-05-17T00:00:00",
        PhoneNumber = "700800900",
        Password,
        ConfirmPassword = confirm,
        Address = Address(),
    };
}
