// The largest discount (percent) the signed-in user may give in the selected company (spec 5.6): set per role,
// the Owner always 100. Sales documents check every line and bill discount against it on the server.
namespace PosSaas.SharedKernel.Pricing;

public interface IUserDiscountLimit
{
    Task<decimal> MaxDiscountPercentAsync(CancellationToken ct = default);
}
