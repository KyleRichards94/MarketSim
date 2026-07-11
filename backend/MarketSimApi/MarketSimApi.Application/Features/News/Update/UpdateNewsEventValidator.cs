using FluentValidation;

namespace MarketSimApi.Application.Features.News.Update;

public sealed class UpdateNewsEventValidator : AbstractValidator<UpdateNewsEventInputPort>
{
    #region - - - Constructors - - -

    public UpdateNewsEventValidator()
    {
        RuleFor(x => x.ID).NotEmpty();
        RuleFor(x => x.Sector).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Headline).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Details).NotEmpty();
        RuleFor(x => x.Forecasts).NotEmpty();
        RuleFor(x => x.ExpertOpinions).NotEmpty();
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Magnitude).GreaterThan(0m).LessThanOrEqualTo(1m);
        RuleFor(x => x.DurationSeconds).GreaterThan(0);
        RuleFor(x => x.FlowOn).NotNull();
    }

    #endregion
}
