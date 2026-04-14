using ECommerce.Domain.Enums;

namespace ECommerce.Domain.Entities;

public class Shipment
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public ShipmentCarrier Carrier { get; set; }
    public string? TrackingNumber { get; set; }
    public ShipmentStatus Status { get; set; }
    public string? LabelUrl { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
