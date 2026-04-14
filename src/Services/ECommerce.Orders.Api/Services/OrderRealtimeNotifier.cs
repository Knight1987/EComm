using ECommerce.Domain.Enums;
using ECommerce.Orders.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Orders.Api.Services;

public class OrderRealtimeNotifier(IHubContext<OrderStatusHub> hub) : IOrderRealtimeNotifier
{
    public Task NotifyOrderStatusAsync(Guid orderId, OrderStatus status, CancellationToken cancellationToken = default)
    {
        return hub.Clients.Group(OrderStatusHub.OrderGroup(orderId))
            .SendAsync("orderStatusChanged", new { orderId, status = status.ToString() }, cancellationToken);
    }
}
