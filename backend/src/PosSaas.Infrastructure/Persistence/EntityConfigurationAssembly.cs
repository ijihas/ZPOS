// Registers an assembly whose IEntityTypeConfiguration types AppDbContext should apply.
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace PosSaas.Infrastructure.Persistence;

public sealed record EntityConfigurationAssembly(Assembly Assembly);

public static class EntityConfigurationServiceCollectionExtensions
{
    /// <summary>Called by each module's AddServices so its entities become part of the shared model.</summary>
    public static IServiceCollection AddEntityConfigurationsFrom(this IServiceCollection services, Assembly assembly) =>
        services.AddSingleton(new EntityConfigurationAssembly(assembly));
}
