using ECommerce.Catalog.Api.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Catalog.Api.Controllers;

[ApiController]
[Route("api/catalog")]
public class CatalogProductsController(CatalogDbContext db) : ControllerBase
{
    [HttpGet("products")]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> Products(CancellationToken cancellationToken)
    {
        var list = await db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Title)
            .Select(p => new
            {
                p.Id,
                p.Sku,
                p.Title,
                p.Description,
                basePriceCents = p.BasePriceCents,
                p.Currency
            })
            .ToListAsync(cancellationToken);
        return Ok(list);
    }
}
