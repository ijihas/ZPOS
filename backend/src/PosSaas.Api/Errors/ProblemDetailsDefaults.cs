// Adds fields every problem response carries (traceId, instance) and localizes it: the title by error code (or
// HTTP status), and validation field codes into messages, keeping the codes in "fieldCodes" for the client.
using Microsoft.AspNetCore.Http.Features;
using PosSaas.Api.Localization;

namespace PosSaas.Api.Errors;

public static class ProblemDetailsDefaults
{
    public static void Enrich(ProblemDetailsContext context)
    {
        var http = context.HttpContext;
        var problem = context.ProblemDetails;
        problem.Instance ??= $"{http.Request.Method} {http.Request.Path}";
        problem.Extensions["traceId"] = http.Features.Get<IHttpActivityFeature>()?.Activity.Id ?? http.TraceIdentifier;

        var args = problem.Extensions.TryGetValue("args", out var a) ? a as IReadOnlyDictionary<string, object?> : null;
        var code = problem.Extensions.TryGetValue("code", out var c) ? c as string : null;
        var title = (code is null ? null : ErrorLocalizer.Translate(code, args)) ?? ErrorLocalizer.Translate($"http.{problem.Status}");
        if (title is not null)
        {
            problem.Title = title;
        }

        if (problem is HttpValidationProblemDetails validation && validation.Errors.Count > 0)
        {
            problem.Extensions["fieldCodes"] = validation.Errors.ToDictionary(e => e.Key, e => e.Value);
            foreach (var (field, codes) in validation.Errors.ToList())
            {
                validation.Errors[field] = codes.Select(fieldCode => ErrorLocalizer.Translate(fieldCode, args) ?? fieldCode).ToArray();
            }
        }
    }
}
