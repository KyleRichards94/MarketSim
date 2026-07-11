using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// LEVERAGE & RISK — the short seller. Sells stock it does not own when the tape looks weak or
// the price is stretched above fair value, hoping to buy back cheaper. If price RISES through
// its pain threshold instead, it must buy the whole position back at market — and shorts
// covering into a rising market are what turn rallies into violent squeezes.
public sealed class ShortSellerStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    private const double EnterProbability = 0.08;

    // Entry filters: shorts want a falling tape or a price stretched above the anchor.
    private const int WeakTapeLookbackTicks = 5;
    private const double OvervaluedThreshold = 0.03;

    // The move against the position that forces a cover (the squeeze trigger), and the profit
    // at which it covers voluntarily.
    private const double SqueezeTriggerPercent = 0.03;
    private const double TakeProfitPercent = 0.08;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    // The open short: how many shares are owed, and where they were borrowed-and-sold.
    private int m_ShortQuantity;
    private decimal m_EntryPrice;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.m_ShortQuantity > 0)
            return this.ManageOpenShort(marketView);

        if (this.RandomNumberGenerator.NextDouble() >= EnterProbability)
            return null;
        if (!LooksShortable(marketView))
            return null;

        var _ShortQuantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(20, 50), tickContext.VolumeScale);
        this.m_ShortQuantity = _ShortQuantity;
        this.m_EntryPrice = marketView.LastTradedPrice;

        return new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _ShortQuantity);
    }

    private OrderIntent? ManageOpenShort(MarketView marketView)
    {
        // SQUEEZED: price ran against the short — buy everything back at market, NOW. Covering
        // buys into a rising tape are the upside mirror of the levered long's cascade.
        if (marketView.LastTradedPrice >= this.m_EntryPrice * (1m + (decimal)SqueezeTriggerPercent))
            return this.CoverShort(marketView);

        // Price fell as hoped: cover for profit.
        if (marketView.LastTradedPrice <= this.m_EntryPrice * (1m - (decimal)TakeProfitPercent))
            return this.CoverShort(marketView);

        return null;
    }

    private OrderIntent CoverShort(MarketView marketView)
    {
        var _CoverQuantity = this.m_ShortQuantity;
        this.m_ShortQuantity = 0;
        this.m_EntryPrice = 0m;

        return new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _CoverQuantity);
    }

    // Weak tape (price below where it was a few ticks ago) or stretched above fair value.
    private static bool LooksShortable(MarketView marketView)
    {
        var _StretchedAboveAnchor = marketView.AnchorPrice > 0m
            && (double)((marketView.LastTradedPrice - marketView.AnchorPrice) / marketView.AnchorPrice) > OvervaluedThreshold;

        var _TapeIsWeak = marketView.RecentPrices.Count >= WeakTapeLookbackTicks
            && marketView.LastTradedPrice < marketView.RecentPrices[^WeakTapeLookbackTicks];

        return _StretchedAboveAnchor || _TapeIsWeak;
    }

    #endregion
}
