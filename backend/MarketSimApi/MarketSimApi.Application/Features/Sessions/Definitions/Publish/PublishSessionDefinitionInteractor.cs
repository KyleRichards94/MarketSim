using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;
using MediatR;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

public sealed class PublishSessionDefinitionInteractor(
    ISessionDefinitionRepository sessionDefinitions,
    INewsEventRepository newsEvents) : IRequestHandler<PublishSessionDefinitionInputPort, Result<ScenarioFingerprintResponse>>
{
    #region - - - Fields - - -

    private readonly ISessionDefinitionRepository SessionDefinitions = sessionDefinitions;
    private readonly INewsEventRepository NewsEvents = newsEvents;

    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    // A fixed-seed game is only verifiable if its market reproduces exactly: that needs a pinned
    // sim-clock epoch (the tick stream stamps sim time) and a bounded tick budget (what the digest
    // covers). Without them there is no honest baseline to pin.
    private static readonly Error NotFingerprintable =
        Error.Validation(
            "session_definition.not_publishable",
            "A fixed-seed game must pin a sim start time and a tick budget before it can be published.");

    #endregion

    #region - - - Methods - - -

    public async Task<Result<ScenarioFingerprintResponse>> Handle(PublishSessionDefinitionInputPort request, CancellationToken cancellationToken)
    {
        var _Definition = await this.SessionDefinitions.GetForUpdateAsync(request.ID, cancellationToken);
        if (_Definition is null)
            return NotFound;

        var _IsFixed = _Definition.SeedPolicy == SeedPolicy.Fixed;
        if (_IsFixed && !(_Definition.SimStartTime.HasValue && _Definition is { DurationPolicy: DurationPolicy.TickBudget, TickBudget: > 0 }))
            return NotFingerprintable;

        var _Seed = DefinitionScenario.ResolveSeed(_Definition);
        var _Fingerprint = await DefinitionScenario.ComputeAsync(_Definition, _Seed, computeDigest: _IsFixed, this.NewsEvents, cancellationToken);

        // Only a fixed-seed baseline has fingerprints to pin; a random-per-run game has no fixed
        // market, so publish just confirms it (the opening tape is a representative sample).
        var _Persisted = false;
        if (_IsFixed && _Fingerprint.BaselineDigest is not null)
        {
            _Definition.CatalogueHash = _Fingerprint.CatalogueHash;
            _Definition.BaselineDigest = _Fingerprint.BaselineDigest;
            await this.SessionDefinitions.UpdateAsync(_Definition, cancellationToken);
            _Persisted = true;
        }

        return new ScenarioFingerprintResponse(
            _Definition.ID,
            _Persisted,
            _Seed,
            _Persisted ? _Fingerprint.CatalogueHash : null,
            _Fingerprint.BaselineDigest,
            _Fingerprint.OpeningTape.Select(quote => new OpeningQuoteDto(quote.Symbol, quote.Sector, quote.LastPrice)).ToList());
    }

    #endregion
}
