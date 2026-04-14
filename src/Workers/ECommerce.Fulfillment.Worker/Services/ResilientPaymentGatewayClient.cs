using System.Net;
using ECommerce.Fulfillment.Worker.Abstractions;
using ECommerce.Fulfillment.Worker.Options;
using ECommerce.Domain.Enums;
using Microsoft.Extensions.Options;

namespace ECommerce.Fulfillment.Worker.Services;

public class ResilientPaymentGatewayClient(
    IHttpClientFactory httpClientFactory,
    IOptions<ExternalApiOptions> options,
    ILogger<ResilientPaymentGatewayClient> logger) : IPaymentGatewayClient
{
    private readonly ExternalApiOptions _opt = options.Value;

    public async Task<PaymentCaptureResult> CaptureAsync(PaymentCaptureRequest request,
        CancellationToken cancellationToken = default)
    {
        if (_opt.UseSimulatedProviders)
        {
            logger.LogInformation("Simulated payment capture for order {OrderId}", request.OrderId);
            return new PaymentCaptureResult(true, $"sim_pm_{Guid.NewGuid():N}", null);
        }

        var url = request.Provider == PaymentProvider.Stripe ? _opt.StripeHealthUrl : _opt.PayPalHealthUrl;
        var client = httpClientFactory.CreateClient("PaymentProvider");
        using var response = await client.GetAsync(url, cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
            return new PaymentCaptureResult(false, string.Empty, response.StatusCode.ToString());

        return new PaymentCaptureResult(true, $"live_pm_{Guid.NewGuid():N}", null);
    }
}
