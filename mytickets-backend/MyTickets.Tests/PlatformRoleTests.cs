using System.Net;

namespace MyTickets.Tests;

public class PlatformRoleTests : IClassFixture<TestApp>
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
}
