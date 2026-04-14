using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Orders.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WebhooksController(ILogger<WebhooksController> logger) : ControllerBase
{
    [HttpPost("stripe")]
    public IActionResult Stripe([FromHeader(Name = "Stripe-Signature")] string? signature)
    {
        if (string.IsNullOrEmpty(signature))
            logger.LogWarning("Stripe webhook without signature (reject in production).");
        return Ok();
    }

    [HttpPost("paypal")]
    public IActionResult PayPal() => Ok();

    [HttpPost("fedex")]
    public IActionResult FedEx() => Ok();

    [HttpPost("ups")]
    public IActionResult Ups() => Ok();
}
