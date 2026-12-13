using PaymentGateway.Adapters.HostedCheckout;
using PaymentGateway.Core.Abstractions;
using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models;
using PaymentGateway.Core.Services;

namespace PaymentGateway.Tests;

public class PaymentOrchestrationServiceTests
{
    private static readonly GatewayCredentials TestCredentials = new()
    {
        BaseUrl = new Uri("https://sandbox.gateway.example/"),
        MerchantId = "merchant_01",
        ApiSecret = "sk_test_001",
        WebhookSigningSecret = "whsec_test_001",
    };

    [Fact]
    public async Task RejectsNonPositiveAmountsBeforeCallingGateway()
    {
        var factory = new PaymentGatewayFactory([]);
        var service = new PaymentOrchestrationService(factory, new InMemoryIdempotencyStore());
        var request = new PaymentRequest
        {
            OrderReference = "ORD-ZERO",
            AmountMinorUnits = 0,
            CurrencyCode = "AED",
            Gateway = GatewayType.HostedCheckout,
            ReturnUrl = new Uri("https://shop.example/return"),
            CallbackUrl = new Uri("https://shop.example/callback"),
        };

        var result = await service.InitiatePaymentAsync(request, TestCredentials);

        Assert.False(result.Succeeded);
        Assert.Equal("invalid_amount", result.ErrorCode);
    }

    [Fact]
    public async Task DeduplicatesRepeatedWebhookDeliveriesUsingEventId()
    {
        const string body =
            """{"event_id":"evt_dup_1","transaction_id":"txn_700","reference":"ORD-700","state":"captured"}""";
        var signature = HmacSha256SignatureValidator.ComputeSignature(body, TestCredentials.WebhookSigningSecret);
        var payload = new WebhookPayload
        {
            RawBody = body,
            Headers = new Dictionary<string, string>
            {
                [HostedCheckoutGatewayAdapter.SignatureHeaderName] = signature,
            },
        };

        var adapter = new HostedCheckoutGatewayAdapter(
            new DummyClient(),
            new HmacSha256SignatureValidator());
        var service = new PaymentOrchestrationService(
            new PaymentGatewayFactory([adapter]),
            new InMemoryIdempotencyStore());

        var first = await service.HandleWebhookAsync(GatewayType.HostedCheckout, payload, TestCredentials);
        var second = await service.HandleWebhookAsync(GatewayType.HostedCheckout, payload, TestCredentials);

        Assert.True(first.IsValid);
        Assert.False(first.IsDuplicate);
        Assert.Equal(PaymentStatus.Captured, first.Status);

        Assert.True(second.IsValid);
        Assert.True(second.IsDuplicate);
    }

    private sealed class InMemoryIdempotencyStore : ICallbackIdempotencyStore
    {
        private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

        public Task<bool> TryClaimAsync(string idempotencyKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(_seen.Add(idempotencyKey));
    }

    private sealed class DummyClient : IHostedCheckoutClient
    {
        public Task<CreateSessionWireResponse> CreateSessionAsync(
            CreateSessionWireRequest payload,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<TransactionStatusWireResponse> GetTransactionAsync(
            string gatewayTransactionId,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();
    }
}
