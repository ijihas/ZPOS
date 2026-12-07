// Maps Result/Error to HTTP results so endpoints stay thin (spec 3.10). Problem bodies carry the error code.
using Microsoft.AspNetCore.Http;

namespace PosSaas.SharedKernel.Http;

public static class ResultHttpExtensions
{
    public static IResult ToProblem(this Error error)
    {
        var extensions = new Dictionary<string, object?> { ["code"] = error.Code };
        if (error.Args is { Count: > 0 }) extensions["args"] = error.Args;

        if (error.Type == ErrorType.Validation && error.Fields is not null)
        {
            return TypedResults.ValidationProblem(
                error.Fields.ToDictionary(f => f.Key, f => f.Value), title: error.Message, extensions: extensions);
        }

        return TypedResults.Problem(statusCode: StatusFor(error.Type), title: error.Message, extensions: extensions);
    }

    public static IResult ToHttp(this Result result) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();

    public static IResult ToHttp<T>(this Result<T> result) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();

    public static IResult ToCreated<T>(this Result<T> result, Func<T, string> location) =>
        result.IsSuccess ? TypedResults.Created(location(result.Value), result.Value) : result.Error.ToProblem();

    public static int StatusFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
        _ => StatusCodes.Status409Conflict,
    };
}
