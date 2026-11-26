using System.Net;
using System.Net.Http.Json;

namespace MyTickets.Tests;

public class ContactTests : IClassFixture<TestApp>
{
    private readonly TestApp _app;
    public ContactTests(TestApp app) => _app = app;

    private Task<HttpResponseMessage> PostAsync(object body) => _app.CreateClient().PostAsJsonAsync("/api/contact", body);

    [Fact]
    public async Task Contact_message_is_emailed_to_the_platform_address()
    {
        var name = $"Sanne {Guid.NewGuid():N}";
        var response = await PostAsync(new { name, email = "sanne@example.com", organisation = "Club Zeven", message = "Do you support season passes?" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var mail = Assert.Single(_app.Emails.To("platform@tickets.test"), m => m.Subject == $"MyTickets contact: {name}");
        Assert.StartsWith("sanne@example.com", mail.Text);
        Assert.Contains("Club Zeven", mail.Text);
        Assert.Contains("Do you support season passes?", mail.Text);
    }

    [Fact]
    public async Task Honeypot_filled_sends_nothing()
    {
        var name = $"Bot {Guid.NewGuid():N}";
        // Even an otherwise invalid message is quietly accepted, so a bot learns nothing.
        var response = await PostAsync(new { name, email = "x", message = "short", website = "http://spam.example" });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(_app.Emails.To("platform@tickets.test"), m => m.Subject.Contains(name));
    }

    [Fact]
    public async Task Short_message_is_refused()
    {
        var response = await PostAsync(new { name = "Sanne", email = "sanne@example.com", message = "Too short" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Line_breaks_in_the_name_never_reach_the_subject()
    {
        var tag = Guid.NewGuid().ToString("N");
        var response = await PostAsync(new { name = $"Eve {tag}\r\nBcc: victim@example.com", email = "eve@example.com", message = "A perfectly fine message." });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var mail = Assert.Single(_app.Emails.To("platform@tickets.test"), m => m.Subject.Contains(tag));
        Assert.DoesNotContain('\r', mail.Subject);
        Assert.DoesNotContain('\n', mail.Subject);
    }
}
