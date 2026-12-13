using PaymentGateway.Core.Enums;

namespace PaymentGateway.Core.Models;

/// <summary>
/// Unified payment initiation request from a client product.
/// Amounts use integer minor units (e.g. 5000 for 50.00) to avoid floating-point rounding
/// bugs across currencies with 2 or 3 decimal places (such as SAR, AED, BHD, and KWD).
/// </summary>
public sealed record PaymentRequest
{
    public required string OrderReference { get; init; }
    public required long AmountMinorUnits { get; init; }
    public required string CurrencyCode { get; init; }
    public required GatewayType Gateway { get; init; }
    public required Uri ReturnUrl { get; init; }
    public required Uri CallbackUrl { get; init; }
    public string? CustomerEmail { get; init; }
}
