using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TixHub.Application.Common.Interfaces;
using TixHub.Infrastructure.BackgroundJobs;
using TixHub.Infrastructure.Documents;
using TixHub.Infrastructure.Messaging;
using TixHub.Infrastructure.Payment;
using TixHub.Infrastructure.Persistence;
using TixHub.Infrastructure.Security;

namespace TixHub.Infrastructure.DependencyInjection;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // EF Core — SQL Server (can swap to SQLite for local dev)
        services.AddDbContext<TixHubDbContext>(opts =>
            opts.UseSqlServer(
                configuration.GetConnectionString("TixHub"),
                sql => sql.MigrationsAssembly(typeof(TixHubDbContext).Assembly.FullName)));

        services.AddScoped<IApplicationDbContext>(sp =>
            sp.GetRequiredService<TixHubDbContext>());

        // Security
        services.Configure<JwtSettings>(opts =>
        {
            var section = configuration.GetSection("Jwt");
            opts.Secret = section["Secret"] ?? string.Empty;
            opts.Issuer = section["Issuer"] ?? string.Empty;
            opts.Audience = section["Audience"] ?? string.Empty;
            opts.ExpiryMinutes = int.TryParse(section["ExpiryMinutes"], out var m) ? m : 60;
        });
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();

        // Simulators
        services.AddSingleton<IPaymentGateway, PaymentGatewaySimulator>();
        services.AddSingleton<IMessagingProvider, MessagingProviderSimulator>();

        // Documents
        services.AddSingleton<IQrCodeGenerator, QrCodeGenerator>();
        services.AddSingleton<IPdfTicketGenerator, PdfTicketGenerator>();

        // Background jobs
        services.AddHostedService<ReservationExpiryJob>();
        services.AddHostedService<SalesAutoOpenJob>();
        services.AddHostedService<EventReminderJob>();
        services.AddHostedService<WaitlistOfferJob>();

        return services;
    }
}
