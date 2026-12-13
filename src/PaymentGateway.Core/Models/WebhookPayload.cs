namespace PaymentGateway.Core.Models;

/// <summary>Raw incoming webhook HTTP body and headers passed to a gateway adapter.</summary>
public sealed record WebhookPayload
{
    public required string RawBody { get; init; }
    public IReadOnlyDictionary<string, string> Headers { get; init; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
}
