// Registers persistence, tenancy, tokens, permission authorization, the audit log, file storage and the outbox worker.
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosSaas.Infrastructure.Auditing;
using PosSaas.Infrastructure.Outbox;
using PosSaas.Infrastructure.Persistence;
using PosSaas.Infrastructure.Security;
using PosSaas.Infrastructure.Storage;
using PosSaas.Infrastructure.Tenancy;
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Auditing;
using PosSaas.SharedKernel.Events;
using PosSaas.SharedKernel.Storage;

namespace PosSaas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Db")
            ?? throw new InvalidOperationException("Connection string 'Db' is not configured.");

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<IEventOutbox, EventOutbox>();

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IAuthorizationHandler, PermissionHandler>();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

        services.AddHostedService<OutboxProcessor>();

        return services;
    }
}
