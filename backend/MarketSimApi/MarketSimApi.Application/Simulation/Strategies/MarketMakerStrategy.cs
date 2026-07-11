using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// LIQUIDITY — the market maker. Rests passive quotes around the mid, alternating sides each
// tick, skewing its centre against its own inventory so it sheds risk. In calm tape it holds
// the spread tight; when recent volatility spikes it widens — and often pulls quotes entirely,
// opening the liquidity air-pockets that make every other archetype's move hit harder.
public sealed class MarketMakerStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // Half-spread quoted in calm markets, and how strongly recent volatility widens it.
    private const double CalmHalfSpread = 0.0012;
    private const double VolatilitySpreadGain = 6.0;

    // Recent absolute per-tick return above which the maker considers the tape violent, and the
    // chance it simply pulls its quote that tick (the air-pocket).
    private const double PanicVolatility = 0.006;
    private const double PullQuoteProbability = 0.6;

    // How far accumulated inventory shifts the quote centre (per unit of full risk budget).
    private const double InventorySkewGain = 0.004;
    private const int InventoryRiskBudget = 300;

    private const int VolatilityWindowTicks = 6;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    // Signed inventory this maker believes it holds (buys add, sells subtract).
    private int m_InventoryQuantity;

    // Alternates which side gets quoted each tick, so one order per tick still makes two-sided
    // markets over time.
    private bool m_QuoteBidNext = true;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        var _RecentVolatility = MeasureRecentVolatility(marketView.RecentPrices);

        // Violent tape: widen dramatically or step away entirely.
        if (_RecentVolatility > PanicVolatility * Math.Max(1.0, tickContext.VolatilityScale)
            && this.RandomNumberGenerator.NextDouble() < PullQuoteProbability)
            return null;

        var _HalfSpread = CalmHalfSpread + _RecentVolatility * VolatilitySpreadGain;

        // Long inventory shifts quotes down (keener to sell, meaner to buy); short shifts up.
        var _InventoryPressure = Math.Clamp(this.m_InventoryQuantity / (double)InventoryRiskBudget, -1.0, 1.0);
        var _QuoteCentre = marketView.LastTradedPrice * (1m - (decimal)(_InventoryPressure * InventorySkewGain));

        var _QuoteSide = this.m_QuoteBidNext ? OrderSide.Buy : OrderSide.Sell;
        this.m_QuoteBidNext = !this.m_QuoteBidNext;

        var _QuotePrice = _QuoteSide == OrderSide.Buy
            ? OrderPricing.Round(_QuoteCentre * (1m - (decimal)_HalfSpread))
            : OrderPricing.Round(_QuoteCentre * (1m + (decimal)_HalfSpread));

        var _Quantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(8, 25), tickContext.VolumeScale);
        this.m_InventoryQuantity += _QuoteSide == OrderSide.Buy ? _Quantity : -_Quantity;

        return new OrderIntent(_QuoteSide, _QuotePrice, _Quantity);
    }

    // Average absolute per-tick return over the last few ticks — the maker's fear gauge.
    private static double MeasureRecentVolatility(IReadOnlyList<decimal> recentPrices)
    {
        if (recentPrices.Count < 2)
            return 0.0;

        var _SampleCount = Math.Min(VolatilityWindowTicks, recentPrices.Count - 1);
        var _SumOfAbsoluteReturns = 0.0;
        for (var _SampleIndex = 0; _SampleIndex < _SampleCount; _SampleIndex++)
        {
            var _Earlier = recentPrices[^(_SampleIndex + 2)];
            var _Later = recentPrices[^(_SampleIndex + 1)];
            if (_Earlier > 0m)
                _SumOfAbsoluteReturns += Math.Abs((double)((_Later - _Earlier) / _Earlier));
        }

        return _SumOfAbsoluteReturns / _SampleCount;
    }

    #endregion
}
