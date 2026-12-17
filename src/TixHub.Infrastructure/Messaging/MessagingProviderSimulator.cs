using Microsoft.Extensions.Logging;
using TixHub.Application.Common.Interfaces;

namespace TixHub.Infrastructure.Messaging;

/// <summary>
/// SRS §2.2: 100ms–3s, 10% failure rate, records every sent message.
/// NFR-6: failure here must not block purchases.
/// </summary>
public sealed class MessagingProviderSimulator(ILogger<MessagingProviderSimulator> logger)
    : IMessagingProvider
{
    private static readonly List<object> _sentMessages = [];
    private static readonly Lock _lock = new();

    public async Task SendEmailAsync(EmailMessage message, CancellationToken ct)
    {
        await Task.Delay(Random.Shared.Next(100, 3001), ct);

        if (Random.Shared.NextDouble() < 0.10)
        {
            logger.LogWarning("Email failed to {To}: {Subject}", message.To, message.Subject);
            throw new InvalidOperationException("Messaging provider transient failure.");
        }

        lock (_lock) { _sentMessages.Add(message); }
        logger.LogInformation("Email sent to {To}: {Subject}", message.To, message.Subject);
    }

    public async Task SendSmsAsync(SmsMessage message, CancellationToken ct)
    {
        await Task.Delay(Random.Shared.Next(100, 3001), ct);

        if (Random.Shared.NextDouble() < 0.10)
        {
            logger.LogWarning("SMS failed to {To}", message.To);
            throw new InvalidOperationException("Messaging provider transient failure.");
        }

        lock (_lock) { _sentMessages.Add(message); }
        logger.LogInformation("SMS sent to {To}", message.To);
    }

    public static IReadOnlyList<object> GetSentMessages()
    {
        lock (_lock) { return _sentMessages.AsReadOnly(); }
    }
}
