namespace PaymentGateway.Core.Models;

/// <summary>
/// Per-market credentials passed in at call time rather than stored inside the middleware.
/// Keeping credentials on the request lets one stateless service serve multiple countries
/// and merchant accounts without holding secrets or merchant state in a local database.
/// </summary>
public sealed record GatewayCredentials
{
    public required Uri BaseUrl { get; init; }
    public required string MerchantId { get; init; }
    public required string ApiSecret { get; init; }
    public required string WebhookSigningSecret { get; init; }
}
