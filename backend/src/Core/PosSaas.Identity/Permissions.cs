// Permission keys owned by the identity module, with their default roles (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Identity;

public static class IdentityPermissions
{
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";

    public static readonly PermissionDefinition[] Definitions =
    [
        new(UsersManage, "users", [SystemRole.Manager]),
        new(RolesManage, "users", []),
    ];
}
