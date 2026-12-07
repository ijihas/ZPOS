// A company-scoped role (spec 4.3). System roles are seeded per company; Owner holds "*" and cannot be edited.
using PosSaas.SharedKernel;
using PosSaas.SharedKernel.Permissions;

namespace PosSaas.Identity.Domain;

public sealed class Role : BaseEntity
{
    public const string OwnerName = "Owner";

    public string Name { get; set; } = string.Empty;

    /// <summary>Set for the seeded system roles; null for custom roles (later).</summary>
    public SystemRole? SystemRole { get; set; }

    public bool IsSystem => SystemRole is not null;
    public bool IsOwner => SystemRole == PosSaas.SharedKernel.Permissions.SystemRole.Owner;
}
