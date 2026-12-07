// Permission keys owned by the "module-registry" module (granted to roles, checked on endpoints).
namespace PosSaas.ModuleRegistry;

public static class ModuleRegistryPermissions
{
    public const string Install = "module-registry.install";
    public const string Uninstall = "module-registry.uninstall";

    public static readonly IReadOnlyList<string> All = [Install, Uninstall];
}
