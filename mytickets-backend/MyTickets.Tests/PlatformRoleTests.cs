using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

namespace MyTickets.Tests;

public partial class PlatformRoleTests : IClassFixture<TestApp>
{
    private readonly TestApp _app;
    public PlatformRoleTests(TestApp app) => _app = app;

    [Fact]
    public async Task Default_administrator_is_administrator_without_anything_stored()
    {
        var root = await _app.PlatformAdminAsync();
        Assert.Equal("Administrator", (await root.GetOkAsync("/api/auth/me")).Str("platformRole"));
        Assert.Equal(HttpStatusCode.OK, (await root.GetAsync("/api/platform/ping")).StatusCode);
    }

    [Fact]
    public async Task Ordinary_accounts_are_kept_out_of_the_platform_area()
    {
        var guest = await _app.NewGuestAsync((await _app.NewShopAsync()).Slug);
        Assert.Equal("None", (await guest.GetOkAsync("/api/auth/me")).Str("platformRole"));
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.GetAsync("/api/platform/ping")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _app.CreateClient().GetAsync("/api/platform/ping")).StatusCode);
    }

    [GeneratedRegex(@"reset-password\?token=(\S+)")]
    private static partial Regex LinkToken();

    [Fact]
    public async Task Nobody_becomes_the_default_administrator_by_signing_up_with_its_address()
    {
        // A fresh run: the configured address has never been used, nobody has signed in as it.
        using var app = new TestApp();
        var signup = await app.CreateClient().PostAsJsonAsync("/api/auth/register", new
        {
            email = TestApp.RootEmail, password = "attacker password", acceptTerms = true, displayName = "Mallory", organisationName = "Takeover Club",
        });
        Assert.Equal(HttpStatusCode.Conflict, signup.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await app.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = TestApp.RootEmail, password = "attacker password" })).StatusCode);

        // The owner of the inbox claims it with "Forgot your password?".
        (await app.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email = TestApp.RootEmail })).EnsureSuccessStatusCode();
        var mail = Assert.Single(app.Emails.To(TestApp.RootEmail));
        var token = Uri.UnescapeDataString(LinkToken().Match(mail.Text).Groups[1].Value);
        await app.CreateClient().PostOkAsync("/api/auth/reset-password", new { token, password = "owner password" });
        var owner = app.CreateClient();
        (await owner.PostAsJsonAsync("/api/auth/login", new { email = TestApp.RootEmail, password = "owner password" })).EnsureSuccessStatusCode();
        Assert.Equal("Administrator", (await owner.GetOkAsync("/api/auth/me")).Str("platformRole"));
    }
}
