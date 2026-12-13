namespace PaymentGateway.Core.Abstractions;

/// <summary>
/// Short-lived deduplication gate for inbound gateway webhooks.
/// Gateways retry callbacks on transient timeouts; marking each event ID atomically
/// ensures downstream client apps receive a given status transition at most once.
/// </summary>
public interface ICallbackIdempotencyStore
{
    /// <summary>
    /// Attempts to claim <paramref name="idempotencyKey"/>. Returns true if this is the
    /// first time the key has been seen; false if it was already processed.
    /// </summary>
    Task<bool> TryClaimAsync(string idempotencyKey, CancellationToken cancellationToken = default);
}
