using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// LEVERAGE & RISK — the levered long. Enters oversized long positions with a hard stop under
// the entry. While price holds it sits tight; the moment price breaks the stop it force-sells
// the ENTIRE position at market. One bot's forced exit pushes price into the next bot's stop —
// the downside-cascade / flash-crash engine.
public sealed class LeveragedLongStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    private const double EnterProbability = 0.08;

    // Stop distance under entry and profit target above it.
    private const double StopLossPercent = 0.03;
    private const double TakeProfitPercent = 0.10;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    // The levered position this bot holds: quantity, where it got in, and where it bails.
    private int m_PositionQuantity;
    private decimal m_EntryPrice;
    private decimal m_StopPrice;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.m_PositionQuantity > 0)
            return this.ManageOpenPosition(marketView);

        if (this.RandomNumberGenerator.NextDouble() >= EnterProbability)
            return null;

        // Enter big — leverage means size — and set the stop the cascade will later find.
        var _EntryQuantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(25, 60), tickContext.VolumeScale);
        this.m_PositionQuantity = _EntryQuantity;
        this.m_EntryPrice = marketView.LastTradedPrice;
        this.m_StopPrice = OrderPricing.Round(marketView.LastTradedPrice * (1m - (decimal)StopLossPercent));

        return new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _EntryQuantity);
    }

    private OrderIntent? ManageOpenPosition(MarketView marketView)
    {
        // STOPPED OUT: dump everything at market, whatever it costs. This is the cascade.
        if (marketView.LastTradedPrice <= this.m_StopPrice)
            return this.ExitPosition(marketView);

        // Target hit: take the win calmly.
        if (marketView.LastTradedPrice >= this.m_EntryPrice * (1m + (decimal)TakeProfitPercent))
            return this.ExitPosition(marketView);

        return null;
    }

    private OrderIntent ExitPosition(MarketView marketView)
    {
        var _ExitQuantity = this.m_PositionQuantity;
        this.m_PositionQuantity = 0;
        this.m_EntryPrice = 0m;
        this.m_StopPrice = 0m;

        return new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _ExitQuantity);
    }

    #endregion
}
