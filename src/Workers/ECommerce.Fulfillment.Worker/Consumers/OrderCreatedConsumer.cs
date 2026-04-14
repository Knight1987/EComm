using System.Net.Http.Json;
using ECommerce.Contracts.Catalog;
using ECommerce.Contracts.Messaging;
using ECommerce.Domain.Enums;
using ECommerce.Fulfillment.Worker.Abstractions;
using ECommerce.Fulfillment.Worker.Models;
using MassTransit;

namespace ECommerce.Fulfillment.Worker.Consumers;

public class OrderCreatedConsumer(
    IHttpClientFactory httpClientFactory,
    IPaymentGatewayClient payments,
    IShippingGatewayClient shipping,
    ILogger<OrderCreatedConsumer> logger) : IConsumer<OrderCreatedMessage>
{
    public async Task Consume(ConsumeContext<OrderCreatedMessage> context)
    {
        var msg = context.Message;
        var ct = context.CancellationToken;

        var orders = httpClientFactory.CreateClient("OrdersInternal");
        var catalog = httpClientFactory.CreateClient("CatalogInternal");

        using var pendingResp = await orders.PostAsJsonAsync(
            "internal/v1/fulfillment/payment-pending",
            new { orderId = msg.OrderId },
            ct);

        if (pendingResp.StatusCode == System.Net.HttpStatusCode.NoContent)
            return;

        if (pendingResp.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            logger.LogWarning("payment-pending conflict for order {OrderId}.", msg.OrderId);
            return;
        }

        if (!pendingResp.IsSuccessStatusCode)
        {
            logger.LogWarning("payment-pending failed for order {OrderId}: {Status}", msg.OrderId,
                (int)pendingResp.StatusCode);
            return;
        }

        var pending = await pendingResp.Content.ReadFromJsonAsync<PaymentPendingResponse>(cancellationToken: ct);
        if (pending?.CatalogLines is null || pending.CatalogLines.Count == 0)
        {
            logger.LogWarning("payment-pending returned no lines for order {OrderId}.", msg.OrderId);
            return;
        }

        var reserveLines = pending.CatalogLines
            .Select(l => new ReserveLine(l.ProductId, l.Qty, l.WarehouseId))
            .ToList();

        var capture = await payments.CaptureAsync(
            new PaymentCaptureRequest(
                msg.OrderId,
                (PaymentProvider)msg.PaymentProvider,
                msg.TotalCents,
                msg.Currency,
                msg.ProviderPaymentMethodRef,
                msg.PaymentIdempotencyKey),
            ct);

        if (!capture.Success)
        {
            await ReleaseCatalogAsync(catalog, reserveLines, ct);
            await MarkFailedAsync(orders, msg.OrderId, capture.ErrorCode ?? "payment_failed", ct);
            return;
        }

        await orders.PostAsJsonAsync(
            "internal/v1/fulfillment/append-payment-and-paid",
            new
            {
                orderId = msg.OrderId,
                paymentProvider = msg.PaymentProvider,
                providerRef = capture.ProviderRef,
                amountCents = msg.TotalCents,
                paymentIdempotencyKey = msg.PaymentIdempotencyKey
            },
            ct);

        await orders.PostAsJsonAsync(
            "internal/v1/fulfillment/mark-fulfillment",
            new { orderId = msg.OrderId },
            ct);

        var label = await shipping.CreateLabelAsync(
            new ShippingLabelRequest(msg.OrderId, (ShipmentCarrier)msg.PreferredCarrier),
            ct);

        if (!label.Success)
        {
            logger.LogError("Shipping failed for order {OrderId}: {Error}", msg.OrderId, label.Error);
            await MarkFailedAsync(orders, msg.OrderId, label.Error ?? "shipping_failed", ct);
            return;
        }

        await orders.PostAsJsonAsync(
            "internal/v1/fulfillment/add-shipment-and-shipped",
            new
            {
                orderId = msg.OrderId,
                carrier = msg.PreferredCarrier,
                trackingNumber = label.TrackingNumber,
                labelUrl = label.LabelUrl
            },
            ct);

        var commit = new ReleaseInventoryRequest(reserveLines);
        using var commitResp = await catalog.PostAsJsonAsync("/internal/v1/inventory/commit-shipment", commit, ct);
        if (!commitResp.IsSuccessStatusCode)
            logger.LogError("Catalog commit-shipment failed for order {OrderId}: {Status}", msg.OrderId,
                (int)commitResp.StatusCode);
    }

    private static async Task ReleaseCatalogAsync(HttpClient catalog, IReadOnlyList<ReserveLine> lines,
        CancellationToken ct)
    {
        var body = new ReleaseInventoryRequest(lines);
        using var resp = await catalog.PostAsJsonAsync("/internal/v1/inventory/release", body, ct);
        if (!resp.IsSuccessStatusCode)
            return;
    }

    private static async Task MarkFailedAsync(HttpClient orders, Guid orderId, string reason, CancellationToken ct)
    {
        await orders.PostAsJsonAsync(
            "internal/v1/fulfillment/mark-failed",
            new { orderId, reason },
            ct);
    }
}
