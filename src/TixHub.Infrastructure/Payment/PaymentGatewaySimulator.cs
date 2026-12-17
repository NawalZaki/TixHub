using Microsoft.Extensions.Logging;
using TixHub.Application.Common.Interfaces;

namespace TixHub.Infrastructure.Payment;

/// <summary>
/// SRS §2.1: 200ms–5s response time, 20% decline rate, 5% timeout, idempotency by OrderId.
/// </summary>
public sealed class PaymentGatewaySimulator(ILogger<PaymentGatewaySimulator> logger)
    : IPaymentGateway
{
    private static readonly Dictionary<Guid, ChargeResponse> _chargeLog = new();
    private static readonly Dictionary<string, RefundResponse> _refundLog = new();
    private static readonly Lock _lock = new();

    public async Task<ChargeResponse> ChargeAsync(ChargeRequest request, CancellationToken ct)
    {
        // Idempotency
        lock (_lock)
        {
            if (_chargeLog.TryGetValue(request.OrderId, out var cached)) return cached;
        }

        var delay = Random.Shared.Next(200, 5001);

        // 5% timeout simulation
        if (Random.Shared.NextDouble() < 0.05)
        {
            await Task.Delay(31_000, ct); // exceeds 30s
            return new ChargeResponse(PaymentResult.Error, null, "Gateway timeout");
        }

        await Task.Delay(delay, ct);

        // 20% failure
        ChargeResponse response;
        if (Random.Shared.NextDouble() < 0.20)
        {
            response = new ChargeResponse(PaymentResult.Declined, null, "Card declined");
            logger.LogWarning("Payment declined for order {OrderId}", request.OrderId);
        }
        else
        {
            var reference = $"PAY-{Guid.NewGuid():N}";
            response = new ChargeResponse(PaymentResult.Success, reference, null);
            logger.LogInformation("Payment success for order {OrderId}, ref {Ref}",
                request.OrderId, reference);
        }

        lock (_lock) { _chargeLog[request.OrderId] = response; }
        return response;
    }

    public async Task<RefundResponse> RefundAsync(RefundRequest request, CancellationToken ct)
    {
        var key = $"{request.OrderId}:{request.OriginalRef}";
        lock (_lock)
        {
            if (_refundLog.TryGetValue(key, out var cached)) return cached;
        }

        await Task.Delay(Random.Shared.Next(200, 5001), ct);
        var reference = $"REF-{Guid.NewGuid():N}";
        var response = new RefundResponse(PaymentResult.Success, reference);
        lock (_lock) { _refundLog[key] = response; }
        logger.LogInformation("Refund issued for order {OrderId}, amount {Amount}",
            request.OrderId, request.Amount);
        return response;
    }
}
