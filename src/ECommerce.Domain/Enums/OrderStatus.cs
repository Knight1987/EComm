namespace ECommerce.Domain.Enums;

public enum OrderStatus
{
    Created = 0,
    PaymentPending = 1,
    Paid = 2,
    Fulfillment = 3,
    Shipped = 4,
    Cancelled = 5,
    Failed = 6
}
