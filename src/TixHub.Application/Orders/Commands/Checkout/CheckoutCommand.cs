using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Commands.Checkout;

public sealed record CheckoutCommand(
    Guid CustomerId,
    Guid ReservationId) : IRequest<Result<CheckoutResponse>>;

public sealed record CheckoutResponse(
    Guid OrderId,
    string Status,
    string? FailureReason = null);
