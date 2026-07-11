using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation.Strategies;

// EVENT-DRIVEN — the headline chaser. The shock engine supplies smooth directional pressure;
// this bot turns it into a SPIKE-AND-FADE: while a shock is fresh it piles hard into its
// direction (overshoot), and as the shock ages it unwinds the whole position (retrace).
public sealed class NewsOverreactorStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // A shock counts as "fresh" while more than this fraction of its life remains, and the bot
    // starts unwinding once less than the fade fraction remains (or the shock has expired).
    private const double FreshFraction = 0.6;
    private const double FadeFraction = 0.35;

    private const double PileInProbability = 0.7;

    // Position accumulated into the shock (signed: + long, - short), unwound as it ages.
    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    private int m_SignedPosition;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        var _Shock = marketView.ActiveShock;

        // No shock (or a dying one) while holding a position -> unwind everything: the retrace.
        if (this.m_SignedPosition != 0 && (_Shock is null || _Shock.RemainingFraction < FadeFraction))
            return this.UnwindPosition(marketView);

        // A fresh shock -> pile into its direction with conviction scaled by its magnitude.
        if (_Shock is not null && _Shock.RemainingFraction > FreshFraction
            && this.RandomNumberGenerator.NextDouble() < PileInProbability)
        {
            var _MagnitudeMultiple = 1.0 + (double)_Shock.Magnitude * 10.0;
            var _Quantity = OrderSizing.ScaleToSpan(this.RandomNumberGenerator.NextInt(8, 20) * _MagnitudeMultiple, tickContext.VolumeScale);

            if (_Shock.DirectionSign > 0)
            {
                this.m_SignedPosition += _Quantity;
                return new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _Quantity);
            }

            this.m_SignedPosition -= _Quantity;
            return new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _Quantity);
        }

        return null;
    }

    private OrderIntent UnwindPosition(MarketView marketView)
    {
        var _UnwindQuantity = Math.Abs(this.m_SignedPosition);
        var _UnwindSide = this.m_SignedPosition > 0 ? OrderSide.Sell : OrderSide.Buy;
        this.m_SignedPosition = 0;

        return _UnwindSide == OrderSide.Buy
            ? new OrderIntent(OrderSide.Buy, OrderPricing.MarketableBuy(marketView), _UnwindQuantity)
            : new OrderIntent(OrderSide.Sell, OrderPricing.MarketableSell(marketView), _UnwindQuantity);
    }

    #endregion
}
