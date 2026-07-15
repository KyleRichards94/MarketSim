namespace MarketSimApi.Application.Simulation;

// A shock template that has fired on a specific ticker and is currently in force. Its lifetime
// is measured in TICKS (converted from the template's simulated duration by the session's span,
// clamped to a sane band), so shocks play out over a comparable number of ticks whatever the
// session's time horizon. It exerts a steady directional pressure on price until it expires,
// and resolves into a client-facing article view with the {ticker}/{sector} tokens filled.
public sealed class ActiveShock
{
    #region - - - Fields - - -

    // Converts a template's magnitude (a price fraction, e.g. 0.20) into a directional pressure
    // strength in [0, 1]. A 20% magnitude maxes out the pressure; smaller magnitudes push less.
    private const double MagnitudeToStrength = 5.0;

    #endregion

    #region - - - Constructors - - -

    public ActiveShock(ShockTemplate template, string tickerSymbol, string tickerSector, long startTickIndex, int durationTicks)
    {
        this.Template = template;
        this.TickerSymbol = tickerSymbol;
        this.TickerSector = tickerSector;
        this.StartTickIndex = startTickIndex;
        this.DurationTicks = durationTicks;
        this.EndsAtTick = startTickIndex + durationTicks;
    }

    #endregion

    #region - - - Properties - - -

    public ShockTemplate Template { get; }
    public string TickerSymbol { get; }
    public string TickerSector { get; }
    public long StartTickIndex { get; }
    public int DurationTicks { get; }
    public long EndsAtTick { get; }

    // Signed directional pressure in [-1, 1] this shock exerts on its ticker while active.
    public double DirectionalPressure
        => this.Template.DirectionSign * Math.Clamp((double)this.Template.Magnitude * MagnitudeToStrength, 0d, 1d);

    #endregion

    #region - - - Methods - - -

    public bool HasExpired(long currentTickIndex) => currentTickIndex >= this.EndsAtTick;

    // The article + live metadata for broadcast, with placeholders resolved to this ticker.
    // Durations are reported in SIMULATED seconds (ticks x the session's span) for the UI.
    public ActiveShockView ToView(long currentTickIndex, double simSpanSecondsPerTick)
    {
        var _RemainingTicks = Math.Max(0L, this.EndsAtTick - currentTickIndex);

        return new ActiveShockView(
            this.Fill(this.Template.Headline),
            this.Fill(this.Template.Details),
            this.Fill(this.Template.Forecasts),
            this.Fill(this.Template.ExpertOpinions),
            this.Template.DirectionSign >= 0 ? "Bullish" : "Bearish",
            this.Template.Magnitude,
            (int)(this.DurationTicks * simSpanSecondsPerTick),
            (int)(_RemainingTicks * simSpanSecondsPerTick),
            this.Template.SectorFlowOn);
    }

    private string Fill(string text)
        => text.Replace("{ticker}", this.TickerSymbol).Replace("{sector}", this.TickerSector);

    #endregion
}
