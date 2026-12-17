namespace MyTickets.Api.Endpoints;

/// <summary>
/// All that still works at an organisation its own admins paused: seeing that it is paused, and resuming it.
/// (Pausing again gets through only to hear that it already is.) These endpoints only let admins in.
/// </summary>
public static class PausedAccess
{
    public static bool Allows(HttpRequest request, string slug) =>
        request.Path.StartsWithSegments($"/api/orgs/{slug}/admin/organisation", out var rest)
        && (rest.HasValue ? rest == "/pause" || rest == "/resume" : HttpMethods.IsGet(request.Method));
}
