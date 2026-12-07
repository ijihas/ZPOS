// Permission keys owned by the "identity" module (granted to roles, checked on endpoints).
namespace PosSaas.Identity;

public static class IdentityPermissions
{
    public const string UserManage = "identity.user.manage";
    public const string RoleManage = "identity.role.manage";

    public static readonly IReadOnlyList<string> All = [UserManage, RoleManage];
}
