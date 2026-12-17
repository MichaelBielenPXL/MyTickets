using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyTickets.Api.Data;

namespace MyTickets.Tests;

public class OrganisationRequestTests : IClassFixture<TestApp>
{
    private readonly TestApp _app;
    public OrganisationRequestTests(TestApp app) => _app = app;

    /// <summary>An organiser who has asked for an organisation and is waiting: the browser, their address and the request's id.</summary>
    private async Task<(HttpClient Client, string Email, string RequestId)> RequesterAsync(string organisationName)
    {
        var client = _app.CreateClient();
        var email = $"requester-{Guid.NewGuid():N}@example.com";
        var registered = await client.PostOkAsync("/api/auth/register", new
        {
            email, password = "correct horse", acceptTerms = true, displayName = "Requester",
            organisationName, kind = "Youth movement", expectedEventsPerYear = 4, message = "We run camps.",
        });
        return (client, email, registered["request"]!.Str("id"));
    }

    [Fact]
    public async Task Signing_up_as_organiser_files_a_request_and_creates_no_organisation()
    {
        var name = $"Chiro Test {Guid.NewGuid():N}";
        var client = _app.CreateClient();
        var registered = await client.PostOkAsync("/api/auth/register", new
        {
            email = $"chiro-{Guid.NewGuid():N}@example.com", password = "correct horse", acceptTerms = true, displayName = "Chiro",
            organisationName = name, kind = "Youth movement",
        });
        Assert.Null(registered["organisationSlug"]);
        Assert.Equal("Pending", registered["request"]!.Str("status"));

        var mine = await client.GetOkAsync("/api/orgs/requests/mine");
        Assert.Equal("Pending", mine.Str("status"));
        Assert.Equal(name, mine.Str("organisationName"));
        Assert.False((await client.GetOkAsync("/api/auth/me"))["canCreateOrganisations"]!.GetValue<bool>());
        Assert.Equal("Pending", (await client.GetOkAsync("/api/auth/me"))["organisationRequest"]!.Str("status"));

        var mails = _app.Emails.To("platform@tickets.test").Where(m => m.Text.Contains(name)).ToList();
        Assert.Single(mails);
        var organisations = await client.GetOkAsync("/api/orgs");
        Assert.DoesNotContain(organisations.AsArray(), o => o!.Str("name") == name);
    }

