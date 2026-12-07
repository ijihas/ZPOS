// Placeholder entity: A shop customer (CRM record).
using PosSaas.SharedKernel;

namespace PosSaas.Customers.Domain;

public sealed class Customer : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
}
