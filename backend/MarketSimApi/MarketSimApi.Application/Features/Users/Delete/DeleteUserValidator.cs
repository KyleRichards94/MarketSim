using FluentValidation;

namespace MarketSimApi.Application.Features.Users.Delete
{
    public sealed class DeleteUserValidator : AbstractValidator<DeleteUserInputPort>
    {

        public DeleteUserValidator()
        {
            RuleFor(u => u.ID)
                .NotEmpty();
        }

    }

}
