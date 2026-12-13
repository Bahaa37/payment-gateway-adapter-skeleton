namespace PaymentGateway.Core.Abstractions;

/// <summary>Verifies cryptographic signatures on inbound provider webhook payloads.</summary>
public interface IWebhookSignatureValidator
{
    bool IsValid(string rawBody, string providedSignature, string signingSecret);
}
