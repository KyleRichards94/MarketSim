using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// AMPLIFIER — the crowd-joiner. Watches the recent buy/sell aggressor imbalance and, once it
// passes a fear/greed threshold, piles onto the crowded side with marketable orders. Its own
// trades deepen the imbalance that recruited it → bubbles, panics, and regime flips.
public sealed class HerdStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // The imbalance level ([-1, 1]) at which the herd instinct kicks in.
    private const double JoinThreshold = 0.35;

    private const double IdleProbability = 0.25;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.RandomNumberGenerator.NextDouble() < IdleProbability)
            return null;

        var _CrowdImbalance = marketView.BuySellImbalance;
        if (Math.Abs(_CrowdImbalance) < JoinThreshold)
            return null;

        // Size with how lopsided the crowd is: a full stampede trades at roughly double weight.
        var _StampedeMultiple = 1.0 + Math.Abs(_CrowdImbalance);
        var _Quantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(4, 14) * _StampedeMultiple, tickContext.VolumeScale);

        return _CrowdImbalance > 0
            ? new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _Quantity)
            : new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _Quantity);
    }

    #endregion
}
