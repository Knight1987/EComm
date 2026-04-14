namespace ECommerce.Contracts.Messaging;

/// <summary>Published when an order is persisted; consumed by Fulfillment worker.</summary>
public record OrderCreatedMessage(
    Guid OrderId,
    Guid UserId,
    int PaymentProvider,
    string ProviderPaymentMethodRef,
    string PaymentIdempotencyKey,
    int PreferredCarrier,
    long TotalCents,
    string Currency);
