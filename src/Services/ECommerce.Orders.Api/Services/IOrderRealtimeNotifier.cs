using ECommerce.Domain.Enums;

namespace ECommerce.Orders.Api.Services;

public interface IOrderRealtimeNotifier
{
    Task NotifyOrderStatusAsync(Guid orderId, OrderStatus status, CancellationToken cancellationToken = default);
}
