// Audit trail for sensitive actions (spec 3.9): staged in the current unit of work and saved with the change.
namespace PosSaas.SharedKernel.Auditing;

public interface IAuditLog
{
    /// <summary>
    /// Stages an audit entry. <paramref name="companyId"/> defaults to the current company; platform-admin actions
    /// pass the affected company. The actor is the current user. Nothing is written until SaveChanges.
    /// </summary>
    void Record(string action, string entityType, Guid? entityId, object? data = null, Guid? companyId = null);
}

/// <summary>Audit action names, "area.verb".</summary>
public static class AuditActions
{
    public const string RolePermissionsChanged = "role.permissions_changed";
    public const string StaffCreated = "staff.created";
    public const string StaffUpdated = "staff.updated";
    public const string StaffDeactivated = "staff.deactivated";
    public const string StaffReactivated = "staff.reactivated";
    public const string StaffPinChanged = "staff.pin_changed";
    public const string PlanChanged = "subscription.plan_changed";
    public const string CompanySuspended = "company.suspended";
    public const string CompanyReactivated = "company.reactivated";
    public const string ModuleEnabled = "module.enabled";
    public const string ModuleDisabled = "module.disabled";
    public const string BranchCreated = "branch.created";
    public const string BranchUpdated = "branch.updated";
    public const string BranchDeleted = "branch.deleted";
    public const string HeadOfficeChanged = "branch.head_office_changed";
}
