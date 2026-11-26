using MyTickets.Api.Data;

namespace MyTickets.Api.Services;

/// <summary>
/// Works out an account's platform role. The account whose address is Platform:DefaultAdministratorEmail is always
/// an administrator, so there is always someone who can appoint staff; everyone else has the role stored on their account.
/// </summary>
public class PlatformRoles(IConfiguration config)
{
    public bool IsDefaultAdministrator(Account account) =>
        config["Platform:DefaultAdministratorEmail"] is { Length: > 0 } email
        && string.Equals(email.Trim(), account.Email, StringComparison.OrdinalIgnoreCase);

    public PlatformRole Effective(Account account) =>
        IsDefaultAdministrator(account) ? PlatformRole.Administrator : account.PlatformRole;
}
