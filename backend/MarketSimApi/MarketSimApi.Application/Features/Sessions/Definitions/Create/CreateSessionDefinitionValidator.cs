using FluentValidation;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

public sealed class CreateSessionDefinitionValidator : AbstractValidator<CreateSessionDefinitionInputPort>
{
    #region - - - Constructors - - -

    public CreateSessionDefinitionValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1024);
        RuleFor(x => x.SeedPolicy).IsInEnum();
        RuleFor(x => x.TickRatePolicy).IsInEnum();
        RuleFor(x => x.DurationPolicy).IsInEnum();

        RuleFor(x => x.SimSpanPerTickSeconds).GreaterThan(0);

        // Bounds mirror the hub's tick-rate clamp (SessionHub MinTickRateMs/MaxTickRateMs).
        RuleFor(x => x.TickRateMs).InclusiveBetween(SessionDefinitionRules.MinTickRateMs, SessionDefinitionRules.MaxTickRateMs);

        // A fixed-seed game must carry the seed it pins; a tick-budgeted game must carry a budget.
        RuleFor(x => x.FixedSeed).NotNull().When(x => x.SeedPolicy == SeedPolicy.Fixed);
        RuleFor(x => x.TickBudget).NotNull().GreaterThan(0).When(x => x.DurationPolicy == DurationPolicy.TickBudget);

        // Asset pool: null (full grid) or a distinct, in-bounds list of known ticker codes.
        RuleFor(x => x.UniverseSymbols)
            .Must(SessionDefinitionRules.IsValidUniverse)
            .WithMessage($"Universe must be omitted (full grid) or {SessionDefinitionRules.MinUniverseSymbols}-{SessionDefinitionRules.MaxUniverseSymbols} distinct, known ticker codes.");
    }

    #endregion
}
