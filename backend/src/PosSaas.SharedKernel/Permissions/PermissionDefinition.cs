// Permissions a module contributes: key, group for the role editor, and which system roles get it by default.
using Microsoft.Extensions.DependencyInjection;

namespace PosSaas.SharedKernel.Permissions;

/// <summary>The system roles seeded for every company (spec 4.3). Owner always holds "*".</summary>
public enum SystemRole
{
    Owner,
    Manager,
    Cashier,
    Waiter,
    Staff,
}

/// <param name="Key">"module.resource.action", e.g. "laundry.order.create".</param>
/// <param name="Group">Module key used to group permissions in the role editor (UI translates it).</param>
/// <param name="DefaultRoles">Non-owner system roles that receive the permission when a company is created.</param>
/// <param name="OwnerOnly">Can never be granted to another role (billing, deleting the company).</param>
public sealed record PermissionDefinition(string Key, string Group, SystemRole[] DefaultRoles, bool OwnerOnly = false);

/// <summary>Registered by each module; Identity merges all sources into the permission catalogue.</summary>
public sealed record PermissionSource(IReadOnlyList<PermissionDefinition> Permissions);

public static class PermissionServiceCollectionExtensions
{
    public static IServiceCollection AddPermissions(this IServiceCollection services, params PermissionDefinition[] permissions) =>
        services.AddSingleton(new PermissionSource(permissions));
}
