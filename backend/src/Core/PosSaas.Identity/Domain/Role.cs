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

    /// <summary>
    /// Largest line or bill discount (percent, 0–100) users with this role may give (spec 5.6). The Owner is always 100.
    /// </summary>
    public decimal MaxDiscountPercent { get; set; }

    public bool IsSystem => SystemRole is not null;

    /// <summary>Default limit per system role: Owner 100, Manager 50, Cashier 10, Waiter 5, Staff 0.</summary>
    public static decimal DefaultMaxDiscount(SystemRole role) => role switch
    {
        PosSaas.SharedKernel.Permissions.SystemRole.Owner => 100m,
        PosSaas.SharedKernel.Permissions.SystemRole.Manager => 50m,
        PosSaas.SharedKernel.Permissions.SystemRole.Cashier => 10m,
        PosSaas.SharedKernel.Permissions.SystemRole.Waiter => 5m,
        _ => 0m,
    };
    public bool IsOwner => SystemRole == PosSaas.SharedKernel.Permissions.SystemRole.Owner;
}
