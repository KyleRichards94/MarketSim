namespace MarketSimApi.Application.Common;

/// <summary>
/// A failure: its classification (<see cref="ErrorType"/>), a short machine-readable
/// Code the frontend can switch on, a human-readable Message, and optional field-level
/// Details (FluentValidation messages) for the unified ProblemDetails <c>errors</c> array.
/// </summary>
public sealed record Error(ErrorType Type, string Code, string Message, IReadOnlyList<string>? Details = null)
{
    #region - - - Methods - - -

    public static Error Validation(string code, string message, IReadOnlyList<string>? details = null)
        => new(ErrorType.Validation, code, message, details);

    public static Error Unauthorized(string code, string message) => new(ErrorType.Unauthorized, code, message);
    public static Error Forbidden(string code, string message) => new(ErrorType.Forbidden, code, message);
    public static Error NotFound(string code, string message) => new(ErrorType.NotFound, code, message);
    public static Error Conflict(string code, string message) => new(ErrorType.Conflict, code, message);
    public static Error Unexpected(string code, string message) => new(ErrorType.Unexpected, code, message);

    #endregion
}
