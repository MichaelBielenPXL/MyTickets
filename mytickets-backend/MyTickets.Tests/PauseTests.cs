using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace MyTickets.Tests;

/// <summary>An organisation's own admins can pause it (and resume it); platform suspension stays above that.</summary>
public class PauseTests : IClassFixture<TestApp>
{
    private readonly TestApp _app;
    public PauseTests(TestApp app) => _app = app;

    private static async Task<string> NameOfAsync(ShopSetup shop) =>
        (await shop.Admin.GetOkAsync($"{shop.Url}/admin/organisation")).Str("name");

    private static async Task<string?> CodeOfAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonNode>())?["code"]?.GetValue<string>();

    [Fact]
    public async Task Admins_pause_by_typing_the_name_and_only_they_can_still_get_in_to_resume()
    {
        var shop = await _app.NewShopAsync();
        var guest = await _app.NewGuestAsync(shop.Slug);
        var name = await NameOfAsync(shop);

        // Members can't, and the name has to be typed exactly.
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.PostAsJsonAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = name })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await shop.Admin.PostAsJsonAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = "something else" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await shop.Admin.PostAsJsonAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = name.ToUpperInvariant() + "x" })).StatusCode);

        await shop.Admin.PostOkAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = $"  {name} " });

        // Everyone else gets the paused answer, also the admin outside Manage...
        foreach (var (client, url) in new[] { (guest, shop.Url), (shop.Admin, shop.Url), (shop.Admin, $"{shop.Url}/staff/context") })
        {
            var response = await client.GetAsync(url);
            Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
            Assert.Equal("organisation-paused", await CodeOfAsync(response));
        }
        Assert.DoesNotContain((await guest.GetOkAsync("/api/orgs")).AsArray(), o => o!.Str("slug") == shop.Slug);
        // ...guests can't reach Manage either...
        Assert.Equal(HttpStatusCode.Forbidden, (await guest.GetAsync($"{shop.Url}/admin/organisation")).StatusCode);
        // ...but the admin still can, sees that it's paused, and resumes it.
        var settings = await shop.Admin.GetOkAsync($"{shop.Url}/admin/organisation");
        Assert.True(settings["pausedByOwner"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.Conflict, (await shop.Admin.PostAsJsonAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = name })).StatusCode);

        await shop.Admin.PostOkAsync($"{shop.Url}/admin/organisation/resume", new { });
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync(shop.Url)).StatusCode);
        Assert.False((await shop.Admin.GetOkAsync($"{shop.Url}/admin/organisation"))["pausedByOwner"]!.GetValue<bool>());
        Assert.Equal(HttpStatusCode.Conflict, (await shop.Admin.PostAsJsonAsync($"{shop.Url}/admin/organisation/resume", new { })).StatusCode);
    }

    [Fact]
    public async Task Platform_suspension_overrides_a_pause_and_admins_cannot_lift_it()
    {
        var shop = await _app.NewShopAsync();
        var name = await NameOfAsync(shop);
        var root = await _app.PlatformAdminAsync();
        var id = (await root.GetOkAsync("/api/platform/organisations")).AsArray().Single(o => o!.Str("slug") == shop.Slug)!.Str("id");

        await shop.Admin.PostOkAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = name });
        var listed = (await root.GetOkAsync("/api/platform/organisations")).AsArray().Single(o => o!.Str("slug") == shop.Slug)!;
        Assert.True(listed["pausedByOwner"]!.GetValue<bool>());

        // The platform takes over: from now on Manage is closed too, and resuming is refused.
        await root.PostOkAsync($"/api/platform/organisations/{id}/suspend", new { reason = "Abuse" });
        var manage = await shop.Admin.GetAsync($"{shop.Url}/admin/organisation");
        Assert.Equal(HttpStatusCode.Locked, manage.StatusCode);
        Assert.Equal("organisation-suspended", await CodeOfAsync(manage));
        Assert.Equal(HttpStatusCode.Locked, (await shop.Admin.PostAsJsonAsync($"{shop.Url}/admin/organisation/resume", new { })).StatusCode);

        // Lifting it lifts everything.
        await root.PostOkAsync($"/api/platform/organisations/{id}/unsuspend", new { });
        Assert.Equal(HttpStatusCode.OK, (await shop.Admin.GetAsync(shop.Url)).StatusCode);
        Assert.False((await shop.Admin.GetOkAsync($"{shop.Url}/admin/organisation"))["pausedByOwner"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Platform_staff_can_lift_a_pause()
    {
        var shop = await _app.NewShopAsync();
        var root = await _app.PlatformAdminAsync();
        var id = (await root.GetOkAsync("/api/platform/organisations")).AsArray().Single(o => o!.Str("slug") == shop.Slug)!.Str("id");

        await shop.Admin.PostOkAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = await NameOfAsync(shop) });
        await root.PostOkAsync($"/api/platform/organisations/{id}/unsuspend", new { });
        Assert.Equal(HttpStatusCode.OK, (await shop.Admin.GetAsync(shop.Url)).StatusCode);
    }

    [Theory]
    [InlineData("POST", "events")]
    [InlineData("POST", "tiers")]
    [InlineData("POST", "cards")]
    [InlineData("PUT", "topup-deals")]
    [InlineData("POST", "products")]
    [InlineData("POST", "categories")]
    [InlineData("PUT", "organisation")]
    [InlineData("PUT", "member-fields")]
    [InlineData("POST", "Events")]
    [InlineData("POST", "payouts/onboarding")]
    [InlineData("PUT", "members/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "events")]
    [InlineData("GET", "members")]
    [InlineData("GET", "summary")]
    public async Task All_of_Manage_is_closed_while_paused(string method, string path)
    {
        var shop = await _app.NewShopAsync();
        await shop.Admin.PostOkAsync($"{shop.Url}/admin/organisation/pause", new { confirmName = await NameOfAsync(shop) });

        var response = await shop.Admin.SendAsync(new HttpRequestMessage(new HttpMethod(method), $"{shop.Url}/admin/{path}") { Content = method == "GET" ? null : JsonContent.Create(new { }) });
        Assert.Equal(HttpStatusCode.Locked, response.StatusCode);
        Assert.Equal("organisation-paused", await CodeOfAsync(response));
    }
}
