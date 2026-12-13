using System.Security.Cryptography;
using System.Text;
using PaymentGateway.Core.Abstractions;

namespace PaymentGateway.Adapters.HostedCheckout;

/// <summary>
/// Validates hex-encoded HMAC-SHA256 webhook signatures using constant-time byte
/// comparison to avoid timing side channels.
/// </summary>
public sealed class HmacSha256SignatureValidator : IWebhookSignatureValidator
{
    public bool IsValid(string rawBody, string providedSignature, string signingSecret)
    {
        if (string.IsNullOrEmpty(rawBody)
            || string.IsNullOrWhiteSpace(providedSignature)
            || string.IsNullOrWhiteSpace(signingSecret))
        {
            return false;
        }

        var normalized = providedSignature.Trim();
        if (normalized.StartsWith("sha256=", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized["sha256=".Length..];
        }

        byte[] providedBytes;
        try
        {
            providedBytes = Convert.FromHexString(normalized);
        }
        catch (FormatException)
        {
            return false;
        }

        var keyBytes = Encoding.UTF8.GetBytes(signingSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(rawBody);
        var expectedBytes = HMACSHA256.HashData(keyBytes, payloadBytes);

        return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
    }

    /// <summary>Computes the canonical lowercase hex HMAC-SHA256 signature for a payload.</summary>
    public static string ComputeSignature(string rawBody, string signingSecret)
    {
        var keyBytes = Encoding.UTF8.GetBytes(signingSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(rawBody);
        var hash = HMACSHA256.HashData(keyBytes, payloadBytes);
        return Convert.ToHexStringLower(hash);
    }
}
