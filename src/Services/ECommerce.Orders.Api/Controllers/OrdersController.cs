using System.Security.Claims;
using ECommerce.Orders.Api.Models;
using ECommerce.Orders.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Orders.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrdersController(OrderCheckoutService checkout) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<OrderCreatedResponse>> Create(
        [FromBody] CreateOrderDto body,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        try
        {
            var result = await checkout.CreateIfNotExistsAsync(userId, body, idempotencyKey, cancellationToken);
            return result is null ? BadRequest() : Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailDto>> Get(Guid id, CancellationToken cancellationToken)
    {
        var dto = await checkout.GetOrderForUserAsync(GetUserId(), id, cancellationToken);
        return dto is null ? NotFound() : Ok(dto);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDetailDto>>> List(CancellationToken cancellationToken)
    {
        return Ok(await checkout.ListForUserAsync(GetUserId(), cancellationToken));
    }

    private Guid GetUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (sub is null || !Guid.TryParse(sub, out var id))
            throw new InvalidOperationException("Missing user id claim.");
        return id;
    }
}
