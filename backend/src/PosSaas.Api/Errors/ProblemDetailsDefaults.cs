// Adds fields every problem response carries: the request trace id and the instance path.
using Microsoft.AspNetCore.Http.Features;

namespace PosSaas.Api.Errors;

public static class ProblemDetailsDefaults
{
    public static void Enrich(ProblemDetailsContext context)
    {
        var http = context.HttpContext;
        context.ProblemDetails.Instance ??= $"{http.Request.Method} {http.Request.Path}";
        context.ProblemDetails.Extensions["traceId"] =
            http.Features.Get<IHttpActivityFeature>()?.Activity.Id ?? http.TraceIdentifier;
    }
}
