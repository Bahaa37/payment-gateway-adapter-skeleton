using PaymentGateway.Core.Abstractions;
using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models;

namespace PaymentGateway.Core.Services;

/// <summary>
/// Thin coordinator that validates requests, routes to the resolved gateway adapter,
/// and enforces callback idempotency before returning normalized results.
/// </summary>
public sealed class PaymentOrchestrationService
{
    private readonly IPaymentGatewayFactory _factory;
    private readonly ICallbackIdempotencyStore _idempotencyStore;

    public PaymentOrchestrationService(
        IPaymentGatewayFactory factory,
        ICallbackIdempotencyStore idempotencyStore)
    {
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _idempotencyStore = idempotencyStore ?? throw new ArgumentNullException(nameof(idempotencyStore));
    }

    public Task<PaymentSessionResult> InitiatePaymentAsync(
        PaymentRequest request,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(credentials);

        if (request.AmountMinorUnits <= 0)
        {
            return Task.FromResult(PaymentSessionResult.Failure(
                "invalid_amount",
                "AmountMinorUnits must be greater than zero."));
        }

        if (string.IsNullOrWhiteSpace(request.CurrencyCode) || request.CurrencyCode.Length != 3)
        {
            return Task.FromResult(PaymentSessionResult.Failure(
                "invalid_currency",
                "CurrencyCode must be a 3-letter ISO 4217 code."));
        }

        var gateway = _factory.GetGateway(request.Gateway);
        return gateway.CreatePaymentSessionAsync(request, credentials, cancellationToken);
    }

    public async Task<WebhookValidationResult> HandleWebhookAsync(
        GatewayType gatewayType,
        WebhookPayload payload,
        GatewayCredentials credentials,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);
        ArgumentNullException.ThrowIfNull(credentials);

        var gateway = _factory.GetGateway(gatewayType);
        var result = await gateway.ValidateWebhookAsync(payload, credentials, cancellationToken);

        if (!result.IsValid)
        {
            return result;
        }

        var eventKey = $"{gatewayType}:{result.EventId ?? result.GatewayTransactionId}";
        var claimed = await _idempotencyStore.TryClaimAsync(eventKey, cancellationToken);

        if (!claimed)
        {
            return WebhookValidationResult.Duplicate(
                result.EventId ?? string.Empty,
                result.GatewayTransactionId ?? string.Empty);
        }

        return result;
    }
}
