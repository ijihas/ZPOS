// A person or account that signs in; global (not company-scoped) because one user can belong to many companies. Spec 4.2.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public enum UserStatus
{
    Active,
    Disabled,
}

public sealed class User : Entity
{
    /// <summary>Display name: the business name for an account that signed up, the person's name for staff.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Spec 4.1: the account's business name ("Welcome, {Business Name}"); null for staff created by a company.</summary>
    public string? BusinessName { get; set; }

    /// <summary>Lower-case, unique when present. Owners sign up with an email; it is the only identifier unique by spec.</summary>
    public string? Email { get; set; }

    /// <summary>False until email verification exists (spec 4.1: behind a feature flag for later).</summary>
    public bool EmailVerified { get; set; }

    /// <summary>
    /// Lower-case, unique when present; for staff created without an email (spec 4.3 "username + PIN"). It stays unique
    /// because it is a login name (DECISIONS D-021).
    /// </summary>
    public string? Username { get; set; }

    /// <summary>Dial code such as "+91" for sign-up accounts; null for staff, whose phone is free text.</summary>
    public string? PhoneCountryCode { get; set; }

    /// <summary>National number (digits only) for sign-up accounts; free text for staff.</summary>
    public string? Phone { get; set; }

    public string? WhatsAppCountryCode { get; set; }
    public string? WhatsAppNumber { get; set; }

    /// <summary>Optional referral code entered at sign-up (format-checked only; no rewards yet).</summary>
    public string? ReferralCode { get; set; }

    /// <summary>Null for PIN-only staff, who can only switch in on a POS device.</summary>
    public string? PasswordHash { get; set; }

    public string PreferredLanguage { get; set; } = "en";
    public bool IsPlatformAdmin { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
}
