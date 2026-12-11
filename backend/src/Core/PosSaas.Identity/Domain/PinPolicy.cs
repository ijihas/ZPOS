// POS PIN rules (spec 4.4): exactly 4 digits; 5 wrong attempts lock the PIN for 15 minutes.
namespace PosSaas.Identity.Domain;

public enum PinCheck
{
    Success,
    Wrong,
    LockedOut,
    NotSet,
}

public static class PinPolicy
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public static bool IsValidFormat(string? pin) => pin is { Length: 4 } && pin.All(char.IsAsciiDigit);

    public static bool IsLocked(UserCompanyMembership m, DateTime now) => m.PinLockedUntil is { } until && until > now;

    /// <summary>Applies one attempt to the membership's counters. <paramref name="pinMatches"/> is ignored while locked.</summary>
    public static PinCheck Register(UserCompanyMembership m, bool pinMatches, DateTime now)
    {
        if (m.PinHash is null) return PinCheck.NotSet;
        if (IsLocked(m, now)) return PinCheck.LockedOut;

        if (pinMatches)
        {
            m.PinFailedAttempts = 0;
            m.PinLockedUntil = null;
            return PinCheck.Success;
        }

        m.PinFailedAttempts++;
        if (m.PinFailedAttempts < MaxFailedAttempts) return PinCheck.Wrong;

        m.PinFailedAttempts = 0;
        m.PinLockedUntil = now + LockoutDuration;
        return PinCheck.LockedOut;
    }

    /// <summary>Setting a new PIN clears any lockout.</summary>
    public static void Reset(UserCompanyMembership m, string pinHash)
    {
        m.PinHash = pinHash;
        m.PinFailedAttempts = 0;
        m.PinLockedUntil = null;
    }
}
