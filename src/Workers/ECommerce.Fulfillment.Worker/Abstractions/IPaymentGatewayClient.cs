using ECommerce.Domain.Enums;

namespace ECommerce.Fulfillment.Worker.Abstractions;

public record PaymentCaptureRequest(
    Guid OrderId,
    PaymentProvider Provider,
    long AmountCents,
    string Currency,
    string ProviderPaymentMethodRef,
    string IdempotencyKey);

public record PaymentCaptureResult(bool Success, string ProviderRef, string? ErrorCode);

public interface IPaymentGatewayClient
{
    Task<PaymentCaptureResult> CaptureAsync(PaymentCaptureRequest request, CancellationToken cancellationToken = default);
}
