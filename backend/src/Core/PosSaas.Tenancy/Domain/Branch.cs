// A physical location of a company; exactly one live branch per company is the head office. Spec 4.2.
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class Branch : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Short code unique within the company (used in document numbers, e.g. "BR1").</summary>
    public string Code { get; set; } = string.Empty;

    public string? Address { get; set; }
    public string? Phone { get; set; }
    public bool IsHeadOffice { get; set; }
    public BranchStatus Status { get; set; } = BranchStatus.Active;
}
