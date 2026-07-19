using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions;

public sealed class GetSessionDefinitionsInteractor(ISessionDefinitionRepository sessionDefinitions) : IRequestHandler<GetSessionDefinitionsInputPort, Result<GetSessionDefinitionsResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    #endregion

    #region - - - Methods - - -

    public async Task<Result<GetSessionDefinitionsResponse>> Handle(GetSessionDefinitionsInputPort request, CancellationToken cancellationToken)
    {
        var _Definitions = await this.SessionDefinitions.AllAsync(cancellationToken);

        var _Bodies = _Definitions
            .Select(definition => new SessionDefinitionBody(
                definition.ID,
                definition.Name,
                definition.Description,
                definition.SeedPolicy.ToString(),
                definition.TickRatePolicy.ToString(),
                definition.TickRateMs,
                definition.SimSpanPerTickSeconds,
                definition.StartingCash,
                definition.MaxTradesPerRun,
                definition.DurationPolicy.ToString(),
                definition.TickBudget,
                definition.BaselineDigest,
                ParseUniverse(definition.UniverseSymbolsJson),
                definition.BackplateImageRef,
                definition.NewsMode.ToString(),
                definition.NewsSpawnIntervalTicks))
            .ToList();

        return new GetSessionDefinitionsResponse(_Bodies);
    }

    // An empty list is the wire signal for "full static grid" (the stored column is null).
    private static IReadOnlyList<string> ParseUniverse(string? universeSymbolsJson)
        => string.IsNullOrWhiteSpace(universeSymbolsJson)
            ? []
            : JsonSerializer.Deserialize<List<string>>(universeSymbolsJson) ?? [];

    #endregion
}
