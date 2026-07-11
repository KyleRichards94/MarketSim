namespace MarketSimApi.Domain.Entities;

// A hand-authored shock template. At runtime one is drawn for a ticker in its sector, its
// {ticker}/{sector} placeholders are filled, and it drives a decaying price move plus flow-on
// to related sectors. Stored in the DB and fully CRUD-able; later this becomes a shock portal
// / AI-generated feed, but the runtime only ever sees rows of this shape.
public class NewsEvent
{
    public Guid ID { get; set; }

    // The sector this event applies to (Tech / Infrastructure / Commodities / Social).
    public required string Sector { get; set; }

    // The article. Headline = "Event"; the prose fields may contain {ticker}/{sector} tokens
    // that are substituted when the shock fires on a specific stock.
    public required string Headline { get; set; }
    public required string Details { get; set; }
    public required string Forecasts { get; set; }
    public required string ExpertOpinions { get; set; }

    // Shock metadata.
    public ShockDirection Direction { get; set; }
    public decimal Magnitude { get; set; }   // target move as a fraction of price, e.g. 0.08 = 8%
    public int DurationSeconds { get; set; }  // simulated time the shock decays over

    // Flow-on vectors: JSON map of other sector -> coefficient, e.g. {"Social":0.4,"Commodities":-0.2}.
    // Kept as JSON so the set of affected sectors is open-ended and the row stays simple to seed.
    public required string FlowOn { get; set; }
}
