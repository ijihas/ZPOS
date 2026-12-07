// Permission keys owned by the "gym" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.Gym;

public static class GymPermissions
{
    public const string MemberManage = "gym.member.manage";
    public const string ClassManage = "gym.class.manage";
    public const string SubscriptionSell = "gym.subscription.sell";

    public static readonly IReadOnlyList<string> All = [MemberManage, ClassManage, SubscriptionSell];
}
