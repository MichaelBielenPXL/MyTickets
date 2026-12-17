using Microsoft.EntityFrameworkCore;
using MyTickets.Api.Data;
using MyTickets.Api.Services;
using MyTickets.Api.Services.Tickets;

namespace MyTickets.Api.Endpoints;

public static class MeEndpoints
{
    public record BlockCardRequest(bool Blocked);

    public static void MapMe(this IEndpointRouteBuilder app)
    {
        // Everything a person has here belongs to their record at this organisation.
        var group = app.MapGroup("/api/orgs/{slug}/me").RequireAuthorization();

        // The details asked when choosing a membership, and which ones this organisation asks. Someone who hasn't
        // joined yet has no record here: an empty form, with their account's email address.
        group.MapGet("/profile", async (HttpContext http, AppDbContext db, AccountService accounts) =>
        {
            var modes = ProfileFields.Read(await db.Organisations.AsNoTracking().FirstAsync());
            var userId = http.User.TryUserId();
            var user = userId is null ? null : await db.Users.AsNoTracking().FirstAsync(u => u.Id == userId);
            if (user is not null)
                return Results.Ok(new { Fields = modes, Profile = ProfileFields.Of(user), Complete = ProfileFields.IsComplete(user, modes), user.Email });
            var account = await accounts.FindAsync(AccountIdOf(http));
            return Results.Ok(new { Fields = modes, Profile = ProfileFields.Empty, Complete = false, account!.Email });
        });

        // Bringing over the details given at another organisation they are in, to fill this one's form with. Nothing is
        // saved: the person checks the form and saves it as usual. Only what this organisation asks comes along.
        group.MapGet("/profile/copy-sources", async (HttpContext http, TenantContext tenant, ProfileCopyService copy) =>
            Results.Ok(await copy.SourcesAsync(AccountIdOf(http), tenant.Required.Id)));

        group.MapGet("/profile/copy-from/{fromSlug}", async (string fromSlug, HttpContext http, AppDbContext db, ProfileCopyService copy) =>
            Results.Ok(ProfileFields.OnlyAsked(await copy.DetailsFromAsync(AccountIdOf(http), fromSlug),
                ProfileFields.Read(await db.Organisations.AsNoTracking().FirstAsync()))));

        // Saving their details is the first step of joining: their record here is made now if it wasn't yet.
        group.MapPut("/profile", async (ProfileFields.Values values, HttpContext http, AppDbContext db, TenantContext tenant,
            AccountService accounts, TimeProvider clock) =>
        {
            var modes = ProfileFields.Read(await db.Organisations.AsNoTracking().FirstAsync());
            if (ProfileFields.Problem(values, modes) is { } problem) return Http.Error(400, problem);
            var userId = http.User.TryUserId() ?? await accounts.EnsureRecordAtAsync(AccountIdOf(http), tenant.Required);
            var user = await db.Users.FirstAsync(u => u.Id == userId);
            ProfileFields.Apply(user, values, modes, clock.GetUtcNow().UtcDateTime);
            await db.SaveChangesAsync();
            return Results.Ok(new { Profile = ProfileFields.Of(user), Complete = true });
        });

        // Every membership they have had here, newest first: the years they were a member, and as what.
        // The lists below are simply empty for someone who hasn't joined yet.
        group.MapGet("/memberships", async (HttpContext http, AppDbContext db, TimeProvider clock) =>
            http.User.TryUserId() is { } userId
                ? Results.Ok(await MembershipService.HistoryAsync(db, userId, clock.GetUtcNow().UtcDateTime))
                : Results.Ok(Array.Empty<object>()));

        group.MapGet("/tickets", async (HttpContext http, AppDbContext db) =>
        {
            if (http.User.TryUserId() is not { } userId) return Results.Ok(Array.Empty<object>());
            var tickets = await (
                from t in db.Tickets.AsNoTracking()
                join e in db.Events on t.EventId equals e.Id
                join o in db.Organisations on e.OrganisationId equals o.Id
                where t.UserId == userId && (t.Status == TicketStatus.Valid || t.Status == TicketStatus.CheckedIn)
                orderby e.StartsAt descending
                select new
                {
                    t.Id, t.Code, t.Status, t.CheckedInAt, TicketType = t.TicketType.Name,
                    EventId = e.Id, EventName = e.Name, e.StartsAt, e.Location,
                    OrganisationName = o.Name, OrganisationSlug = o.Slug,
                }).ToListAsync();
            return Results.Ok(tickets);
        });

        // One ticket as a PDF to print or keep: the same as in the email after buying.
        group.MapGet("/tickets/{id:guid}/pdf", async (Guid id, string? lang, HttpContext http, AppDbContext db, TicketDocuments documents) =>
        {
            if (http.User.TryUserId() is not { } userId) return Http.Error(404, "Ticket not found.");
            var ticket = await db.Tickets.AsNoTracking().Where(t => t.Id == id && t.UserId == userId)
                .Select(t => new { EventName = t.TicketType.Event.Name }).FirstOrDefaultAsync();
            if (ticket is null) return Http.Error(404, "Ticket not found.");
            var organisation = await db.Organisations.AsNoTracking().FirstAsync();
            var pdf = TicketPdf.Render(await documents.PagesAsync([id]), dutch: lang == "nl");
            return Results.File(pdf, "application/pdf", TicketDocuments.FileName(organisation.Slug, ticket.EventName));
        });

        group.MapGet("/cards", async (HttpContext http, AppDbContext db) =>
        {
            if (http.User.TryUserId() is not { } userId) return Results.Ok(Array.Empty<object>());
            // Members claim cards by tapping them (see CardEndpoints); they see the printed number, not the chip's serial.
            var cards = await db.NfcCards.AsNoTracking().Where(c => c.Wallet!.UserId == userId).OrderBy(c => c.LinkedAt)
                .Select(c => new { c.Id, c.Number, c.Label, c.Blocked, c.LinkedAt }).ToListAsync();
            return Results.Ok(cards.Select(c => new { c.Id, Number = CardCodes.Display(c.Number), c.Label, c.Blocked, c.LinkedAt }));
        });

        group.MapPut("/cards/{id:guid}/blocked", async (Guid id, BlockCardRequest req, HttpContext http, AppDbContext db) =>
        {
            var userId = http.User.UserId();
            var rows = await db.NfcCards.Where(c => c.Id == id && c.Wallet!.UserId == userId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Blocked, req.Blocked));
            return rows == 0 ? Http.Error(404, "Card not found.") : Results.NoContent();
        });

