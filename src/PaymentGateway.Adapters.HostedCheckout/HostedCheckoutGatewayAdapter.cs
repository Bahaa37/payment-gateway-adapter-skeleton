using System.Text.Json;
using PaymentGateway.Core.Abstractions;
using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models;

namespace PaymentGateway.Adapters.HostedCheckout;

/// <summary>
/// Reference <see cref="IPaymentGateway"/> adapter demonstrating provider translation:
/// maps unified requests to provider wire DTOs, verifies HMAC-SHA256 webhook signatures,
/// and normalizes provider-specific status strings into <see cref="PaymentStatus"/>.
/// </summary>
public sealed class HostedCheckoutGatewayAdapter : IPaymentGateway
{
    public const string SignatureHeaderName = "X-Gateway-Signature";

    private readonly IHostedCheckoutClient _client;
    private readonly IWebhookSignatureValidator _signatureValidator;

    public HostedCheckoutGatewayAdapter(
        IHostedCheckoutClient client,
        IWebhookSignatureValidator signatureValidator)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _signatureValidator = signatureValidator ?? throw new ArgumentNullException(nameof(signatureValidator));
    }

    public GatewayType GatewayType => GatewayType.HostedCheckout;

    public async Task<PaymentSessionResult> CreatePaymentSessionAsync(
        PaymentRequest request,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(credentials);

        var wireRequest = new CreateSessionWireRequest(
            MerchantId: credentials.MerchantId,
            Reference: request.OrderReference,
            AmountMinorUnits: request.AmountMinorUnits,
            Currency: request.CurrencyCode.ToUpperInvariant(),
            ReturnUrl: request.ReturnUrl.ToString(),
            WebhookUrl: request.CallbackUrl.ToString(),
            CustomerEmail: request.CustomerEmail);

        try
        {
            var wireResponse = await _client.CreateSessionAsync(wireRequest, credentials, cancellationToken);
            if (!Uri.TryCreate(wireResponse.CheckoutUrl, UriKind.Absolute, out var paymentUrl))
            {
                return PaymentSessionResult.Failure(
                    "invalid_provider_url",
                    "Gateway returned a malformed checkout URL.");
            }

            return PaymentSessionResult.Success(
                wireResponse.SessionId,
                paymentUrl,
                wireResponse.ExpiresAtUtc);
        }
        catch (HttpRequestException ex)
        {
            return PaymentSessionResult.Failure("gateway_http_error", ex.Message);
        }
    }

    public async Task<PaymentStatusResult> GetPaymentStatusAsync(
        string gatewayTransactionId,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(gatewayTransactionId))
        {
            return new PaymentStatusResult
            {
                Succeeded = false,
                ErrorMessage = "GatewayTransactionId is required.",
            };
        }

        try
        {
            var wire = await _client.GetTransactionAsync(gatewayTransactionId, credentials, cancellationToken);
            return new PaymentStatusResult
            {
                Succeeded = true,
                GatewayTransactionId = wire.TransactionId,
                Status = MapStatus(wire.State),
                AmountMinorUnits = wire.AmountMinorUnits,
                CurrencyCode = wire.Currency,
            };
        }
        catch (HttpRequestException ex)
        {
            return new PaymentStatusResult
            {
                Succeeded = false,
                GatewayTransactionId = gatewayTransactionId,
                ErrorMessage = ex.Message,
            };
        }
    }

    public Task<WebhookValidationResult> ValidateWebhookAsync(
        WebhookPayload payload,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(credentials);

        if (!TryGetHeader(payload.Headers, SignatureHeaderName, out var signature))
        {
            return Task.FromResult(WebhookValidationResult.Rejected(
                $"Missing required '{SignatureHeaderName}' header."));
        }

        if (!_signatureValidator.IsValid(payload.RawBody, signature, credentials.WebhookSigningSecret))
        {
            return Task.FromResult(WebhookValidationResult.Rejected("Invalid webhook signature."));
        }

        HostedCheckoutWebhookEvent? webhookEvent;
        try
        {
            webhookEvent = JsonSerializer.Deserialize<HostedCheckoutWebhookEvent>(payload.RawBody);
        }
        catch (JsonException)
        {
            return Task.FromResult(WebhookValidationResult.Rejected("Malformed webhook JSON payload."));
        }

        if (webhookEvent is null
            || string.IsNullOrWhiteSpace(webhookEvent.EventId)
            || string.IsNullOrWhiteSpace(webhookEvent.TransactionId))
        {
            return Task.FromResult(WebhookValidationResult.Rejected(
                "Webhook payload is missing required event_id or transaction_id."));
        }

        return Task.FromResult(new WebhookValidationResult
        {
            IsValid = true,
            EventId = webhookEvent.EventId,
            GatewayTransactionId = webhookEvent.TransactionId,
            OrderReference = webhookEvent.Reference,
            Status = MapStatus(webhookEvent.State),
        });
    }

    private static bool TryGetHeader(
        IReadOnlyDictionary<string, string> headers,
        string name,
        out string value)
    {
        foreach (var pair in headers)
        {
            if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(pair.Value))
            {
                value = pair.Value;
                return true;
            }
        }

        value = string.Empty;
        return false;
    }

    private static PaymentStatus MapStatus(string providerState) =>
        providerState.Trim().ToLowerInvariant() switch
        {
            "authorized" => PaymentStatus.Authorized,
            "captured" or "paid" or "succeeded" => PaymentStatus.Captured,
            "failed" or "declined" => PaymentStatus.Failed,
            "cancelled" or "voided" => PaymentStatus.Cancelled,
            "refunded" => PaymentStatus.Refunded,
            _ => PaymentStatus.Pending,
        };
}
