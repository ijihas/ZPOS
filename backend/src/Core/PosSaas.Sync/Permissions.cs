// Permission keys owned by the "sync" module, with the system roles that get them by default (spec 4.3).
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Sync;

public static class SyncPermissions
{
    public const string Push = "sync.push";
    public const string Pull = "sync.pull";

    private static readonly SystemRole[] Everyone = [SystemRole.Manager, SystemRole.Cashier, SystemRole.Waiter, SystemRole.Staff];

    public static readonly PermissionDefinition[] Definitions = [new(Push, "sync", Everyone), new(Pull, "sync", Everyone)];
}
