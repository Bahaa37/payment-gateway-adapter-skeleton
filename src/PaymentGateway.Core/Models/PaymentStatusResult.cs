using PaymentGateway.Core.Enums;

namespace PaymentGateway.Core.Models;

/// <summary>Normalized status snapshot fetched directly from a gateway provider.</summary>
public sealed record PaymentStatusResult
{
    public required bool Succeeded { get; init; }
    public string? GatewayTransactionId { get; init; }
    public PaymentStatus Status { get; init; }
    public long? AmountMinorUnits { get; init; }
    public string? CurrencyCode { get; init; }
    public string? ErrorMessage { get; init; }
}
