using MyTickets.Api.Data;
using MyTickets.Api.Services;

namespace MyTickets.Api.Endpoints;

/// <summary>The platform area: what MyTickets' own staff do, under one address only platform staff get into.</summary>
public static class PlatformEndpoints
{
    private const string AccountItem = "platformAccount";

    public static void MapPlatform(this IEndpointRouteBuilder app)
    {
        var platform = app.MapGroup("/api/platform").RequirePlatformRole(PlatformRole.Staff);
        platform.MapGet("/ping", () => Results.Ok());
    }

    /// <summary>Signed in (401 otherwise) and at least this platform role (403 otherwise).</summary>
    public static RouteGroupBuilder RequirePlatformRole(this RouteGroupBuilder group, PlatformRole minimum)
    {
        group.AddEndpointFilter(async (ctx, next) =>
        {
            var http = ctx.HttpContext;
            var account = Sessions.AccountId(http) is { } id
                ? await http.RequestServices.GetRequiredService<AccountService>().FindAsync(id)
                : null;
            if (account is null) return Http.Error(401, "Not signed in.");
            if (http.RequestServices.GetRequiredService<PlatformRoles>().Effective(account) < minimum)
                return Http.Error(403, "Platform staff only.");
            http.Items[AccountItem] = account;
            return await next(ctx);
        });
        return group;
    }

    /// <summary>The signed-in account, inside a group guarded by <see cref="RequirePlatformRole"/>.</summary>
    public static Account PlatformAccount(this HttpContext http) => (Account)http.Items[AccountItem]!;
}
