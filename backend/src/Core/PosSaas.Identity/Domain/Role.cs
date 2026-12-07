// A company-scoped role (e.g. Owner, Cashier, Waiter) that groups permissions.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class Role : BaseEntity
{
    public const string OwnerName = "Owner";

    public string Name { get; set; } = string.Empty;

    /// <summary>Built-in roles (like Owner) cannot be deleted.</summary>
    public bool IsSystem { get; set; }
}
