using MediatR;
using Microsoft.EntityFrameworkCore;
using TixHub.Application.Common.Interfaces;
using TixHub.Domain.Common.Errors;

namespace TixHub.Application.Orders.Commands.CancelOrder;

public sealed class CancelOrderCommandHandler(
    IApplicationDbContext db,
    IPaymentGateway paymentGateway)
    : IRequestHandler<CancelOrderCommand, Result>
{
    public async Task<Result> Handle(CancelOrderCommand request, CancellationToken ct)
    {
        var order = await db.Orders
            .Include(o => o.Tickets)
            .FirstOrDefaultAsync(o => o.Id == request.OrderId, ct);

        if (order is null) return Result.Failure(Error.NotFound("Order", request.OrderId));
        if (order.CustomerId != request.CustomerId) return Result.Failure(Error.Unauthorized());

        var cancelResult = order.Cancel(DateTime.UtcNow);
        if (cancelResult.IsFailure) return Result.Failure(cancelResult.Error);

        var refundAmount = cancelResult.Value;

        // Idempotent refund: only once per order
        var refund = await paymentGateway.RefundAsync(
            new(order.Id, order.PaymentGatewayRef!, refundAmount), ct);

        await db.SaveChangesAsync(ct);
        return Result.Success();
    }
}
