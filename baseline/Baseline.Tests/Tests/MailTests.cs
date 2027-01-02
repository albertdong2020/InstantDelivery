using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// What batch 16d promises about mail (docs/端点清单.md, bugs 17 and 18, "新" and the
/// new password). The old API sends real mail through Gmail, so nothing of this was
/// ever recorded. Explicit: verify.sh asks for each class by name.
/// Frozen data: nobody has an e-mail address; employee 1 is the seed account
/// "courier"; employee 50 has no account; 151 is in the warehouse.
/// </summary>
public abstract class MailTestBase : IAsyncLifetime
{
    protected const string Address = "baseline@example.com";

    public async ValueTask InitializeAsync() => await FrozenDatabase.Fresh();

    public async ValueTask DisposeAsync() => await FrozenDatabase.Fresh();

    protected static Task<HttpResponseMessage> Add(string? email) => Api.Post("Employees", new
    {
        FirstName = "Zenon", LastName = "Mailowy", Gender = "Male", Role = "Courier", Email = email, Salary = 1000,
    }, As.Employee);

    /// <summary>The employee is there, whatever happened to the mail.</summary>
    protected static async Task AssertSaved(JsonElement answer)
    {
        var id = answer.GetProperty("id").GetInt32();
        Assert.Equal("Mailowy", (await Read($"Employees/{id}")).GetProperty("lastName").GetString());
        Assert.Equal([id], await Listed());
    }

    protected static async Task<int[]> Listed() =>
        (await Read("Employees/Page?PageSize=5&PageIndex=1&LastName=Mailowy")).GetProperty("pageCollection")
            .EnumerateArray().Select(e => e.GetProperty("id").GetInt32()).ToArray();

    protected static void GiveAddress(int employee) =>
        Database.Write($"UPDATE Employees SET Email = '{Address}' WHERE Id = {employee}");

    protected static async Task AssertAssigned()
    {
        Assert.Equal("InDelivery", (await Read("Packages/151")).GetProperty("status").GetString());
        Assert.Equal(1, (await Read("Packages/151/Employee")).GetProperty("id").GetInt32());
    }

    protected static Task<HttpResponseMessage> NewPassword(int employee, As who = As.Employee) =>
        Api.PostEmpty($"Employees/{employee}/ResendPassword", who);

    protected static async Task<bool> CanLogIn(string user, string password)
    {
        using var login = await Api.RequestToken(user, password);
        return login.IsSuccessStatusCode;
    }

    /// <summary>200 and a JSON object with exactly these fields.</summary>
    protected static async Task<JsonElement> Answer(HttpResponseMessage resp, params string[] fields)
    {
        var text = await resp.Content.ReadAsStringAsync();
        Assert.True((int)resp.StatusCode == 200, $"{(int)resp.StatusCode} {text}");
        var body = JsonDocument.Parse(text).RootElement;
        Assert.Equal(JsonValueKind.Object, body.ValueKind);
        Assert.Equal(fields.Order(), body.EnumerateObject().Select(p => p.Name).Order());
        return body;
    }

    protected static async Task AssertEmpty(int status, HttpResponseMessage resp)
    {
        Assert.Equal(status, (int)resp.StatusCode);
        Assert.Equal("", await resp.Content.ReadAsStringAsync());
    }

    protected static async Task<JsonElement> Read(string path)
    {
        using var resp = await Api.Get(path, As.Employee);
        Assert.Equal(200, (int)resp.StatusCode);
        return JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
    }
}

/// <summary>The API has no Email:Host. It only writes a line in its log, and must not call that "sent".</summary>
[Collection(ApiCollection.Name)]
public class MailOffTests : MailTestBase
{
    [Fact(Explicit = true)]
    public async Task New_employee_is_saved_but_the_mail_is_not_sent()
    {
        using var resp = await Add(Address);
        var answer = await Answer(resp, "id", "emailSent");
        Assert.False(answer.GetProperty("emailSent").GetBoolean());
        await AssertSaved(answer);
    }

    [Fact(Explicit = true)]
    public async Task Package_is_assigned_but_the_mail_is_not_sent()
    {
        GiveAddress(1);
        using var resp = await Api.PostForm("Packages/Assign/151", 1, As.Employee);
        Assert.False((await Answer(resp, "emailSent")).GetProperty("emailSent").GetBoolean());
        await AssertAssigned();
    }

    [Fact(Explicit = true)]
    public async Task New_password_is_not_sent_so_the_old_one_still_works()
    {
        GiveAddress(1);
        using var resp = await NewPassword(1);
        Assert.False((await Answer(resp, "emailSent")).GetProperty("emailSent").GetBoolean());
        Assert.True(await CanLogIn("courier", "courier123"), "The old password is gone.");
    }
}

/// <summary>The API sends to FakeSmtp: real mail code, and nothing leaves the machine.</summary>
[Collection(ApiCollection.Name)]
public class MailTests : MailTestBase
{
    // The API gives up after 10 seconds; the rest is for a slow machine.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    // --- A new employee

    [Theory(Explicit = true)]
    [InlineData(null)]
    [InlineData("")]
    public async Task New_employee_without_an_address_is_refused(string? email)
    {
        await using var smtp = new FakeSmtp();
        using var resp = await Add(email);
        await AssertEmpty(400, resp);
        Assert.Empty(await Listed());
        Assert.Empty(smtp.Mails);
    }

