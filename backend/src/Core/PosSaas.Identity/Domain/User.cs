// A person who signs in; global (not company-scoped) because one user can belong to many companies.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class User : Entity
{
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
