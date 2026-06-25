using FluentValidation;

namespace MarketSimApi.Application.Features.Auth.Login;

public sealed class LoginValidator : AbstractValidator<LoginInputPort>
{
    public LoginValidator()
    {
        RuleFor(x => x.UserNameOrEmail)
            .NotEmpty()
            .MaximumLength(256);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MaximumLength(256);
    }
}
