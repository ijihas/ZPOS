// Permission keys owned by the module registry, with their default roles (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.ModuleRegistry;

public static class ModuleRegistryPermissions
{
    public const string ModulesManage = "modules.manage";

    public static readonly PermissionDefinition[] Definitions = [new(ModulesManage, "modules", [])];
}
