using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ECommerce.Orders.Api.Hubs;

[Authorize]
public class OrderStatusHub : Hub
{
    public static string OrderGroup(Guid orderId) => $"order:{orderId:D}";

    public async Task SubscribeOrder(Guid orderId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, OrderGroup(orderId));
    }

    public async Task UnsubscribeOrder(Guid orderId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, OrderGroup(orderId));
    }
}
