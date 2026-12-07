// Permission keys owned by the "zoho-crm" module (granted to roles, checked on endpoints).
namespace PosSaas.Integrations.ZohoCrm;

public static class ZohoCrmPermissions
{
    public const string Connect = "zoho-crm.connect";
    public const string Sync = "zoho-crm.sync";

    public static readonly IReadOnlyList<string> All = [Connect, Sync];
}
