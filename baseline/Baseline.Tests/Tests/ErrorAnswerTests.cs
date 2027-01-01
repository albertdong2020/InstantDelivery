using System.Text.Json;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// What the API answers to bad input after batch 16c (docs/端点清单.md, bugs 6,
/// 11 and 14). The old API does these wrong, so there is nothing to compare with
/// and no golden files. Explicit: verify.sh asks for this class by name.
/// </summary>
[Collection(ApiCollection.Name)]
public class ErrorAnswerTests : IAsyncLifetime
{
    private const string BadUserName = "Nazwa użytkownika może zawierać tylko litery bez polskich znaków, cyfry oraz znaki @ _ .";
    private const string ShortPassword = "Hasło musi składać się z co najmniej 6 znaków";

    public async ValueTask InitializeAsync() => await FrozenDatabase.Fresh();

    public async ValueTask DisposeAsync() => await FrozenDatabase.Fresh();

    // --- Bug 6: the current password is wrong

    [Fact(Explicit = true)]
    public async Task Wrong_current_password_is_a_bad_request()
    {
        using var resp = await Api.Post("Account/ChangePassword",
            new { CurrentPassword = "wrong-one", NewPassword = "changed123", ConfirmNewPassword = "changed123" }, As.Employee);
        await AssertEmpty400(resp);

        Assert.True(await CanLogIn("employee", "employee123"));
        Assert.False(await CanLogIn("employee", "changed123"));
    }

    // --- Bug 11: an update is checked like a new employee

    [Theory(Explicit = true)]
    [InlineData("firstName", "łucja 1")]
    [InlineData("lastName", "żyła")]
    [InlineData("lastName", null)]
    [InlineData("phoneNumber", "abc")]
    [InlineData("email", "nic")]
    public async Task Invalid_update_is_refused_and_nothing_is_saved(string field, string? value)
    {
        var before = await Employee(2);
        var changed = Fields(before);
        changed["comments"] = "changed"; // valid: must not be saved either
        changed[field] = value;

        using var resp = await Api.Put("Employees", changed, As.Employee);
        await AssertEmpty400(resp);
        Assert.Equal(before, await Employee(2));
    }

    [Fact(Explicit = true)]
    public async Task Invalid_update_of_an_unknown_employee_is_a_bad_request()
    {
        var changed = Fields(await Employee(2));
        changed["id"] = 999999;
        changed["firstName"] = "łucja 1";

        using var resp = await Api.Put("Employees", changed, As.Employee);
        await AssertEmpty400(resp);
    }

    // None of the frozen employees has an e-mail address. They must stay editable.
    [Fact(Explicit = true)]
    public async Task Employee_without_email_and_phone_can_still_be_changed()
    {
        var changed = Fields(await Employee(2));
        Assert.Null(changed["email"]);
        changed["phoneNumber"] = null;
        changed["comments"] = "changed";

        using var resp = await Api.Put("Employees", changed, As.Employee);
        Assert.Equal(200, (int)resp.StatusCode);
        Assert.Contains("\"comments\":\"changed\"", await Employee(2));
    }

    // --- Bug 14: why the account is refused

    [Theory(Explicit = true)]
    [InlineData("baseline-new", "baseline123", BadUserName)]
    [InlineData("łucja", "baseline123", BadUserName)]
    [InlineData("baselinenew", "abc", ShortPassword)]
    [InlineData("baseline-new", "abc", BadUserName)] // both are wrong: the user name comes first
    public async Task Refused_registration_says_why(string userName, string password, string reason)
    {
        using var resp = await Register(userName, password);
        Assert.Equal(400, (int)resp.StatusCode);
        var body = JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(["message"], body.EnumerateObject().Select(p => p.Name));
        Assert.Equal(reason, body.GetProperty("message").GetString());
        Assert.False(await CanLogIn(userName, password), "The refused account was saved.");
    }

    // The rule itself does not change: everything the message allows is allowed.
    [Fact(Explicit = true)]
    public async Task User_name_with_the_allowed_signs_is_accepted()
    {
        using var resp = await Register("Base_line.1@x", "abc123");
        Assert.Equal(200, (int)resp.StatusCode);
        Assert.True(await CanLogIn("Base_line.1@x", "abc123"));
    }

    private static Task<HttpResponseMessage> Register(string userName, string password) =>
        Api.Post("Customers/Register", new
        {
            UserName = userName, Password = password, ConfirmPassword = password, FirstName = "Zofia", LastName = "Nowa",
            Email = "baseline@example.com", Gender = "Female", Address = new { City = "Radom", Country = "Polska" },
        });

    private static async Task AssertEmpty400(HttpResponseMessage resp)
    {
        Assert.Equal(400, (int)resp.StatusCode);
        Assert.Equal("", await resp.Content.ReadAsStringAsync());
    }

    private static async Task<bool> CanLogIn(string user, string password)
    {
        using var login = await Api.RequestToken(user, password);
        return login.IsSuccessStatusCode;
    }

    private static async Task<string> Employee(int id)
    {
        using var resp = await Api.Get($"Employees/{id}", As.Employee);
        Assert.Equal(200, (int)resp.StatusCode);
        return await resp.Content.ReadAsStringAsync();
    }

    private static Dictionary<string, object?> Fields(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, object?>>(json)!;
}
