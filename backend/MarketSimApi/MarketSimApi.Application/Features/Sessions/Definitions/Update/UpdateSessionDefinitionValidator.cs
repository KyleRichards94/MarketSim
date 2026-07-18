using FluentValidation;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Update;

public sealed class UpdateSessionDefinitionValidator : AbstractValidator<UpdateSessionDefinitionInputPort>
{
    #region - - - Constructors - - -

    public UpdateSessionDefinitionValidator()
    {
        RuleFor(x => x.ID).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.SeedPolicy).IsInEnum();
        RuleFor(x => x.TickRatePolicy).IsInEnum();
        RuleFor(x => x.DurationPolicy).IsInEnum();

        RuleFor(x => x.SimSpanPerTickSeconds).GreaterThan(0);
        RuleFor(x => x.TickRateMs).InclusiveBetween(SessionDefinitionRules.MinTickRateMs, SessionDefinitionRules.MaxTickRateMs);

        RuleFor(x => x.FixedSeed).NotNull().When(x => x.SeedPolicy == SeedPolicy.Fixed);
        RuleFor(x => x.TickBudget).NotNull().GreaterThan(0).When(x => x.DurationPolicy == DurationPolicy.TickBudget);

        RuleFor(x => x.UniverseSymbols)
            .Must(SessionDefinitionRules.IsValidUniverse)
            .WithMessage($"Universe must be omitted (full grid) or {SessionDefinitionRules.MinUniverseSymbols}-{SessionDefinitionRules.MaxUniverseSymbols} distinct, known ticker codes.");
    }

    #endregion
}
