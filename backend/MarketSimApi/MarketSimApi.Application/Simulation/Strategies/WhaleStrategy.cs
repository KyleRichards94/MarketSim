using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// LIQUIDITY (consumer) — the whale. Sits out almost every tick, then fires one marketable
// order sized against the VISIBLE depth of the opposite side of the book, sweeping several
// levels at once: sudden spikes, gaps, and big prints.
public sealed class WhaleStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // Chance per tick that the whale surfaces. Deliberately NOT scaled by the tick's span —
    // whales pace the wall-clock drama, not the simulated calendar.
    private const double SurfaceProbability = 0.02;

    // The slice of the visible opposite-side depth one sweep consumes.
    private const double MinDepthFraction = 0.5;
    private const double MaxDepthFraction = 1.1;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.RandomNumberGenerator.NextDouble() >= SurfaceProbability)
            return null;

        // Lean with the prevailing pressure so whale prints reinforce the story more often than
        // they fight it, but keep a real chance of an out-of-nowhere counter-sweep.
        var _BuyProbability = Math.Clamp(0.5 + 0.3 * tickContext.DriftPressure, 0.15, 0.85);
        var _SweepSide = this.RandomNumberGenerator.NextDouble() < _BuyProbability ? OrderSide.Buy : OrderSide.Sell;

        var _OppositeDepth = _SweepSide == OrderSide.Buy ? marketView.VisibleAskDepth : marketView.VisibleBidDepth;
        if (_OppositeDepth <= 0)
            return null;

        var _DepthFraction = MinDepthFraction + this.RandomNumberGenerator.NextDouble() * (MaxDepthFraction - MinDepthFraction);
        var _SweepQuantity = Math.Max(1, (int)(_OppositeDepth * _DepthFraction));

        // Reach deep past the touch so the sweep actually clears several levels.
        var _SweepPrice = _SweepSide == OrderSide.Buy
            ? OrderPricing.Round(marketView.LastTradedPrice * 1.05m)
            : OrderPricing.Round(marketView.LastTradedPrice * 0.95m);

        return new OrderIntent(_SweepSide, _SweepPrice, _SweepQuantity);
    }

    #endregion
}
