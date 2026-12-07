// Adapter implementing the Customers ICrmSync port against the Zoho CRM API (not implemented yet).
using PosSaas.Customers.Application;
using PosSaas.Customers.Domain;

namespace PosSaas.Integrations.ZohoCrm.Application;

internal sealed class ZohoCrmSync : ICrmSync
{
    public string Provider => ZohoCrmModule.ModuleKey;

    public Task UpsertCustomerAsync(Customer customer, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException("Zoho CRM sync is not implemented yet.");
}
