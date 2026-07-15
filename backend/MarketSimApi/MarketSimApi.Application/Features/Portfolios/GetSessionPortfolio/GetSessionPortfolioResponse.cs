namespace MarketSimApi.Application.Features.Portfolios.GetSessionPortfolio
{
    // The persisted spine of the caller's portfolio in one session. Live equity/positions ride
    // the session stream ("PortfolioUpdate"), not this endpoint.
    public sealed record GetSessionPortfolioResponse(
        Guid PortfolioID,
        Guid SessionID,
        decimal StartingCash,
        decimal Cash,
        decimal RealizedPnL,
        DateTime CreatedAt);
}
