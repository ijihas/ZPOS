// A permission key granted to a company-scoped role; "*" (Owner) grants everything.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class RolePermission : BaseEntity
{
    public Guid RoleId { get; set; }
    public string Permission { get; set; } = string.Empty;
}
