using FluentValidation;

namespace MarketSimApi.Application.Common.Validation;

public static class PasswordRules
{
    #region - - - Fields - - -

    private const int s_MinLength = 8;
    private const int s_MaxLength = 128;

    #endregion

    #region - - - Methods - - -

    public static IRuleBuilderOptions<T, string> Password<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty()
                .WithMessage("Password is required.")
            .MinimumLength(s_MinLength)
                .WithMessage($"Password must be at least {s_MinLength} characters.")
            .MaximumLength(s_MaxLength)
                .WithMessage($"Password must be at most {s_MaxLength} characters.")
            .Must(ContainLetter)
                .WithMessage("Password must contain at least one letter.")
            .Must(ContainDigit)
                .WithMessage("Password must contain at least one digit.");
    }

    private static bool ContainLetter(string password)
        => password.Any(char.IsLetter);

    private static bool ContainDigit(string password)
        => password.Any(char.IsDigit);

    #endregion
}
