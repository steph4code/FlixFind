using Microsoft.AspNetCore.Http.HttpResults;

namespace FlixFind.Api.Common;

/// <summary>
/// What a service hands back to an endpoint: either a value, or field errors that stopped the work.
/// Knows nothing about HTTP; <see cref="ServiceResultExtensions.ToHttpResult{T}"/> turns it into a response.
/// </summary>
public sealed record ServiceResult<T>
{
    private ServiceResult(T? value, Dictionary<string, string[]>? errors)
    {
        Value = value;
        Errors = errors;
    }

    /// <summary>The result when it succeeded; null when it did not.</summary>
    public T? Value { get; }

    /// <summary>Field name to messages when it did not succeed; null when it did.</summary>
    public Dictionary<string, string[]>? Errors { get; }

    public static ServiceResult<T> Ok(T value) => new(value, null);

    public static ServiceResult<T> Invalid(Dictionary<string, string[]> errors) => new(default, errors);

    /// <summary>A single field error.</summary>
    public static ServiceResult<T> Invalid(string field, string message) =>
        Invalid(new Dictionary<string, string[]> { [field] = [message] });
}

public static class ServiceResultExtensions
{
    /// <summary>200 with the value, or a 400 validation problem listing the field errors.</summary>
    public static Results<Ok<T>, ValidationProblem> ToHttpResult<T>(this ServiceResult<T> result) =>
        result.Errors is { } errors
            ? TypedResults.ValidationProblem(errors)
            : TypedResults.Ok(result.Value!);
}
