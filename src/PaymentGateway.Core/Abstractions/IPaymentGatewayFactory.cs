using PaymentGateway.Core.Enums;

namespace PaymentGateway.Core.Abstractions;

/// <summary>Resolves the concrete <see cref="IPaymentGateway"/> adapter for a requested provider.</summary>
public interface IPaymentGatewayFactory
{
    IPaymentGateway GetGateway(GatewayType gatewayType);
}
