// Permission keys owned by the "crm" module (granted to roles, checked on endpoints).
namespace PosSaas.Modules.Crm;

public static class CrmPermissions
{
    public const string LeadManage = "crm.lead.manage";
    public const string ContactManage = "crm.contact.manage";
    public const string PipelineManage = "crm.pipeline.manage";

    public static readonly IReadOnlyList<string> All = [LeadManage, ContactManage, PipelineManage];
}
