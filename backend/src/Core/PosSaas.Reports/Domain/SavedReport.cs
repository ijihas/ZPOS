// Placeholder entity: A report definition a user saved for reuse.
using PosSaas.SharedKernel;

namespace PosSaas.Reports.Domain;

public sealed class SavedReport : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Definition { get; set; } = string.Empty;
}