        // The member's QR code, and which wallet apps it can be saved to on this server.
        group.MapGet("/pass", async (HttpContext http, AppDbContext db, AppleWalletPasses apple, GoogleWalletPasses google, WalletWalletPasses walletWallet,
            IConfiguration config, IHostEnvironment env) =>
        {
            var wallets = WalletPassesOn(config, env);
            var userId = http.User.UserId();
            var membershipId = await db.Memberships.Where(m => m.UserId == userId).Select(m => (Guid?)m.Id).FirstOrDefaultAsync();
            if (membershipId is null) return Http.Error(404, "Join this organisation first.");
            var code = await MemberPasses.EnsureCodeAsync(db, membershipId.Value);
            return Results.Ok(new { Code = code, Display = MemberPasses.Display(code), AppleWallet = wallets && (walletWallet.Enabled || apple.Enabled), GoogleWallet = wallets && (walletWallet.Enabled || google.Enabled) });
        });

        group.MapGet("/pass/apple", async (HttpContext http, AppDbContext db, IImageStore images, TimeProvider clock, AppleWalletPasses apple,
            WalletWalletPasses walletWallet, ILogger<WalletWalletPasses> log, IConfiguration config, IHostEnvironment env) =>
        {
            if (!WalletPassesOn(config, env)) return Http.Error(404, "Apple Wallet passes are not set up on this server.");
            if (walletWallet.Enabled)
            {
                var made = await MadeByWalletWalletAsync(http, db, images, clock, walletWallet, log);
                if (made.Result is { } refused) return refused;
                return Results.File(made.Pass!.ApplePass, "application/vnd.apple.pkpass", made.FileName);
            }
            if (!apple.Enabled) return Http.Error(404, "Apple Wallet passes are not set up on this server.");
            var pass = await PassDataAsync(http, db, images, clock);
            if (pass is null) return Http.Error(404, "Join this organisation first.");
            var file = $"{OrganisationSlug.FromName(pass.OrganisationName)}-membership.pkpass";
            return Results.File(apple.Build(pass), "application/vnd.apple.pkpass", file);
        });

