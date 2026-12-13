namespace PaymentGateway.Core.Models;

/// <summary>Result of asking a gateway adapter to create a hosted checkout session.</summary>
public sealed record PaymentSessionResult
{
    public required bool Succeeded { get; init; }
    public string? GatewayTransactionId { get; init; }
    public Uri? PaymentUrl { get; init; }
    public DateTimeOffset? ExpiresAtUtc { get; init; }
    public string? ErrorCode { get; init; }
    public string? ErrorMessage { get; init; }

    public static PaymentSessionResult Success(
        string gatewayTransactionId,
        Uri paymentUrl,
        DateTimeOffset expiresAtUtc) => new()
        {
            Succeeded = true,
            GatewayTransactionId = gatewayTransactionId,
            PaymentUrl = paymentUrl,
            ExpiresAtUtc = expiresAtUtc,
        };

    public static PaymentSessionResult Failure(string errorCode, string errorMessage) => new()
    {
        Succeeded = false,
        ErrorCode = errorCode,
        ErrorMessage = errorMessage,
    };
}
