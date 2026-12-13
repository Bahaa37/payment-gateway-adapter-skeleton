using PaymentGateway.Core.Enums;

namespace PaymentGateway.Core.Models;

/// <summary>Outcome of authenticating and normalizing an inbound gateway webhook.</summary>
public sealed record WebhookValidationResult
{
    public required bool IsValid { get; init; }
    public bool IsDuplicate { get; init; }
    public string? EventId { get; init; }
    public string? GatewayTransactionId { get; init; }
    public string? OrderReference { get; init; }
    public PaymentStatus Status { get; init; }
    public string? RejectionReason { get; init; }

    public static WebhookValidationResult Rejected(string reason) => new()
    {
        IsValid = false,
        RejectionReason = reason,
    };

    public static WebhookValidationResult Duplicate(string eventId, string gatewayTransactionId) => new()
    {
        IsValid = true,
        IsDuplicate = true,
        EventId = eventId,
        GatewayTransactionId = gatewayTransactionId,
    };
}
