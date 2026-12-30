using System.Net.Http.Json;
using Baseline.Tests.Harness;

namespace Baseline.Tests.Tests;

/// <summary>
/// The login cookie of the NEW API. The old API has nothing to compare with, so
/// there are no golden files: these are rules, not recordings. Explicit, so a
/// normal run (also against the old API) leaves them out; verify.sh asks for
/// them by class name from batch 3 on. Nothing here changes data.
/// </summary>
public class CookieTests
{
    private const string Write = "Account/ChangePassword";

    // Too short, so it is refused (400 with a modelState) even if it gets through.
    private static JsonContent Harmless() =>
        JsonContent.Create(new { CurrentPassword = "employee123", NewPassword = "abc", ConfirmNewPassword = "abc" });

    private static async Task<string> SetCookie()
    {
        using var login = await Api.RequestToken("employee", "employee123");
        Assert.Equal(200, (int)login.StatusCode);
        return Assert.Single(login.Headers.GetValues("Set-Cookie"));
    }

    private static async Task<string> Cookie() => (await SetCookie()).Split(';')[0];

    [Fact(Explicit = true)]
    public async Task Cookie_is_locked_down()
    {
        var attributes = (await SetCookie()).Split(';').Skip(1).Select(a => a.Trim().ToLowerInvariant()).ToList();
        Assert.Contains("httponly", attributes);          // JavaScript cannot read it
        Assert.Contains("secure", attributes);            // HTTPS only (browsers make an exception for localhost)
        Assert.Contains("samesite=strict", attributes);   // not sent with requests that other sites start
        Assert.DoesNotContain(attributes, a => a.StartsWith("domain=")); // not shared with subdomains
        Assert.DoesNotContain(attributes, a => a.StartsWith("expires=") || a.StartsWith("max-age=")); // gone when the browser closes
    }

    [Fact(Explicit = true)]
    public async Task Answer_to_a_login_does_not_repeat_the_cookie()
    {
        using var login = await Api.RequestToken("employee", "employee123");
        var value = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0].Split('=', 2)[1];
        Assert.DoesNotContain(value, await login.Content.ReadAsStringAsync());
    }

    [Fact(Explicit = true)]
    public async Task Changed_cookie_is_refused()
    {
        var cookie = await Cookie();
        var i = cookie.Length / 2;
        var forged = cookie[..i] + (cookie[i] == 'A' ? 'B' : 'A') + cookie[(i + 1)..];
        using var resp = await Api.Raw(HttpMethod.Get, "Account/Roles", null, forged);
        await Golden.Check("Auth/Anonymous-Refused", resp);
    }

    [Fact(Explicit = true)]
    public async Task Unknown_user_gets_the_same_answer_as_a_wrong_password()
    {
        using var resp = await Api.RequestToken("nobody", "wrong");
        await Golden.Check("Token/WrongPassword", resp);
    }

    // CSRF: another site makes the browser send a write, and the browser adds the cookie.
    [Theory(Explicit = true)]
    [InlineData("Sec-Fetch-Site", "cross-site")]
    [InlineData("Sec-Fetch-Site", "same-site")]
    [InlineData("Origin", "https://evil.example")]
    [InlineData("Origin", "null")]
    public async Task Write_started_by_another_site_is_refused(string header, string value)
    {
        using var resp = await Api.Raw(HttpMethod.Post, Write, Harmless(), await Cookie(), (header, value));
        Assert.Equal(400, (int)resp.StatusCode);
        Assert.Equal("", await resp.Content.ReadAsStringAsync()); // empty = stopped before the controller
    }

    [Fact(Explicit = true)]
    public async Task Write_from_our_own_pages_gets_through()
    {
        // As Vite's proxy or a reverse proxy may pass it on: Origin and Host differ, but the browser says same-origin.
        using var resp = await Api.Raw(HttpMethod.Post, Write, Harmless(), await Cookie(),
            ("Sec-Fetch-Site", "same-origin"), ("Origin", "http://localhost:5173"));
        await Golden.Check("Account/ChangePassword-TooShort", resp);
    }

    [Fact(Explicit = true)]
    public async Task Other_sites_get_no_CORS_permission()
    {
        using var resp = await Api.Raw(HttpMethod.Get, "Account/Roles", null, await Cookie(), ("Origin", "https://evil.example"));
        Assert.False(resp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact(Explicit = true)]
    public async Task Logout_clears_the_cookie()
    {
        var cookie = await Cookie();
        using var resp = await Api.Raw(HttpMethod.Post, "Account/Logout", null, cookie);
        Assert.Equal(200, (int)resp.StatusCode);
        var cleared = Assert.Single(resp.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith(cookie.Split('=')[0] + "=;", cleared);
        Assert.Contains("expires=Thu, 01 Jan 1970", cleared);
    }
}
