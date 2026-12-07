// Links a user to a company with a role; global so a user's companies can be listed across tenants.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class UserCompanyMembership : Entity
{
    public Guid UserId { get; set; }
    public Guid CompanyId { get; set; }
    public Guid RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
