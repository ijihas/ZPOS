// Permission keys owned by the "reports" module (granted to roles, checked on endpoints).
namespace PosSaas.Reports;

public static class ReportsPermissions
{
    public const string View = "reports.view";
    public const string Export = "reports.export";

    public static readonly IReadOnlyList<string> All = [View, Export];
}
