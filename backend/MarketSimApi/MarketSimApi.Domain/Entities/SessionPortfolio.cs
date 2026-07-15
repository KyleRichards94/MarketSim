namespace MarketSimApi.Domain.Entities;

// One user's trading account inside one session run — 1 user x 1 session = 1 portfolio,
// created the first time an authenticated user joins the session's stream. This row is the
// portfolio's PERSISTED spine (cash and realized P&L move only when orders fill); the live
// mark-to-market view (equity, unrealized P&L, open positions) is computed in-memory against
// the running market and journaled into PortfolioSnapshot rows for replay.
public class SessionPortfolio
{
    #region - - - Properties - - -

    public Guid ID { get; set; }
    public Guid SessionID { get; set; }
    public Guid UserID { get; set; }

    // The cash the user opened the session with — the baseline every P&L figure is measured
    // against. Constant per game-type for fairness (a future SessionDefinition knob).
    public decimal StartingCash { get; set; }

    // Spendable cash right now: falls when a buy fills, rises when a sell fills.
    public decimal Cash { get; set; }

    // P&L banked by closed positions. Unrealized P&L is never stored here — it is a live
    // function of the market and belongs to the stream/snapshots.
    public decimal RealizedPnL { get; set; }

    public DateTime CreatedAt { get; set; }

    #endregion
}
