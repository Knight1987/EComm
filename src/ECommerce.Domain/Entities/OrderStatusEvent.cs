using ECommerce.Domain.Enums;

namespace ECommerce.Domain.Entities;

public class OrderStatusEvent
{
    public long Id { get; set; }
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public OrderStatus? FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public string Source { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
}
