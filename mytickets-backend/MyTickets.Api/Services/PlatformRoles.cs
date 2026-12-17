using MyTickets.Api.Data;

namespace MyTickets.Api.Services;

/// <summary>
/// Works out an account's platform role. The account whose address is Platform:DefaultAdministratorEmail is always
/// an administrator, so there is always someone who can appoint staff; everyone else has the role stored on their account.
/// </summary>
public class PlatformRoles(IConfiguration config)
{
    /// <summary>Platform:DefaultAdministratorEmail, normalised like account addresses; null when it is not set.</summary>
    public string? DefaultAdministratorEmail =>
        AccountService.Normalise(config["Platform:DefaultAdministratorEmail"]) is { Length: > 0 } email ? email : null;

    public bool IsDefaultAdministrator(Account account) =>
        DefaultAdministratorEmail is { } email && string.Equals(email, account.Email, StringComparison.OrdinalIgnoreCase);

    public PlatformRole Effective(Account account) =>
        IsDefaultAdministrator(account) ? PlatformRole.Administrator : account.PlatformRole;
}
