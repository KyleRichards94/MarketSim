using FluentValidation;
using MarketSimApi.Application.Common.Validation;

namespace MarketSimApi.Application.Features.Users.Update;

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserInputPort>
{
    #region - - - Constructors - - -

    public UpdateUserValidator()
    {
        RuleFor(u => u.ID)
            .NotEmpty();

        RuleFor(u => u.UserName)
            .NotEmpty()
            .MaximumLength(256)
            .Matches("^[a-zA-Z0-9]+$")
                .WithMessage("UserName can only contain letters and digits.");

        RuleFor(u => u.Email)
            .Email();

        RuleFor(u => u.FirstName)
            .MaximumLength(128)
            .When(u => u.FirstName is not null);

        RuleFor(u => u.LastName)
            .MaximumLength(128)
            .When(u => u.LastName is not null);
    }

    #endregion
}
