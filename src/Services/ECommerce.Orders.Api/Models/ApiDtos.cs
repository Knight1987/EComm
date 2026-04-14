using ECommerce.Domain.Enums;

namespace ECommerce.Orders.Api.Models;

public record CreateOrderLineDto(Guid ProductId, int Qty);

public record CreateOrderDto(
    IReadOnlyList<CreateOrderLineDto> Lines,
    PaymentProvider PaymentProvider,
    string ProviderPaymentMethodRef,
    ShipmentCarrier PreferredCarrier);

public record OrderCreatedResponse(Guid OrderId, string Status);

public record OrderLineResponseDto(Guid ProductId, string Sku, string Title, int Qty, long UnitPriceCents);

public record OrderDetailDto(
    Guid Id,
    string Status,
    string Currency,
    long TotalCents,
    DateTimeOffset CreatedAt,
    IReadOnlyList<OrderLineResponseDto> Lines,
    IReadOnlyList<PaymentDto> Payments,
    IReadOnlyList<ShipmentDto> Shipments);

public record PaymentDto(string Provider, string Status, long AmountCents, string ProviderRef, DateTimeOffset CreatedAt);

public record ShipmentDto(string Carrier, string Status, string? TrackingNumber, DateTimeOffset CreatedAt);

public record AdminSummaryDto(long OrdersLast24h, long RevenueCentsLast24h, long AnalyticsEventsLast24h);

public record AnalyticsSummaryRemoteDto(long EventsLast24h);