    [Fact(Explicit = true)]
    public async Task New_employee_gets_a_mail_with_a_password_that_works()
    {
        await using var smtp = new FakeSmtp();
        using var resp = await Add(Address);
        var answer = await Answer(resp, "id", "emailSent");
        Assert.True(answer.GetProperty("emailSent").GetBoolean());
        await AssertSaved(answer);
        Assert.True(await CanLogIn("zenonmailowy", PasswordIn(Assert.Single(smtp.Mails), "zenonmailowy")));
    }

    [Theory(Explicit = true)]
    [InlineData(SmtpMode.Down)]
    [InlineData(SmtpMode.Refuse)]
    [InlineData(SmtpMode.Hang)]
    public async Task New_employee_is_saved_when_the_mail_fails(SmtpMode mode)
    {
        await using var smtp = new FakeSmtp(mode);
        var clock = Stopwatch.StartNew();
        using var resp = await Add(Address);
        Assert.True(clock.Elapsed < Patience, $"The answer took {clock.Elapsed.TotalSeconds:0} s.");
        var answer = await Answer(resp, "id", "emailSent");
        Assert.False(answer.GetProperty("emailSent").GetBoolean());
        await AssertSaved(answer);
    }

    // --- Bug 18: a package for a courier

    [Fact(Explicit = true)]
    public async Task Courier_gets_one_mail_about_the_package()
    {
        GiveAddress(1);
        await using var smtp = new FakeSmtp();
        using var resp = await Api.PostForm("Packages/Assign/151", 1, As.Employee);
        Assert.True((await Answer(resp, "emailSent")).GetProperty("emailSent").GetBoolean());
        await AssertAssigned();
        Assert.Equal(Address, Assert.Single(smtp.Mails).To);
    }

    [Theory(Explicit = true)]
    [InlineData(SmtpMode.Down)]
    [InlineData(SmtpMode.Refuse)]
    public async Task Package_is_assigned_when_the_mail_fails(SmtpMode mode)
    {
        GiveAddress(1);
        await using var smtp = new FakeSmtp(mode);
        using var resp = await Api.PostForm("Packages/Assign/151", 1, As.Employee);
        Assert.False((await Answer(resp, "emailSent")).GetProperty("emailSent").GetBoolean());
        await AssertAssigned();
    }

    // --- A new password

    [Fact(Explicit = true)]
    public async Task New_password_is_mailed_and_replaces_the_old_one()
    {
        GiveAddress(1);
        await using var smtp = new FakeSmtp();
        using var resp = await NewPassword(1);
        Assert.True((await Answer(resp, "emailSent")).GetProperty("emailSent").GetBoolean());
        Assert.True(await CanLogIn("courier", PasswordIn(Assert.Single(smtp.Mails), "courier")), "The new password does not work.");
        Assert.False(await CanLogIn("courier", "courier123"), "The old password still works.");
    }

    [Theory(Explicit = true)]
    [InlineData(SmtpMode.Down)]
    [InlineData(SmtpMode.Refuse)]
    [InlineData(SmtpMode.Hang)]
    public async Task Old_password_stays_when_the_mail_fails(SmtpMode mode)
    {
        GiveAddress(1);
        await using var smtp = new FakeSmtp(mode);
        using var resp = await NewPassword(1);
        Assert.False((await Answer(resp, "emailSent")).GetProperty("emailSent").GetBoolean());
        Assert.True(await CanLogIn("courier", "courier123"), "The old password is gone.");
    }

    [Fact(Explicit = true)]
    public async Task Employee_without_an_address_gets_no_new_password()
    {
        using var resp = await NewPassword(1);
        await AssertEmpty(400, resp);
        Assert.True(await CanLogIn("courier", "courier123"), "The old password is gone.");
    }

    [Fact(Explicit = true)]
    public async Task Employee_without_an_account_gets_no_new_password()
    {
        GiveAddress(50);
        await using var smtp = new FakeSmtp();
        using var resp = await NewPassword(50);
        await AssertEmpty(400, resp);
        Assert.Empty(smtp.Mails);
    }

    [Fact(Explicit = true)]
    public async Task Unknown_employee_is_not_found()
    {
        using var resp = await NewPassword(999999);
        await AssertEmpty(404, resp);
    }

    [Theory(Explicit = true)]
    [InlineData(As.Anonymous)]
    [InlineData(As.Admin)]
    [InlineData(As.Courier)]
    [InlineData(As.Customer)]
    public async Task Only_office_staff_may_ask_for_a_new_password(As who)
    {
        GiveAddress(1);
        await using var smtp = new FakeSmtp();
        using var resp = await NewPassword(1, who);
        Assert.Equal(401, (int)resp.StatusCode);
        Assert.Empty(smtp.Mails);
        Assert.True(await CanLogIn("courier", "courier123"), "The old password is gone.");
    }

    private static string PasswordIn(Mail mail, string userName)
    {
        Assert.Equal(Address, mail.To);
        Assert.Contains($"<strong>{userName}</strong>", mail.Body);
        var found = Regex.Match(mail.Body, "Hasło: <strong>([^<]+)</strong>");
        Assert.True(found.Success, "No password in the mail.");
        return found.Groups[1].Value;
    }
}
