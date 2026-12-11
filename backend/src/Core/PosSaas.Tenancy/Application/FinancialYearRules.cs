namespace PosSaas.Tenancy.Application;

public static class FinancialYearRules
{
    public static Dictionary<string, string[]> Validate(FinancialYearRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 64)
            errors["name"] = ["Fiscal year name is required and must be 64 characters or fewer."];
        if (request.StartDate is null) errors["startDate"] = ["Start date is required."];
        if (request.EndDate is null) errors["endDate"] = ["End date is required."];
        if (request.StartDate is { } start && request.EndDate is { } end && start > end)
            errors["endDate"] = ["End date must be on or after the start date."];
        if (request.IsDefault && (!request.IsActive || request.IsClosed))
            errors["isDefault"] = ["A fiscal year must be active and open to be the default."];
        if (request.IsClosed && request.IsActive)
            errors["isActive"] = ["A closed fiscal year cannot be active."];
        return errors;
    }

    public static bool Overlaps(DateOnly start, DateOnly end, DateOnly otherStart, DateOnly otherEnd) =>
        start <= otherEnd && end >= otherStart;
}
