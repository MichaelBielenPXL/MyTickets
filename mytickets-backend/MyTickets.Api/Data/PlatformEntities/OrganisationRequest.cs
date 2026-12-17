namespace MyTickets.Api.Data;

public enum OrganisationRequestStatus { Pending, Approved, Denied }

/// <summary>
/// Someone's request for an organisation. Platform staff approve it (the organisation is created, owned by the
/// requester) or deny it with a reason. An account has at most one pending request.
/// </summary>
public class OrganisationRequest
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public required string OrganisationName { get; set; }
    public string? Kind { get; set; }
    public int? ExpectedEventsPerYear { get; set; }
    public string? Message { get; set; }
    /// <summary>"nl" writes the emails about this request in Dutch.</summary>
    public string? Language { get; set; }
    public OrganisationRequestStatus Status { get; set; }
    public string? DecisionReason { get; set; }
    public Guid? DecidedByAccountId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>The organisation made from it, once approved.</summary>
    public Guid? TenantId { get; set; }
}
