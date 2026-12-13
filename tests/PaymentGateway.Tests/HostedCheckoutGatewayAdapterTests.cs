using PaymentGateway.Adapters.HostedCheckout;
using PaymentGateway.Core.Enums;
using PaymentGateway.Core.Models;

namespace PaymentGateway.Tests;

public class HostedCheckoutGatewayAdapterTests
{
    private static readonly GatewayCredentials TestCredentials = new()
    {
        BaseUrl = new Uri("https://sandbox.gateway.example/"),
        MerchantId = "merchant_eg_01",
        ApiSecret = "sk_test_000",
        WebhookSigningSecret = "whsec_test_999",
    };

    private static PaymentRequest SampleRequest() => new()
    {
        OrderReference = "ORD-2026-1001",
        AmountMinorUnits = 12500,
        CurrencyCode = "sar",
        Gateway = GatewayType.HostedCheckout,
        ReturnUrl = new Uri("https://shop.example/return"),
        CallbackUrl = new Uri("https://shop.example/callbacks/payment"),
        CustomerEmail = "buyer@example.com",
    };

    [Fact]
    public async Task CreatePaymentSessionMapsWireRequestAndNormalizesResponse()
    {
        var expiresAt = new DateTimeOffset(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);
        var fakeClient = new FakeHostedCheckoutClient
        {
            SessionResponse = new CreateSessionWireResponse(
                SessionId: "sess_901",
                CheckoutUrl: "https://pay.gateway.example/session/sess_901",
                ExpiresAtUtc: expiresAt),
        };
        var adapter = new HostedCheckoutGatewayAdapter(fakeClient, new HmacSha256SignatureValidator());

        var result = await adapter.CreatePaymentSessionAsync(SampleRequest(), TestCredentials);

        Assert.True(result.Succeeded);
        Assert.Equal("sess_901", result.GatewayTransactionId);
        Assert.Equal(new Uri("https://pay.gateway.example/session/sess_901"), result.PaymentUrl);
        Assert.Equal(expiresAt, result.ExpiresAtUtc);
        Assert.NotNull(fakeClient.LastSessionRequest);
        Assert.Equal("SAR", fakeClient.LastSessionRequest!.Currency);
        Assert.Equal("merchant_eg_01", fakeClient.LastSessionRequest.MerchantId);
    }

    [Fact]
    public async Task CreatePaymentSessionTranslatesHttpErrorsIntoFailureResult()
    {
        var fakeClient = new FakeHostedCheckoutClient
        {
            ExceptionToThrow = new HttpRequestException("Upstream returned 503"),
        };
        var adapter = new HostedCheckoutGatewayAdapter(fakeClient, new HmacSha256SignatureValidator());

        var result = await adapter.CreatePaymentSessionAsync(SampleRequest(), TestCredentials);

        Assert.False(result.Succeeded);
        Assert.Equal("gateway_http_error", result.ErrorCode);
        Assert.Contains("503", result.ErrorMessage);
    }

    [Fact]
    public async Task GetPaymentStatusNormalizesProviderState()
    {
        var fakeClient = new FakeHostedCheckoutClient
        {
            StatusResponse = new TransactionStatusWireResponse(
                TransactionId: "txn_555",
                State: "paid",
                AmountMinorUnits: 12500,
                Currency: "SAR"),
        };
        var adapter = new HostedCheckoutGatewayAdapter(fakeClient, new HmacSha256SignatureValidator());

        var result = await adapter.GetPaymentStatusAsync("txn_555", TestCredentials);

        Assert.True(result.Succeeded);
        Assert.Equal(PaymentStatus.Captured, result.Status);
        Assert.Equal(12500, result.AmountMinorUnits);
        Assert.Equal("SAR", result.CurrencyCode);
    }

    [Fact]
    public async Task ValidateWebhookAcceptsValidSignedPayload()
    {
        const string body =
            """{"event_id":"evt_42","transaction_id":"txn_555","reference":"ORD-2026-1001","state":"captured"}""";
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
            new FakeHostedCheckoutClient(),
            new HmacSha256SignatureValidator());

        var result = await adapter.ValidateWebhookAsync(payload, TestCredentials);

        Assert.True(result.IsValid);
        Assert.Equal("evt_42", result.EventId);
        Assert.Equal("txn_555", result.GatewayTransactionId);
        Assert.Equal("ORD-2026-1001", result.OrderReference);
        Assert.Equal(PaymentStatus.Captured, result.Status);
    }

    [Fact]
    public async Task ValidateWebhookRejectsMissingSignatureHeader()
    {
        var payload = new WebhookPayload
        {
            RawBody = """{"event_id":"evt_43","transaction_id":"txn_556","reference":"ORD-1","state":"paid"}""",
        };
        var adapter = new HostedCheckoutGatewayAdapter(
            new FakeHostedCheckoutClient(),
            new HmacSha256SignatureValidator());

        var result = await adapter.ValidateWebhookAsync(payload, TestCredentials);

        Assert.False(result.IsValid);
        Assert.Contains(HostedCheckoutGatewayAdapter.SignatureHeaderName, result.RejectionReason);
    }

    private sealed class FakeHostedCheckoutClient : IHostedCheckoutClient
    {
        public CreateSessionWireRequest? LastSessionRequest { get; private set; }
        public CreateSessionWireResponse? SessionResponse { get; set; }
        public TransactionStatusWireResponse? StatusResponse { get; set; }
        public Exception? ExceptionToThrow { get; set; }

        public Task<CreateSessionWireResponse> CreateSessionAsync(
            CreateSessionWireRequest payload,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default)
        {
            LastSessionRequest = payload;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return Task.FromResult(SessionResponse!);
        }

        public Task<TransactionStatusWireResponse> GetTransactionAsync(
            string gatewayTransactionId,
            GatewayCredentials credentials,
            CancellationToken cancellationToken = default)
        {
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }

            return Task.FromResult(StatusResponse!);
        }
    }
}
