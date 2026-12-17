using MediatR;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Commands.CancelOrder;

public sealed record CancelOrderCommand(Guid CustomerId, Guid OrderId) : IRequest<Result>;
