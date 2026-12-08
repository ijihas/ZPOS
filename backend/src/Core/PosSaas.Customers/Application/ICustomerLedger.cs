// Customer credit (khata, spec 5.4): the port modules use to check and read a customer's balance before selling on
// account. Postings (charges, payments against the balance) come from Accounts in Phase 5, which will maintain
// Customer.Balance through this service; until then the balance only changes through those future postings.
using Microsoft.EntityFrameworkCore;
using PosSaas.Customers.Domain;
using PosSaas.Infrastructure.Persistence;
using PosSaas.SharedKernel;

namespace PosSaas.Customers.Application;

/// <param name="Balance">Owed by the customer (positive) or paid in advance (negative).</param>
/// <param name="Available">Credit left before the limit; null when there is no limit.</param>
public sealed record CustomerCredit(Guid CustomerId, decimal Balance, decimal? CreditLimit, decimal? Available);

public interface ICustomerLedger
{
    Task<CustomerCredit?> GetCreditAsync(Guid customerId, CancellationToken ct = default);

    /// <summary>Whether <paramref name="amount"/> more on account stays within the customer's credit limit.</summary>
    Task<Result> CheckCreditAsync(Guid customerId, decimal amount, CancellationToken ct = default);
}

internal sealed class CustomerLedger(AppDbContext db) : ICustomerLedger
{
    public static readonly Error CustomerNotFound = Error.NotFound("customer.not_found", "Customer not found.");

    public static Error OverLimit(decimal available) => Error.Conflict("customer.credit_limit_exceeded",
        "This would take the customer over their credit limit.", new Dictionary<string, object?> { ["available"] = available });

    public async Task<CustomerCredit?> GetCreditAsync(Guid customerId, CancellationToken ct = default) =>
        await db.Set<Customer>().Where(c => c.Id == customerId).Select(c => new { c.Balance, c.CreditLimit }).FirstOrDefaultAsync(ct) is { } c
            ? Credit(customerId, c.Balance, c.CreditLimit)
            : null;

    public async Task<Result> CheckCreditAsync(Guid customerId, decimal amount, CancellationToken ct = default)
    {
        if (await GetCreditAsync(customerId, ct) is not { } credit) return CustomerNotFound;
        return credit.Available is { } available && amount > available ? OverLimit(available) : Result.Success();
    }

    public static CustomerCredit Credit(Guid id, decimal balance, decimal? limit) =>
        new(id, balance, limit, limit is { } l ? Math.Max(0m, l - balance) : null);
}
