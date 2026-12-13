using PaymentGateway.Core.Abstractions;
using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models;
using PaymentGateway.Core.Services;

namespace PaymentGateway.Tests;

public class PaymentGatewayFactoryTests
{
    [Fact]
    public void ResolvesRegisteredAdapterByGatewayType()
    {
        var stub = new StubGateway(GatewayType.HostedCheckout);
        var factory = new PaymentGatewayFactory([stub]);

        var resolved = factory.GetGateway(GatewayType.HostedCheckout);

        Assert.Same(stub, resolved);
    }

    [Fact]
    public void ThrowsNotSupportedForUnregisteredGatewayType()
    {
        var factory = new PaymentGatewayFactory([]);

        Assert.Throws<NotSupportedException>(() => factory.GetGateway(GatewayType.HostedCheckout));
    }

    [Fact]
    public void RejectsDuplicateRegistrationsForSameGatewayType()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new PaymentGatewayFactory(
            [
                new StubGateway(GatewayType.HostedCheckout),
                new StubGateway(GatewayType.HostedCheckout),
            ]));
    }

    private sealed class StubGateway(GatewayType type) : IPaymentGateway
    {
        public GatewayType GatewayType => type;

        public Task<PaymentSessionResult> CreatePaymentSessionAsync(
            PaymentRequest request,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<PaymentStatusResult> GetPaymentStatusAsync(
            string gatewayTransactionId,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<WebhookValidationResult> ValidateWebhookAsync(
            WebhookPayload payload,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }
}
