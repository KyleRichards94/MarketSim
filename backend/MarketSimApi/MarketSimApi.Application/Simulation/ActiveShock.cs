namespace MarketSimApi.Application.Simulation;

// A shock template that has fired on a specific ticker and is currently in force. It exerts a
// steady directional pressure on price until its duration (in simulated time) elapses, and it
// can resolve itself into a client-facing article view with the {ticker}/{sector} tokens filled.
public sealed class ActiveShock
{
    #region - - - Fields - - -

    // Converts a template's magnitude (a price fraction, e.g. 0.20) into a directional pressure
    // strength in [0, 1]. A 20% magnitude maxes out the pressure; smaller magnitudes push less.
    private const double MagnitudeToStrength = 5.0;

    #endregion

    #region - - - Constructors - - -

    public ActiveShock(ShockTemplate template, string tickerSymbol, string tickerSector, DateTime startedAt)
    {
        this.Template = template;
        this.TickerSymbol = tickerSymbol;
        this.TickerSector = tickerSector;
        this.StartedAt = startedAt;
        this.EndsAt = startedAt.AddSeconds(template.DurationSeconds);
    }

    #endregion

    #region - - - Properties - - -

    public ShockTemplate Template { get; }
    public string TickerSymbol { get; }
    public string TickerSector { get; }
    public DateTime StartedAt { get; }
    public DateTime EndsAt { get; }

    // Signed directional pressure in [-1, 1] this shock exerts on its ticker while active.
    public double DirectionalPressure
        => this.Template.DirectionSign * Math.Clamp((double)this.Template.Magnitude * MagnitudeToStrength, 0d, 1d);

    #endregion

    #region - - - Methods - - -

    public bool HasExpired(DateTime simulationTime) => simulationTime >= this.EndsAt;

    // The article + live metadata for broadcast, with placeholders resolved to this ticker.
    public ActiveShockView ToView(DateTime simulationTime)
    {
        var _RemainingSeconds = (int)Math.Max(0d, (this.EndsAt - simulationTime).TotalSeconds);

        return new ActiveShockView(
            this.Fill(this.Template.Headline),
            this.Fill(this.Template.Details),
            this.Fill(this.Template.Forecasts),
            this.Fill(this.Template.ExpertOpinions),
            this.Template.DirectionSign >= 0 ? "Bullish" : "Bearish",
            this.Template.Magnitude,
            this.Template.DurationSeconds,
            _RemainingSeconds,
            this.Template.SectorFlowOn);
    }

    private string Fill(string text)
        => text.Replace("{ticker}", this.TickerSymbol).Replace("{sector}", this.TickerSector);

    #endregion
}
