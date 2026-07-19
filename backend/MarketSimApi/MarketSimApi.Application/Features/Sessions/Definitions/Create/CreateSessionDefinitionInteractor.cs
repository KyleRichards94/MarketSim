using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Create;

public sealed class CreateSessionDefinitionInteractor(ISessionDefinitionRepository sessionDefinitions) : IRequestHandler<CreateSessionDefinitionInputPort, Result<Guid>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    private static readonly Error NameTaken =
        Error.Conflict("session_definition.name_taken", "A game-type with that name already exists.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<Guid>> Handle(CreateSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        if (await this.SessionDefinitions.NameExistsAsync(request.Name, null, cancellationToken))
            return NameTaken;

        var _Definition = new SessionDefinition
        {
            ID = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            SeedPolicy = request.SeedPolicy,
            FixedSeed = request.SeedPolicy == SeedPolicy.Fixed ? request.FixedSeed : null,
            SimSpanPerTickSeconds = request.SimSpanPerTickSeconds,
            TickRatePolicy = request.TickRatePolicy,
            StartingCash = request.StartingCash,
            TickRateMs = request.TickRateMs,
            MaxTradesPerRun = request.MaxTradesPerRun,
            DurationPolicy = request.DurationPolicy,
            TickBudget = request.DurationPolicy == DurationPolicy.TickBudget ? request.TickBudget : null,
            SimStartTime = request.SimStartTime,

            // Persist the asset pool as JSON; null/empty => full static grid.
            UniverseSymbolsJson = request.UniverseSymbols is { Count: > 0 }
                ? JsonSerializer.Serialize(request.UniverseSymbols)
                : null,

            // News arrival: the cadence only means anything on the continuous tape.
            NewsMode = request.NewsMode,
            NewsSpawnIntervalTicks = request.NewsMode == NewsMode.OpenRandom ? request.NewsSpawnIntervalTicks : null,
        };

        await this.SessionDefinitions.CreateAsync(_Definition, cancellationToken);

        return _Definition.ID;
    }

    #endregion
}
