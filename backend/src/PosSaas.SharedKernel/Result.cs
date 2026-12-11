// Lightweight success/failure result used instead of exceptions for expected outcomes.
namespace PosSaas.SharedKernel;

/// <summary>How a failure maps to HTTP: Validation 400, Unauthorized 401, Forbidden 403, NotFound 404, Conflict/Failure 409.</summary>
public enum ErrorType
{
    Failure,
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    TooManyRequests,
}

/// <summary>
/// An expected failure. <see cref="Code"/> is stable and machine-readable (the API translates it, see
/// errors.{lang}.json); <see cref="Message"/> is the English fallback. <see cref="Fields"/> maps request fields
/// to validation codes such as "validation.required".
/// </summary>
public sealed record Error(
    string Code,
    string Message,
    ErrorType Type = ErrorType.Failure,
    IReadOnlyDictionary<string, string[]>? Fields = null,
    IReadOnlyDictionary<string, object?>? Args = null)
{
    public static readonly Error None = new(string.Empty, string.Empty);

    public static Error Validation(IReadOnlyDictionary<string, string[]> fields) =>
        new("validation.failed", "One or more fields are invalid.", ErrorType.Validation, fields);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message, IReadOnlyDictionary<string, object?>? args = null) =>
        new(code, message, ErrorType.Conflict, Args: args);
    public static Error Forbidden(string code, string message) => new(code, message, ErrorType.Forbidden);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
}

public record Result
{
    protected Result(bool isSuccess, Error error)
    {
        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    public static implicit operator Result(Error error) => Failure(error);
}

public sealed record Result<T> : Result
{
    private readonly T? _value;

    private Result(T? value, bool isSuccess, Error error) : base(isSuccess, error) => _value = value;

    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot read the value of a failed result.");

    public static Result<T> Success(T value) => new(value, true, Error.None);
    public static new Result<T> Failure(Error error) => new(default, false, error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);
}

/// <summary>Collects field validation codes; <see cref="ToError"/> is null when nothing failed.</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _fields = [];

    public ValidationErrors Add(string field, string code)
    {
        if (!_fields.TryGetValue(field, out var codes)) _fields[field] = codes = [];
        codes.Add(code);
        return this;
    }

    public ValidationErrors AddIf(bool condition, string field, string code) => condition ? Add(field, code) : this;

    public bool HasErrors => _fields.Count > 0;

    public Error? ToError() => HasErrors
        ? Error.Validation(_fields.ToDictionary(f => f.Key, f => f.Value.ToArray()))
        : null;
}
