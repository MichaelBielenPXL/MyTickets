using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using MyTickets.Api.Services;
using MyTickets.Api.Services.Email;

namespace MyTickets.Tests;

/// <summary>Runs the real API against a throwaway SQLite file.</summary>
public class TestApp : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"mytickets-test-{Guid.NewGuid():N}.db");

    /// <summary>Where this run keeps its database files.</summary>
    public string DataFolder => _dbPath + "-data";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // One folder per test run: the shared list of organisations plus a database file per organisation.
        builder.UseSetting("Data:Folder", _dbPath + "-data");
        builder.UseSetting("ConnectionStrings:cache", "");
        builder.UseSetting("RateLimits:AuthPerMinute", "100000");
        builder.UseSetting("Storage:Endpoint", "");
        builder.UseSetting("Storage:Folder", _dbPath + "-images");
        // Where issued cards' links point; writing cards is refused without it.
        builder.UseSetting("App:PublicUrl", PublicUrl);
        builder.UseSetting("Platform:DefaultAdministratorEmail", RootEmail);
        builder.UseSetting("Platform:NotificationEmail", "platform@tickets.test");
        // Emails are kept for the test to read instead of being sent.
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }

    /// <summary>The default platform administrator's address.</summary>
    public const string RootEmail = "root@tickets.test";

    private readonly SemaphoreSlim _rootLock = new(1, 1);
    private bool _rootClaimed;

    /// <summary>
    /// A browser signed in as the default platform administrator. The app makes that account at startup without a
    /// password; the first call gives it one, as "Forgot your password?" would.
    /// </summary>
    public async Task<HttpClient> PlatformAdminAsync()
    {
        await _rootLock.WaitAsync();
        try
        {
            if (!_rootClaimed)
            {
                using var scope = Services.CreateScope();
                var accounts = scope.ServiceProvider.GetRequiredService<AccountService>();
                var root = await accounts.FindAsync(RootEmail) ?? throw new InvalidOperationException("The default administrator's account was not made at startup.");
                await accounts.SetPasswordAsync(root.Id, "correct horse");
                _rootClaimed = true;
            }
        }
        finally { _rootLock.Release(); }
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email = RootEmail, password = "correct horse" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return client;
    }

    /// <summary>Every email the app sent during this run.</summary>
    public CapturedEmails Emails { get; } = new();

    /// <summary>The site's public address in tests; empty to test what happens before it is set.</summary>
    protected virtual string PublicUrl => "https://tickets.test";

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_dbPath + "-data")) Directory.Delete(_dbPath + "-data", recursive: true);
        if (Directory.Exists(_dbPath + "-images")) Directory.Delete(_dbPath + "-images", recursive: true);
    }

    /// <summary>A browser with its own cookies, signed in to one organisation as a brand-new guest account there.</summary>
    public async Task<HttpClient> NewGuestAsync(string organisationSlug, string name = "Guest", string? email = null)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = email ?? $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com", password = "correct horse", acceptTerms = true,
            displayName = name, joinOrganisationSlug = organisationSlug,
        });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        // Their details, as given when choosing a membership. Tests about that form start from NewBareGuestAsync.
        (await client.PutAsJsonAsync($"/api/orgs/{organisationSlug}/me/profile", new { firstName = name, lastName = "Tester" })).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>A guest who has only chosen an email address and password, as right after signing up.</summary>
    public async Task<HttpClient> NewBareGuestAsync(string organisationSlug)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = $"bare-{Guid.NewGuid():N}@example.com", password = "correct horse", acceptTerms = true, joinOrganisationSlug = organisationSlug,
        });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return client;
    }

    /// <summary>A browser with its own cookies, signed in as a brand-new organiser whose request for a first organisation has been approved.</summary>
    public async Task<HttpClient> NewUserAsync(string name)
    {
        var client = CreateClient();
        var registered = await client.PostOkAsync("/api/auth/register",
            new
            {
                email = $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com", password = "correct horse", acceptTerms = true, displayName = name,
                organisationName = $"Test {Guid.NewGuid():N}",
            });
        await ApproveAsync(registered["request"]!.Str("id"));
        return client;
    }

    /// <summary>The signed-in owner asks for another organisation and platform staff approve it. Returns <c>{ slug }</c>.</summary>
    public async Task<JsonNode> CreateOrganisationAsync(HttpClient owner, object body)
    {
        var asked = await owner.PostOkAsync("/api/orgs", body);
        return await ApproveAsync(asked["request"]!.Str("id"));
    }

    /// <summary>Platform staff approve a request, which makes the organisation. Returns <c>{ slug }</c>.</summary>
    public async Task<JsonNode> ApproveAsync(string requestId) =>
        await (await PlatformAdminAsync()).PostOkAsync($"/api/platform/requests/{requestId}/approve", new { });
}

public static class HttpExtensions
{
    public static async Task<JsonNode> PostOkAsync(this HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"POST {url} -> {(int)response.StatusCode} {text}");
        return text.Length == 0 ? new JsonObject() : JsonNode.Parse(text)!;
    }

    public static async Task<JsonNode> GetOkAsync(this HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"GET {url} -> {(int)response.StatusCode} {text}");
        return JsonNode.Parse(text)!;
    }

    /// <summary>Follows a checkout address as the buyer and presses "Pay" on the test checkout page.</summary>
    public static async Task PayAsync(this HttpClient client, JsonNode started)
    {
        var url = started["checkoutUrl"]!.GetValue<string>();
        // The address is /<organisation>/checkout/<payment>.
        var parts = url.Trim('/').Split('/');
        (await client.PostAsync($"/api/orgs/{parts[0]}/payments/{parts[2]}/test-pay", null)).EnsureSuccessStatusCode();
    }

    public static string Str(this JsonNode node, string key) => node[key]!.GetValue<string>();
    public static int Int(this JsonNode node, string key) => node[key]!.GetValue<int>();
}

/// <summary>Keeps the emails the app sends, so tests can read them (and follow their links).</summary>
public class CapturedEmails : IEmailSender
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<EmailMessage> _sent = new();

    public Task SendAsync(EmailMessage message, CancellationToken ct = default)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }

    /// <summary>The emails sent to this address, oldest first.</summary>
    public List<EmailMessage> To(string address) => _sent.Where(m => m.To == address).ToList();
}
