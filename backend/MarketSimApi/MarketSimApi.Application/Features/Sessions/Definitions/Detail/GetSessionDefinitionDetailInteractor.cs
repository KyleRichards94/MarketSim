using System.Text.Json;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Detail;

public sealed class GetSessionDefinitionDetailInteractor(ISessionDefinitionRepository sessionDefinitions)
    : IRequestHandler<GetSessionDefinitionDetailInputPort, Result<SessionDefinitionDetailResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<SessionDefinitionDetailResponse>> Handle(GetSessionDefinitionDetailInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetAsync(request.ID, cancellationToken);
        if (_Definition is null)
            return NotFound;

        return new SessionDefinitionDetailResponse(
            _Definition.ID,
            _Definition.Name,
            _Definition.Description,
            _Definition.SeedPolicy.ToString(),
            _Definition.FixedSeed,
            _Definition.SimSpanPerTickSeconds,
            _Definition.StartingCash,
            _Definition.MaxTradesPerRun,
            _Definition.TickRatePolicy.ToString(),
            _Definition.TickRateMs,
            _Definition.DurationPolicy.ToString(),
            _Definition.TickBudget,
            _Definition.SimStartTime,
            ParseUniverse(_Definition.UniverseSymbolsJson),
            _Definition.NewsMode.ToString(),
            _Definition.NewsSpawnIntervalTicks,
            _Definition.BackplateImageRef,
            _Definition.CatalogueHash,
            _Definition.BaselineDigest,
            // Published == carries a pinned baseline; that's what locks its market inputs.
            _Definition.BaselineDigest is not null);
    }

    // An empty list is the wire signal for "full static grid" (the stored column is null).
    private static IReadOnlyList<string> ParseUniverse(string? universeSymbolsJson)
        => string.IsNullOrWhiteSpace(universeSymbolsJson)
            ? []
            : JsonSerializer.Deserialize<List<string>>(universeSymbolsJson) ?? [];

    #endregion
}
