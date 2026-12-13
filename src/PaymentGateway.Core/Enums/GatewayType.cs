namespace PaymentGateway.Core.Enums;

/// <summary>
/// Supported payment gateway providers behind the unified facade.
/// Adding a new provider means adding a value here and registering its adapter.
/// </summary>
public enum GatewayType
{
    HostedCheckout = 1,
}
