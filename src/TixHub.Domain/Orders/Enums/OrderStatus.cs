namespace TixHub.Domain.Orders.Enums;

public enum OrderStatus
{
    PendingPayment = 1,
    Confirmed = 2,
    Cancelled = 3,
    Refunded = 4,
    Expired = 5
}
