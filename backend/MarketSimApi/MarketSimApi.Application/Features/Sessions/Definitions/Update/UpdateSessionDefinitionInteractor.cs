using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Update;

public sealed class UpdateSessionDefinitionInteractor(ISessionDefinitionRepository sessionDefinitions) : IRequestHandler<UpdateSessionDefinitionInputPort, Result>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    private static readonly Error NameTaken =
        Error.Conflict("session_definition.name_taken", "A game-type with that name already exists.");

    // Once a definition is published its BaselineDigest is a fairness contract with every score on
    // its leaderboard. Editing a fingerprinted input (the market itself) would silently invalidate
    // that contract, so a published game-type is immutable in those fields — the market forks a new
    // version instead. Cosmetic/pacing fields (name, description, tick rate) stay editable.
    private static readonly Error PublishedImmutable =
        Error.Conflict(
            "session_definition.published_immutable",
            "This game-type is published; its market inputs are locked. Only the name, description, and tick-rate pacing can change — create a new game-type to alter the market.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(UpdateSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetForUpdateAsync(request.ID, cancellationToken);

        if (_Definition is null)
            return Result.Failure(NotFound);

        if (await this.SessionDefinitions.NameExistsAsync(request.Name, request.ID, cancellationToken))
            return Result.Failure(NameTaken);

        var _RequestedUniverseJson = request.UniverseSymbols is { Count: > 0 }
            ? JsonSerializer.Serialize(request.UniverseSymbols)
            : null;

        // A published game-type (BaselineDigest set) locks its market inputs; reject any change to
        // a fingerprinted field, but still allow cosmetic/pacing edits below.
        if (_Definition.BaselineDigest is not null && MarketInputsChanged(_Definition, request, _RequestedUniverseJson))
            return Result.Failure(PublishedImmutable);

        _Definition.Name = request.Name;
        _Definition.Description = request.Description;
        _Definition.SeedPolicy = request.SeedPolicy;
        _Definition.FixedSeed = request.SeedPolicy == SeedPolicy.Fixed ? request.FixedSeed : null;
        _Definition.SimSpanPerTickSeconds = request.SimSpanPerTickSeconds;

        // Player-layer knobs: never fingerprinted, so they stay editable even after publish.
        _Definition.StartingCash = request.StartingCash;
        _Definition.MaxTradesPerRun = request.MaxTradesPerRun;
        _Definition.TickRatePolicy = request.TickRatePolicy;
        _Definition.TickRateMs = request.TickRateMs;
        _Definition.DurationPolicy = request.DurationPolicy;
        _Definition.TickBudget = request.DurationPolicy == DurationPolicy.TickBudget ? request.TickBudget : null;
        _Definition.SimStartTime = request.SimStartTime;
        _Definition.UniverseSymbolsJson = _RequestedUniverseJson;
        _Definition.NewsMode = request.NewsMode;
        _Definition.NewsSpawnIntervalTicks = request.NewsMode == NewsMode.OpenRandom ? request.NewsSpawnIntervalTicks : null;

        await this.SessionDefinitions.UpdateAsync(_Definition, cancellationToken);

        return Result.Success();
    }

    // The fingerprinted inputs — the ones folded into the baseline digest. Tick RATE and
    // name/description are deliberately excluded: they are pacing/presentation, never the market.
    private static bool MarketInputsChanged(Domain.Entities.SessionDefinition current, UpdateSessionDefinitionInputPort request, string? requestedUniverseJson)
        => current.SeedPolicy != request.SeedPolicy
        || (request.SeedPolicy == SeedPolicy.Fixed && current.FixedSeed != request.FixedSeed)
        || current.SimSpanPerTickSeconds != request.SimSpanPerTickSeconds
        || current.DurationPolicy != request.DurationPolicy
        || current.TickBudget != (request.DurationPolicy == DurationPolicy.TickBudget ? request.TickBudget : null)
        || current.SimStartTime != request.SimStartTime
        || current.UniverseSymbolsJson != requestedUniverseJson
        // News ARRIVAL shapes the path — mode + cadence are market inputs.
        || current.NewsMode != request.NewsMode
        || current.NewsSpawnIntervalTicks != (request.NewsMode == NewsMode.OpenRandom ? request.NewsSpawnIntervalTicks : null);

    #endregion
}
