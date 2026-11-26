using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace MyTickets.Tests;

public partial class PlatformStaffTests : IClassFixture<TestApp>
{
    private readonly TestApp _app;
    public PlatformStaffTests(TestApp app) => _app = app;

    [GeneratedRegex(@"reset-password\?token=(\S+)")]
    private static partial Regex LinkToken();

    private static string NewEmail(string name) => $"{name}-{Guid.NewGuid():N}@example.com";

    private async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = _app.CreateClient();
        (await client.PostAsJsonAsync("/api/auth/login", new { email, password })).EnsureSuccessStatusCode();
        return client;
    }

    /// <summary>An account that is not staff yet: a guest of a new shop.</summary>
    private async Task<(HttpClient Client, string Email, Guid Id)> NewPersonAsync(string name)
    {
        var email = NewEmail(name);
        var client = await _app.NewGuestAsync((await _app.NewShopAsync()).Slug, name, email);
        return (client, email, Guid.Parse((await client.GetOkAsync("/api/auth/me")).Str("id")));
    }

    [Fact]
    public async Task Administrator_adds_staff_who_set_a_password_from_the_email()
    {
        var root = await _app.PlatformAdminAsync();
        var email = NewEmail("sam");
        var row = await root.PostOkAsync("/api/platform/staff", new { name = "Sam", email });
        Assert.Equal("Staff", row.Str("role"));

        var mail = Assert.Single(_app.Emails.To(email));
        Assert.Contains("https://tickets.test/reset-password?token=", mail.Text);
        var token = Uri.UnescapeDataString(LinkToken().Match(mail.Text).Groups[1].Value);

        // No password yet, so nobody can sign in, not even with an empty one.
        Assert.False((await _app.CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = "" })).IsSuccessStatusCode);
        await _app.CreateClient().PostOkAsync("/api/auth/reset-password", new { token, password = "sams password" });

        var sam = await SignInAsync(email, "sams password");
        Assert.Equal("Staff", (await sam.GetOkAsync("/api/auth/me")).Str("platformRole"));
        Assert.Equal(HttpStatusCode.OK, (await sam.GetAsync("/api/platform/requests")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await sam.GetAsync("/api/platform/staff")).StatusCode);

        var list = await root.GetOkAsync("/api/platform/staff");
        Assert.Contains(list.AsArray(), r => r!.Str("email") == email && !r!["isDefault"]!.GetValue<bool>());
        Assert.Contains(list.AsArray(), r => r!.Str("email") == TestApp.RootEmail && r!["isDefault"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Adding_an_existing_account_promotes_it_without_email()
    {
        var root = await _app.PlatformAdminAsync();
        var (client, email, id) = await NewPersonAsync("kim");
        var before = _app.Emails.To(email).Count;

        var row = await root.PostOkAsync("/api/platform/staff", new { name = "Someone else", email });
        Assert.Equal(id.ToString(), row.Str("id"));
        Assert.Equal("Staff", row.Str("role"));
        Assert.Equal(before, _app.Emails.To(email).Count);
        Assert.Equal("Staff", (await client.GetOkAsync("/api/auth/me")).Str("platformRole"));
    }

    [Fact]
    public async Task Roles_cannot_be_escalated()
    {
        var root = await _app.PlatformAdminAsync();
        var (a, aEmail, aId) = await NewPersonAsync("a");
        var (b, _, bId) = await NewPersonAsync("b");
        await root.PostOkAsync("/api/platform/staff", new { name = "A", email = aEmail });
        var rootId = Guid.Parse((await root.GetOkAsync("/api/auth/me")).Str("id"));

        // Staff manage nothing.
        Assert.Equal(HttpStatusCode.Forbidden, (await a.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = "Staff" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await a.PutAsJsonAsync($"/api/platform/staff/{aId}", new { role = "Administrator" })).StatusCode);

        // Only the default administrator makes administrators.
        Assert.Equal(HttpStatusCode.OK, (await root.PutAsJsonAsync($"/api/platform/staff/{aId}", new { role = "Administrator" })).StatusCode);
        Assert.Equal("Administrator", (await a.GetOkAsync("/api/auth/me")).Str("platformRole"));
        Assert.Equal(HttpStatusCode.Forbidden, (await a.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = "Administrator" })).StatusCode);
        // Numbers bind to the enum as well: 2 is Administrator, 3 is no role at all.
        Assert.Equal(HttpStatusCode.Forbidden, (await a.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = 2 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await a.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = 3 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await root.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = 3 })).StatusCode);
        Assert.Equal("None", (await b.GetOkAsync("/api/auth/me")).Str("platformRole"));

        // An administrator can appoint staff, but not touch administrators or the default one.
        Assert.Equal(HttpStatusCode.OK, (await a.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = "Staff" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await a.PutAsJsonAsync($"/api/platform/staff/{rootId}", new { role = "None" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await root.PutAsJsonAsync($"/api/platform/staff/{rootId}", new { role = "None" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await a.PutAsJsonAsync($"/api/platform/staff/{aId}", new { role = "None" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await root.PutAsJsonAsync($"/api/platform/staff/{bId}", new { role = "Nonsense" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await root.PutAsJsonAsync($"/api/platform/staff/{Guid.NewGuid()}", new { role = "None" })).StatusCode);

        // The default administrator removes an administrator.
        Assert.Equal(HttpStatusCode.OK, (await root.PutAsJsonAsync($"/api/platform/staff/{aId}", new { role = "None" })).StatusCode);
        Assert.Equal("None", (await a.GetOkAsync("/api/auth/me")).Str("platformRole"));
    }
}
