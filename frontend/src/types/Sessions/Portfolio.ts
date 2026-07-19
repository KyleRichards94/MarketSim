// Mirrors MarketSimApi.Application.Simulation.Portfolios.PortfolioView, streamed to the
// OWNING user only on the "PortfolioUpdate" hub event after every session frame — the
// account marked-to-market against the prices on screen. tickIndex/simTime pin each frame to
// the session timeline (the same key the server journals PortfolioSnapshot rows under, so a
// replay can line equity up against the seeded market).

export interface PositionView {
    symbol: string;
    quantity: number;
    averageCost: number;
    markPrice: number;
    unrealizedPnL: number;
}

export interface PortfolioView {
    portfolioID: string;
    tickIndex: number;
    simTime: string;
    startingCash: number;
    maxTradesPerRun: number;
    cash: number;
    equity: number;
    realizedPnL: number;
    unrealizedPnL: number;
    positions: PositionView[];
}
