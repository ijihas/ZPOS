namespace PosSaas.SharedKernel.Search;

public sealed record SearchRecordResponse(
    Guid Id,
    string Name,
    string Description,
    string Module,
    string Breadcrumb,
    string Route,
    string Icon);

public sealed record SearchPageResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    bool HasMore);
