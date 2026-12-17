using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace TixHub.Infrastructure.Persistence;

/// <summary>
/// Used by `dotnet ef` CLI during design time (migrations).
/// </summary>
public sealed class TixHubDbContextFactory : IDesignTimeDbContextFactory<TixHubDbContext>
{
    public TixHubDbContext CreateDbContext(string[] args)
    {
        var opts = new DbContextOptionsBuilder<TixHubDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=TixHub_Dev;Trusted_Connection=True;")
            .Options;

        // Null publisher — domain events are not dispatched at design time
        return new TixHubDbContext(opts, new NoOpPublisher());
    }

    private sealed class NoOpPublisher : IPublisher
    {
        public Task Publish(object notification, CancellationToken ct = default) => Task.CompletedTask;
        public Task Publish<TNotification>(TNotification notification, CancellationToken ct = default)
            where TNotification : INotification => Task.CompletedTask;
    }
}
