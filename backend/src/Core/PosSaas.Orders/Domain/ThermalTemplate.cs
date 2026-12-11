using PosSaas.SharedKernel;

namespace PosSaas.Orders.Domain;

public sealed class ThermalTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string TemplateType { get; set; } = string.Empty;
    public int PaperWidthMm { get; set; }
    public string LayoutJson { get; set; } = "{}";
    public int Version { get; set; } = 1;
    public bool IsDefault { get; set; }
    public string Status { get; set; } = "Active";
}
