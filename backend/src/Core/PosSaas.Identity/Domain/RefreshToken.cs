// A rotating refresh token (spec 4.4). Only the SHA-256 hash is stored; reuse of a rotated token revokes its family.
using PosSaas.SharedKernel;

namespace PosSaas.Identity.Domain;

public sealed class RefreshToken : Entity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>All tokens of one sign-in session share a family; rotation keeps it, reuse detection revokes it.</summary>
    public Guid FamilyId { get; set; }

    /// <summary>The company/branch the session was in, so a refresh re-issues a company token.</summary>
    public Guid? CompanyId { get; set; }

    public Guid? BranchId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? RevokedReason { get; set; }
    public Guid? ReplacedByTokenId { get; set; }

    /// <summary>False when the user signed in without "Remember me": the cookie then ends with the browser session.</summary>
    public bool Persistent { get; set; } = true;

    public bool IsActive(DateTime now) => RevokedAt is null && ExpiresAt > now;
}
