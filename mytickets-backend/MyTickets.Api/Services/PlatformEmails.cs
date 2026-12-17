using MyTickets.Api.Services.Email;

namespace MyTickets.Api.Services;

/// <summary>The emails the platform itself sends, in Dutch or English like <see cref="PasswordResetService"/>'s.</summary>
public static class PlatformEmails
{
    /// <summary>To platform staff: someone asked for an organisation.</summary>
    public static EmailMessage RequestReceived(string to, string organisationName, string requesterName, string requesterEmail, bool dutch) =>
        dutch
            ? new(to, $"Nieuwe aanvraag voor een organisatie: {organisationName}",
                $"""
                Hallo,

                {requesterName} ({requesterEmail}) vraagt een organisatie aan: {organisationName}.

                Bekijk de aanvraag in het platformgedeelte van MyTickets en keur ze goed of af.

                MyTickets
                """)
            : new(to, $"New organisation request: {organisationName}",
                $"""
                Hello,

                {requesterName} ({requesterEmail}) has asked for an organisation: {organisationName}.

                Review the request in the platform area of MyTickets and approve or deny it.

                MyTickets
                """);

    /// <summary>To the requester: their organisation exists. <paramref name="adminLink"/> is its admin page.</summary>
    public static EmailMessage RequestApproved(string to, string organisationName, string adminLink, bool dutch) =>
        dutch
            ? new(to, $"{organisationName} is goedgekeurd",
                $"""
                Hallo,

                Goed nieuws: je aanvraag voor {organisationName} is goedgekeurd. Je organisatie staat klaar. Beheer ze hier:

                {adminLink}

                MyTickets
                """)
            : new(to, $"{organisationName} has been approved",
                $"""
                Hello,

                Good news: your request for {organisationName} has been approved. Your organisation is ready. Manage it here:

                {adminLink}

                MyTickets
                """);

    /// <summary>To the requester: the request was turned down, and why.</summary>
    public static EmailMessage RequestDenied(string to, string organisationName, string reason, bool dutch) =>
        dutch
            ? new(to, $"Je aanvraag voor {organisationName}",
                $"""
                Hallo,

                We hebben je aanvraag voor {organisationName} helaas niet kunnen goedkeuren.

                Reden: {reason}

                Je kunt een nieuwe aanvraag indienen wanneer je wilt.

                MyTickets
                """)
            : new(to, $"Your request for {organisationName}",
                $"""
                Hello,

                Unfortunately we could not approve your request for {organisationName}.

                Reason: {reason}

                You are welcome to submit a new request at any time.

                MyTickets
                """);

    /// <summary>To a new staff member: choose a password to get in.</summary>
    public static EmailMessage StaffInvite(string to, string link, bool dutch) =>
        dutch
            ? new(to, "Je bent toegevoegd aan MyTickets",
                $"""
                Hallo,

                Je bent toegevoegd als MyTickets-platformmedewerker. Kies een wachtwoord: {link}

                De link blijft zeven dagen geldig en werkt één keer.

                MyTickets
                """)
            : new(to, "You've been added to MyTickets",
                $"""
                Hello,

                You've been added as MyTickets platform staff. Choose a password: {link}

                The link works once and stays valid for seven days.

                MyTickets
                """);

    /// <summary>
    /// To the platform: a message from the contact form. The sender's address leads the body (there is no Reply-To),
    /// and line breaks are stripped from the name so it cannot add headers through the subject.
    /// </summary>
    public static EmailMessage ContactMessage(string to, string name, string email, string? organisation, string message) =>
        new(to, $"MyTickets contact: {name.ReplaceLineEndings(" ")}",
            $"""
            {email}

            Name: {name}
            Organisation: {(string.IsNullOrWhiteSpace(organisation) ? "-" : organisation)}

            {message}
            """);
}
