using PaymentGateway.Core.Abstractions;
using PaymentGateway.Core.Enums;

namespace PaymentGateway.Core.Services;

/// <summary>
/// Dictionary-backed gateway factory built from DI-registered <see cref="IPaymentGateway"/> adapters.
/// Failing fast on duplicate registrations prevents silent overrides at startup.
/// </summary>
public sealed class PaymentGatewayFactory : IPaymentGatewayFactory
{
    private readonly IReadOnlyDictionary<GatewayType, IPaymentGateway> _gateways;

    public PaymentGatewayFactory(IEnumerable<IPaymentGateway> gateways)
    {
        ArgumentNullException.ThrowIfNull(gateways);

        var map = new Dictionary<GatewayType, IPaymentGateway>();
        foreach (var gateway in gateways)
        {
            if (!map.TryAdd(gateway.GatewayType, gateway))
            {
                throw new InvalidOperationException(
                    $"Multiple payment gateway adapters registered for '{gateway.GatewayType}'.");
            }
        }

        _gateways = map;
    }

    public IPaymentGateway GetGateway(GatewayType gatewayType)
    {
        if (_gateways.TryGetValue(gatewayType, out var gateway))
        {
            return gateway;
        }

        throw new NotSupportedException($"Payment gateway '{gatewayType}' is not registered.");
    }
}
