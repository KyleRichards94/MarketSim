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

    #endregion

    #region - - - Methods - - -

    public async Task<Result> Handle(UpdateSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetForUpdateAsync(request.ID, cancellationToken);

        if (_Definition is null)
            return Result.Failure(NotFound);

        if (await this.SessionDefinitions.NameExistsAsync(request.Name, request.ID, cancellationToken))
            return Result.Failure(NameTaken);

        _Definition.Name = request.Name;
        _Definition.Description = request.Description;
        _Definition.SeedPolicy = request.SeedPolicy;
        _Definition.FixedSeed = request.SeedPolicy == SeedPolicy.Fixed ? request.FixedSeed : null;
        _Definition.SimSpanPerTickSeconds = request.SimSpanPerTickSeconds;
        _Definition.TickRatePolicy = request.TickRatePolicy;
        _Definition.TickRateMs = request.TickRateMs;
        _Definition.DurationPolicy = request.DurationPolicy;
        _Definition.TickBudget = request.DurationPolicy == DurationPolicy.TickBudget ? request.TickBudget : null;
        _Definition.SimStartTime = request.SimStartTime;
        _Definition.UniverseSymbolsJson = request.UniverseSymbols is { Count: > 0 }
            ? JsonSerializer.Serialize(request.UniverseSymbols)
            : null;

        await this.SessionDefinitions.UpdateAsync(_Definition, cancellationToken);

        return Result.Success();
    }

    #endregion
}
