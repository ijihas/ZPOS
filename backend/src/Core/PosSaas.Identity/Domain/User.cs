// A person who signs in; global (not company-scoped) because one user can belong to many companies. Spec 4.2.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public enum UserStatus
{
    Active,
    Disabled,
}

public sealed class User : Entity
{
    public string FullName { get; set; } = string.Empty;

    /// <summary>Lower-case, unique when present. Owners sign up with an email.</summary>
    public string? Email { get; set; }

    /// <summary>Lower-case, unique when present; for staff created without an email (spec 4.3 "username + PIN").</summary>
    public string? Username { get; set; }

    public string? Phone { get; set; }

    /// <summary>Null for PIN-only staff, who can only switch in on a POS device.</summary>
    public string? PasswordHash { get; set; }

    public string PreferredLanguage { get; set; } = "en";
    public bool IsPlatformAdmin { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
}
