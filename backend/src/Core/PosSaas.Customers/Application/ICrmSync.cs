// Port implemented by CRM integration modules (e.g. Zoho CRM) to push customer changes out.
using PosSaas.Customers.Domain;

namespace PosSaas.Customers.Application;

public interface ICrmSync
{
    /// <summary>Provider key, matching the integration module key (e.g. "zoho-crm").</summary>
    string Provider { get; }

    Task UpsertCustomerAsync(Customer customer, CancellationToken cancellationToken = default);
}
