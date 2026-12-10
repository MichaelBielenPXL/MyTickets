using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;

namespace MyTickets.Api.Services;

/// <summary>
/// Wallet passes made by WalletWallet (walletwallet.dev): one call gives both the Apple .pkpass and the Google
/// Wallet save link, without our own Apple certificate or Google issuer account. On when WalletPasses:WalletWallet:ApiKey
/// is set; it then takes over both wallet buttons. Every call counts toward the plan's monthly passes.
/// WalletPasses:WalletWallet:CustomBranding = true sends the organisation's colour and logo (a paid WalletWallet feature).
/// </summary>
public class WalletWalletPasses(HttpClient http, IConfiguration config)
{
    public record Made(byte[] ApplePass, string? GoogleSaveUrl);

    /// <summary>WalletWallet said no or could not be reached.</summary>
    public class Failed(string message) : Exception(message);

    private IConfigurationSection Settings => config.GetSection("WalletPasses:WalletWallet");

    public bool Enabled => !string.IsNullOrEmpty(Settings["ApiKey"]);

    public async Task<Made> CreateAsync(MemberPassData pass, CancellationToken ct = default)
    {
        var body = new JsonObject
        {
            ["barcodeValue"] = pass.Code,
            ["barcodeFormat"] = "QR",
            ["barcodeAltText"] = MemberPasses.Display(pass.Code),
            ["logoText"] = pass.OrganisationName,
            ["organizationName"] = Cut(pass.OrganisationName, 64),
            ["description"] = $"{pass.OrganisationName} membership",
            ["primaryFields"] = new JsonArray(Field("MEMBER", pass.MemberName)),
            ["secondaryFields"] = new JsonArray(
                Field("MEMBERSHIP", pass.Tier),
                Field(pass.Active ? "VALID UNTIL" : "EXPIRED", WalletColors.Until(pass.ExpiresAt))),
            ["backFields"] = new JsonArray(Field("AT THE DOOR AND THE BAR",
                "Show this code to staff. They scan it the same way they would tap your card.")),
        };
        if (Settings.GetValue<bool>("CustomBranding"))
        {
            body["color"] = WalletColors.Of(pass.BrandColor).Background;
            // WalletWallet takes images of at most 1 MB, as an HTTPS link or a PNG data URI.
            if (pass.LogoPng is { Length: <= 1_000_000 } logo) body["logoURL"] = "data:image/png;base64," + Convert.ToBase64String(logo);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.walletwallet.dev/api/passes") { Content = JsonContent.Create(body) };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Settings["ApiKey"]);
        HttpResponseMessage response;
        try { response = await http.SendAsync(request, ct); }
        catch (HttpRequestException e) { throw new Failed($"WalletWallet could not be reached: {e.Message}"); }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested) { throw new Failed("WalletWallet did not answer in time."); }

        using (response)
        {
            var json = await ReadJsonAsync(response, ct);
            if (!response.IsSuccessStatusCode)
                throw new Failed($"WalletWallet refused the pass ({(int)response.StatusCode}): {json?["error"]?.ToString() ?? "no reason given"}");
            if (json?["applePass"]?.GetValue<string>() is not { Length: > 0 } apple)
                throw new Failed("WalletWallet's answer had no Apple pass.");
            return new Made(Convert.FromBase64String(apple), json["googleSaveUrl"]?.GetValue<string>());
        }
    }

    private static async Task<JsonNode?> ReadJsonAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try { return JsonNode.Parse(await response.Content.ReadAsStringAsync(ct)); }
        catch (System.Text.Json.JsonException) { return null; }
    }

    private static JsonObject Field(string label, string value) => new() { ["label"] = label, ["value"] = value };

    private static string Cut(string text, int max) => text.Length <= max ? text : text[..max];
}
