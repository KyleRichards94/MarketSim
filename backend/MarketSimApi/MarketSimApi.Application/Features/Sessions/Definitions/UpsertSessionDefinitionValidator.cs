using FluentValidation;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions;

// Shared create/update rules for the authoring payload. Create/Update ports compose this.
public sealed class UpsertSessionDefinitionValidator : AbstractValidator<UpsertSessionDefinition>
{
    public UpsertSessionDefinitionValidator()
    {
        RuleFor(inputPort => inputPort.Name).NotEmpty().MaximumLength(128);
        RuleFor(inputPort => inputPort.Description).NotEmpty().MaximumLength(1024);
        RuleFor(inputPort => inputPort.SeedPolicy).IsInEnum();
        RuleFor(inputPort => inputPort.TickRatePolicy).IsInEnum();
        RuleFor(inputPort => inputPort.DurationPolicy).IsInEnum();
        RuleFor(inputPort => inputPort.StartingCash).InclusiveBetween(SessionDefinitionRules.MinStartingCash, SessionDefinitionRules.MaxStartingCash);
        RuleFor(inputPort => inputPort.MaxTradesPerRun).InclusiveBetween(SessionDefinitionRules.MinTradesPerRun, SessionDefinitionRules.MaxTradesPerRunCeiling);

        RuleFor(inputPort => inputPort.SimSpanPerTickSeconds).GreaterThan(0);

        // Bounds mirror the hub's tick-rate clamp (SessionDefinitionRules / SessionHost).
        RuleFor(inputPort => inputPort.TickRateMs).InclusiveBetween(SessionDefinitionRules.MinTickRateMs, SessionDefinitionRules.MaxTickRateMs);

        RuleFor(inputPort => inputPort.FixedSeed).NotNull().When(inputPort => inputPort.SeedPolicy == SeedPolicy.Fixed);
        RuleFor(inputPort => inputPort.TickBudget).NotNull().GreaterThan(0).When(inputPort => inputPort.DurationPolicy == DurationPolicy.TickBudget);

        RuleFor(inputPort => inputPort.NewsMode).IsInEnum();
        RuleFor(inputPort => inputPort.NewsSpawnIntervalTicks)
            .InclusiveBetween(SessionDefinitionRules.MinNewsSpawnIntervalTicks, SessionDefinitionRules.MaxNewsSpawnIntervalTicks)
            .When(inputPort => inputPort.NewsSpawnIntervalTicks is not null);

        RuleFor(inputPort => inputPort.TicksPerTurn).NotNull()
            .InclusiveBetween(SessionDefinitionRules.MinTicksPerTurn, SessionDefinitionRules.MaxTicksPerTurn)
            .When(inputPort => inputPort.NewsMode == NewsMode.TurnBased);
        RuleFor(inputPort => inputPort.StoriesPerWave).NotNull()
            .InclusiveBetween(SessionDefinitionRules.MinStoriesPerWave, SessionDefinitionRules.MaxStoriesPerWave)
            .When(inputPort => inputPort.NewsMode == NewsMode.TurnBased);
        RuleFor(inputPort => inputPort.ActionWindowMode).NotNull().IsInEnum()
            .When(inputPort => inputPort.NewsMode == NewsMode.TurnBased);
        RuleFor(inputPort => inputPort.ActionWindowSeconds).NotNull()
            .InclusiveBetween(SessionDefinitionRules.MinActionWindowSeconds, SessionDefinitionRules.MaxActionWindowSeconds)
            .When(inputPort => inputPort.NewsMode == NewsMode.TurnBased
                && inputPort.ActionWindowMode == ActionWindowMode.Timed);

        RuleFor(inputPort => inputPort.UniverseSymbols)
            .Must(SessionDefinitionRules.IsValidUniverse)
            .WithMessage($"Universe must be omitted (full grid) or {SessionDefinitionRules.MinUniverseSymbols}-{SessionDefinitionRules.MaxUniverseSymbols} distinct, known ticker codes.");
    }
}
