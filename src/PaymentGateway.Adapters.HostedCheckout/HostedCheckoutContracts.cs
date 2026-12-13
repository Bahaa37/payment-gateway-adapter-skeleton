using System.Text.Json.Serialization;

namespace PaymentGateway.Adapters.HostedCheckout;

/// <summary>Wire DTOs specific to the HostedCheckout provider.</summary>
public sealed record CreateSessionWireRequest(
    [property: JsonPropertyName("merchant_id")] string MerchantId,
    [property: JsonPropertyName("reference")] string Reference,
    [property: JsonPropertyName("amount")] long AmountMinorUnits,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("return_url")] string ReturnUrl,
    [property: JsonPropertyName("webhook_url")] string WebhookUrl,
    [property: JsonPropertyName("customer_email")] string? CustomerEmail);

public sealed record CreateSessionWireResponse(
    [property: JsonPropertyName("session_id")] string SessionId,
    [property: JsonPropertyName("checkout_url")] string CheckoutUrl,
    [property: JsonPropertyName("expires_at")] DateTimeOffset ExpiresAtUtc);

public sealed record TransactionStatusWireResponse(
    [property: JsonPropertyName("transaction_id")] string TransactionId,
    [property: JsonPropertyName("state")] string State,
    [property: JsonPropertyName("amount")] long AmountMinorUnits,
    [property: JsonPropertyName("currency")] string Currency);

public sealed record HostedCheckoutWebhookEvent(
    [property: JsonPropertyName("event_id")] string EventId,
    [property: JsonPropertyName("transaction_id")] string TransactionId,
    [property: JsonPropertyName("reference")] string Reference,
    [property: JsonPropertyName("state")] string State);
