namespace MarketSimApi.Application.Simulation;

// An executed match between an aggressing order and a resting order, printed at the
// resting order's price (the aggressor crossed the spread to reach it).
public sealed record Trade(
    decimal Price,
    int Quantity,
    OrderSide AggressorSide,
    long RestingOrderId,
    long AggressorOrderId,
    DateTime ExecutedAt);
