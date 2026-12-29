using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// Account/ChangePassword. Token and Account/Roles are covered in ExampleTests.
/// Tokens differ on every login, so logins are checked by status, not by golden file.
/// </summary>
[Collection(ApiCollection.Name)]
public class AccountTests : ApiTest
{
    private const string OldPassword = "employee123";
    private const string NewPassword = "changed123";

    [Fact]
    public async Task Change_password_then_only_the_new_one_works()
    {
        await FrozenDatabase.Fresh();

        using var changed = await Change(OldPassword, NewPassword, NewPassword);
        await Golden.Check("Account/ChangePassword", changed);

        await AssertLogin(NewPassword, works: true);
        await AssertLogin(OldPassword, works: false);

        await FrozenDatabase.Fresh();
    }

    // [MinLength(6)] and [Compare] on ChangePasswordDto.
    [Theory]
    [InlineData("TooShort", "abc", "abc")]
    [InlineData("Mismatch", NewPassword, "different123")]
    public async Task Change_password_is_rejected(string label, string password, string confirm)
    {
        await FrozenDatabase.Fresh();

        using var rejected = await Change(OldPassword, password, confirm);
        await Golden.Check($"Account/ChangePassword-{label}", rejected);

        await AssertLogin(OldPassword, works: true);
        await AssertLogin(password, works: false);

        await FrozenDatabase.Fresh();
    }

    // Meant to be a 400, but the controller calls BadRequest(ModelState) with a
    // valid ModelState, and Web API throws on that. Status only: the body is an
    // exception page with a .NET stack trace, which nothing else can repeat.
    [Fact]
    public async Task KnownBug_wrong_current_password_is_a_server_error()
    {
        await FrozenDatabase.Fresh();

        using var resp = await Change("wrong-one", NewPassword, NewPassword);
        Assert.Equal(500, (int)resp.StatusCode);

        await AssertLogin(OldPassword, works: true);
        await AssertLogin(NewPassword, works: false);

        await FrozenDatabase.Fresh();
    }

    private static Task<HttpResponseMessage> Change(string current, string password, string confirm) =>
        Api.Post("Account/ChangePassword",
            new { CurrentPassword = current, NewPassword = password, ConfirmNewPassword = confirm }, As.Employee);

    private static async Task AssertLogin(string password, bool works)
    {
        using var login = await Api.RequestToken("employee", password);
        Assert.Equal(works ? 200 : 400, (int)login.StatusCode);
    }
}
