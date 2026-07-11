using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// BRAKE — the contrarian. Compares price to its own recent moving average and fades the
// deviation: sells rallies, buys dips. The counter-force to momentum — produces reversals and
// snap-backs, and stops trends compounding forever.
public sealed class MeanReversionStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // The moving-average window, and the deviation from it (at real-time scale) worth fading.
    private const int AverageWindowTicks = 12;
    private const double DeviationBand = 0.004;

    private const double MaxConvictionMultiple = 3.0;
    private const double IdleProbability = 0.35;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.RandomNumberGenerator.NextDouble() < IdleProbability)
            return null;
        if (marketView.RecentPrices.Count < AverageWindowTicks)
            return null;

        var _MovingAverage = 0m;
        for (var _WindowIndex = 1; _WindowIndex <= AverageWindowTicks; _WindowIndex++)
            _MovingAverage += marketView.RecentPrices[^_WindowIndex];
        _MovingAverage /= AverageWindowTicks;

        if (_MovingAverage <= 0m)
            return null;

        var _Deviation = (double)((marketView.LastTradedPrice - _MovingAverage) / _MovingAverage);
        var _ScaledBand = DeviationBand * Math.Max(1.0, tickContext.VolatilityScale);
        if (Math.Abs(_Deviation) < _ScaledBand)
            return null;

        var _Conviction = Math.Min(Math.Abs(_Deviation) / _ScaledBand, MaxConvictionMultiple);
        var _Quantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(4, 15) * _Conviction, tickContext.VolumeScale);

        // Stretched above the average -> fade it down; stretched below -> buy the dip.
        return _Deviation > 0
            ? new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _Quantity)
            : new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _Quantity);
    }

    #endregion
}