        group.MapGet("/pass/google", async (HttpContext http, AppDbContext db, IImageStore images, TimeProvider clock, GoogleWalletPasses google, IConfiguration config,
            WalletWalletPasses walletWallet, ILogger<WalletWalletPasses> log, IHostEnvironment env) =>
        {
            if (!WalletPassesOn(config, env)) return Http.Error(404, "Google Wallet passes are not set up on this server.");
            if (walletWallet.Enabled)
            {
                var made = await MadeByWalletWalletAsync(http, db, images, clock, walletWallet, log);
                if (made.Result is { } refused) return refused;
                return made.Pass!.GoogleSaveUrl is { } link ? Results.Redirect(link) : Http.Error(404, "Google Wallet passes are not set up on this server.");
            }
            if (!google.Enabled) return Http.Error(404, "Google Wallet passes are not set up on this server.");
            var pass = await PassDataAsync(http, db, images, clock);
            if (pass is null) return Http.Error(404, "Join this organisation first.");
            var origin = config["WalletPasses:PublicBaseUrl"]?.TrimEnd('/') ?? $"{http.Request.Scheme}://{http.Request.Host}";
            return Results.Redirect(google.SaveUrl(pass, origin));
        });

        // Payments: the buyer's view of one payment, checking it with Stripe, and the buttons of the test checkout.
        var payments = app.MapGroup("/api/orgs/{slug}/payments").RequireAuthorization();

        payments.MapGet("/{id:guid}", async (Guid id, HttpContext http, AppDbContext db) =>
        {
            var payment = await PaymentViewAsync(db, id, http.User.UserId());
            return payment is null ? Http.Error(404, "Payment not found.") : Results.Ok(payment);
        });

        // Coming back from Stripe's page: ask Stripe how it went, so the buyer does not have to wait for the webhook.
        payments.MapPost("/{id:guid}/refresh", async (Guid id, HttpContext http, AppDbContext db, PaymentService service) =>
        {
            var userId = http.User.UserId();
            if (!await db.Payments.AnyAsync(p => p.Id == id && p.UserId == userId)) return Http.Error(404, "Payment not found.");
            try { await service.SyncAsync(id); }
            catch (StripeException)
            {
                // Stripe is unreachable for a moment. The payment simply stays pending and is checked again later.
            }
            return Results.Ok(await PaymentViewAsync(db, id, userId));
        });

        // The buyer went back from Stripe's page without paying.
        payments.MapPost("/{id:guid}/cancel", async (Guid id, HttpContext http, AppDbContext db, PaymentService service) =>
        {
            var userId = http.User.UserId();
            if (!await db.Payments.AnyAsync(p => p.Id == id && p.UserId == userId)) return Http.Error(404, "Payment not found.");
            try { await service.CancelAsync(id); }
            catch (StripeException) { }
            return Results.Ok(await PaymentViewAsync(db, id, userId));
        });

