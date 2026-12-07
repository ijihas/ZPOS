// Permission keys owned by the "restaurant" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.Restaurant;

public static class RestaurantPermissions
{
    public const string KotCreate = "restaurant.kot.create";
    public const string KotUpdate = "restaurant.kot.update";
    public const string TableManage = "restaurant.table.manage";

    public static readonly IReadOnlyList<string> All = [KotCreate, KotUpdate, TableManage];
}