    [Fact]
    public async Task Approving_creates_the_organisation_owned_by_the_requester_and_emails_them()
    {
        var (client, email, id) = await RequesterAsync($"Approved {Guid.NewGuid():N}");
        var root = await _app.PlatformAdminAsync();

        var approved = await root.PostOkAsync($"/api/platform/requests/{id}/approve", new { });
        var slug = approved.Str("slug");

        var me = await client.GetOkAsync("/api/auth/me");
        var membership = me["memberships"]!.AsArray().Single(m => m!.Str("slug") == slug);
        Assert.Equal("Admin", membership!.Str("role"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/orgs/{slug}/admin/events")).StatusCode);
        Assert.Contains($"https://tickets.test/{slug}/admin", Assert.Single(_app.Emails.To(email)).Text);
        var mine = await client.GetOkAsync("/api/orgs/requests/mine");
        Assert.Equal("Approved", mine.Str("status"));
        Assert.Equal(slug, mine.Str("organisationSlug"));
    }

    [Fact]
    public async Task Denying_needs_a_reason_emails_it_and_allows_a_new_request()
    {
        var (client, email, id) = await RequesterAsync($"Denied {Guid.NewGuid():N}");
        var root = await _app.PlatformAdminAsync();

        Assert.Equal(HttpStatusCode.BadRequest, (await root.PostAsJsonAsync($"/api/platform/requests/{id}/deny", new { reason = "" })).StatusCode);
        await root.PostOkAsync($"/api/platform/requests/{id}/deny", new { reason = "Not an event organiser" });

        Assert.Contains("Not an event organiser", Assert.Single(_app.Emails.To(email)).Text);
        var mine = await client.GetOkAsync("/api/orgs/requests/mine");
        Assert.Equal("Denied", mine.Str("status"));
        Assert.Equal("Not an event organiser", mine.Str("decisionReason"));
        Assert.True((await client.GetOkAsync("/api/auth/me"))["canCreateOrganisations"]!.GetValue<bool>());

        var again = await client.PostOkAsync("/api/orgs", new { name = $"Second try {Guid.NewGuid():N}" });
        Assert.Equal("Pending", again["request"]!.Str("status"));
    }

    [Fact]
    public async Task Only_one_pending_request_per_account()
    {
        var (client, _, _) = await RequesterAsync($"First {Guid.NewGuid():N}");
        var second = await client.PostAsJsonAsync("/api/orgs", new { name = $"Second {Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("request-pending", JsonNode.Parse(await second.Content.ReadAsStringAsync())!.Str("code"));
    }

    [Fact]
    public async Task Approving_twice_creates_one_organisation()
    {
        var name = $"Twice {Guid.NewGuid():N}";
        var (_, _, id) = await RequesterAsync(name);
        var root = await _app.PlatformAdminAsync();

        var results = await Task.WhenAll(
            root.PostAsync($"/api/platform/requests/{id}/approve", JsonContent.Create(new { })),
            root.PostAsync($"/api/platform/requests/{id}/approve", JsonContent.Create(new { })));

        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Conflict);
        using var scope = _app.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Tenants.CountAsync(t => t.Name == name));
    }

    [Fact]
    public async Task Approval_picks_a_free_address_when_the_name_was_taken_meanwhile()
    {
        var name = $"Same Name {Guid.NewGuid():N}";
        var (_, _, a) = await RequesterAsync(name);
        var (_, _, b) = await RequesterAsync(name);
        var root = await _app.PlatformAdminAsync();

        var slug = (await root.PostOkAsync($"/api/platform/requests/{a}/approve", new { })).Str("slug");
        Assert.Equal(slug + "-2", (await root.PostOkAsync($"/api/platform/requests/{b}/approve", new { })).Str("slug"));
    }

    [Fact]
    public async Task Staff_only_endpoints_refuse_ordinary_accounts()
    {
        var (client, _, id) = await RequesterAsync($"Nope {Guid.NewGuid():N}");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/platform/requests")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"/api/platform/requests/{id}/approve", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync($"/api/platform/requests/{id}/deny", new { reason = "x" })).StatusCode);
    }

    [Fact]
    public async Task Staff_see_pending_requests_with_who_asked()
    {
        var name = $"Listed {Guid.NewGuid():N}";
        var (_, email, id) = await RequesterAsync(name);
        var root = await _app.PlatformAdminAsync();

        var pending = (await root.GetOkAsync("/api/platform/requests?status=Pending")).AsArray();
        var entry = Assert.Single(pending, r => r!.Str("id") == id)!;
        Assert.Equal(name, entry.Str("organisationName"));
        Assert.Equal(email, entry["requester"]!.Str("email"));
        Assert.Equal(4, entry.Int("expectedEventsPerYear"));

        await root.PostOkAsync($"/api/platform/requests/{id}/deny", new { reason = "No" });
        Assert.DoesNotContain((await root.GetOkAsync("/api/platform/requests?status=Pending")).AsArray(), r => r!.Str("id") == id);
        Assert.Contains((await root.GetOkAsync("/api/platform/requests?status=Decided")).AsArray(), r => r!.Str("id") == id);
    }

    [Fact]
    public async Task An_organisation_cannot_be_called_requests()
    {
        var client = _app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email = $"reserved-{Guid.NewGuid():N}@example.com", password = "correct horse", acceptTerms = true, displayName = "Reserved",
            organisationName = "Requests",
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(MyTickets.Api.Endpoints.OrganisationSlug.IsReserved("request-received"));
        Assert.True(MyTickets.Api.Endpoints.OrganisationSlug.IsReserved("platform"));
    }

    [Fact]
    public async Task A_refused_request_at_sign_up_leaves_no_account_behind()
    {
        var client = _app.CreateClient();
        var email = $"orphan-{Guid.NewGuid():N}@example.com";
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            email, password = "correct horse", acceptTerms = true, displayName = "Orphan",
            organisationName = $"Long {Guid.NewGuid():N}", message = new string('x', 2001),
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsJsonAsync("/api/auth/login", new { email, password = "correct horse" })).StatusCode);
    }

    [Fact]
    public async Task Existing_owner_can_still_manage_after_request_feature()
    {
        var shop = await _app.NewShopAsync();
        Assert.Equal(HttpStatusCode.OK, (await shop.Admin.GetAsync($"{shop.Url}/admin/events")).StatusCode);
        Assert.True((await shop.Admin.GetOkAsync("/api/auth/me"))["isOwner"]!.GetValue<bool>());
    }
}

public class ApprovalEmailWithoutPublicUrlTests(TestAppWithoutPublicUrl app) : IClassFixture<TestAppWithoutPublicUrl>
{
    [Fact]
    public async Task The_approval_email_links_to_the_address_the_site_was_reached_at()
    {
        var email = $"early-{Guid.NewGuid():N}@example.com";
        var registered = await app.CreateClient().PostOkAsync("/api/auth/register", new
        {
            email, password = "correct horse", acceptTerms = true, displayName = "Early", organisationName = $"Early {Guid.NewGuid():N}"[..20],
        });
        var slug = (await app.ApproveAsync(registered["request"]!.Str("id"))).Str("slug");
        Assert.Contains($"http://localhost/{slug}/admin", Assert.Single(app.Emails.To(email)).Text);
    }
}
