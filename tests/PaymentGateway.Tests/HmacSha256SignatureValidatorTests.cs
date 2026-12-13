using PaymentGateway.Adapters.HostedCheckout;

namespace PaymentGateway.Tests;

public class HmacSha256SignatureValidatorTests
{
    private readonly HmacSha256SignatureValidator _validator = new();

    [Fact]
    public void AcceptsMatchingHexSignature()
    {
        const string body = "{\"event_id\":\"evt_1\",\"state\":\"captured\"}";
        const string secret = "whsec_test_secret_123";
        var signature = HmacSha256SignatureValidator.ComputeSignature(body, secret);

        Assert.True(_validator.IsValid(body, signature, secret));
    }

    [Fact]
    public void AcceptsSha256PrefixedHeaderFormat()
    {
        const string body = "{\"event_id\":\"evt_2\",\"state\":\"paid\"}";
        const string secret = "whsec_test_secret_123";
        var signature = "sha256=" + HmacSha256SignatureValidator.ComputeSignature(body, secret);

        Assert.True(_validator.IsValid(body, signature, secret));
    }

    [Fact]
    public void RejectsTamperedPayload()
    {
        const string original = "{\"event_id\":\"evt_3\",\"amount\":1000}";
        const string tampered = "{\"event_id\":\"evt_3\",\"amount\":100}";
        const string secret = "whsec_test_secret_123";
        var signature = HmacSha256SignatureValidator.ComputeSignature(original, secret);

        Assert.False(_validator.IsValid(tampered, signature, secret));
    }

    [Fact]
    public void RejectsMalformedNonHexSignature()
    {
        Assert.False(_validator.IsValid("{\"ok\":true}", "not-valid-hex!", "whsec_test_secret_123"));
    }
}
