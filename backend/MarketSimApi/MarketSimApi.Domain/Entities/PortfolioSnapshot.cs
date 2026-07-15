namespace MarketSimApi.Domain.Entities;

// One frame of a portfolio's replay: the full account state at a known point on the session's
// tick timeline. TickIndex is the replay key — the market path is a pure function of
// (seed, span, tick index), so re-running the seed and stepping to TickIndex reproduces the
// exact market this state was marked against. SimTime places the frame on the simulated
// calendar; CapturedAt records when it really happened (wall clock), for pacing playback.
//
// Snapshots are journaled by the session's broadcast loop (one per shipped frame while the
// state is changing — unchanged frames are skipped, so idle portfolios don't grow the table).
public class PortfolioSnapshot
{
    #region - - - Properties - - -

    public long ID { get; set; }
    public Guid PortfolioID { get; set; }

    // Position on the session's tick timeline (continues from the warm-up ticks).
    public long TickIndex { get; set; }

    public DateTime SimTime { get; set; }
    public DateTime CapturedAt { get; set; }

    public decimal Cash { get; set; }

    // Mark-to-market account value at this tick: cash + every open position at last price.
    public decimal Equity { get; set; }

    public decimal RealizedPnL { get; set; }

    // The open positions at this tick as JSON — [{symbol, quantity, averageCost, markPrice,
    // unrealizedPnL}] — kept schemaless so replay payloads round-trip without a join table.
    public string PositionsJson { get; set; } = "[]";

    #endregion
}
