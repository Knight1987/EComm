using System.Net.Http.Json;
using ECommerce.Contracts.Catalog;
using ECommerce.Contracts.Messaging;
using ECommerce.Domain.Entities;
using ECommerce.Domain.Enums;
using ECommerce.Orders.Api.Data;
using ECommerce.Orders.Api.Infrastructure;
using ECommerce.Orders.Api.Models;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Orders.Api.Services;

public class OrderCheckoutService(
    OrdersDbContext db,
    IPublishEndpoint publish,
    IHttpClientFactory httpClientFactory,
    ILogger<OrderCheckoutService> logger)
{
    private const string CatalogClientName = "CatalogInternal";

    public async Task<OrderCreatedResponse?> CreateIfNotExistsAsync(
        Guid userId,
        CreateOrderDto dto,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (dto.Lines.Count == 0)
            throw new ArgumentException("At least one line is required.", nameof(dto));

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            var existing = await db.Orders.AsNoTracking()
                .FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, cancellationToken);
            if (existing is not null)
                return new OrderCreatedResponse(existing.Id, existing.Status.ToString());
        }

        var reserveRequest = new ReserveInventoryRequest(
            dto.Lines.Select(l => new ReserveLine(l.ProductId, l.Qty, SystemConstants.DefaultWarehouseId)).ToList());

        var client = httpClientFactory.CreateClient(CatalogClientName);
        ReserveInventoryResponse? reserveResponse;
        using (var reserveHttp = await client.PostAsJsonAsync("/internal/v1/inventory/reserve", reserveRequest,
                   cancellationToken))
        {
            if (reserveHttp.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                var err = await reserveHttp.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(err) ? "Inventory reservation failed." : err);
            }

            if (!reserveHttp.IsSuccessStatusCode)
                throw new InvalidOperationException($"Catalog reserve failed: {(int)reserveHttp.StatusCode}");

            reserveResponse = await reserveHttp.Content.ReadFromJsonAsync<ReserveInventoryResponse>(cancellationToken);
            if (reserveResponse is null)
                throw new InvalidOperationException("Invalid catalog reserve response.");
        }

        var orderId = Guid.NewGuid();
        var lines = reserveResponse.Items.Select(i => new OrderLine
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = i.ProductId,
            ProductSku = i.Sku,
            ProductTitle = i.Title,
            Qty = i.Qty,
            UnitPriceCents = i.UnitPriceCents
        }).ToList();

        var paymentIdempotency = $"pay_{orderId:N}";

        var order = new Order
        {
            Id = orderId,
            UserId = userId,
            Status = OrderStatus.Created,
            Currency = reserveResponse.Currency,
            TotalCents = reserveResponse.TotalCents,
            IdempotencyKey = idempotencyKey,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            Lines = lines
        };

        db.Orders.Add(order);
        db.OrderStatusEvents.Add(new OrderStatusEvent
        {
            OrderId = orderId,
            FromStatus = null,
            ToStatus = OrderStatus.Created,
            Source = "OrderCheckoutService",
            OccurredAt = DateTimeOffset.UtcNow
        });

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Order persist failed after catalog reserve; releasing inventory for order {OrderId}", orderId);
            await ReleaseCatalogAsync(client, reserveRequest.Lines, cancellationToken).ConfigureAwait(false);
            throw;
        }

        await publish.Publish(
            new OrderCreatedMessage(
                orderId,
                userId,
                (int)dto.PaymentProvider,
                dto.ProviderPaymentMethodRef,
                paymentIdempotency,
                (int)dto.PreferredCarrier,
                reserveResponse.TotalCents,
                order.Currency),
            cancellationToken);

        return new OrderCreatedResponse(orderId, OrderStatus.Created.ToString());
    }

    private async Task ReleaseCatalogAsync(HttpClient client, IReadOnlyList<ReserveLine> lines,
        CancellationToken cancellationToken)
    {
        var release = new ReleaseInventoryRequest(lines);
        using var resp = await client.PostAsJsonAsync("/internal/v1/inventory/release", release, cancellationToken);
        if (!resp.IsSuccessStatusCode)
            logger.LogWarning("Catalog release returned {Status} after order persist failure.", (int)resp.StatusCode);
    }

    public async Task<OrderDetailDto?> GetOrderForUserAsync(Guid userId, Guid orderId,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders
            .AsNoTracking()
            .Include(o => o.Lines)
            .Include(o => o.Payments)
            .Include(o => o.Shipments)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
            return null;

        return Map(order);
    }

    public async Task<IReadOnlyList<OrderDetailDto>> ListForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var orders = await db.Orders.AsNoTracking()
            .Include(o => o.Lines)
            .Include(o => o.Payments)
            .Include(o => o.Shipments)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Take(50)
            .ToListAsync(cancellationToken);

        return orders.Select(Map).ToList();
    }

    private static OrderDetailDto Map(Order order)
    {
        var lineDtos = order.Lines.Select(l => new OrderLineResponseDto(
            l.ProductId,
            l.ProductSku,
            l.ProductTitle,
            l.Qty,
            l.UnitPriceCents)).ToList();

        var payments = order.Payments.Select(p => new PaymentDto(
            p.Provider.ToString(),
            p.Status.ToString(),
            p.AmountCents,
            p.ProviderRef,
            p.CreatedAt)).ToList();

        var shipments = order.Shipments.Select(s => new ShipmentDto(
            s.Carrier.ToString(),
            s.Status.ToString(),
            s.TrackingNumber,
            s.CreatedAt)).ToList();

        return new OrderDetailDto(
            order.Id,
            order.Status.ToString(),
            order.Currency,
            order.TotalCents,
            order.CreatedAt,
            lineDtos,
            payments,
            shipments);
    }
}
