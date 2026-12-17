using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace MyTickets.Tests;

public class SuspensionTests : IClassFixture<TestApp>
{
    private readonly TestApp _app;
    public SuspensionTests(TestApp app) => _app = app;

    [Fact]
    public async Task Suspension_blocks_everyone_and_lifting_it_restores_access()
    {
        var shop = await _app.NewShopAsync();
        var guest = await _app.NewGuestAsync(shop.Slug);
        var anonymous = _app.CreateClient();
        var root = await _app.PlatformAdminAsync();
        var id = (await root.GetOkAsync("/api/platform/organisations")).AsArray().Single(o => o!.Str("slug") == shop.Slug)!.Str("id");

        var urls = new (HttpClient Client, string Url)[]
        {
            (guest, shop.Url), (shop.Admin, $"{shop.Url}/admin/members"), (shop.Admin, $"{shop.Url}/staff/context"), (anonymous, $"/api/public/orgs/{shop.Slug}"),
        };

        await root.PostOkAsync($"/api/platform/organisations/{id}/suspend", new { reason = "Abuse" });
        foreach (var (client, url) in urls)
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
            Assert.Equal("organisation-suspended", (await response.Content.ReadFromJsonAsync<JsonNode>())!.Str("code"));
        }
        Assert.DoesNotContain((await guest.GetOkAsync("/api/orgs")).AsArray(), o => o!.Str("slug") == shop.Slug);
        var listed = (await root.GetOkAsync("/api/platform/organisations")).AsArray().Single(o => o!.Str("slug") == shop.Slug)!;
        Assert.Equal("Abuse", listed.Str("suspendedReason"));
        Assert.NotNull(listed["suspendedAt"]);
        // Still listed for its owner, marked, so the app doesn't open it for them.
        bool SuspendedIn(JsonNode me) => me["memberships"]!.AsArray().Single(m => m!.Str("slug") == shop.Slug)!["suspended"]!.GetValue<bool>();
        Assert.True(SuspendedIn(await shop.Admin.GetOkAsync("/api/auth/me")));

        await root.PostOkAsync($"/api/platform/organisations/{id}/unsuspend", new { });
        foreach (var (client, url) in urls)
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(url)).StatusCode);
        Assert.Contains((await guest.GetOkAsync("/api/orgs")).AsArray(), o => o!.Str("slug") == shop.Slug);
        Assert.False(SuspendedIn(await shop.Admin.GetOkAsync("/api/auth/me")));
    }

    [Fact]
    public async Task Suspending_needs_a_reason_and_platform_staff()
    {
        var shop = await _app.NewShopAsync();
        var guest = await _app.NewGuestAsync(shop.Slug);
        var root = await _app.PlatformAdminAsync();
        var id = (await root.GetOkAsync("/api/platform/organisations")).AsArray().Single(o => o!.Str("slug") == shop.Slug)!.Str("id");

        Assert.Equal(HttpStatusCode.BadRequest, (await root.PostAsJsonAsync($"/api/platform/organisations/{id}/suspend", new { reason = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.PostAsJsonAsync($"/api/platform/organisations/{id}/suspend", new { reason = "Because" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync(shop.Url)).StatusCode);
    }
}
