using FluentValidation;
using MarketSimApi.Application.Common.Validation;
using System.ComponentModel.DataAnnotations;

namespace MarketSimApi.Application.Features.Users.Create
{
    public sealed class CreateUserValidator : AbstractValidator<CreateUserInputPort>
    {

        public CreateUserValidator()
        {
            RuleFor(u => u.UserName)
                .NotEmpty()
                .MaximumLength(256)
                .Matches("^[a-zA-Z0-9]+$")
                    .WithMessage("UserName can only contain letters and digits.");

            RuleFor(x => x.Password)
                .Password();

            RuleFor(x => x.Email).Email();
        }

    }

}
