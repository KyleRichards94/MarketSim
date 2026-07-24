using MarketSimApi.Application.Abstractions;

namespace MarketSimApi.Application.Features.Portfolios.GetPortfolioHistory;

// The caller's portfolio across every session they have played, newest first.
// Row shape is PortfolioHistoryBody (projected once in the repository).
public sealed record GetPortfolioHistoryResponse(IReadOnlyList<PortfolioHistoryBody> Portfolios);
