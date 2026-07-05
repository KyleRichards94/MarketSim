namespace MarketSimApi.Application.Common;

/// <summary>Outcome of a use case with no value — success or a single <see cref="Error"/>.</summary>
public class Result
{
    #region - - - Constructors - - -

    protected Result(bool isSuccess, Error? error)
    {
        // Guard against contradictory states (success + error, or failure + no error).
        if (isSuccess && error is not null)
            throw new InvalidOperationException("A successful result cannot carry an error.");
        if (!isSuccess && error is null)
            throw new InvalidOperationException("A failed result must carry an error.");

        IsSuccess = isSuccess;
        Error = error;
    }

    #endregion

    #region - - - Properties - - -

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    #endregion

    #region - - - Methods - - -

    public static Result<string> Created(string Entity) => $"{Entity} Created, success.";
    public static Result Success() => new(true, null);
    public static Result Failure(Error error) => new(false, error);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);

    #endregion
}

/// <summary>Outcome that carries a value on success.</summary>
public sealed class Result<T> : Result
{
    #region - - - Fields - - -

    private readonly T? m_Value;

    #endregion

    #region - - - Constructors - - -

    private Result(T value) : base(true, null) => m_Value = value;
    private Result(Error error) : base(false, error) => m_Value = default;

    #endregion

    #region - - - Properties - - -

    /// <summary>The value. Throws if accessed on a failed result — check IsSuccess first.</summary>
    public T Value => IsSuccess
        ? m_Value!
        : throw new InvalidOperationException("Cannot access the value of a failed result.");

    #endregion

    #region - - - Methods - - -

    public static Result<T> Success(T value) => new(value);
    public static new Result<T> Failure(Error error) => new(error);

    // Ergonomics: `return response;` or `return Error.Unauthorized(...);` in a handler.
    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(Error error) => new(error);

    #endregion
}
