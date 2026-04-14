using System.Security.Claims;
using ECommerce.Analytics.Api.Data;
using ECommerce.Analytics.Api.Models;
using ECommerce.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Analytics.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalyticsController(AnalyticsDbContext db) : ControllerBase
{
    [HttpPost("events")]
    [AllowAnonymous]
    public async Task<IActionResult> Ingest([FromBody] AnalyticsIngestDto dto, CancellationToken cancellationToken)
    {
        Guid? userId = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (Guid.TryParse(sub, out var uid))
                userId = uid;
        }

        db.AnalyticsEvents.Add(new AnalyticsEvent
        {
            EventType = dto.EventType,
            SessionId = dto.SessionId,
            UserId = userId,
            Path = dto.Path,
            MetadataJson = dto.MetadataJson,
            OccurredAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        return Accepted();
    }

    [HttpGet("summary")]
    [AllowAnonymous]
    public async Task<ActionResult<AnalyticsSummaryDto>> Summary(CancellationToken cancellationToken)
    {
        var since = DateTimeOffset.UtcNow.AddHours(-24);
        var count = await db.AnalyticsEvents.AsNoTracking().CountAsync(e => e.OccurredAt >= since, cancellationToken);
        return new AnalyticsSummaryDto(count);
    }
}
