using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models;

namespace PaymentGateway.Core.Abstractions;

/// <summary>
/// Unified contract implemented by every payment gateway adapter.
/// Client applications interact with one integration surface while each provider's
/// protocol, status mapping, and signature scheme stay isolated inside its adapter.
/// </summary>
public interface IPaymentGateway
{
    GatewayType GatewayType { get; }

    Task<PaymentSessionResult> CreatePaymentSessionAsync(
        PaymentRequest request,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default);

    Task<PaymentStatusResult> GetPaymentStatusAsync(
        string gatewayTransactionId,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default);

    Task<WebhookValidationResult> ValidateWebhookAsync(
        WebhookPayload payload,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default);
}
