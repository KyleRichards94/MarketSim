using FluentValidation;

namespace MarketSimApi.Application.Features.News.Create;

public sealed class CreateNewsEventValidator : AbstractValidator<CreateNewsEventInputPort>
{
    public CreateNewsEventValidator()
    {
        RuleFor(x => x.Event).SetValidator(new UpsertNewsEventValidator());
    }
}
