using System.Net.Http.Headers;
using System.Text.Json.Serialization;

namespace Billing.Api.Tariffs;

// Billing signs in as itself (client credentials) and adds the token to every call.
// The token is cached until shortly before it expires (section 10).
public sealed class ClientCredentialsHandler(
    IHttpClientFactory httpClients,
    IConfiguration config) : DelegatingHandler
{
    private static readonly SemaphoreSlim Lock = new(1, 1);
    private static string? _token;
    private static DateTimeOffset _expiresAt;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync(ct));
        return await base.SendAsync(request, ct);
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (_token is not null && DateTimeOffset.UtcNow < _expiresAt) return _token;

        await Lock.WaitAsync(ct);
        try
        {
            if (_token is not null && DateTimeOffset.UtcNow < _expiresAt) return _token;

            var http = httpClients.CreateClient("keycloak");
            var response = await http.PostAsync("/realms/voltbill/protocol/openid-connect/token",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = config["Keycloak:ClientId"] ?? "billing-worker",
                    ["client_secret"] = config["Keycloak:ClientSecret"]
                        ?? throw new InvalidOperationException("Keycloak:ClientSecret is not set"),
                }), ct);
            response.EnsureSuccessStatusCode();

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(ct)
                ?? throw new InvalidOperationException("Empty token response");

            _token = token.AccessToken;
            _expiresAt = DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn - 30);
            return _token;
        }
        finally
        {
            Lock.Release();
        }
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
