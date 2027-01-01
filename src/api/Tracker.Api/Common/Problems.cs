using Microsoft.AspNetCore.Http.HttpResults;

namespace Tracker.Api.Common;

/// <summary>One problem. The frontend translates the code, see ADR-002.</summary>
public sealed record Problem(string Field, string Code);

public sealed record ErrorResponse(IReadOnlyList<Problem> Errors);

/// <summary>Collects problems, so that a user sees all of them at once.</summary>
public sealed class Checks
{
    private readonly List<Problem> _errors = [];

    public bool Failed => _errors.Count > 0;

    public Checks Require(bool condition, string field, string code)
    {
        if (!condition && !_errors.Exists(e => e.Field == field))
        {
            _errors.Add(new Problem(field, code));
        }

        return this;
    }

    public Checks Text(string? value, string field, int maximum) =>
        Require(!string.IsNullOrWhiteSpace(value), field, "text.required")
            .Require((value?.Length ?? 0) <= maximum, field, "text.tooLong");

    public BadRequest<ErrorResponse> Response() => TypedResults.BadRequest(new ErrorResponse(_errors));
}

public static class Failures
{
    public static NotFound<ErrorResponse> NotFound() => TypedResults.NotFound(Of("request.notFound"));

    public static Conflict<ErrorResponse> Conflict(string code) => TypedResults.Conflict(Of(code));

    public static ErrorResponse Of(string code) => new([new Problem("", code)]);
}
