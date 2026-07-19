using FluentValidation;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Behaviors;

/// <summary>
/// MediatR pipeline behavior: runs FluentValidation validators before the handler.
/// Failures become <see cref="Result"/> / <see cref="Result{T}"/> so HTTP always maps
/// through <c>ToActionResult</c> (one ProblemDetails shape). Non-Result responses still throw.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    #region - - - Fields - - -

    private readonly IEnumerable<IValidator<TRequest>> Validators;

    #endregion

    #region - - - Constructors - - -

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => this.Validators = validators;

    #endregion

    #region - - - Methods - - -

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!this.Validators.Any())
            return await next();

        var _Context = new ValidationContext<TRequest>(request);
        var _Failures = this.Validators
            .Select(validator => validator.Validate(_Context))
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (_Failures.Count == 0)
            return await next();

        var _Messages = _Failures.Select(failure => failure.ErrorMessage).ToList();
        var _Error = Error.Validation(
            "validation.failed",
            "One or more validation errors occurred.",
            _Messages);

        if (TryToResultFailure(_Error, out var _Failed))
            return _Failed!;

        throw new ValidationException(_Failures);
    }

    private static bool TryToResultFailure(Error error, out TResponse? response)
    {
        response = default;

        if (typeof(TResponse) == typeof(Result))
        {
            response = (TResponse)(object)Result.Failure(error);
            return true;
        }

        if (typeof(TResponse).IsGenericType
            && typeof(TResponse).GetGenericTypeDefinition() == typeof(Result<>))
        {
            var _ValueType = typeof(TResponse).GetGenericArguments()[0];
            var _Method = typeof(Result)
                .GetMethods()
                .Single(method => method is { Name: nameof(Result.Failure), IsGenericMethodDefinition: true }
                    && method.GetParameters().Length == 1
                    && method.GetParameters()[0].ParameterType == typeof(Error))
                .MakeGenericMethod(_ValueType);

            response = (TResponse)_Method.Invoke(null, [error])!;
            return true;
        }

        return false;
    }

    #endregion
}
