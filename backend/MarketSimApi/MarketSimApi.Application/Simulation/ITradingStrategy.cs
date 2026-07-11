namespace MarketSimApi.Application.Simulation;

// A bot's decision for a single tick: place this order, or do nothing (null).
public sealed record OrderIntent(OrderSide Side, decimal Price, int Quantity);

// A compact, strategy-facing view of the news shock currently in force on the instrument.
// RemainingFraction runs 1 → 0 over the shock's life, so a strategy can pile in while it is
// fresh and fade it as it ages.
public sealed record ShockSignal(int DirectionSign, decimal Magnitude, double RemainingFraction);

// The slice of market state a strategy is allowed to see when it decides — the bot anatomy's
// "sees each tick" surface:
// - LastTradedPrice / BestBidPrice / BestAskPrice: the live tape and top of book.
// - AnchorPrice: the instrument's slow-moving fair value (the valuation-anchor guardrail).
// - RecentPrices: rolling last-traded prices, oldest first — momentum and mean-reversion food.
// - BuySellImbalance: recent aggressor volume skew in [-1, 1] (+1 = all buyers) — herd food.
// - VisibleBidDepth / VisibleAskDepth: total resting quantity near the top — whale sizing food.
// - ActiveShock: the live news shock, if any — overreactor food.
public sealed record MarketView(
    decimal LastTradedPrice,
    decimal? BestBidPrice,
    decimal? BestAskPrice,
    decimal AnchorPrice,
    IReadOnlyList<decimal> RecentPrices,
    double BuySellImbalance,
    int VisibleBidDepth,
    int VisibleAskDepth,
    ShockSignal? ActiveShock);

// A pluggable trading behaviour — the extension seam of the whole bot architecture. Archetypes
// (momentum, mean-reversion, market-maker, herd, leveraged, short, whale, news-reactive, ...)
// are just implementations. Strategies MAY hold private state (position, entry price, stop
// level, inventory) — each bot owns its own instance. Determinism contract: all randomness
// comes from the injected IRandomSource and all time from the TickContext; never touch
// Random.Shared or the wall clock.
public interface ITradingStrategy
{
    OrderIntent? Decide(MarketView marketView, TickContext tickContext);
}
