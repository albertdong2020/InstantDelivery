using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>UsersController, Admin only. Refusals are in AuthTests.</summary>
[Collection(ApiCollection.Name)]
public class UsersTests : ApiTest
{
    // User names are unique, so the order has no ties.
    [Theory]
    [InlineData("Default", "PageSize=5&PageIndex=1&SortDirection=&SortProperty=")]
    [InlineData("Sorted-Page2", "PageSize=5&PageIndex=2&SortDirection=Ascending&SortProperty=UserName")]
    public async Task Users_page(string label, string query)
    {
        using var resp = await Api.Get("Users/Page?" + query, As.Admin);
        await Golden.Check($"Users/Page-{label}", resp);
    }

    // Roles are sent as a bare JSON number, as the WPF client does.
    // The new role shows up in the next token, not in tokens already issued.
    [Fact]
    public async Task Change_role_then_new_login_has_it()
    {
        await FrozenDatabase.Fresh();

        await Api.Token(As.Employee); // log in before the change: below this must be the OLD token, whatever the test order
        using var changed = await Api.Post("Users/ChangeRole/employee", 1, As.Admin); // 1 = Courier
        await Golden.Check("Users/ChangeRole", changed);

        using var fresh = await Api.GetAs("employee", "employee123", "Account/Roles");
        await Golden.Check("Users/Roles-AfterChange-NewToken", fresh);
        using var old = await Api.Get("Account/Roles", As.Employee);
        await Golden.Check("Users/Roles-AfterChange-OldToken", old);

        await FrozenDatabase.Fresh();
    }

    [Fact]
    public async Task Change_role_of_unknown_user_is_not_found()
    {
        using var resp = await Api.Post("Users/ChangeRole/nobody", 1, As.Admin);
        await Golden.Check("Users/ChangeRole-UnknownUser", resp);
    }
}
