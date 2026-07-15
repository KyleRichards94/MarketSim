using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// AMPLIFIER — the trend-follower. Measures the return over a lookback window and chases it:
// buys strength, sells weakness, with marketable orders sized to conviction. Feeds moves back
// into themselves → breakouts, runs, blow-off tops.
public sealed class MomentumStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // How many recent prices the trend is measured over, and the minimum absolute return over
    // that lookback that counts as a trend worth chasing.
    private const int LookbackTicks = 8;
    private const double EntryThresholdReturn = 0.0015;

    // Conviction cap: a monster trend sizes at most this multiple of the base quantity.
    private const double MaxConvictionMultiple = 3.0;

    private const double IdleProbability = 0.35;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.RandomNumberGenerator.NextDouble() < IdleProbability)
            return null;
        if (marketView.RecentPrices.Count < LookbackTicks)
            return null;

        var _PriceThen = marketView.RecentPrices[^LookbackTicks];
        if (_PriceThen <= 0m)
            return null;

        var _LookbackReturn = (double)((marketView.LastTradedPrice - _PriceThen) / _PriceThen);
        if (Math.Abs(_LookbackReturn) < EntryThresholdReturn)
            return null;

        var _Conviction = Math.Min(Math.Abs(_LookbackReturn) / EntryThresholdReturn, MaxConvictionMultiple);
        var _Quantity = OrderSizing.Whole(this.RandomNumberGenerator.NextInt(4, 15) * _Conviction);

        return _LookbackReturn > 0
            ? new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _Quantity)
            : new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _Quantity);
    }

    #endregion
}
