using ECommerce.Catalog.Api.Data;
using ECommerce.Catalog.Api.Infrastructure;
using ECommerce.Catalog.Api.Options;
using ECommerce.Contracts.Catalog;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ECommerce.Catalog.Api.Controllers;

[ApiController]
[Route("internal/v1/inventory")]
public class InternalInventoryController(CatalogDbContext db, IOptions<CatalogOptions> options) : ControllerBase
{
    private readonly CatalogOptions _opt = options.Value;

    private bool Authorize()
    {
        if (string.IsNullOrEmpty(_opt.InternalApiKey))
            return true;
        return Request.Headers.TryGetValue(InternalApiKeyMiddleware.HeaderName, out var k) && k == _opt.InternalApiKey;
    }

    [HttpPost("reserve")]
    public async Task<ActionResult<ReserveInventoryResponse>> Reserve(
        [FromBody] ReserveInventoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!Authorize())
            return Unauthorized();

        if (request.Lines.Count == 0)
            return BadRequest("No lines.");

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var productIds = request.Lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id) && p.IsActive)
            .ToDictionaryAsync(p => p.Id, cancellationToken);
        if (products.Count != productIds.Count)
            return Conflict("Invalid or inactive product.");

        var whIds = request.Lines.Select(l => l.WarehouseId).Distinct().ToList();
        var stocks = await db.InventoryStocks
            .Where(s => productIds.Contains(s.ProductId) && whIds.Contains(s.WarehouseId))
            .ToListAsync(cancellationToken);
        var stockMap = stocks.ToDictionary(s => (s.ProductId, s.WarehouseId));

        foreach (var line in request.Lines)
        {
            if (!stockMap.TryGetValue((line.ProductId, line.WarehouseId), out var st))
                return Conflict($"No stock row for product {line.ProductId}.");
            var available = st.Quantity - st.Reserved;
            if (available < line.Qty)
                return Conflict($"Insufficient stock for {products[line.ProductId].Sku}.");
        }

        foreach (var line in request.Lines)
        {
            stockMap[(line.ProductId, line.WarehouseId)].Reserved += line.Qty;
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        var items = request.Lines.Select(l =>
        {
            var p = products[l.ProductId];
            return new ReservedLineItem(l.ProductId, p.Sku, p.Title, l.Qty, p.BasePriceCents, p.Currency);
        }).ToList();
        var currency = items[0].Currency;
        var total = items.Sum(i => i.UnitPriceCents * i.Qty);
        return Ok(new ReserveInventoryResponse(items, total, currency));
    }

    [HttpPost("release")]
    public async Task<IActionResult> Release([FromBody] ReleaseInventoryRequest request, CancellationToken cancellationToken)
    {
        if (!Authorize())
            return Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var line in request.Lines)
        {
            var st = await db.InventoryStocks.FirstOrDefaultAsync(
                s => s.ProductId == line.ProductId && s.WarehouseId == line.WarehouseId, cancellationToken);
            if (st is null)
                continue;
            st.Reserved -= line.Qty;
            if (st.Reserved < 0)
                st.Reserved = 0;
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("commit-shipment")]
    public async Task<IActionResult> CommitShipment([FromBody] ReleaseInventoryRequest request,
        CancellationToken cancellationToken)
    {
        if (!Authorize())
            return Unauthorized();

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var line in request.Lines)
        {
            var st = await db.InventoryStocks.FirstAsync(
                s => s.ProductId == line.ProductId && s.WarehouseId == line.WarehouseId, cancellationToken);
            st.Reserved -= line.Qty;
            st.Quantity -= line.Qty;
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return Ok();
    }
}
