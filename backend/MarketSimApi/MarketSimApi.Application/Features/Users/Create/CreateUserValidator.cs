using FluentValidation;
using MarketSimApi.Application.Common.Validation;

namespace MarketSimApi.Application.Features.Users.Create;

public sealed class CreateUserValidator : AbstractValidator<CreateUserInputPort>
{
    #region - - - Constructors - - -

    public CreateUserValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty()
            .MaximumLength(64)
            .Matches("^[a-zA-Z0-9]+$")
                .WithMessage("UserName can only contain letters and digits.");

        RuleFor(x => x.Password)
            .Password();

        RuleFor(x => x.Email).Email();
    }

    #endregion
}
