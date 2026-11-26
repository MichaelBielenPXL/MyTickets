using MyTickets.Api.Services;
using MyTickets.Api.Services.Email;

namespace MyTickets.Api.Endpoints;

/// <summary>The contact form on the front page: anyone can write to the platform, no account needed.</summary>
public static class ContactEndpoints
{
    /// <summary>Website is a honeypot: people never see it, so a filled one is a bot.</summary>
    public record ContactRequest(string? Name, string? Email, string? Organisation, string? Message, string? Website);

    public static void MapContact(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/contact", async (ContactRequest req, IEmailSender mailer, IConfiguration config, ILoggerFactory logs) =>
        {
            if (!string.IsNullOrWhiteSpace(req.Website)) return Results.NoContent();

            var name = req.Name?.Trim() ?? "";
            var email = AccountService.Normalise(req.Email);
            var organisation = req.Organisation?.Trim();
            var message = req.Message?.Trim() ?? "";
            if (name.Length is < 1 or > 80) return Http.Error(400, "Enter your name.");
            if (!AccountService.IsPlausibleEmail(email)) return Http.Error(400, "Enter a valid email address.");
            if ((organisation?.Length ?? 0) > 120) return Http.Error(400, "The organisation name is too long.");
            if (message.Length is < 10 or > 2000) return Http.Error(400, "Write a message of 10 to 2000 characters.");

            var log = logs.CreateLogger("MyTickets.Api.Endpoints.ContactEndpoints");
            if (config["Platform:NotificationEmail"] is not { Length: > 0 } platform)
                log.LogWarning("Platform:NotificationEmail is not set; the contact message from {Email} was not delivered", email);
            else
                try { await mailer.SendAsync(PlatformEmails.ContactMessage(platform, name, email, organisation, message)); }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    log.LogError(e, "Sending the contact message from {Email} failed", email);
                }
            return Results.NoContent();
        }).RequireRateLimiting("auth");
    }
}
