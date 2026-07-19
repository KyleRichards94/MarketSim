using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Common;
using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

// Shared Preview/Publish core: compute fingerprint (+ optional persist of digests).
public static class FingerprintSessionDefinition
{
    private static readonly Error NotFound =
        Error.NotFound("session_definition.not_found", "No session definition exists with the provided ID.");

    // A fixed-seed game is only verifiable if its market reproduces exactly: that needs a pinned
    // sim-clock epoch and a bounded tick budget.
    private static readonly Error NotFingerprintable =
        Error.Validation(
            "session_definition.not_publishable",
            "A fixed-seed game must pin a sim start time and a tick budget before it can be published.");

    public static async Task<Result<ScenarioFingerprintResponse>> ExecuteAsync(
        Guid definitionId,
        bool persist,
        ISessionDefinitionRepository sessionDefinitions,
        INewsEventRepository newsEvents,
        CancellationToken cancellationToken)
    {
        var _Definition = persist
            ? await sessionDefinitions.GetForUpdateAsync(definitionId, cancellationToken)
            : await sessionDefinitions.GetAsync(definitionId, cancellationToken);

        if (_Definition is null)
            return NotFound;

        var _IsFixed = _Definition.SeedPolicy == SeedPolicy.Fixed;
        var _CanDigest = _IsFixed
            && _Definition.SimStartTime.HasValue
            && _Definition is { DurationPolicy: DurationPolicy.TickBudget, TickBudget: > 0 };

        if (persist && _IsFixed && !_CanDigest)
            return NotFingerprintable;

        var _Seed = DefinitionScenario.ResolveSeed(_Definition);
        var _ComputeDigest = persist ? _IsFixed : _CanDigest;
        var _Fingerprint = await DefinitionScenario.ComputeAsync(
            _Definition, _Seed, _ComputeDigest, newsEvents, cancellationToken);

        var _Persisted = false;
        if (persist && _IsFixed && _Fingerprint.BaselineDigest is not null)
        {
            _Definition.CatalogueHash = _Fingerprint.CatalogueHash;
            _Definition.BaselineDigest = _Fingerprint.BaselineDigest;
            await sessionDefinitions.UpdateAsync(_Definition, cancellationToken);
            _Persisted = true;
        }

        return ToResponse(_Definition.ID, persist, _Persisted, _Seed, _Fingerprint);
    }

    private static ScenarioFingerprintResponse ToResponse(
        Guid definitionId,
        bool persist,
        bool persisted,
        long seed,
        Simulation.Determinism.ScenarioFingerprinter.Fingerprint fingerprint)
    {
        // Preview exposes the hash whenever a digest was computed; Publish only after pin.
        long? _CatalogueHash = persist
            ? (persisted ? fingerprint.CatalogueHash : null)
            : (fingerprint.BaselineDigest is null ? null : fingerprint.CatalogueHash);

        return new(
            definitionId,
            persisted,
            seed,
            _CatalogueHash,
            fingerprint.BaselineDigest,
            fingerprint.OpeningTape.Select(quote => new OpeningQuoteDto(quote.Symbol, quote.Sector, quote.LastPrice)).ToList());
    }
}
