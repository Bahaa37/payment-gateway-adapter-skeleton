using System.Net.Http.Headers;
using System.Net.Http.Json;
using PaymentGateway.Core.Models;

namespace PaymentGateway.Adapters.HostedCheckout;

/// <summary>
/// Outbound HTTP boundary for the HostedCheckout provider.
/// Isolated behind an interface so the adapter's mapping, error translation, and
/// signature logic can be tested without live network calls.
/// </summary>
public interface IHostedCheckoutClient
{
    Task<CreateSessionWireResponse> CreateSessionAsync(
        CreateSessionWireRequest payload,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default);

    Task<TransactionStatusWireResponse> GetTransactionAsync(
        string gatewayTransactionId,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default);
}

public sealed class HostedCheckoutClient : IHostedCheckoutClient
{
    private readonly HttpClient _httpClient;

    public HostedCheckoutClient(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    }

    public async Task<CreateSessionWireResponse> CreateSessionAsync(
        CreateSessionWireRequest payload,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        var endpoint = new Uri(credentials.BaseUrl, "v1/sessions");
        using var message = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = JsonContent.Create(payload),
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.ApiSecret);

        using var response = await _httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<CreateSessionWireResponse>(cancellationToken)
            ?? throw new InvalidOperationException("HostedCheckout returned an empty session response.");
    }

    public async Task<TransactionStatusWireResponse> GetTransactionAsync(
        string gatewayTransactionId,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        var escapedId = Uri.EscapeDataString(gatewayTransactionId);
        var endpoint = new Uri(credentials.BaseUrl, $"v1/transactions/{escapedId}");
        using var message = new HttpRequestMessage(HttpMethod.Get, endpoint);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.ApiSecret);

        using var response = await _httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TransactionStatusWireResponse>(cancellationToken)
            ?? throw new InvalidOperationException("HostedCheckout returned an empty transaction response.");
    }
}
