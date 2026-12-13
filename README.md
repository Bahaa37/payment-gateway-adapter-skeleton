# Payment Gateway Adapter Skeleton

A clean .NET 9 reference skeleton for a stateless, multi-provider payment gateway facade.

This repository demonstrates the core adapter, factory, signature-verification, and callback-idempotency pattern I used in production to unify 7 regional and global payment gateways across 9 countries behind one API. All client names, provider credentials, and employer code are omitted; this is a standalone, sanitized implementation built to be read and tested directly.

## The problem

When an ordering platform operates across multiple countries, every market brings different payment providers, wire formats, currency minor units, and webhook verification schemes (HMAC headers, encrypted callbacks, custom status strings). Integrating each provider directly into client applications duplicates validation, error handling, and webhook security across every service.

## Architecture

```mermaid
flowchart TD
    Client["Client Applications<br/>(Web / Mobile / Back-office)"] --> Orch["PaymentOrchestrationService<br/>Request Validation + Callback Idempotency"]
    Orch --> Factory{"IPaymentGatewayFactory<br/>Resolves adapter by GatewayType"}
    Factory --> Adapter["HostedCheckoutGatewayAdapter<br/>IPaymentGateway"]
    Adapter --> Http["IHostedCheckoutClient<br/>Outbound Provider HTTP"]
    Adapter --> Sig["IWebhookSignatureValidator<br/>Constant-Time HMAC-SHA256"]
    Orch --> Idem["ICallbackIdempotencyStore<br/>Duplicate Webhook Gate"]
    Provider["External Payment Provider"] -->|Signed Webhook| Orch
```

## Design decisions

- **Stateless by design, credentials passed per request.** `GatewayCredentials` arrive on each call instead of being persisted in a middleware database. One stateless deployment can serve multiple countries and merchant accounts, scales horizontally without shared database state, and holds no customer card or transaction records.
- **One adapter per gateway behind `IPaymentGateway`.** Provider DTOs (`CreateSessionWireRequest`, `HostedCheckoutWebhookEvent`), HTTP auth headers, and status mapping live inside the adapter assembly. Adding a new gateway means implementing `IPaymentGateway` and registering it in DI without modifying orchestration code.
- **Fail-fast factory registration.** `PaymentGatewayFactory` rejects duplicate registrations for the same `GatewayType` at construction time rather than letting DI silently overwrite an adapter.
- **Minor units as `long` integers.** Amounts are modeled as `AmountMinorUnits` (`long`) instead of `decimal` or `double` to avoid rounding inconsistencies between 2-decimal currencies (AED, SAR, EGP) and 3-decimal currencies (BHD, KWD).
- **Constant-time HMAC signature checks plus idempotency.** `HmacSha256SignatureValidator` uses `CryptographicOperations.FixedTimeEquals` to prevent timing attacks. `PaymentOrchestrationService` claims each `GatewayType:EventId` key through `ICallbackIdempotencyStore` so provider retries do not trigger duplicate downstream callbacks.

## Project layout

```
src/
  PaymentGateway.Core/                     Interfaces, normalized models, factory, orchestration service
  PaymentGateway.Adapters.HostedCheckout/  Reference hosted-checkout adapter, HTTP client, HMAC validator
tests/
  PaymentGateway.Tests/                    xUnit tests for factory, adapter, HMAC validation, idempotency
```

## How to run

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (or newer).

```bash
dotnet restore PaymentGateway.Skeleton.slnx
dotnet build PaymentGateway.Skeleton.slnx --configuration Release
dotnet test PaymentGateway.Skeleton.slnx --configuration Release --verbosity normal
```

## What I would do differently in production

- **Add Polly resilience pipelines on `HostedCheckoutClient`.** In production, outbound `HttpClient` calls should be wrapped with `Microsoft.Extensions.Http.Resilience` (bounded retries on 5xx/timeouts with jitter and a circuit breaker), while keeping non-idempotent charge calls outside blind retry loops unless the provider supports an idempotency header.
- **Back `ICallbackIdempotencyStore` with Redis or a unique database constraint.** An in-memory store works for tests and single-node prototypes only; multi-instance production deployments need atomic distributed claims with a TTL (such as Redis `SET NX EX`) so concurrent webhook retries across pods cannot race.
- **Add webhook timestamp tolerance.** Beyond HMAC verification, real adapters should reject signed payloads whose timestamp header falls outside a replay window (for example, 5 minutes) and log structured audit entries with correlation IDs.

## Contact

Bahaa Aldeen Mohamed - [Bahaa.dev.net@gmail.com](mailto:Bahaa.dev.net@gmail.com) - [bahaa37.github.io](https://bahaa37.github.io)
