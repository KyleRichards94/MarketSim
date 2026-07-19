using FluentValidation;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

public sealed class CreateSessionDefinitionValidator : AbstractValidator<CreateSessionDefinitionInputPort>
{
    #region - - - Constructors - - -

    public CreateSessionDefinitionValidator()
    {
        RuleFor(inputPort => inputPort.Name).NotEmpty().MaximumLength(128);
        RuleFor(inputPort => inputPort.Description).NotEmpty().MaximumLength(1024);
        RuleFor(inputPort => inputPort.SeedPolicy).IsInEnum();
        RuleFor(inputPort => inputPort.TickRatePolicy).IsInEnum();
        RuleFor(inputPort => inputPort.DurationPolicy).IsInEnum();
        RuleFor(inputPort => inputPort.StartingCash).InclusiveBetween(SessionDefinitionRules.MinStartingCash, SessionDefinitionRules.MaxStartingCash);
        RuleFor(inputPort => inputPort.MaxTradesPerRun).InclusiveBetween(SessionDefinitionRules.MinTradesPerRun, SessionDefinitionRules.MaxTradesPerRunCeiling);

        RuleFor(inputPort => inputPort.SimSpanPerTickSeconds).GreaterThan(0);

        // Bounds mirror the hub's tick-rate clamp (SessionHub MinTickRateMs/MaxTickRateMs).
        RuleFor(inputPort => inputPort.TickRateMs).InclusiveBetween(SessionDefinitionRules.MinTickRateMs, SessionDefinitionRules.MaxTickRateMs);

        // A fixed-seed game must carry the seed it pins; a tick-budgeted game must carry a budget.
        RuleFor(inputPort => inputPort.FixedSeed).NotNull().When(inputPort => inputPort.SeedPolicy == SeedPolicy.Fixed);
        RuleFor(inputPort => inputPort.TickBudget).NotNull().GreaterThan(0).When(inputPort => inputPort.DurationPolicy == DurationPolicy.TickBudget);

        // News arrival: cadence is optional (null => classic 120) but must be sane when given.
        RuleFor(inputPort => inputPort.NewsMode).IsInEnum();
        RuleFor(inputPort => inputPort.NewsSpawnIntervalTicks)
            .InclusiveBetween(SessionDefinitionRules.MinNewsSpawnIntervalTicks, SessionDefinitionRules.MaxNewsSpawnIntervalTicks)
            .When(inputPort => inputPort.NewsSpawnIntervalTicks is not null);

        // Asset pool: null (full grid) or a distinct, in-bounds list of known ticker codes.
        RuleFor(inputPort => inputPort.UniverseSymbols)
            .Must(SessionDefinitionRules.IsValidUniverse)
            .WithMessage($"Universe must be omitted (full grid) or {SessionDefinitionRules.MinUniverseSymbols}-{SessionDefinitionRules.MaxUniverseSymbols} distinct, known ticker codes.");
    }

    #endregion
}
