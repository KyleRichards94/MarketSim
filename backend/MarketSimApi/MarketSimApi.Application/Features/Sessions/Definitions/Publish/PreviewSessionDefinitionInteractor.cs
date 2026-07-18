using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

public sealed class PreviewSessionDefinitionInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    INewsEventRepository newsEvents) : IRequestHandler<PreviewSessionDefinitionInputPort, Result<ScenarioFingerprintResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly INewsEventRepository NewsEvents = newsEvents;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<ScenarioFingerprintResponse>> Handle(PreviewSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetAsync(request.ID, cancellationToken);
        if (_Definition is null)
            return NotFound;

        var _Seed = DefinitionScenario.ResolveSeed(_Definition);
        // A digest is only meaningful for a bounded, sim-clock-pinned fixed-seed scenario; otherwise
        // the preview is opening-tape only.
        var _CanDigest = _Definition.SeedPolicy == SeedPolicy.Fixed
            && _Definition.SimStartTime.HasValue
            && _Definition is { DurationPolicy: DurationPolicy.TickBudget, TickBudget: > 0 };

        var _Fingerprint = await DefinitionScenario.ComputeAsync(_Definition, _Seed, _CanDigest, this.NewsEvents, cancellationToken);

        return new ScenarioFingerprintResponse(
            _Definition.ID,
            Persisted: false,
            _Seed,
            _Fingerprint.BaselineDigest is null ? null : _Fingerprint.CatalogueHash,
            _Fingerprint.BaselineDigest,
            _Fingerprint.OpeningTape.Select(quote => new OpeningQuoteDto(quote.Symbol, quote.Sector, quote.LastPrice)).ToList());
    }

    #endregion
}
