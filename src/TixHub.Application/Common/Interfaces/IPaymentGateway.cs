namespace TixHub.Application.Common.Interfaces;

public enum PaymentResult { Success, Declined, Error }

public sealed record ChargeRequest(Guid OrderId, Guid CustomerId, decimal Amount);
public sealed record ChargeResponse(PaymentResult Result, string? Reference, string? FailureReason);

public sealed record RefundRequest(Guid OrderId, string OriginalRef, decimal Amount);
public sealed record RefundResponse(PaymentResult Result, string? Reference);

public interface IPaymentGateway
{
    Task<ChargeResponse> ChargeAsync(ChargeRequest request, CancellationToken ct);
    Task<RefundResponse> RefundAsync(RefundRequest request, CancellationToken ct);
}
