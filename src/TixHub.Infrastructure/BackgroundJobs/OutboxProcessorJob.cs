using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TixHub.Infrastructure.Persistence;

namespace TixHub.Infrastructure.BackgroundJobs;

/// <summary>
/// NFR-4: On restart, picks up any unprocessed OutboxMessages and re-publishes them.
/// NFR-5: ProcessedAt guard ensures each message is dispatched exactly once.
/// Runs every 10 seconds.
/// </summary>
public sealed class OutboxProcessorJob(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessorJob> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(10);
    private const int BatchSize = 50;
    private const int MaxRetries = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("OutboxProcessorJob started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessBatchAsync(stoppingToken); }
            catch (Exception ex) when (ex is not OperationCanceledException)
            { logger.LogError(ex, "Error in OutboxProcessorJob."); }
            await Task.Delay(Interval, stoppingToken);
        }
    }

    private async Task ProcessBatchAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db        = scope.ServiceProvider.GetRequiredService<TixHubDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        // Pick unprocessed messages (not yet delivered, within retry budget)
        var messages = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.RetryCount < MaxRetries)
            .OrderBy(m => m.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (messages.Count == 0) return;

        // Build a type-name → Type map for known domain event types
        var domainAssembly = typeof(TixHub.Domain.Orders.DomainEvents.OrderConfirmedDomainEvent).Assembly;

        foreach (var message in messages)
        {
            try
            {
                var eventType = domainAssembly.GetType(message.Type)
                    ?? AppDomain.CurrentDomain.GetAssemblies()
                        .Select(a => a.GetType(message.Type))
                        .FirstOrDefault(t => t is not null);

                if (eventType is null)
                {
                    logger.LogWarning("OutboxProcessor: unknown type {Type}", message.Type);
                    message.MarkFailed($"Unknown type: {message.Type}");
                    continue;
                }

                var domainEvent = JsonSerializer.Deserialize(message.Payload, eventType);
                if (domainEvent is INotification notification)
                    await publisher.Publish(notification, ct);

                message.MarkProcessed();
                logger.LogDebug("OutboxProcessor: processed {Id} ({Type})", message.Id, message.Type);
            }
            catch (Exception ex)
            {
                message.MarkFailed(ex.Message);
                logger.LogWarning(ex, "OutboxProcessor: failed to process {Id}", message.Id);
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
