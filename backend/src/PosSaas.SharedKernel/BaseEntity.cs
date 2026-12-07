// Base type for every company-owned entity: TenantId (= CompanyId) and IsDeleted drive the global query filter.
namespace PosSaas.SharedKernel;

public abstract class BaseEntity : Entity
{
    /// <summary>The owning company's Id (column kept as TenantId).</summary>
    public Guid TenantId { get; set; }

    /// <summary>The user who created the row; null for system-created rows (seeding, background jobs).</summary>
    public Guid? CreatedByUserId { get; set; }

    /// <summary>Soft delete flag. Removing a BaseEntity sets this instead of deleting the row.</summary>
    public bool IsDeleted { get; set; }
}
