namespace ECommerce.Orders.Api.Models;

public record PaymentPendingRequest(Guid OrderId);

public record CatalogReleaseLineDto(Guid ProductId, Guid WarehouseId, int Qty);

public record PaymentPendingResponse(IReadOnlyList<CatalogReleaseLineDto> CatalogLines);

public record AppendPaymentAndPaidRequest(
    Guid OrderId,
    int PaymentProvider,
    string ProviderRef,
    long AmountCents,
    string PaymentIdempotencyKey);

public record MarkFulfillmentRequest(Guid OrderId);

public record AddShipmentAndShippedRequest(
    Guid OrderId,
    int Carrier,
    string? TrackingNumber,
    string? LabelUrl);

public record MarkFailedRequest(Guid OrderId, string Reason);