        // Paid: what completing it set in motion (the tickets email, say) goes out now, as after a Stripe payment.
        payments.MapPost("/{id:guid}/test-pay", (Guid id, HttpContext http, AppDbContext db, PaymentService service, OutboxDispatcher outbox) =>
            FinishTestPayment(id, http, db, async () =>
            {
                var done = await service.CompleteAsync(id);
                if (done) await outbox.ProcessDueAsync();
                return done;
            }));
        payments.MapPost("/{id:guid}/test-cancel", (Guid id, HttpContext http, AppDbContext db, PaymentService service) =>
            FinishTestPayment(id, http, db, () => service.FailAsync(id)));
    }

    /// <summary>One payment as its buyer sees it.</summary>
    private static Task<PaymentView?> PaymentViewAsync(AppDbContext db, Guid id, Guid userId) => (
        from p in db.Payments.AsNoTracking()
        join o in db.Organisations on p.OrganisationId equals o.Id
        where p.Id == id && p.UserId == userId
        select new PaymentView(p.Id, p.AmountCents, p.Description, p.Purpose, p.Status, p.Provider, p.CreatedAt, p.CompletedAt, o.Name, o.Slug)
    ).FirstOrDefaultAsync();

    public record PaymentView(Guid Id, int AmountCents, string Description, PaymentPurpose Purpose, PaymentStatus Status,
        string Provider, DateTime CreatedAt, DateTime? CompletedAt, string OrganisationName, string OrganisationSlug);

    private static async Task<IResult> FinishTestPayment(Guid id, HttpContext http, AppDbContext db, Func<Task<bool>> finish)
    {
        var userId = http.User.UserId();
        // Only payments that went to the test checkout can be finished by pressing a button.
        if (!await db.Payments.AnyAsync(p => p.Id == id && p.UserId == userId && p.Provider == TestCheckout.ProviderName))
            return Http.Error(404, "Payment not found.");
        return await finish() ? Results.NoContent() : Http.Error(409, "This payment was already finished or has expired.");
    }

    /// <summary>
    /// Apple and Google Wallet passes are still a developer feature: on a developer's machine, or where
    /// WalletPasses:Enabled is switched on. Off on a live site until they are finished.
    /// </summary>
    private static bool WalletPassesOn(IConfiguration config, IHostEnvironment env) =>
        config.GetValue<bool?>("WalletPasses:Enabled") ?? env.IsDevelopment();

    /// <summary>The member's pass from WalletWallet, or the error to answer with.</summary>
    private static async Task<(WalletWalletPasses.Made? Pass, string FileName, IResult? Result)> MadeByWalletWalletAsync(
        HttpContext http, AppDbContext db, IImageStore images, TimeProvider clock, WalletWalletPasses walletWallet, ILogger log)
    {
        var pass = await PassDataAsync(http, db, images, clock);
        if (pass is null) return (null, "", Http.Error(404, "Join this organisation first."));
        try
        {
            var made = await walletWallet.CreateAsync(pass, http.RequestAborted);
            return (made, $"{OrganisationSlug.FromName(pass.OrganisationName)}-membership.pkpass", null);
        }
        catch (WalletWalletPasses.Failed e)
        {
            log.LogWarning("Wallet pass not made: {Reason}", e.Message);
            return (null, "", Http.Error(502, "The wallet pass could not be made right now. Try again later."));
        }
    }

    private static async Task<MemberPassData?> PassDataAsync(HttpContext http, AppDbContext db, IImageStore images, TimeProvider clock)
    {
        var userId = http.User.UserId();
        var membership = await db.Memberships.AsNoTracking().Include(m => m.Tier).Include(m => m.User).Include(m => m.Organisation)
            .FirstOrDefaultAsync(m => m.UserId == userId);
        if (membership is null) return null;
        var code = await MemberPasses.EnsureCodeAsync(db, membership.Id);
        var org = membership.Organisation;
        // Wallet apps only take PNG pictures; a JPEG or WebP logo is left off.
        byte[]? logo = null;
        if (org.LogoKey is { } key && key.EndsWith(".png", StringComparison.Ordinal) && await images.OpenAsync(key) is { } stream)
        {
            await using (stream)
            {
                using var copy = new MemoryStream();
                await stream.CopyToAsync(copy);
                logo = copy.ToArray();
            }
        }
        return new MemberPassData(membership.Id, org.Id, org.Name, org.BrandColor, membership.User.DisplayName, membership.Tier.Name,
            membership.ExpiresAt, membership.IsActive(clock.GetUtcNow().UtcDateTime), code, logo, Images.Url(org.LogoKey));
    }

    /// <summary>The MyTickets account of this request (these endpoints are for signed-in people only).</summary>
    private static Guid AccountIdOf(HttpContext http) =>
        Sessions.AccountId(http) ?? throw new AppProblem(401, "Sign in first.");
}
