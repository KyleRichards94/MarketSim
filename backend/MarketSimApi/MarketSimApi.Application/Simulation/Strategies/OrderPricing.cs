namespace MarketSimApi.Application.Simulation.Strategies;

// Shared pricing arithmetic for the archetypes. "Marketable" prices cross the spread so the
// order executes immediately against resting liquidity — the aggressive orders that move price.
internal static class OrderPricing
{
    #region - - - Fields - - -

    // How far past the touch a marketable order reaches, so it sweeps a level or two instead of
    // stopping at the very first resting order.
    private const decimal AggressionPad = 0.02m;

    #endregion

    #region - - - Methods - - -

    public static decimal MarketableBuy(MarketView marketView)
        => Round((marketView.BestAskPrice ?? marketView.LastTradedPrice) + AggressionPad);

    public static decimal MarketableSell(MarketView marketView)
        => Round((marketView.BestBidPrice ?? marketView.LastTradedPrice) - AggressionPad);

    public static decimal Round(decimal price)
        => Math.Max(0.01m, Math.Round(price, 2));

    #endregion
}
