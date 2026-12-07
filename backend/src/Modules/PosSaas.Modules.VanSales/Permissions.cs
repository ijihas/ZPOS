// Permission keys owned by the "van-sales" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.VanSales;

public static class VanSalesPermissions
{
    public const string RouteManage = "van-sales.route.manage";
    public const string SaleCreate = "van-sales.sale.create";
    public const string CollectionRecord = "van-sales.collection.record";

    public static readonly IReadOnlyList<string> All = [RouteManage, SaleCreate, CollectionRecord];
}
