// All permissions contributed by the registered modules, and the default grants per system role (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Identity.Application;

public sealed class PermissionCatalog
{
    public PermissionCatalog(IEnumerable<PermissionSource> sources)
    {
        All = sources.SelectMany(s => s.Permissions)
            .GroupBy(p => p.Key).Select(g => g.First())
            .OrderBy(p => p.Group).ThenBy(p => p.Key)
            .ToList();
        _byKey = All.ToDictionary(p => p.Key);
    }

    private readonly Dictionary<string, PermissionDefinition> _byKey;

    public IReadOnlyList<PermissionDefinition> All { get; }

    public PermissionDefinition? Find(string key) => _byKey.GetValueOrDefault(key);

    /// <summary>Owner gets "*"; other system roles get the permissions that list them as a default role.</summary>
    public IReadOnlyList<string> DefaultsFor(SystemRole role) => role == SystemRole.Owner
        ? [PermissionClaims.All]
        : All.Where(p => !p.OwnerOnly && p.DefaultRoles.Contains(role)).Select(p => p.Key).ToList();
}
