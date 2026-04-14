using System.Net;
using ECommerce.Fulfillment.Worker.Abstractions;
using ECommerce.Fulfillment.Worker.Options;
using ECommerce.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ECommerce.Fulfillment.Worker.Services;

public class ResilientShippingGatewayClient(
    IHttpClientFactory httpClientFactory,
    IOptions<ExternalApiOptions> options,
    ILogger<ResilientShippingGatewayClient> logger) : IShippingGatewayClient
{
    private readonly ExternalApiOptions _opt = options.Value;

    public async Task<ShippingLabelResult> CreateLabelAsync(ShippingLabelRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_opt.UseSimulatedProviders)
        {
            logger.LogInformation("Simulated shipping label for order {OrderId}", request.OrderId);
            var tracking = "1Z" + Guid.NewGuid().ToString("N")[..18];
            return new ShippingLabelResult(true, tracking, "https://example.com/label.pdf", null);
        }

        var url = request.Carrier == ShipmentCarrier.FedEx ? _opt.FedExHealthUrl : _opt.UpsHealthUrl;
        var client = httpClientFactory.CreateClient("ShippingCarrier");
        using var response = await client.GetAsync(url, cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
            return new ShippingLabelResult(false, null, null, response.StatusCode.ToString());

        var trackingNumber = "1Z" + Guid.NewGuid().ToString("N")[..18];
        return new ShippingLabelResult(true, trackingNumber, "https://example.com/label.pdf", null);
    }
}
