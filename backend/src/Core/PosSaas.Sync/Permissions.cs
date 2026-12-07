// Permission keys owned by the "sync" module (granted to roles, checked on endpoints).
namespace PosSaas.Sync;

public static class SyncPermissions
{
    public const string Push = "sync.push";
    public const string Pull = "sync.pull";

    public static readonly IReadOnlyList<string> All = [Push, Pull];
}
