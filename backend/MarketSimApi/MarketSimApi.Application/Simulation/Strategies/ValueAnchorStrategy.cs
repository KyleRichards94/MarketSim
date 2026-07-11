using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// BRAKE — the patient value investor. Compares price to the instrument's fair-value anchor and
// only acts on a real mispricing: buys far below the anchor, sells far above, in size, but
// rarely. The long-run stabiliser — dynamic support under crashes, resistance over manias.
public sealed class ValueAnchorStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // The gap to fair value that counts as a mispricing worth trading.
    private const double MispricingThreshold = 0.05;

    // Patience: value money moves seldom, but in size when it does.
    private const double IdleProbability = 0.6;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.RandomNumberGenerator.NextDouble() < IdleProbability)
            return null;
        if (marketView.AnchorPrice <= 0m)
            return null;

        // Positive gap = price sits below fair value (cheap); negative = above (expensive).
        var _GapToFairValue = (double)((marketView.AnchorPrice - marketView.LastTradedPrice) / marketView.AnchorPrice);
        if (Math.Abs(_GapToFairValue) < MispricingThreshold)
            return null;

        var _Quantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(10, 30), tickContext.VolumeScale);

        return _GapToFairValue > 0
            ? new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _Quantity)
            : new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _Quantity);
    }

    #endregion
}
