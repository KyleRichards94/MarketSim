using MarketSimApi.Application.Simulation.Determinism;

namespace MarketSimApi.Application.Simulation;

// The simplest possible participant: on some ticks it quotes an order near the last price.
// Two forces shape that quote — random noise (scaled to the tick's time span) and the tick's
// directional pressure (from sector correlation / news shocks), which both biases which side
// it takes and nudges the price it centres on. At real-time the orders are small and calm;
// ramped up, they are large with wider (but capped) moves. A stand-in until real archetypes land.
// The random stream is this bot's OWN seeded stream — deterministic per scenario seed.
public sealed class RandomStrategy(IRandomSource randomNumberGenerator) : ITradingStrategy
{
    #region - - - Fields - - -

    // Fraction of ticks the bot sits out, so the tape does not fire on every bot every tick.
    private const double IdleProbability = 0.4;

    // How hard directional pressure skews the buy/sell coin-flip. At full pressure (±1) the
    // buy probability swings to 0.5 ± this, so a strong shock produces a lopsided order flow.
    private const double DirectionalBiasStrength = 0.45;

    // How much directional pressure shifts the centre price this bot quotes around, before the
    // per-tick random noise is layered on. Scaled by VolatilityScale so a longer span moves more.
    private const double DriftPriceGain = 0.0008;

    // Per-order random price move at real-time (fraction of price), and the ceiling it may reach
    // once scaled for long spans. The cap keeps a day-in-one-tick from gapping the price wildly.
    private const double BaseNoisePercent = 0.0008;
    private const double MaxNoisePercent = 0.03;

    private readonly IRandomSource RandomNumberGenerator = randomNumberGenerator;

    #endregion

    #region - - - Methods - - -

    public OrderIntent? Decide(MarketView marketView, TickContext tickContext)
    {
        if (this.RandomNumberGenerator.NextDouble() < IdleProbability)
            return null;

        // Lean into the pressure: positive pressure -> more buyers -> upward price push.
        var _BuyProbability = Math.Clamp(0.5 + DirectionalBiasStrength * tickContext.DriftPressure, 0.05, 0.95);
        var _OrderSide = this.RandomNumberGenerator.NextDouble() < _BuyProbability ? OrderSide.Buy : OrderSide.Sell;

        // Centre the quote where pressure is dragging price, then layer on capped random noise.
        var _DirectionalMove = (decimal)(tickContext.DriftPressure * DriftPriceGain * tickContext.VolatilityScale);
        var _NoisePercent = Math.Min(BaseNoisePercent * tickContext.VolatilityScale, MaxNoisePercent);
        var _NoiseMove = (decimal)(_NoisePercent * (this.RandomNumberGenerator.NextDouble() * 2 - 1));

        var _CentrePrice = marketView.LastTradedPrice * (1m + _DirectionalMove);
        var _QuotedPrice = Math.Round(_CentrePrice * (1m + _NoiseMove), 2);
        if (_QuotedPrice <= 0m)
            _QuotedPrice = 0.01m;

        // Volume grows linearly with time, so a day-tick carries a day's worth of quantity.
        var _OrderQuantity = (int)Math.Ceiling(this.RandomNumberGenerator.NextInt(1, 25) * tickContext.VolumeScale);
        return new OrderIntent(_OrderSide, _QuotedPrice, _OrderQuantity);
    }

    #endregion
}
