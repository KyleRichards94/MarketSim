namespace MarketSimApi.Application.Simulation;

// A bot's decision for a single tick: place this order, or do nothing (null).
public sealed record OrderIntent(OrderSide Side, decimal Price, int Quantity);

// The slice of market state a strategy is allowed to see when it decides. Kept small on
// purpose — widen it (spread, recent trades, position, news) as strategies grow.
public sealed record MarketView(decimal LastTradedPrice, decimal? BestBidPrice, decimal? BestAskPrice);

// A pluggable trading behaviour. This is the main extension seam: new bot archetypes
// (momentum, mean-reversion, market-maker, news-reactive, ...) are just new implementations.
// The TickContext carries both the time-scaling and the net directional pressure the strategy
// should lean into.
public interface ITradingStrategy
{
    OrderIntent? Decide(MarketView marketView, TickContext tickContext);
}
