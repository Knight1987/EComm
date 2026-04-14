using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Orders.Api.Data;
using ECommerce.Orders.Api.Infrastructure;
using ECommerce.Orders.Api.Models;
using ECommerce.Orders.Api.Options;
using ECommerce.Orders.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Orders.Api.Controllers;

[ApiController]
[Route("internal/v1/fulfillment")]
[DisableRateLimiting]
public class InternalFulfillmentController(
    OrdersDbContext db,
    IOrderRealtimeNotifier notifier,
    IOptions<OrdersInternalOptions> internalOptions) : ControllerBase
{
    public const string InternalApiKeyHeader = "X-Internal-Key";

    private bool AuthorizeInternal()
    {
        var key = internalOptions.Value.InternalApiKey;
        if (string.IsNullOrEmpty(key))
            return true;
        return Request.Headers.TryGetValue(InternalApiKeyHeader, out var provided) && provided == key;
    }

    private IActionResult UnauthorizedInternal() => Unauthorized();

    [HttpPost("payment-pending")]
    public async Task<IActionResult> PaymentPending(
        [FromBody] PaymentPendingRequest request,
        CancellationToken cancellationToken)
    {
        if (!AuthorizeInternal())
            return UnauthorizedInternal();

        var order = await db.Orders.Include(o => o.Lines)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return NotFound();

        var lines = order.Lines
            .Select(l => new CatalogReleaseLineDto(l.ProductId, SystemConstants.DefaultWarehouseId, l.Qty))
            .ToList();

        if (order.Status is OrderStatus.Paid or OrderStatus.Fulfillment or OrderStatus.Shipped)
            return NoContent();

        if (order.Status == OrderStatus.Failed)
            return Conflict("Order already failed.");

        if (order.Status == OrderStatus.PaymentPending)
            return Ok(new PaymentPendingResponse(lines));

        if (order.Status != OrderStatus.Created)
            return Conflict($"Unexpected status {order.Status}.");

        await TransitionAsync(order, OrderStatus.PaymentPending, "InternalFulfillment:payment-pending", cancellationToken);
        return Ok(new PaymentPendingResponse(lines));
    }

    [HttpPost("append-payment-and-paid")]
    public async Task<IActionResult> AppendPaymentAndPaid(
        [FromBody] AppendPaymentAndPaidRequest request,
        CancellationToken cancellationToken)
    {
        if (!AuthorizeInternal())
            return UnauthorizedInternal();

        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return NotFound();

        if (await db.Payments.AnyAsync(p => p.IdempotencyKey == request.PaymentIdempotencyKey, cancellationToken))
            return Ok();

        if (order.Status == OrderStatus.Paid)
            return Ok();

        if (order.Status != OrderStatus.PaymentPending)
            return Conflict($"Expected PaymentPending, was {order.Status}.");

        db.Payments.Add(new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Provider = (PaymentProvider)request.PaymentProvider,
            ProviderRef = request.ProviderRef,
            AmountCents = request.AmountCents,
            Status = PaymentStatus.Captured,
            IdempotencyKey = request.PaymentIdempotencyKey,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await TransitionAsync(order, OrderStatus.Paid, "InternalFulfillment:append-payment-and-paid", cancellationToken);
        return Ok();
    }

    [HttpPost("mark-fulfillment")]
    public async Task<IActionResult> MarkFulfillment([FromBody] MarkFulfillmentRequest request,
        CancellationToken cancellationToken)
    {
        if (!AuthorizeInternal())
            return UnauthorizedInternal();

        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return NotFound();

        if (order.Status == OrderStatus.Fulfillment || order.Status == OrderStatus.Shipped)
            return Ok();

        if (order.Status != OrderStatus.Paid)
            return Conflict($"Expected Paid, was {order.Status}.");

        await TransitionAsync(order, OrderStatus.Fulfillment, "InternalFulfillment:mark-fulfillment", cancellationToken);
        return Ok();
    }

    [HttpPost("add-shipment-and-shipped")]
    public async Task<IActionResult> AddShipmentAndShipped([FromBody] AddShipmentAndShippedRequest request,
        CancellationToken cancellationToken)
    {
        if (!AuthorizeInternal())
            return UnauthorizedInternal();

        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return NotFound();

        if (order.Status == OrderStatus.Shipped)
            return Ok();

        if (order.Status != OrderStatus.Fulfillment)
            return Conflict($"Expected Fulfillment, was {order.Status}.");

        db.Shipments.Add(new Shipment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Carrier = (ShipmentCarrier)request.Carrier,
            TrackingNumber = request.TrackingNumber,
            Status = ShipmentStatus.InTransit,
            LabelUrl = request.LabelUrl,
            CreatedAt = DateTimeOffset.UtcNow
        });

        await TransitionAsync(order, OrderStatus.Shipped, "InternalFulfillment:add-shipment-and-shipped",
            cancellationToken);
        return Ok();
    }

    [HttpPost("mark-failed")]
    public async Task<IActionResult> MarkFailed([FromBody] MarkFailedRequest request,
        CancellationToken cancellationToken)
    {
        if (!AuthorizeInternal())
            return UnauthorizedInternal();

        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == request.OrderId, cancellationToken);
        if (order is null)
            return NotFound();

        if (order.Status == OrderStatus.Shipped)
            return Conflict("Cannot fail a shipped order.");

        if (order.Status == OrderStatus.Failed)
            return Ok();

        await TransitionAsync(order, OrderStatus.Failed, "InternalFulfillment:mark-failed:" + request.Reason,
            cancellationToken);
        return Ok();
    }

    private async Task TransitionAsync(Order order, OrderStatus next, string source, CancellationToken ct)
    {
        var from = order.Status;
        order.Status = next;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        db.OrderStatusEvents.Add(new OrderStatusEvent
        {
            OrderId = order.Id,
            FromStatus = from,
            ToStatus = next,
            Source = source,
            OccurredAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await notifier.NotifyOrderStatusAsync(order.Id, next, ct);
    }
}
