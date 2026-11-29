using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using MyTickets.Api.Data;
using MyTickets.Api.Services;

namespace MyTickets.Api.Endpoints;

/// <summary>The organisation named in the URL and the caller's membership of it (null when not a member).</summary>
public record OrgAccess(Organisation Org, Membership? Membership);

public static class Http
{
    /// <summary>The answer for anything that belongs to a suspended organisation.</summary>
    public static IResult Suspended() => Results.Json(
        new { error = "This organisation is suspended.", code = "organisation-suspended" }, statusCode: StatusCodes.Status423Locked);

    /// <summary>The answer for anything that belongs to an organisation its own admins paused.</summary>
    public static IResult Paused() => Results.Json(
        new { error = "This organisation is paused.", code = "organisation-paused" }, statusCode: StatusCodes.Status423Locked);

    /// <summary>Why an organisation can't be used right now: its admins paused it, or the platform suspended it.</summary>
    public static IResult Unavailable(bool pausedByOwner) => pausedByOwner ? Paused() : Suspended();

    public static IResult Error(int status, string message) => Results.Json(new { error = message }, statusCode: status);

    /// <summary>The address people reach this site at, for links in emails: App:PublicUrl when set, otherwise this request's.</summary>
    public static string SiteAddress(HttpContext http, IConfiguration config) =>
        config["App:PublicUrl"] is { Length: > 0 } configured ? configured.TrimEnd('/') : $"{http.Request.Scheme}://{http.Request.Host}";

    /// <summary>
    /// The signed-in account's record at this organisation. Someone signed in without one hasn't joined yet: what needs
    /// a record answers "Join this organisation first."
    /// </summary>
    public static Guid UserId(this ClaimsPrincipal user) => user.TryUserId() ?? throw AppProblem.Forbidden("Join this organisation first.");

    /// <summary>The account's record at this organisation, or null when they haven't joined it (yet).</summary>
    public static Guid? TryUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static OrgAccess Org(this HttpContext http) => (OrgAccess)http.Items["org"]!;

    /// <summary>Loads the organisation from the {slug} in the URL and refuses callers below the given role.</summary>
    public static RouteGroupBuilder RequireOrg(this RouteGroupBuilder group, OrgRole? minimumRole)
    {
        group.RequireAuthorization();
        group.AddEndpointFilter((ctx, next) => OrgFilter(ctx, next, minimumRole));
        return group;
    }

    /// <summary>For one job at the event (bar, door...): refuses roles that don't do it.</summary>
    public static RouteHandlerBuilder RequireTask(this RouteHandlerBuilder endpoint, StaffTask task) =>
        endpoint.AddEndpointFilter(async (ctx, next) =>
            ctx.HttpContext.Org().Membership is { } m && StaffTasks.Can(m.Role, task)
                ? await next(ctx)
                : Error(403, "You don't have access to this."));

    public static async ValueTask<object?> OrgFilter(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next, OrgRole? minimumRole)
    {
        var http = ctx.HttpContext;
        var db = http.RequestServices.GetRequiredService<AppDbContext>();
        var slug = http.Request.RouteValues["slug"] as string;
        var org = await http.RequestServices.GetRequiredService<AppCache>().OrganisationBySlugAsync(slug ?? "");
        if (org is null) return Error(404, "Organisation not found.");
        var userId = http.User.TryUserId();
        var membership = userId is null ? null : await db.Memberships.AsNoTracking().Include(m => m.Tier)
            .FirstOrDefaultAsync(m => m.OrganisationId == org.Id && m.UserId == userId);
        if (minimumRole is { } min)
        {
            if (membership is null) return Error(403, "Join this organisation first.");
            if (membership.Role < min) return Error(403, "You don't have access to this.");
        }
        http.Items["org"] = new OrgAccess(org, membership);
        return await next(ctx);
    }

    public static DateTime Utc(DateTime value) =>
        value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value.ToUniversalTime();

    public static DateTime? Utc(DateTime? value) => value is { } v ? Utc(v) : null;

    /// <summary>Card serial numbers arrive as "04:a2:1b:..." from phones or typed by hand; store one canonical form.</summary>
    public static string? NormaliseCardUid(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var hex = new string(raw.Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
        var separatorsOnly = raw.All(c => Uri.IsHexDigit(c) || c is ':' or '-' or ' ');
        return separatorsOnly && hex.Length is >= 8 and <= 20 ? hex : null;
    }

    /// <summary>1250 -> "€12,50", the European way.</summary>
    public static string Euro(int cents) => $"€{cents / 100},{cents % 100:00}";

    /// <summary>Members spend tokens, one per euro: 700 -> "7 tokens", 1250 -> "12,50 tokens", 100 -> "1 token".</summary>
    public static string Tokens(int cents) =>
        (cents % 100 == 0 ? $"{cents / 100}" : $"{cents / 100},{cents % 100:00}") + (cents == 100 ? " token" : " tokens");
}
