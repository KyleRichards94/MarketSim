namespace MarketSimApi.Application.Simulation.Portfolios;

// The live portfolio frame streamed to its owning user after every broadcast frame — the
// account marked-to-market against the prices the user is watching. TickIndex/SimTime pin the
// frame to the session timeline, so the client can line equity up against the price charts.
public sealed record PortfolioView(
    Guid PortfolioID,
    long TickIndex,
    DateTime SimTime,
    decimal StartingCash,
    decimal Cash,
    decimal Equity,
    decimal RealizedPnL,
    decimal UnrealizedPnL,
    // The run's trade budget: completed trades so far vs the game-type's cap.
    int TradesUsed,
    int MaxTradesPerRun,
    IReadOnlyList<PositionView> Positions);

// One open position marked at the instrument's last traded price.
public sealed record PositionView(
    string Symbol,
    int Quantity,
    decimal AverageCost,
    decimal MarkPrice,
    decimal UnrealizedPnL);
