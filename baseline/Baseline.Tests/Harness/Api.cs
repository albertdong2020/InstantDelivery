using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Baseline.Tests.Harness;

/// <summary>The four seed accounts (README of the original project).</summary>
public enum As { Anonymous, Admin, Employee, Courier, Customer }

/// <summary>
/// Thin HTTP client for the API under test. Knows how to log in as each seed
/// account and nothing else: the tests say which URL and body, the harness
/// only records or compares what comes back.
/// </summary>
public static class Api
{
    // No cookie jar: the harness sends each account's cookie itself, like the bearer tokens.
    // No redirects: an API that answers "go to the login page" must not look like a 200.
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }) { BaseAddress = Settings.BaseUrl, Timeout = TimeSpan.FromSeconds(60) };
    private static readonly Dictionary<As, string> Tokens = new();

    public static readonly (As Who, string User, string Password)[] Accounts =
    [
        (As.Admin, "admin", "admin123"),
        (As.Employee, "employee", "employee123"),
        (As.Courier, "courier", "courier123"),
        (As.Customer, "customer", "customer123"),
    ];

    public static Task<HttpResponseMessage> Get(string path, As who = As.Anonymous) =>
        Send(new HttpRequestMessage(HttpMethod.Get, path), who);

    public static Task<HttpResponseMessage> Delete(string path, As who = As.Anonymous) =>
        Send(new HttpRequestMessage(HttpMethod.Delete, path), who);

    public static Task<HttpResponseMessage> Post(string path, object? body, As who = As.Anonymous) =>
        Send(new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) }, who);

    public static Task<HttpResponseMessage> Put(string path, object? body, As who = As.Anonymous) =>
        Send(new HttpRequestMessage(HttpMethod.Put, path) { Content = JsonContent.Create(body) }, who);

    /// <summary>
    /// POST one bare number as a form (body "=5"), the way the WPF client calls
    /// Assign, MarkAsDelivered and DetachPackageFromEmployee.
    /// </summary>
    public static Task<HttpResponseMessage> PostForm(string path, int value, As who = As.Anonymous) =>
        Send(new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent([new KeyValuePair<string, string>("", value.ToString())]),
        }, who);

    /// <summary>POST without a body; the input is in the query string (ChangeVehicle).</summary>
    public static Task<HttpResponseMessage> PostEmpty(string path, As who = As.Anonymous) =>
        Send(new HttpRequestMessage(HttpMethod.Post, path), who);

    /// <summary>
    /// Log in. Old API: POST /Token with the OAuth password grant, as both old
    /// clients do. New API: POST /Account/Login, same form fields, same answer
    /// to a wrong password (Token/WrongPassword.json).
    /// </summary>
    public static Task<HttpResponseMessage> RequestToken(string user, string password) =>
        Http.PostAsync(Settings.CookieLogin ? "Account/Login" : "Token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "password",
            ["username"] = user,
            ["password"] = password,
        }));

    /// <summary>
    /// GET with a new login instead of a cached seed token: for accounts a test
    /// has just created or changed.
    /// </summary>
    public static async Task<HttpResponseMessage> GetAs(string user, string password, string path)
    {
        using var login = await RequestToken(user, password);
        var text = await login.Content.ReadAsStringAsync();
        Assert.True(login.IsSuccessStatusCode, $"Login as {user} failed: {(int)login.StatusCode} {text}");
        var req = new HttpRequestMessage(HttpMethod.Get, path);
        SignIn(req, Credential(login, text));
        return await Http.SendAsync(req);
    }

    /// <summary>What a successful login gives the caller: "name=value" of the cookies, or the access token.</summary>
    private static string Credential(HttpResponseMessage login, string body)
    {
        if (!Settings.CookieLogin)
            return JsonDocument.Parse(body).RootElement.GetProperty("access_token").GetString()!;
        var cookies = login.Headers.TryGetValues("Set-Cookie", out var all) ? all.Select(c => c.Split(';')[0]).ToList() : [];
        Assert.True(cookies.Count > 0, "Login succeeded but set no cookie.");
        return string.Join("; ", cookies);
    }

    private static void SignIn(HttpRequestMessage req, string credential)
    {
        if (Settings.CookieLogin)
            req.Headers.Add("Cookie", credential);
        else
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential);
    }

    /// <summary>For CookieTests: any headers, any credential, nothing added.</summary>
    public static Task<HttpResponseMessage> Raw(HttpMethod verb, string path, HttpContent? body, string? cookie,
        params (string Name, string Value)[] headers)
    {
        var req = new HttpRequestMessage(verb, path) { Content = body };
        if (cookie is not null) req.Headers.Add("Cookie", cookie);
        foreach (var (name, value) in headers) req.Headers.Add(name, value);
        return Http.SendAsync(req);
    }

    /// <summary>Tokens and cookies survive a database restore (they are not stored in the DB), so cache them.</summary>
    public static async Task<string> Token(As who)
    {
        if (Tokens.TryGetValue(who, out var cached))
            return cached;
        var (_, user, password) = Accounts.Single(a => a.Who == who);
        using var resp = await RequestToken(user, password);
        var text = await resp.Content.ReadAsStringAsync();
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"Login as {user} failed: {(int)resp.StatusCode} {text}");
        var token = Credential(resp, text);
        Tokens[who] = token;
        return token;
    }

    /// <summary>
    /// After a restore the API's pooled connections are dead, and the first
    /// request may fail with 500. Call something cheap until it answers.
    /// </summary>
    public static async Task WarmUp()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var resp = await Get("Packages/Cost?Weight=1&Height=1&Width=1&Length=1");
                if (resp.IsSuccessStatusCode) return;
                if (attempt >= 5) throw new InvalidOperationException($"API not healthy: {(int)resp.StatusCode}");
            }
            catch (HttpRequestException e) when (attempt < 5)
            {
                _ = e;
            }
            catch (HttpRequestException e)
            {
                throw new InvalidOperationException($"API not reachable at {Settings.BaseUrl}. Is it running?", e);
            }
            await Task.Delay(500);
        }
    }

    private static async Task<HttpResponseMessage> Send(HttpRequestMessage req, As who)
    {
        if (who != As.Anonymous)
            SignIn(req, await Token(who));

        // Set before sending: a request that times out may still have written.
        var wasDirty = Database.Dirty;
        if (req.Method != HttpMethod.Get)
            Database.Dirty = true;
        var resp = await Http.SendAsync(req);
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            Database.Dirty = wasDirty; // refused before the controller ran: nothing written
        return resp;
    }
}
