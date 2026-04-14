using ECommerce.Domain.Enums;

namespace ECommerce.Fulfillment.Worker.Abstractions;

public record ShippingLabelRequest(Guid OrderId, ShipmentCarrier Carrier);

public record ShippingLabelResult(
    bool Success,
    string? TrackingNumber,
    string? LabelUrl,
    string? Error);

public interface IShippingGatewayClient
{
    Task<ShippingLabelResult> CreateLabelAsync(ShippingLabelRequest request, CancellationToken cancellationToken = default);
}
