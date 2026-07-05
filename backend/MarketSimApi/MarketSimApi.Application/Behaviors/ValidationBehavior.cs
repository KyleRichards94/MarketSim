using FluentValidation;
using MediatR;

namespace MarketSimApi.Application.Behaviors;

/// <summary>
/// MediatR pipeline behavior: runs all FluentValidation validators registered for the
/// request before the handler executes. If any fail, throws ValidationException and the
/// handler never runs. This is how "every route requires input-port validation" is
/// enforced structurally rather than by convention.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    #region - - - Fields - - -

    private readonly IEnumerable<IValidator<TRequest>> _validators;

    #endregion

    #region - - - Constructors - - -

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        => _validators = validators;

    #endregion

    #region - - - Methods - - -

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);

            var failures = _validators
                .Select(v => v.Validate(context))
                .SelectMany(result => result.Errors)
                .Where(failure => failure is not null)
                .ToList();

            if (failures.Count != 0)
                throw new ValidationException(failures);
        }

        return await next();
    }

    #endregion
}
