// Spec 4.1: a password needs at least 8 characters, an uppercase and a lowercase letter, a number and a special character.
namespace PosSaas.Identity.Domain;

public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    /// <summary>The validation codes of every rule the password breaks, in checklist order (empty when it is valid).</summary>
    public static IReadOnlyList<string> Check(string? password)
    {
        var value = password ?? string.Empty;
        var failures = new List<string>();
        if (value.Length < MinLength) failures.Add("validation.password_too_short");
        if (value.Length > MaxLength) failures.Add("validation.too_long");
        if (!value.Any(char.IsUpper)) failures.Add("validation.password_uppercase");
        if (!value.Any(char.IsLower)) failures.Add("validation.password_lowercase");
        if (!value.Any(char.IsDigit)) failures.Add("validation.password_digit");
        if (!value.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c))) failures.Add("validation.password_special");
        return failures;
    }
}

public static class ReferralCodes
{
    /// <summary>Upper-cased code when it has 4–20 letters A–Z or digits; null otherwise.</summary>
    public static string? Normalize(string? value)
    {
        var code = (value ?? string.Empty).Trim().ToUpperInvariant();
        return code.Length is >= 4 and <= 20 && code.All(c => c is >= 'A' and <= 'Z' or >= '0' and <= '9') ? code : null;
    }
}
