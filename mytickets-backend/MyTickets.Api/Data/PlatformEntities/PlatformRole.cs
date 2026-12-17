namespace MyTickets.Api.Data;

/// <summary>What someone may do on the MyTickets platform itself, apart from any organisation they are in.</summary>
public enum PlatformRole
{
    None = 0,
    /// <summary>Reviews organisation requests.</summary>
    Staff = 1,
    /// <summary>Everything staff can do, plus managing staff.</summary>
    Administrator = 2,
}
