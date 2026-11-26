using Microsoft.EntityFrameworkCore;
using MyTickets.Api.Data;
using MyTickets.Api.Endpoints;
using MyTickets.Api.Services.Email;

namespace MyTickets.Api.Services;

/// <summary>
/// Asking for an organisation and platform staff deciding on it. Approving is what creates the organisation.
/// Refusals are <see cref="AppProblem"/>s.
/// </summary>
public class OrganisationRequests(PlatformDbContext platform, OrganisationProvisioner provisioner, IEmailSender mailer,
    IConfiguration config, TimeProvider clock, ILogger<OrganisationRequests> log)
{
    /// <summary>What the person who asked sees of their request.</summary>
    public record Summary(Guid Id, string OrganisationName, OrganisationRequestStatus Status, string? DecisionReason, DateTime CreatedAt, string? OrganisationSlug);

    /// <summary>Everything about a request that can be refused up front, so sign-up can check it before saving an account.</summary>
    public static void Validate(string name, string? kind, int? expectedEvents, string? message)
    {
        name = name.Trim();
        if (name.Length is < 2 or > 80) throw AppProblem.BadRequest("Give the organisation a name of 2 to 80 characters.");
        var slug = OrganisationSlug.FromName(name);
        if (slug.Length == 0 || OrganisationSlug.IsReserved(slug)) throw AppProblem.BadRequest("Choose a different organisation name.");
        if (kind?.Trim().Length > 80) throw AppProblem.BadRequest("The kind of organisation is too long.");
        if (message?.Trim().Length > 2000) throw AppProblem.BadRequest("The message is too long.");
        if (expectedEvents is < 0 or > 100000) throw AppProblem.BadRequest("Enter a sensible number of events per year.");
    }

    public async Task<OrganisationRequest> SubmitAsync(Account account, string name, string? kind, int? expectedEvents, string? message, string? language)
    {
        Validate(name, kind, expectedEvents, message);
        name = name.Trim();
        kind = kind?.Trim();
        message = message?.Trim();
        if (await platform.OrganisationRequests.AnyAsync(r => r.AccountId == account.Id && r.Status == OrganisationRequestStatus.Pending))
            throw AppProblem.Conflict("You already have a request waiting for a decision.", "request-pending");

        var request = new OrganisationRequest
        {
            Id = Guid.NewGuid(), AccountId = account.Id, OrganisationName = name,
            Kind = string.IsNullOrEmpty(kind) ? null : kind, ExpectedEventsPerYear = expectedEvents,
            Message = string.IsNullOrEmpty(message) ? null : message, Language = language == "nl" ? "nl" : null,
            Status = OrganisationRequestStatus.Pending, CreatedAt = clock.GetUtcNow().UtcDateTime,
        };
        platform.OrganisationRequests.Add(request);
        await platform.SaveChangesAsync();

        if (config["Platform:NotificationEmail"] is { Length: > 0 } staff)
            await TrySendAsync(PlatformEmails.RequestReceived(staff, name, account.DisplayName, account.Email, dutch: false));
        else
            log.LogWarning("Platform:NotificationEmail is not set; nobody was told about the request for {Name}", name);
        return request;
    }

    /// <summary>
    /// Creates the organisation, owned by whoever asked, and returns its page address. <paramref name="site"/> is the
    /// address the link in the approval email points to.
    /// </summary>
    public async Task<string> ApproveAsync(Guid requestId, Account decider, string site)
    {
        var request = await FindAsync(requestId);
        var owner = await OwnerOfAsync(request);
        // Claimed before anything is created, so two staff members approving at once can't make two organisations.
        await DecideAsync(requestId, OrganisationRequestStatus.Approved, null, decider);

        Organisation created;
        try
        {
            created = await CreateOrganisationAsync(request, owner);
        }
        catch
        {
            // Nothing was created (the provisioner undoes its own half-made organisation): put the request back so it can be approved again.
            await platform.OrganisationRequests.Where(r => r.Id == requestId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, OrganisationRequestStatus.Pending)
                    .SetProperty(r => r.DecidedByAccountId, (Guid?)null).SetProperty(r => r.DecidedAt, (DateTime?)null));
            throw;
        }

        // From here the organisation exists, so the request stays approved whatever goes wrong next.
        try
        {
            await platform.OrganisationRequests.Where(r => r.Id == requestId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.TenantId, created.Id));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Organisation {Slug} was created for request {Request} but linking them failed", created.Slug, requestId);
        }
        var link = $"{site.TrimEnd('/')}/{created.Slug}/admin";
        await TrySendAsync(PlatformEmails.RequestApproved(owner.Email, created.Name, link, request.Language == "nl"));
        return created.Slug;
    }

    /// <summary>A taken address gets a number added. Tries again if someone takes our pick in the same instant.</summary>
    private async Task<Organisation> CreateOrganisationAsync(OrganisationRequest request, Account owner)
    {
        var baseSlug = OrganisationSlug.FromName(request.OrganisationName);
        if (baseSlug.Length == 0 || OrganisationSlug.IsReserved(baseSlug))
            throw AppProblem.BadRequest("This name can no longer be used for an organisation page.");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var slug = baseSlug;
            for (var n = 2; await platform.Tenants.AnyAsync(t => t.Slug == slug); n++) slug = $"{baseSlug}-{n}";
            try
            {
                return (await provisioner.CreateAsync(owner, ownerIsNew: false, request.OrganisationName, slug, description: "")).Organisation;
            }
            catch (SlugTakenException) { }
        }
        throw AppProblem.Conflict("Could not find a free page address for this name.");
    }

    public async Task DenyAsync(Guid requestId, Account decider, string reason)
    {
        reason = reason.Trim();
        if (reason.Length == 0) throw AppProblem.BadRequest("Give a reason for denying the request.");
        if (reason.Length > 1000) throw AppProblem.BadRequest("The reason is too long.");
        var request = await FindAsync(requestId);
        var owner = await OwnerOfAsync(request);
        await DecideAsync(requestId, OrganisationRequestStatus.Denied, reason, decider);
        await TrySendAsync(PlatformEmails.RequestDenied(owner.Email, request.OrganisationName, reason, request.Language == "nl"));
    }

    /// <summary>The account's latest request, if any.</summary>
    public async Task<Summary?> LatestAsync(Guid accountId) =>
        await (
            from r in platform.OrganisationRequests.AsNoTracking()
            where r.AccountId == accountId
            orderby r.CreatedAt descending
            select new Summary(r.Id, r.OrganisationName, r.Status, r.DecisionReason, r.CreatedAt,
                platform.Tenants.Where(t => t.Id == r.TenantId).Select(t => t.Slug).FirstOrDefault())
        ).FirstOrDefaultAsync();

    /// <summary>Read before the decision is recorded, so a missing account never leaves a request decided but not acted on.</summary>
    private async Task<Account> OwnerOfAsync(OrganisationRequest request) =>
        await platform.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == request.AccountId) ?? throw AppProblem.NotFound("Account not found.");

    private async Task<OrganisationRequest> FindAsync(Guid id) =>
        await platform.OrganisationRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id) ?? throw AppProblem.NotFound("Request not found.");

    /// <summary>Records the decision, only while the request is still waiting.</summary>
    private async Task DecideAsync(Guid id, OrganisationRequestStatus status, string? reason, Account decider)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var changed = await platform.OrganisationRequests.Where(r => r.Id == id && r.Status == OrganisationRequestStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, status).SetProperty(r => r.DecisionReason, reason)
                .SetProperty(r => r.DecidedByAccountId, decider.Id).SetProperty(r => r.DecidedAt, now));
        if (changed == 0) throw AppProblem.Conflict("This request was already decided.");
    }

    /// <summary>A failed email never fails what the person did.</summary>
    private async Task TrySendAsync(EmailMessage message)
    {
        try { await mailer.SendAsync(message); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Sending the email \"{Subject}\" failed", message.Subject);
        }
    }
}
