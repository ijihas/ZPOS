// A permission key granted to a company-scoped role; "*" grants everything.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class RolePermission : BaseEntity
{
    public const string All = "*";

    public Guid RoleId { get; set; }
    public string Permission { get; set; } = string.Empty;
}
