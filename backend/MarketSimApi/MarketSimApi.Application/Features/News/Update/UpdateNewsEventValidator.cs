using FluentValidation;

namespace MarketSimApi.Application.Features.News.Update;

public sealed class UpdateNewsEventValidator : AbstractValidator<UpdateNewsEventInputPort>
{
    public UpdateNewsEventValidator()
    {
        RuleFor(x => x.ID).NotEmpty();
        RuleFor(x => x.Event).SetValidator(new UpsertNewsEventValidator());
    }
}
