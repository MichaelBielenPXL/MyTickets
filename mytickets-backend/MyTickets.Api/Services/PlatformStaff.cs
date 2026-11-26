using Microsoft.EntityFrameworkCore;
using MyTickets.Api.Data;

namespace MyTickets.Api.Services;

/// <summary>
/// Who is platform staff. Any administrator adds and removes staff; only the default administrator
/// (see <see cref="PlatformRoles"/>) grants or revokes the Administrator role, and nobody changes the default administrator.
/// Removing someone only takes their role away: the account stays.
/// </summary>
public class PlatformStaff(PlatformDbContext platform, PlatformRoles roles, PasswordResetService resets, TimeProvider clock)
{
    public record Row(Guid Id, string Name, string Email, PlatformRole Role, bool IsDefault);

    public async Task<List<Row>> ListAsync()
    {
        var defaultAdministrator = roles.DefaultAdministratorEmail;
        return (await platform.Accounts.AsNoTracking()
                .Where(a => a.PlatformRole != PlatformRole.None || a.Email == defaultAdministrator)
                .OrderBy(a => a.DisplayName).ThenBy(a => a.Email)
                .ToListAsync())
            .Select(RowOf).ToList();
    }

    /// <summary>
    /// Run at startup: makes the default administrator's account, without a password, when nobody has it yet. Signing up
    /// with that address is then refused like any taken address, so nobody becomes administrator by registering it first;
    /// whoever owns the inbox sets the password with "Forgot your password?".
    /// </summary>
    public async Task EnsureDefaultAdministratorAsync()
    {
        if (roles.DefaultAdministratorEmail is not { } address) return;
        if (await platform.Accounts.AnyAsync(a => a.Email == address)) return;
        platform.Accounts.Add(new Account
        {
            Id = Guid.NewGuid(), Email = address, DisplayName = address.Split('@')[0], CreatedAt = clock.GetUtcNow().UtcDateTime,
        });
        // Another instance starting at the same moment made it first: that's fine.
        try { await platform.SaveChangesAsync(); }
        catch (DbUpdateException) { platform.ChangeTracker.Clear(); }
    }

    /// <summary>
    /// Makes the address staff: an account that exists and has no platform role becomes Staff (no email); a new
    /// address gets an account without a password and an email to choose one. Anyone who already has a role is left as they are.
    /// </summary>
    public async Task<Row> AddAsync(string? name, string? email, string site, string? language)
    {
        var address = AccountService.Normalise(email);
        if (!AccountService.IsPlausibleEmail(address)) throw AppProblem.BadRequest("Enter a valid email address.");

        var account = await platform.Accounts.FirstOrDefaultAsync(a => a.Email == address);
        if (account is not null)
        {
            if (roles.Effective(account) == PlatformRole.None)
            {
                account.PlatformRole = PlatformRole.Staff;
                await platform.SaveChangesAsync();
            }
            return RowOf(account);
        }

        var displayName = name?.Trim() ?? "";
        if (displayName.Length is < 1 or > 100) throw AppProblem.BadRequest("Enter a name of up to 100 characters.");
        // No password and no terms accepted yet: they choose a password from the email, and nobody can sign in before.
        account = new Account
        {
            Id = Guid.NewGuid(), Email = address, DisplayName = displayName,
            CreatedAt = clock.GetUtcNow().UtcDateTime, PlatformRole = PlatformRole.Staff,
        };
        platform.Accounts.Add(account);
        try { await platform.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            platform.ChangeTracker.Clear();
            throw AppProblem.Conflict("There is already a MyTickets account with this email address.", code: "account-exists");
        }
        await resets.InviteAsync(account, site, language);
        return RowOf(account);
    }

    public async Task<Row> SetRoleAsync(Account actor, Guid accountId, PlatformRole? role)
    {
        // JSON numbers bind to the enum too, undefined ones included (3 would outrank Administrator), so check the value.
        if (role is not { } wanted || !Enum.IsDefined(wanted)) throw AppProblem.BadRequest("Choose a role: None, Staff or Administrator.");
        var account = await platform.Accounts.FirstOrDefaultAsync(a => a.Id == accountId) ?? throw AppProblem.NotFound("Account not found.");
        if (roles.IsDefaultAdministrator(account)) throw AppProblem.Forbidden("The default administrator can't be changed.");

        // Granting or taking away Administrator is the default administrator's alone.
        var touchesAdministrator = wanted >= PlatformRole.Administrator || account.PlatformRole >= PlatformRole.Administrator;
        if (touchesAdministrator && !roles.IsDefaultAdministrator(actor))
            throw AppProblem.Forbidden("Only the default administrator can grant or remove the Administrator role.");

        account.PlatformRole = wanted;
        await platform.SaveChangesAsync();
        return RowOf(account);
    }

    private Row RowOf(Account a) => new(a.Id, a.DisplayName, a.Email, roles.Effective(a), roles.IsDefaultAdministrator(a));
}
