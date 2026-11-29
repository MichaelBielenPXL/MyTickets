using Microsoft.EntityFrameworkCore;
using MyTickets.Api.Data;
using MyTickets.Api.Services;

namespace MyTickets.Api.Endpoints;

/// <summary>The platform area: what MyTickets' own staff do, under one address only platform staff get into.</summary>
public static class PlatformEndpoints
{
    public record DenyRequest(string? Reason);
    public record SuspendRequest(string? Reason);

    public record AddStaffRequest(string? Name, string? Email, string? Language);
    public record SetRoleRequest(PlatformRole? Role);

    private const string AccountItem = "platformAccount";

    public static void MapPlatform(this IEndpointRouteBuilder app)
    {
        var platform = app.MapGroup("/api/platform").RequirePlatformRole(PlatformRole.Staff);
        platform.MapGet("/ping", () => Results.Ok());

        // Pending ones oldest first (the queue), decided ones newest first.
        platform.MapGet("/requests", async (string? status, PlatformDbContext db) =>
        {
            var pending = !string.Equals(status, "Decided", StringComparison.OrdinalIgnoreCase);
            var query = db.OrganisationRequests.AsNoTracking()
                .Where(r => pending ? r.Status == OrganisationRequestStatus.Pending : r.Status != OrganisationRequestStatus.Pending);
            query = pending ? query.OrderBy(r => r.CreatedAt) : query.OrderByDescending(r => r.DecidedAt);
            return Results.Ok(await (
                from r in query.Take(100)
                join a in db.Accounts on r.AccountId equals a.Id
                select new
                {
                    r.Id, r.OrganisationName, r.Kind, r.ExpectedEventsPerYear, r.Message, r.Status, r.CreatedAt, r.DecidedAt, r.DecisionReason,
                    Requester = new { Name = a.DisplayName, a.Email },
                    OrganisationSlug = db.Tenants.Where(t => t.Id == r.TenantId).Select(t => t.Slug).FirstOrDefault(),
                }).ToListAsync());
        });

        platform.MapPost("/requests/{id:guid}/approve", async (Guid id, HttpContext http, OrganisationRequests requests, IConfiguration config) =>
            Results.Ok(new { Slug = await requests.ApproveAsync(id, http.PlatformAccount(), Http.SiteAddress(http, config)) }));

        platform.MapPost("/requests/{id:guid}/deny", async (Guid id, DenyRequest req, HttpContext http, OrganisationRequests requests) =>
        {
            await requests.DenyAsync(id, http.PlatformAccount(), req.Reason ?? "");
            return Results.Ok();
        });

        platform.MapGet("/organisations", async (PlatformDbContext db) =>
            Results.Ok(await db.Tenants.AsNoTracking().OrderBy(t => t.Name).Select(t => new
            {
                t.Id, t.Slug, t.Name, t.CreatedAt, t.SuspendedAt, t.SuspendedReason, t.PausedByOwner,
                Owners = (from o in db.TenantOwners join a in db.Accounts on o.AccountId equals a.Id where o.TenantId == t.Id orderby a.Email select a.Email).ToList(),
            }).ToListAsync()));

        // Everything stays as it is; the organisation just cannot be used until it is lifted.
        platform.MapPost("/organisations/{id:guid}/suspend", async (Guid id, SuspendRequest req, PlatformDbContext db, AppCache cache, TimeProvider clock) =>
        {
            var reason = req.Reason?.Trim() ?? "";
            if (reason.Length == 0) return Http.Error(400, "Say why the organisation is suspended.");
            var tenant = await db.Tenants.FindAsync(id);
            if (tenant is null) return Http.Error(404, "Organisation not found.");
            tenant.SuspendedAt = clock.GetUtcNow().UtcDateTime;
            tenant.SuspendedReason = reason;
            // The platform takes over a pause: from now on its admins can't lift it themselves.
            tenant.PausedByOwner = false;
            await db.SaveChangesAsync();
            await cache.OrganisationChangedAsync(tenant.Slug);
            return Results.Ok();
        });

        platform.MapPost("/organisations/{id:guid}/unsuspend", async (Guid id, PlatformDbContext db, AppCache cache) =>
        {
            var tenant = await db.Tenants.FindAsync(id);
            if (tenant is null) return Http.Error(404, "Organisation not found.");
            tenant.SuspendedAt = null;
            tenant.SuspendedReason = null;
            tenant.PausedByOwner = false;
            await db.SaveChangesAsync();
            await cache.OrganisationChangedAsync(tenant.Slug);
            return Results.Ok();
        });

        // Only administrators manage staff; who may grant which role is decided in PlatformStaff.
        var staff = app.MapGroup("/api/platform/staff").RequirePlatformRole(PlatformRole.Administrator);
        staff.MapGet("", async (PlatformStaff people) => Results.Ok(await people.ListAsync()));
        staff.MapPost("", async (AddStaffRequest req, HttpContext http, PlatformStaff people, IConfiguration config) =>
            Results.Ok(await people.AddAsync(req.Name, req.Email, Http.SiteAddress(http, config), req.Language)));
        staff.MapPut("/{accountId:guid}", async (Guid accountId, SetRoleRequest req, HttpContext http, PlatformStaff people) =>
            Results.Ok(await people.SetRoleAsync(http.PlatformAccount(), accountId, req.Role)));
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
