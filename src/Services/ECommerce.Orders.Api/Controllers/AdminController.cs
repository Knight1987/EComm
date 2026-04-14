using System.Net.Http.Json;
using ECommerce.Orders.Api.Data;
using ECommerce.Orders.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Orders.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController(OrdersDbContext db, IHttpClientFactory httpClientFactory, IConfiguration configuration)
    : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<AdminSummaryDto>> Summary(CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow.AddHours(-24);
        var orders = await db.Orders.AsNoTracking().CountAsync(o => o.CreatedAt >= since, cancellationToken);
        var revenue = await db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= since)
            .SumAsync(o => (long?)o.TotalCents, cancellationToken) ?? 0;

        long events = 0;
        var baseUrl = configuration["Analytics:BaseUrl"]?.TrimEnd('/');
        if (!string.IsNullOrEmpty(baseUrl))
        {
            try
            {
                var client = httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(5);
                var summary = await client.GetFromJsonAsync<AnalyticsSummaryRemoteDto>(
                    $"{baseUrl}/api/analytics/summary", cancellationToken);
                events = summary?.EventsLast24h ?? 0;
            }
            catch
            {
                events = 0;
            }
        }

        return new AdminSummaryDto(orders, revenue, events);
    }
}
