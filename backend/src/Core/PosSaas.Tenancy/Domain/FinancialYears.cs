// The financial year a new company starts in: the dates given on the creation screen, or the year containing today
// that begins in the company's financial-year start month.
namespace PosSaas.Tenancy.Domain;

public static class FinancialYears
{
    public static FinancialYear Current(Guid companyId, DateOnly? start, DateOnly? end, int startMonth, DateOnly? today = null)
    {
        var now = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (start is null || end is null)
        {
            var month = startMonth is >= 1 and <= 12 ? startMonth : 1;
            var year = now.Month >= month ? now.Year : now.Year - 1;
            start = new DateOnly(year, month, 1);
            end = start.Value.AddYears(1).AddDays(-1);
        }
        return new FinancialYear
        {
            TenantId = companyId,
            Name = start.Value.Year == end.Value.Year ? $"{start.Value.Year}" : $"{start.Value.Year}-{end.Value.Year}",
            StartDate = start.Value,
            EndDate = end.Value,
            IsDefault = true,
        };
    }
}
