// A physical location of a company; exactly one branch per company is the head office.
using PosSaas.SharedKernel;

namespace PosSaas.Tenancy.Domain;

public sealed class Branch : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsHeadOffice { get; set; }
}
