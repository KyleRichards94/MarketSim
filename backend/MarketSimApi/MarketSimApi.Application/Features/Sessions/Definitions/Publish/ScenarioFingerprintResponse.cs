namespace MarketSimApi.Application.Features.Sessions.Definitions.Publish;

// The result of fingerprinting a game-type's baseline — shared by Publish (persisted) and Preview
// (dry-run, not persisted). BaselineDigest/CatalogueHash are null when the definition isn't a
// bounded fixed-seed scenario (there is nothing to pin — only an opening tape to look at).
public sealed record ScenarioFingerprintResponse(
    Guid DefinitionId,
    bool Persisted,
    long ResolvedSeed,
    long? CatalogueHash,
    string? BaselineDigest,
    IReadOnlyList<OpeningQuoteDto> OpeningTape);

public sealed record OpeningQuoteDto(string Symbol, string Sector, decimal LastPrice);
