using FluentValidation;

namespace MarketSimApi.Application.Features.Users.Delete;

public sealed class DeleteUserValidator : AbstractValidator<DeleteUserInputPort>
{
    #region - - - Constructors - - -

    public DeleteUserValidator()
    {
        RuleFor(u => u.ID)
            .NotEmpty();
    }

    #endregion
}
