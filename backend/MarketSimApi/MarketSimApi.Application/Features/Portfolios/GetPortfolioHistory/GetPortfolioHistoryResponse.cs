namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory
{
    // The caller's portfolio across every session they have played, newest first — the session
    // history list. LastEquity/LastTickIndex come from the final journaled snapshot (null when
    // the session never recorded one).
    public sealed record GetPortfolioHistoryResponse(IReadOnlyList<PortfolioHistoryBody> Portfolios);

    public sealed record PortfolioHistoryBody(
        Guid PortfolioID,
        Guid SessionID,
        DateTime SessionStartedAt,
        string? DefinitionName,
        decimal StartingCash,
        decimal Cash,
        decimal RealizedPnL,
        decimal? LastEquity,
        long? LastTickIndex,
        DateTime CreatedAt);
}
